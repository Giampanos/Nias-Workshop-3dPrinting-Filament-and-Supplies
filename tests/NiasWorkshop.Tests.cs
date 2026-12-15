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
            Run("EmbeddedStore save, backups and clone", StoreSaveBackupsAndClone);
            Run("EmbeddedStore backup ring retention", BackupRingRetention);
            Run("EmbeddedStore legacy ADS compatibility", LegacyAdsCompatibility);
            Run("EmbeddedStore backup file export/import", BackupFileRoundTrip);
            Run("EmbeddedStore rejects invalid backup files", InvalidBackupFiles);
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
            var clone = EmbeddedStore.Clone(loaded);
            clone.Spools[0].Brand = "Changed";
            clone.Spools[0].SpoolRemainings[0] = 1;
            Assert(loaded.Spools[0].Brand == "Alpha" && loaded.Spools[0].SpoolRemainings[0] == 400, "Clone must be independent");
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
