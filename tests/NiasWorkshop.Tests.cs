using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace NiasWorkshop.Tests
{
    internal static class TestProgram
    {
        private static int passed;
        private static int failed;

        [STAThread]
        private static int Main()
        {
            Run("SpoolInventory.Normalize legacy data", NormalizeLegacyData);
            Run("SpoolInventory.Normalize quantity 0", NormalizeEmptyQuantity);
            Run("SpoolInventory.Normalize expands and trims", NormalizeExistingList);
            Run("SpoolInventory.Sync sorts and sets open spool", SyncSortsAndSetsOpen);
            Run("SpoolInventory.SetQuantity adds and trims spools", SetQuantityBehavior);
            Run("SpoolInventory.Consume deducts selected spool", ConsumeBehavior);
            Run("SpoolInventory.FinishOpen removes open spool", FinishOpenBehavior);
            Run("SpoolInventory.ApplyEdit creates new spool", ApplyEditNewSpool);
            Run("SpoolInventory.ApplyEdit preserves other spools", ApplyEditExistingSpool);
            Run("SpoolInventory.ApplyEdit adds and trims spools", ApplyEditQuantityChanges);
            Run("SpoolInventory.ApplyEdit clamps weight changes", ApplyEditWeightChange);
            Run("SpoolInventory.ApplyExplicitEdit and FinishAt", ExplicitSpoolEditing);
            Run("EmbeddedStore save, backups and clone", StoreSaveBackupsAndClone);
            Run("EmbeddedStore backup ring retention", BackupRingRetention);
            Run("EmbeddedStore legacy ADS compatibility", LegacyAdsCompatibility);
            Run("EmbeddedStore backup file export/import", BackupFileRoundTrip);
            Run("EmbeddedStore rejects invalid backup files", InvalidBackupFiles);
            Run("EmbeddedStore backup selection and restore", BackupSelectionAndRestore);
            Run("InventoryOperations shopping purchase conversion", ShoppingPurchaseConversion);
            Run("InventoryOperations duplicate filament/nozzle merge", DuplicateMerging);
            Run("LowStockSettings configurable thresholds", ConfigurableLowStock);
            Run("InventoryOperations add low-stock to shopping list", AddLowStockToShoppingList);
            Run("InventoryOperations usage history events", UsageHistoryEvents);
            Run("HistoryOperations monthly insights and event cap", HistoryInsightsAndBound);
            Run("ExportService text, CSV and shopping list", ExportFormats);
            Run("AppInfo version and runtime metadata", AppInfoMetadata);
            Run("InventoryWarning missing-stream detection", MissingStreamWarning);

            Console.WriteLine();
            Console.WriteLine($"Passed: {passed}, Failed: {failed}");
            return failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                passed++;
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("FAIL  " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void AssertSequence(IEnumerable<int> actual, params int[] expected)
        {
            var values = actual.ToArray();
            Assert(values.SequenceEqual(expected),
                $"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", values)}]");
        }

        private static Spool NewSpool(int quantity, params int[] remainings) => new()
        {
            Brand = "Test",
            Type = "PLA",
            Color = "Black",
            SpoolWeightGrams = 1000,
            Quantity = quantity,
            RemainingGrams = remainings.Length > 0 ? remainings[0] : 0,
            SpoolRemainings = remainings.ToList()
        };

        private static void NormalizeLegacyData()
        {
            var spool = new Spool { SpoolWeightGrams = 1000, Quantity = 3, RemainingGrams = 450 };
            spool.SpoolRemainings = null!;
            SpoolInventory.Normalize(spool);
            AssertSequence(spool.SpoolRemainings, 450, 450, 450);
            Assert(spool.Quantity == 3, "Quantity should stay 3");
            Assert(spool.RemainingGrams == 450, "RemainingGrams should equal open spool");
        }

        private static void NormalizeEmptyQuantity()
        {
            var spool = new Spool { SpoolWeightGrams = 1000, Quantity = 0, RemainingGrams = 500 };
            SpoolInventory.Normalize(spool);
            Assert(spool.SpoolRemainings.Count == 0, "No spools expected");
            Assert(spool.Quantity == 0, "Quantity should be 0");
            Assert(spool.RemainingGrams == 0, "RemainingGrams should be 0");
        }

        private static void NormalizeExistingList()
        {
            var expanded = new Spool { SpoolWeightGrams = 1000, Quantity = 3, RemainingGrams = 200, SpoolRemainings = [800, 200] };
            SpoolInventory.Normalize(expanded);
            AssertSequence(expanded.SpoolRemainings, 200, 800, 1000);

            var trimmed = new Spool { SpoolWeightGrams = 1000, Quantity = 1, RemainingGrams = 0, SpoolRemainings = [200, 800] };
            SpoolInventory.Normalize(trimmed);
            AssertSequence(trimmed.SpoolRemainings, 200);
            Assert(trimmed.RemainingGrams == 200, "Open spool should be smallest remaining");
        }

        private static void SyncSortsAndSetsOpen()
        {
            var spool = new Spool { SpoolRemainings = [900, 200, 500] };
            SpoolInventory.Sync(spool);
            AssertSequence(spool.SpoolRemainings, 200, 500, 900);
            Assert(spool.Quantity == 3, "Quantity should match list count");
            Assert(spool.RemainingGrams == 200, "RemainingGrams should be open spool");
        }

        private static void SetQuantityBehavior()
        {
            var spool = NewSpool(2, 200, 800);
            SpoolInventory.SetQuantity(spool, 4);
            AssertSequence(spool.SpoolRemainings, 200, 800, 1000, 1000);
            Assert(spool.Quantity == 4 && spool.RemainingGrams == 200, "Expected 4 spools with open 200 g");

            SpoolInventory.SetQuantity(spool, 1);
            AssertSequence(spool.SpoolRemainings, 200);
            Assert(spool.Quantity == 1 && spool.RemainingGrams == 200, "Expected 1 spool with 200 g");

            SpoolInventory.SetQuantity(spool, 0);
            Assert(spool.SpoolRemainings.Count == 0 && spool.Quantity == 0 && spool.RemainingGrams == 0, "Expected empty stock");
        }

        private static void ConsumeBehavior()
        {
            var spool = NewSpool(2, 200, 800);
            SpoolInventory.Consume(spool, 1, 300);
            AssertSequence(spool.SpoolRemainings, 200, 500);
            Assert(spool.RemainingGrams == 200, "Open spool should remain 200 g");

            SpoolInventory.Consume(spool, 0, 300);
            AssertSequence(spool.SpoolRemainings, 0, 500);
            Assert(spool.Quantity == 2 && spool.RemainingGrams == 0, "Open spool should be empty");

            SpoolInventory.Consume(spool, 99, 100);
            AssertSequence(spool.SpoolRemainings, 0, 500);
            Assert(spool.RemainingGrams == 0, "Out-of-range index should target open spool");

            SpoolInventory.Consume(spool, 1, 0);
            AssertSequence(spool.SpoolRemainings, 0, 500);
        }

        private static void FinishOpenBehavior()
        {
            var spool = NewSpool(2, 200, 800);
            Assert(SpoolInventory.FinishOpen(spool), "First finish should succeed");
            AssertSequence(spool.SpoolRemainings, 800);
            Assert(spool.Quantity == 1 && spool.RemainingGrams == 800, "One full spool should remain");
            Assert(SpoolInventory.FinishOpen(spool), "Second finish should succeed");
            Assert(spool.Quantity == 0 && spool.RemainingGrams == 0, "All spools finished");
            Assert(!SpoolInventory.FinishOpen(spool), "Empty stock should not finish again");
        }

        private static void ApplyEditNewSpool()
        {
            var spool = NewSpool(0);
            SpoolInventory.ApplyEdit(spool, 3, 700, 1000);
            AssertSequence(spool.SpoolRemainings, 700, 700, 700);
            Assert(spool.Quantity == 3 && spool.RemainingGrams == 700, "New spools should use entered remaining grams");
        }

        private static void ApplyEditExistingSpool()
        {
            var spool = NewSpool(3, 200, 800, 1000);
            SpoolInventory.ApplyEdit(spool, 3, 450, 1000);
            AssertSequence(spool.SpoolRemainings, 450, 800, 1000);
            Assert(spool.Quantity == 3 && spool.RemainingGrams == 450, "Only open spool should change");

            SpoolInventory.ApplyEdit(spool, 2, 450, 1000);
            AssertSequence(spool.SpoolRemainings, 450, 800);
            Assert(spool.Quantity == 2 && spool.RemainingGrams == 450, "Trimming should drop highest remaining spool");
        }

        private static void ApplyEditQuantityChanges()
        {
            var spool = NewSpool(2, 200, 800);
            SpoolInventory.ApplyEdit(spool, 4, 200, 1000);
            AssertSequence(spool.SpoolRemainings, 200, 800, 1000, 1000);
            SpoolInventory.ApplyEdit(spool, 1, 200, 1000);
            AssertSequence(spool.SpoolRemainings, 200);
            Assert(spool.Quantity == 1 && spool.RemainingGrams == 200, "Expected one open spool");
        }

        private static void ApplyEditWeightChange()
        {
            var spool = NewSpool(2, 200, 800);
            SpoolInventory.ApplyEdit(spool, 2, 200, 500);
            AssertSequence(spool.SpoolRemainings, 200, 500);
            Assert(spool.SpoolWeightGrams == 500, "Weight should update");

            SpoolInventory.ApplyEdit(spool, 2, 900, 500);
            AssertSequence(spool.SpoolRemainings, 500, 500);
            Assert(spool.RemainingGrams == 500, "Remaining input should clamp to spool weight");
        }

        private static void ExplicitSpoolEditing()
        {
            var spool = NewSpool(2, 200, 800);
            SpoolInventory.ApplyExplicitEdit(spool, new[] { 650, 400 }, 1000);
            AssertSequence(spool.SpoolRemainings, 400, 650);
            Assert(spool.Quantity == 2 && spool.RemainingGrams == 400, "Explicit editing should preserve each entered spool value");

            SpoolInventory.ApplyExplicitEdit(spool, new[] { 1200, -5, 300 }, 1000);
            AssertSequence(spool.SpoolRemainings, 0, 300, 1000);
            Assert(spool.Quantity == 3, "Explicit editing should clamp values and update quantity");

            var finish = NewSpool(3, 200, 800, 1000);
            Assert(SpoolInventory.FinishAt(finish, 1), "FinishAt should remove the selected spool");
            AssertSequence(finish.SpoolRemainings, 200, 1000);
            Assert(!SpoolInventory.FinishAt(finish, 99) && !SpoolInventory.FinishAt(finish, -1),
                "Out-of-range spool finish should fail without changing inventory");
            AssertSequence(finish.SpoolRemainings, 200, 1000);
        }

        private static InventoryData AddSampleSpool(InventoryData data, string brand)
        {
            data.Spools.Add(new Spool
            {
                Brand = brand,
                Type = "PLA",
                Color = "Black",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 2,
                RemainingGrams = 600,
                SpoolRemainings = [400, 600],
                PricePerSpool = 20m,
                AddedAt = "2026-12-15T00:00:00Z"
            });
            return data;
        }

        private static void StoreSaveBackupsAndClone()
        {
            var initialStatus = EmbeddedStore.LoadWithStatus();
            var initial = initialStatus.Data;
            Assert(!initialStatus.HasInventoryStreams && initialStatus.Generation == 0, "Fresh test EXE should have no inventory stream");
            Assert(initial.Spools.Count == 0 && initial.Nozzles.Count == 0 && initial.ShoppingList.Count == 0, "Fresh test EXE should start empty");
            Assert(EmbeddedStore.ListBackups().Count == 0, "Fresh test EXE should have no backups");

            EmbeddedStore.Save(initial);
            var savedStatus = EmbeddedStore.LoadWithStatus();
            Assert(savedStatus.HasInventoryStreams && savedStatus.Generation == 1, "First save should create generation 1 stream");
            Assert(EmbeddedStore.ListBackups().Count == 0, "First save has no previous state to back up");

            var data = AddSampleSpool(new InventoryData(), "Alpha");
            HistoryOperations.RecordRestore(data, "Stored history");
            EmbeddedStore.Save(data);
            var backups = EmbeddedStore.ListBackups();
            Assert(backups.Count == 1, "Second save should create one backup");
            Assert(backups[0].Generation == 1 && backups[0].Data.Spools.Count == 0 && backups[0].SavedAtUtc.HasValue,
                "Backup should hold prior empty generation");

            data.Nozzles.Add(new NozzleStock { PrinterBrand = "Bambu Lab", System = "A1", Diameter = "0.4 mm", Material = "Brass", Quantity = 1 });
            EmbeddedStore.Save(data);
            backups = EmbeddedStore.ListBackups();
            var newest = backups.OrderByDescending(b => b.Generation).First();
            Assert(backups.Count == 2 && newest.Generation == 2, "Third save should keep two backups");
            Assert(newest.Data.Spools.Count == 1 && newest.Data.Spools[0].SpoolRemainings.SequenceEqual(new[] { 400, 600 }),
                "Backup should preserve per-spool remaining grams");
            Assert(newest.Data.Nozzles.Count == 0, "Backup should be previous generation");

            var loaded = EmbeddedStore.Load();
            Assert(loaded.Spools.Count == 1 && loaded.Nozzles.Count == 1, "Latest generation should load two item types");
            Assert(loaded.History.Count == 1 && loaded.History[0].Summary == "Stored history",
                "History events should persist in the EXE inventory stream");
            var clone = EmbeddedStore.Clone(loaded);
            clone.Spools[0].Brand = "Changed";
            clone.Spools[0].SpoolRemainings[0] = 1;
            clone.History[0].Summary = "Changed event";
            Assert(loaded.Spools[0].Brand == "Alpha" && loaded.Spools[0].SpoolRemainings[0] == 400, "Clone must be independent");
            Assert(loaded.History[0].Summary == "Stored history", "Clone history must be independent");
        }

        private static void BackupRingRetention()
        {
            var data = EmbeddedStore.Load();
            for (var i = 0; i < 12; i++)
            {
                AddSampleSpool(data, "Ring" + i);
                EmbeddedStore.Save(data);
            }
            var backups = EmbeddedStore.ListBackups();
            Assert(backups.Count == 10, "Backup ring should retain 10 slots, got " + backups.Count);
            var generations = backups.Select(b => b.Generation).OrderBy(g => g).ToList();
            Assert(generations.SequenceEqual(Enumerable.Range((int)generations[0], 10).Select(g => (long)g)),
                "Backup generations should be a contiguous range of 10");
            Assert(backups.All(b => b.SavedAtUtc.HasValue), "Every backup should have a timestamp");
            var loaded = EmbeddedStore.Load();
            Assert(loaded.Spools.Count == 13, "Current inventory should have all 13 spool entries, got " + loaded.Spools.Count);
            var latestBackup = backups.OrderByDescending(b => b.Generation).First();
            Assert(latestBackup.Generation == generations.Max() && latestBackup.Data.Spools.Count == loaded.Spools.Count - 1,
                "Newest backup should be one save behind current inventory");
        }

        private static void LegacyAdsCompatibility()
        {
            const string legacyJson = "{\"Generation\":1000,\"Data\":{\"Spools\":[{" +
                "\"Id\":\"11111111-2222-3333-4444-555555555555\",\"Brand\":\"Legacy\",\"Type\":\"PLA\",\"Color\":\"Black\"," +
                "\"Diameter\":\"1.75 mm\",\"SpoolWeightGrams\":1000,\"Quantity\":2,\"RemainingGrams\":350," +
                "\"PricePerSpool\":12.5,\"Notes\":\"\",\"AddedAt\":\"2026-01-01T00:00:00Z\"}]," +
                "\"Nozzles\":[{\"Id\":\"11111111-2222-3333-4444-555555555556\",\"PrinterBrand\":\"Bambu Lab\"," +
                "\"System\":\"A1\",\"Diameter\":\"0.4 mm\",\"Material\":\"Brass\",\"Quantity\":1," +
                "\"PricePerUnit\":10,\"Notes\":\"\",\"AddedAt\":\"2026-01-01T00:00:00Z\"}],\"ShoppingList\":[]}}";
            WriteAds(System.Windows.Forms.Application.ExecutablePath + ":NiasInventoryA", legacyJson);

            var loaded = EmbeddedStore.Load();
            Assert(loaded.Spools.Count == 1 && loaded.Nozzles.Count == 1, "Legacy inventory should load");
            var spool = loaded.Spools[0];
            Assert(spool.Brand == "Legacy" && spool.Quantity == 2, "Legacy spool fields should load");
            AssertSequence(spool.SpoolRemainings, 350, 350);
            Assert(spool.RemainingGrams == 350, "Legacy RemainingGrams should become per-spool default");
        }

        private static void BackupFileRoundTrip()
        {
            var path = Path.Combine(Path.GetTempPath(), "NiasWorkshop-test-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var data = new InventoryData();
                data.Spools.Add(new Spool
                {
                    Brand = "Exported",
                    Type = "PETG",
                    Color = "Blue",
                    Diameter = "1.75 mm",
                    SpoolWeightGrams = 1000,
                    Quantity = 2,
                    RemainingGrams = 300,
                    SpoolRemainings = [300, 900],
                    PricePerSpool = 24.5m,
                    Notes = "shelf A"
                });
                data.Nozzles.Add(new NozzleStock
                {
                    PrinterBrand = "Bambu Lab",
                    System = "A1",
                    Diameter = "0.4 mm",
                    Material = "Hardened steel",
                    Quantity = 3,
                    PricePerUnit = 11.75m
                });
                data.ShoppingList.Add(new ShoppingItem
                {
                    Name = "Bambu Lab PLA Basic · Black",
                    Category = "Filament",
                    Brand = "Bambu Lab",
                    Type = "PLA Basic",
                    Color = "Black",
                    Diameter = "1.75 mm",
                    SpoolWeightGrams = 1000,
                    Quantity = 2,
                    Unit = "spools",
                    PricePerSpool = 21.99m
                });
                data.History.Add(new HistoryEvent
                {
                    TimestampUtc = "2026-12-15T10:00:00.0000000Z",
                    EventType = HistoryOperations.TypeRestore,
                    Category = "Backup",
                    Summary = "Before export",
                    Quantity = 1
                });

                EmbeddedStore.ExportBackupFile(data, path);
                var text = File.ReadAllText(path);
                Assert(text.IndexOf("NiasWorkshopInventoryBackup", StringComparison.Ordinal) >= 0, "Export should include format marker");
                Assert(text.IndexOf("PricePerSpool", StringComparison.Ordinal) >= 0, "Export should include price fields");

                var imported = EmbeddedStore.ImportBackupFile(path);
                Assert(imported.Spools.Count == 1 && imported.Nozzles.Count == 1 && imported.ShoppingList.Count == 1,
                    "Import should restore all item types");
                Assert(imported.Spools[0].Brand == "Exported" && imported.Spools[0].PricePerSpool == 24.5m,
                    "Spool fields should round-trip");
                AssertSequence(imported.Spools[0].SpoolRemainings, 300, 900);
                Assert(imported.Nozzles[0].Quantity == 3 && imported.Nozzles[0].PricePerUnit == 11.75m,
                    "Nozzle fields should round-trip");
                Assert(imported.ShoppingList[0].Quantity == 2 && imported.ShoppingList[0].PricePerSpool == 21.99m,
                    "Shopping price fields should round-trip");
                Assert(imported.History.Count == 1 && imported.History[0].Summary == "Before export",
                    "Usage history should round-trip through backup files");
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static void InvalidBackupFiles()
        {
            var folder = Path.Combine(Path.GetTempPath(), "NiasWorkshop-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var empty = Path.Combine(folder, "empty.json");
                File.WriteAllText(empty, "");
                AssertThrowsInvalid(empty, "empty file");

                var badJson = Path.Combine(folder, "bad.json");
                File.WriteAllText(badJson, "{not valid json");
                AssertThrowsInvalid(badJson, "invalid JSON");

                var plainInventory = Path.Combine(folder, "plain.json");
                File.WriteAllText(plainInventory, "{\"Spools\":[],\"Nozzles\":[],\"ShoppingList\":[]}");
                AssertThrowsInvalid(plainInventory, "plain inventory JSON");

                var wrongVersion = Path.Combine(folder, "future.json");
                File.WriteAllText(wrongVersion, "{\"Format\":\"NiasWorkshopInventoryBackup\",\"Version\":99,\"Data\":{\"Spools\":[]}}");
                AssertThrowsInvalid(wrongVersion, "unsupported version");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
        }

        private static void AssertThrowsInvalid(string path, string label)
        {
            try
            {
                EmbeddedStore.ImportBackupFile(path);
            }
            catch (InvalidDataException)
            {
                return;
            }
            throw new Exception("Expected InvalidDataException for " + label);
        }

        private static void MissingStreamWarning()
        {
            var remembered = new InventoryWarning.RememberedState
            {
                LastPath = @"C:\Old\NiasWorkshop.exe",
                FilamentCount = 2,
                NozzleCount = 1,
                ShoppingCount = 0
            };
            var empty = new InventoryData();
            Assert(InventoryWarning.ShouldWarn(false, empty, @"C:\New\NiasWorkshop.exe", remembered),
                "Empty copied EXE should warn when last-known inventory was non-empty");
            Assert(InventoryWarning.ShouldWarn(false, empty, @"C:\Old\NiasWorkshop.exe", remembered),
                "Replaced EXE at remembered path should warn when streams are missing");
            Assert(!InventoryWarning.ShouldWarn(true, empty, @"C:\New\NiasWorkshop.exe", remembered),
                "EXE with inventory streams should not warn");
            Assert(!InventoryWarning.ShouldWarn(false, AddSampleSpool(new InventoryData(), "Local"), @"C:\New\NiasWorkshop.exe", remembered),
                "Non-empty current inventory should not warn");
            Assert(!InventoryWarning.ShouldWarn(false, empty, @"C:\New\NiasWorkshop.exe", new InventoryWarning.RememberedState { LastPath = @"C:\Old\NiasWorkshop.exe" }),
                "No remembered items should not warn");
            remembered.LastWarningPath = @"C:\New\NiasWorkshop.exe";
            Assert(!InventoryWarning.ShouldWarn(false, empty, @"C:\New\NiasWorkshop.exe", remembered),
                "Same copied EXE should not repeat the warning");
        }

        private static void BackupSelectionAndRestore()
        {
            var backups = EmbeddedStore.ListBackups();
            Assert(backups.Count > 0, "Expected backups created by earlier save tests");
            var selected = backups.OrderBy(b => b.Generation).First();
            var bySlot = BackupOperations.SelectBySlot(backups, selected.Slot);
            Assert(bySlot is not null && bySlot.Generation == selected.Generation, "SelectBySlot should return the matching backup slot");
            Assert(BackupOperations.SelectBySlot(backups, 999) is null, "Unknown backup slot should not select anything");

            var current = EmbeddedStore.LoadWithStatus();
            var restored = BackupOperations.PrepareRestore(selected);
            Assert(restored.Spools.Count == selected.Data.Spools.Count &&
                   restored.Nozzles.Count == selected.Data.Nozzles.Count &&
                   restored.ShoppingList.Count == selected.Data.ShoppingList.Count,
                "Restored data should match the selected backup");
            if (restored.Spools.Count > 0)
            {
                var originalBrand = selected.Data.Spools[0].Brand;
                restored.Spools[0].Brand = "Mutated restore";
                Assert(selected.Data.Spools[0].Brand == originalBrand, "Prepared restore must be independent of the backup snapshot");
                restored.Spools[0].Brand = originalBrand;
            }

            EmbeddedStore.Save(restored);
            var after = EmbeddedStore.LoadWithStatus();
            Assert(after.HasInventoryStreams, "Restored inventory should persist streams");
            Assert(after.Data.Spools.Count == selected.Data.Spools.Count &&
                   after.Data.Nozzles.Count == selected.Data.Nozzles.Count &&
                   after.Data.ShoppingList.Count == selected.Data.ShoppingList.Count,
                "Reloaded inventory should match the selected backup");
            var afterBackups = EmbeddedStore.ListBackups();
            var previousBackup = afterBackups.FirstOrDefault(b => b.Generation == current.Generation);
            Assert(previousBackup is not null, "Restoring a backup should automatically back up the previous generation");
            Assert(previousBackup!.Data.Spools.Count == current.Data.Spools.Count &&
                   previousBackup.Data.Nozzles.Count == current.Data.Nozzles.Count,
                "Automatic pre-restore backup should contain the previous inventory");
        }

        private static void ShoppingPurchaseConversion()
        {
            var data = new InventoryData();
            var filament = new ShoppingItem
            {
                Name = "Bambu Lab PLA Basic · Black",
                Category = "Filament",
                Brand = " Bambu Lab ",
                Type = "PLA Basic",
                Color = "Black",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 2,
                PricePerSpool = 21.99m,
                PricePerUnit = 99m,
                Notes = "order #4",
                Unit = "spools"
            };
            var nozzle = new ShoppingItem
            {
                Name = "Bambu Lab A1 · 0.4 mm Hardened steel",
                Category = "Nozzle",
                Brand = "Bambu Lab",
                Type = "Bambu Lab A1",
                Diameter = "0.4 mm",
                Material = "Hardened steel",
                Quantity = 3,
                PricePerSpool = 88m,
                PricePerUnit = 9.5m,
                Notes = "spare",
                Unit = "pcs"
            };
            var defaults = new ShoppingItem
            {
                Name = "Missing fields",
                Category = "Filament",
                Quantity = 0
            };
            data.ShoppingList.AddRange([filament, nozzle, defaults]);
            var timestamp = new DateTime(2026, 12, 15, 10, 30, 0, DateTimeKind.Utc);

            var filamentResult = InventoryOperations.ConvertShoppingItemToInventory(data, filament.Id, timestamp);
            Assert(filamentResult?.AddedSpool is not null && filamentResult.AddedNozzle is null, "Filament purchase should add a spool");
            var spool = filamentResult!.AddedSpool!;
            Assert(spool.Brand == "Bambu Lab" && spool.Type == "PLA Basic" && spool.Quantity == 2, "Spool identity and quantity should carry over");
            Assert(spool.SpoolWeightGrams == 1000 && spool.PricePerSpool == 21.99m && spool.Notes == "order #4", "Spool weight, price and notes should carry over");
            Assert(spool.AddedAt == timestamp.ToString("O"), "Purchase timestamp should be preserved");
            AssertSequence(spool.SpoolRemainings, 1000, 1000);
            Assert(data.ShoppingList.All(s => s.Id != filament.Id), "Purchased filament should leave the shopping list");

            var nozzleResult = InventoryOperations.ConvertShoppingItemToInventory(data, nozzle.Id, timestamp);
            Assert(nozzleResult?.AddedNozzle is not null && nozzleResult.AddedSpool is null, "Nozzle purchase should add a nozzle");
            var addedNozzle = nozzleResult!.AddedNozzle!;
            Assert(addedNozzle.PrinterBrand == "Bambu Lab" && addedNozzle.System == "Bambu Lab A1", "Nozzle identity should carry over");
            Assert(addedNozzle.Quantity == 3 && addedNozzle.PricePerUnit == 9.5m && addedNozzle.Notes == "spare", "Nozzle quantity, price and notes should carry over");
            Assert(data.Nozzles.Count == 1 && data.ShoppingList.Count == 1, "Nozzle purchase should update both lists");

            var defaultResult = InventoryOperations.ConvertShoppingItemToInventory(data, defaults.Id, timestamp);
            Assert(defaultResult?.AddedSpool is not null, "Purchase with missing details should still create a spool");
            Assert(defaultResult!.AddedSpool!.SpoolWeightGrams == 1000 && defaultResult.AddedSpool.Quantity == 1, "Missing quantity should default to one full spool");
            Assert(defaultResult.AddedSpool.Type == "PLA" && defaultResult.AddedSpool.Color == "Black", "Missing filament fields should use defaults");
            Assert(data.ShoppingList.Count == 0, "All shopping items should be converted");

            InventoryOperations.UndoShoppingPurchase(data, defaultResult);
            Assert(data.Spools.All(s => s.Id != defaultResult.AddedSpool!.Id), "Undo purchase should remove the added spool");
            Assert(data.ShoppingList.Any(s => s.Id == defaults.Id), "Undo purchase should restore the shopping item");
            Assert(InventoryOperations.ConvertShoppingItemToInventory(data, Guid.NewGuid(), timestamp) is null,
                "Unknown shopping item should not convert");
        }

        private static void DuplicateMerging()
        {
            var data = new InventoryData();
            var existingSpool = new Spool
            {
                Brand = "Prusament",
                Type = "PLA",
                Color = "Black",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [400],
                PricePerSpool = 0m,
                Notes = ""
            };
            SpoolInventory.Sync(existingSpool);
            data.Spools.Add(existingSpool);
            var candidate = new Spool
            {
                Brand = " prusament ",
                Type = "pla",
                Color = "BLACK",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [800, 1000],
                PricePerSpool = 25m,
                Notes = "sale"
            };
            SpoolInventory.Sync(candidate);
            var found = InventoryOperations.FindDuplicateSpool(data, candidate);
            Assert(found?.Id == existingSpool.Id, "Duplicate filament should match case-insensitively and ignore surrounding spaces");
            InventoryOperations.MergeSpool(existingSpool, candidate);
            AssertSequence(existingSpool.SpoolRemainings, 400, 800, 1000);
            Assert(existingSpool.Quantity == 3 && existingSpool.PricePerSpool == 25m && existingSpool.Notes == "sale",
                "Merge should add spools and fill missing price/notes");
            Assert(candidate.SpoolRemainings.Count == 2, "Merge should not mutate the incoming spool");

            var differentWeight = new Spool
            {
                Brand = "Prusament",
                Type = "PLA",
                Color = "Black",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 500
            };
            Assert(InventoryOperations.FindDuplicateSpool(data, differentWeight) is null,
                "Different spool weight should not be treated as a duplicate");
            Assert(InventoryOperations.FindDuplicateSpool(data, existingSpool) is null,
                "A spool should not match itself when editing");

            var existingNozzle = new NozzleStock
            {
                PrinterBrand = "Bambu Lab",
                System = "A1",
                Diameter = "0.4 mm",
                Material = "Brass",
                Quantity = 2,
                PricePerUnit = 0m,
                Notes = ""
            };
            data.Nozzles.Add(existingNozzle);
            var incomingNozzle = new NozzleStock
            {
                PrinterBrand = "bambu lab",
                System = "a1",
                Diameter = "0.4 mm",
                Material = "brass",
                Quantity = 3,
                PricePerUnit = 8.5m,
                Notes = "new batch"
            };
            var foundNozzle = InventoryOperations.FindDuplicateNozzle(data, incomingNozzle);
            Assert(foundNozzle?.Id == existingNozzle.Id, "Duplicate nozzle should match case-insensitively");
            InventoryOperations.MergeNozzle(existingNozzle, incomingNozzle);
            Assert(existingNozzle.Quantity == 5 && existingNozzle.PricePerUnit == 8.5m && existingNozzle.Notes == "new batch",
                "Nozzle merge should add quantity and fill missing price/notes");

            existingNozzle.PricePerUnit = 12m;
            existingNozzle.Notes = "keep";
            InventoryOperations.MergeNozzle(existingNozzle, incomingNozzle);
            Assert(existingNozzle.Quantity == 8 && existingNozzle.PricePerUnit == 12m && existingNozzle.Notes == "keep",
                "Nozzle merge should preserve existing price and notes when already present");
            Assert(InventoryOperations.FindDuplicateNozzle(data, existingNozzle) is null,
                "A nozzle should not match itself when editing");
        }

        private static void ConfigurableLowStock()
        {
            var defaults = new LowStockSettings();
            var spool = new Spool
            {
                Brand = "Threshold",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [100, 100]
            };
            SpoolInventory.Sync(spool);
            Assert(defaults.IsLowStock(spool), "Default settings should mark two spools at 20% remaining as low stock");
            var stricter = new LowStockSettings { FilamentRemainingPercent = 10 };
            Assert(!stricter.IsLowStock(spool), "Lower remaining threshold should not mark 20% remaining as low");
            var quantityRule = new LowStockSettings { FilamentQuantityThreshold = 2, FilamentRemainingPercent = 10 };
            Assert(quantityRule.IsLowStock(spool), "Higher quantity threshold should mark two spools as low");
            spool.Quantity = 0;
            spool.SpoolRemainings.Clear();
            Assert(!quantityRule.IsLowStock(spool), "Empty stock should never be low stock");

            var nozzle = new NozzleStock { Quantity = 2 };
            Assert(!defaults.IsLowStock(nozzle), "Two nozzles should not be low under default threshold");
            Assert(new LowStockSettings { NozzleQuantityThreshold = 2 }.IsLowStock(nozzle), "Custom nozzle threshold should apply");
            nozzle.Quantity = 0;
            Assert(!new LowStockSettings { NozzleQuantityThreshold = 5 }.IsLowStock(nozzle), "Zero nozzles should never be low stock");

            var clamped = new LowStockSettings
            {
                FilamentQuantityThreshold = -5,
                FilamentRemainingPercent = 500,
                NozzleQuantityThreshold = 999999
            };
            clamped.Normalize();
            Assert(clamped.FilamentQuantityThreshold == 0 && clamped.FilamentRemainingPercent == 100 && clamped.NozzleQuantityThreshold == 100000,
                "Settings should be clamped to valid ranges");
        }

        private static void AddLowStockToShoppingList()
        {
            var data = new InventoryData();
            var lowSpool = new Spool
            {
                Brand = "LowBrand",
                Type = "PLA",
                Color = "Red",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [500],
                PricePerSpool = 18.75m
            };
            SpoolInventory.Sync(lowSpool);
            var alreadyListedSpool = new Spool
            {
                Brand = "ListedBrand",
                Type = "PETG",
                Color = "Blue",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [400],
                PricePerSpool = 22m
            };
            SpoolInventory.Sync(alreadyListedSpool);
            var healthySpool = new Spool
            {
                Brand = "HealthyBrand",
                Type = "PLA",
                Color = "White",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [900, 900, 900],
                PricePerSpool = 20m
            };
            SpoolInventory.Sync(healthySpool);
            var lowNozzle = new NozzleStock
            {
                PrinterBrand = "Bambu Lab",
                System = "A1",
                Diameter = "0.4 mm",
                Material = "Brass",
                Quantity = 1,
                PricePerUnit = 9.25m
            };
            data.Spools.AddRange([lowSpool, alreadyListedSpool, healthySpool]);
            data.Nozzles.Add(lowNozzle);
            data.ShoppingList.Add(new ShoppingItem
            {
                Name = "Already listed",
                Category = "Filament",
                Brand = "ListedBrand",
                Type = "PETG",
                Color = "Blue",
                Diameter = "1.75 mm",
                Quantity = 1,
                Unit = "spools"
            });

            var timestamp = new DateTime(2026, 12, 15, 11, 0, 0, DateTimeKind.Utc);
            var result = InventoryOperations.AddLowStockToShoppingList(data, new LowStockSettings(), timestamp);
            Assert(result.Added.Count == 2 && result.AlreadyOnList == 1,
                $"Expected 2 added and 1 already listed, got {result.Added.Count}/{result.AlreadyOnList}");
            var addedFilament = result.Added.FirstOrDefault(i => i.Category == "Filament");
            var addedNozzle = result.Added.FirstOrDefault(i => i.Category == "Nozzle");
            Assert(addedFilament is not null && addedFilament.Brand == "LowBrand" && addedFilament.PricePerSpool == 18.75m,
                "Low-stock filament should be added with its price");
            Assert(addedFilament!.AddedAt == timestamp.ToString("O") && addedFilament.Unit == "spools" && addedFilament.Quantity == 1,
                "Added filament shopping item should have timestamp, unit and default quantity");
            Assert(addedNozzle is not null && addedNozzle.Brand == "Bambu Lab" && addedNozzle.PricePerUnit == 9.25m,
                "Low-stock nozzle should be added with its price");
            Assert(data.ShoppingList.All(i => i.Brand != "HealthyBrand"), "Healthy stock should not be added");

            var second = InventoryOperations.AddLowStockToShoppingList(data, new LowStockSettings(), timestamp);
            Assert(second.Added.Count == 0 && second.AlreadyOnList == 3,
                $"Second run should skip all 3 low-stock items already on the shopping list, got {second.Added.Count}/{second.AlreadyOnList}");

            var addedIds = result.Added.Select(i => i.Id).ToList();
            InventoryOperations.RemoveShoppingItems(data, result.Added);
            Assert(addedIds.All(id => data.ShoppingList.All(i => i.Id != id)), "Removing added items should roll back the low-stock action");
        }

        private static void UsageHistoryEvents()
        {
            var data = new InventoryData();
            var spool = new Spool
            {
                Brand = "HistBrand",
                Type = "PETG",
                Color = "Blue",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [300, 900],
                PricePerSpool = 20m
            };
            SpoolInventory.Sync(spool);
            data.Spools.Add(spool);
            var nov = new DateTime(2026, 11, 10, 10, 0, 0, DateTimeKind.Utc);
            var dec1 = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
            var dec15 = new DateTime(2026, 12, 15, 11, 0, 0, DateTimeKind.Utc);

            var use = InventoryOperations.RecordFilamentUse(data, spool.Id, 1, 1200, nov);
            Assert(use?.GramsUsed == 900, "Usage should clamp to the selected spool's remaining grams");
            AssertSequence(spool.SpoolRemainings, 0, 300);
            Assert(data.History.Count == 1, "Usage should record one history event");
            var usedEvent = data.History[0];
            Assert(usedEvent.EventType == HistoryOperations.TypeUsed && usedEvent.Grams == 900 &&
                   usedEvent.Brand == "HistBrand" && usedEvent.TimestampUtc == nov.ToString("O"),
                "Used event should capture spool details, grams and timestamp");
            Assert(usedEvent.Summary.IndexOf("HistBrand", StringComparison.Ordinal) >= 0,
                "Used event summary should mention the filament");
            Assert(InventoryOperations.RecordFilamentUse(data, spool.Id, 0, 0, nov) is null,
                "Zero usage should not record an event");
            Assert(InventoryOperations.RecordFilamentUse(data, Guid.NewGuid(), 0, 5, nov) is null,
                "Unknown spool should not record usage");

            var finish = InventoryOperations.FinishSpoolAt(data, spool.Id, 1, dec1);
            Assert(finish?.RemainingGrams == 300 && spool.Quantity == 1, "FinishSpoolAt should record remaining grams and remove the selected spool");
            Assert(data.History.Count == 2 && data.History[1].EventType == HistoryOperations.TypeSpoolFinished &&
                   data.History[1].Grams == 300, "Finished spool event should be recorded");
            Assert(InventoryOperations.FinishSpoolAt(data, spool.Id, 5, dec1) is null,
                "Invalid spool selection should not finish or record an event");

            data.ShoppingList.Add(new ShoppingItem
            {
                Name = "Bambu Lab PLA Basic · Black",
                Category = "Filament",
                Brand = "Bambu Lab",
                Type = "PLA Basic",
                Color = "Black",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 2,
                PricePerSpool = 21.5m,
                Unit = "spools"
            });
            var itemId = data.ShoppingList[0].Id;
            var purchase = InventoryOperations.ConvertShoppingItemToInventory(data, itemId, dec15);
            Assert(purchase?.HistoryEvent is not null && data.History.Count == 3,
                "Purchase conversion should record a purchase event");
            var purchaseEvent = data.History[2];
            Assert(purchaseEvent.EventType == HistoryOperations.TypePurchase && purchaseEvent.Quantity == 2 &&
                   purchaseEvent.Amount == 43.0m && purchaseEvent.Category == "Filament",
                "Purchase event should capture quantity, amount and category");
            Assert(purchaseEvent.Summary.IndexOf("Purchased 2 spools", StringComparison.Ordinal) >= 0,
                "Purchase summary should mention quantity and spools");

            InventoryOperations.UndoShoppingPurchase(data, purchase!);
            Assert(data.History.Count == 2 && data.History.All(e => e.EventType != HistoryOperations.TypePurchase),
                "Undo purchase should remove its history event");

            var restore = HistoryOperations.RecordRestore(data, "Restored built-in backup from test", dec15);
            Assert(data.History.Count == 3 && restore.EventType == HistoryOperations.TypeRestore &&
                   restore.Summary.IndexOf("Restored", StringComparison.Ordinal) >= 0,
                "Restore should record a restore event");

            var clone = EmbeddedStore.Clone(data);
            clone.History[0].Grams = 1;
            Assert(data.History[0].Grams == 900, "Cloned history events must be independent of the original");
        }

        private static void HistoryInsightsAndBound()
        {
            var data = new InventoryData();
            void AddEvent(string type, int month, int day, int grams = 0, int quantity = 0, decimal amount = 0m, string summary = "")
            {
                var timestamp = new DateTime(2026, month, day, 12, 0, 0, DateTimeKind.Utc);
                HistoryOperations.Add(data, new HistoryEvent
                {
                    TimestampUtc = HistoryOperations.FormatTimestamp(timestamp),
                    EventType = type,
                    Grams = grams,
                    Quantity = quantity,
                    Amount = amount,
                    Summary = summary
                });
            }
            AddEvent(HistoryOperations.TypeUsed, 11, 5, grams: 500, quantity: 1);
            AddEvent(HistoryOperations.TypeUsed, 11, 15, grams: 300, quantity: 1);
            AddEvent(HistoryOperations.TypeUsed, 12, 3, grams: 700, quantity: 1);
            AddEvent(HistoryOperations.TypePurchase, 11, 20, quantity: 1, amount: 10.50m);
            AddEvent(HistoryOperations.TypePurchase, 12, 4, quantity: 2, amount: 25.25m, summary: "Purchase Dec");
            AddEvent(HistoryOperations.TypeSpoolFinished, 12, 10, grams: 120, quantity: 1, summary: "Finished HistBrand");
            AddEvent(HistoryOperations.TypeRestore, 12, 11, quantity: 1, summary: "Restored test backup");

            var usage = HistoryOperations.FilamentUsageByMonth(data);
            Assert(usage.Count == 2 && usage[0].Month == "2026-12" && usage[0].Grams == 700 && usage[0].Events == 1 &&
                   usage[1].Month == "2026-11" && usage[1].Grams == 800 && usage[1].Events == 2,
                "Monthly filament usage should sum grams and sort newest month first");
            var spend = HistoryOperations.SpendByMonth(data);
            Assert(spend.Count == 2 && spend[0].Month == "2026-12" && spend[0].Amount == 25.25m && spend[0].Purchases == 1 &&
                   spend[1].Month == "2026-11" && spend[1].Amount == 10.50m && spend[1].Purchases == 1,
                "Monthly spend should sum purchase amounts and sort newest month first");
            Assert(HistoryOperations.TotalFilamentUsed(data) == 1500, "Total filament used should sum all usage events");
            Assert(HistoryOperations.TotalPurchaseSpend(data) == 35.75m && HistoryOperations.PurchaseCount(data) == 2,
                "Total purchase spend and count should include all purchase events");

            var finished = HistoryOperations.RecentFinishedSpools(data, 10);
            Assert(finished.Count == 1 && finished[0].Summary == "Finished HistBrand",
                "Recently finished spools should list finished spool events");
            var recent = HistoryOperations.RecentEvents(data, 2);
            Assert(recent.Count == 2 && recent[0].EventType == HistoryOperations.TypeRestore &&
                   recent[1].EventType == HistoryOperations.TypeSpoolFinished,
                "Recent events should be newest first and respect the limit");

            var bounded = new InventoryData();
            for (var i = 0; i < HistoryOperations.MaxEvents + 5; i++)
            {
                HistoryOperations.Add(bounded, new HistoryEvent
                {
                    TimestampUtc = HistoryOperations.FormatTimestamp(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(i)),
                    EventType = HistoryOperations.TypeUsed,
                    Grams = 1,
                    Quantity = 1,
                    Summary = "Event " + i
                });
            }
            Assert(bounded.History.Count == HistoryOperations.MaxEvents, "History should be bounded to the maximum event count");
            Assert(bounded.History[0].Summary == "Event 5" && bounded.History[bounded.History.Count - 1].Summary == "Event " + (HistoryOperations.MaxEvents + 4),
                "History cap should drop the oldest events first");
        }

        private static void ExportFormats()
        {
            var data = new InventoryData();
            data.Spools.Add(new Spool
            {
                Brand = "ExportBrand",
                Type = "PETG",
                Color = "Blue",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 2,
                RemainingGrams = 300,
                SpoolRemainings = [300, 900],
                PricePerSpool = 24.5m,
                Notes = "shelf A, box \"1\""
            });
            data.Spools.Add(new Spool
            {
                Brand = "EmptyBrand",
                Type = "PLA",
                Color = "Black",
                Quantity = 0,
                SpoolRemainings = []
            });
            data.Nozzles.Add(new NozzleStock
            {
                PrinterBrand = "Bambu Lab",
                System = "A1",
                Diameter = "0.4 mm",
                Material = "Brass",
                Quantity = 2,
                PricePerUnit = 9.5m,
                Notes = "drawer 2"
            });
            data.ShoppingList.Add(new ShoppingItem
            {
                Name = "Bambu Lab PLA Basic · Black",
                Category = "Filament",
                Brand = "Bambu Lab",
                Type = "PLA Basic",
                Color = "Black",
                Quantity = 2,
                PricePerSpool = 21.5m,
                Unit = "spools"
            });

            var text = ExportService.BuildInventoryText(data, new DateTime(2026, 12, 15, 12, 0, 0));
            Assert(text.IndexOf("ExportBrand", StringComparison.Ordinal) >= 0, "Text export should include in-stock filament");
            Assert(text.IndexOf("EmptyBrand", StringComparison.Ordinal) < 0, "Text export should exclude empty filament");
            Assert(text.IndexOf("TOTAL INVENTORY VALUE", StringComparison.Ordinal) >= 0, "Text export should include total value");

            var csv = ExportService.BuildInventoryCsv(data);
            var lines = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert(lines.Length == 3, "CSV should contain a header plus two in-stock rows, got " + lines.Length);
            Assert(lines[0].StartsWith("Category,Brand,Type,Color,Diameter,Material", StringComparison.Ordinal), "CSV should start with the expected header");
            Assert(lines[1].IndexOf("\"shelf A, box \"\"1\"\"\"", StringComparison.Ordinal) >= 0, "CSV should quote commas and double embedded quotes");
            Assert(lines[1].StartsWith("Filament,ExportBrand,PETG,Blue,1.75 mm,,1000,2,300,1200,24.50,49.00,", StringComparison.Ordinal),
                "CSV filament row should include totals and prices");
            Assert(lines[2].StartsWith("Nozzle,Bambu Lab,A1,,0.4 mm,Brass,,2,,,9.50,19.00,drawer 2", StringComparison.Ordinal),
                "CSV nozzle row should map brand/system/material and price");
            Assert(csv.IndexOf("EmptyBrand", StringComparison.Ordinal) < 0, "CSV should exclude empty filament");

            var shopping = ExportService.BuildShoppingListText(data, new DateTime(2026, 12, 15, 12, 0, 0));
            Assert(shopping.IndexOf("[Filament] Bambu Lab PLA Basic · Black — 2 spools", StringComparison.Ordinal) >= 0,
                "Shopping list text should include item, quantity and unit");
            var expectedPrice = 21.50m.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture);
            var expectedEstimate = 43.00m.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture);
            Assert(shopping.IndexOf($"{expectedPrice} each · est. {expectedEstimate}", StringComparison.Ordinal) >= 0,
                "Shopping list text should include unit price and estimate");
            Assert(shopping.IndexOf($"ESTIMATED TOTAL: {expectedEstimate}", StringComparison.Ordinal) >= 0,
                "Shopping list text should include estimated total");
        }

        private static void AppInfoMetadata()
        {
            Assert(AppInfo.VersionText().IndexOf("1.2.0", StringComparison.Ordinal) >= 0,
                "Version text should include the app version, got " + AppInfo.VersionText());
            Assert(AppInfo.RuntimeText().IndexOf(".NET Framework 4.8", StringComparison.Ordinal) >= 0,
                "Runtime text should mention the target framework");
            Assert(!string.IsNullOrWhiteSpace(AppInfo.BuildDateText()), "Build date text should not be blank");
        }

        private static void WriteAds(string path, string content)
        {
            using var handle = CreateFileW(path, 0x40000000u, 0x00000007u, IntPtr.Zero, 2u, 0x00000080u, IntPtr.Zero);
            if (handle.IsInvalid)
                throw new IOException("Could not open test ADS (Win32 error " + Marshal.GetLastWin32Error() + ")");
            using var stream = new FileStream(handle, FileAccess.Write);
            var bytes = Encoding.UTF8.GetBytes(content);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(flushToDisk: true);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
        private static extern SafeFileHandle CreateFileW(string fileName, uint desiredAccess, uint shareMode,
            IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);
    }
}
