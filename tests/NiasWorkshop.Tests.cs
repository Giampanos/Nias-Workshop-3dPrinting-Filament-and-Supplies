using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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
            Run("InventoryOperations shopping purchase merge and undo", ShoppingPurchaseMerge);
            Run("InventoryOperations duplicate filament/nozzle merge", DuplicateMerging);
            Run("LowStockSettings configurable thresholds", ConfigurableLowStock);
            Run("InventoryOperations add low-stock to shopping list", AddLowStockToShoppingList);
            Run("InventoryOperations usage history events", UsageHistoryEvents);
            Run("HistoryOperations monthly insights and event cap", HistoryInsightsAndBound);
            Run("HistoryOperations lifetime totals beyond event cap", HistoryLifetimeTotals);
            Run("InventoryOperations remaining-value calculation", RemainingValueCalculation);
            Run("ExportService text, CSV and shopping list", ExportFormats);
            Run("MainForm startup size and window placement clamping", WindowSizing);
            Run("AppInfo version and runtime metadata", AppInfoMetadata);
            Run("AboutInfo metadata and clipboard summary", AboutInfoMetadata);
            Run("UpdateChecker version compare and release parsing", UpdateCheckerBehavior);
            Run("UpdateInstaller download path and checksum validation", UpdateInstallerValidation);
            Run("UpdateInstaller copy preserves inventory streams", UpdateCopyPreservesStreams);
            Run("InventoryWarning missing-stream detection", MissingStreamWarning);
            Run("DpiScale rounds device DPI to pixels", DpiScaling);
            Run("EmbeddedStore save conflict detection", SaveConflictDetection);
            Run("EmbeddedStore backup recovery metadata", BackupRecoveryMetadata);
            Run("BackupReminder interval and change maths", BackupReminderMaths);
            Run("Inventory schema migration", SchemaMigration);
            Run("ImportService CSV parse and merge round-trip", CsvImportRoundTrip);
            Run("InsightsService run-out forecast and brand usage", InsightsForecast);
            Run("LabelService spool labels", SpoolLabels);
            Run("ExportService history and shopping CSV", HistoryAndShoppingCsv);
            Run("ViewLogic filtering, sorting and empty messages", ViewLogicFiltering);
            Run("StorageChecks storage location warnings", StorageLocationWarnings);
            Run("Theme high-contrast palette resolution", ThemePalette);
            Run("PrintService page footer", PageFooterText);
            Run("ReferenceCatalog filament brand and product-line coverage", ReferenceCatalogFilamentCoverage);
            Run("ReferenceCatalog printer and nozzle compatibility coverage", ReferenceCatalogNozzleCoverage);
            Run("ReferenceCatalog custom-brand and case-insensitive lookup", ReferenceCatalogCustomLookup);
            Run("EntryForm editable suggestion fields keep custom values", EntryFormEditableCombos);
            Run("ResinBottleInventory normalize, consume, finish and edit", ResinBottleInventoryBehavior);
            Run("ReferenceCatalog resin brand, type and color coverage", ReferenceCatalogResinCoverage);
            Run("InventoryOperations resin shopping purchase, merge and undo", ResinShoppingPurchase);
            Run("InventoryOperations resin low-stock shopping list", ResinLowStockShoppingList);
            Run("InventoryOperations resin use, finish, history and insights", ResinUsageAndHistory);
            Run("ExportService and ImportService resin round-trip", ResinExportImportRoundTrip);
            Run("ViewLogic resin filtering, sorting and empty messages", ViewLogicResinFiltering);
            Run("GoogleDriveSync discovery candidates and folder creation", GoogleDriveSyncDiscoveryBehavior);
            Run("GoogleDriveSync settings persistence", GoogleDriveSyncSettingsPersistence);
            Run("GoogleDriveSync JSON compatibility and ColorHex", GoogleDriveSyncJsonCompatibility);
            Run("GoogleDriveSync in-place write, retry and timestamps", GoogleDriveSyncInPlaceWriteAndRetry);
            Run("GoogleDriveSync service smart sync, guard and errors", GoogleDriveSyncServiceBehavior);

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

        private static T RunSync<T>(Func<Task<T>> operation) =>
            Task.Run(operation).GetAwaiter().GetResult();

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

        private static ResinBottle NewResinBottle(int quantity, params int[] remainings) => new()
        {
            Brand = "Test Resin",
            Type = "Standard",
            Color = "Gray",
            BottleWeightGrams = 1000,
            Quantity = quantity,
            RemainingGrams = remainings.Length > 0 ? remainings[0] : 0,
            BottleRemainings = remainings.ToList()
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

        private static void ShoppingPurchaseMerge()
        {
            var data = new InventoryData();
            var existingSpool = new Spool
            {
                Brand = "Bambu Lab",
                Type = "PLA Basic",
                Color = "Black",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                SpoolRemainings = [400],
                PricePerSpool = 20m,
                Notes = "existing"
            };
            SpoolInventory.Sync(existingSpool);
            data.Spools.Add(existingSpool);
            var filamentItem = new ShoppingItem
            {
                Name = "Bambu Lab PLA Basic · Black",
                Category = "Filament",
                Brand = " bambu lab ",
                Type = "pla basic",
                Color = "BLACK",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 2,
                PricePerSpool = 21.5m,
                Unit = "spools"
            };
            var existingNozzle = new NozzleStock
            {
                PrinterBrand = "Bambu Lab",
                System = "A1",
                Diameter = "0.4 mm",
                Material = "Brass",
                Quantity = 1,
                PricePerUnit = 9m
            };
            data.Nozzles.Add(existingNozzle);
            var nozzleItem = new ShoppingItem
            {
                Name = "Bambu Lab A1 · 0.4 mm Brass",
                Category = "Nozzle",
                Brand = "Bambu Lab",
                Type = "A1",
                Diameter = "0.4 mm",
                Material = "Brass",
                Quantity = 3,
                PricePerUnit = 9.5m,
                Unit = "pcs"
            };
            data.ShoppingList.AddRange([filamentItem, nozzleItem]);
            Assert(InventoryOperations.FindDuplicateSpoolForPurchase(data, filamentItem)?.Id == existingSpool.Id,
                "Matching shopping filament should find existing spool");
            Assert(InventoryOperations.FindDuplicateNozzleForPurchase(data, nozzleItem)?.Id == existingNozzle.Id,
                "Matching shopping nozzle should find existing nozzle");

            var timestamp = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
            var filamentResult = InventoryOperations.ConvertShoppingItemToInventory(data, filamentItem.Id, timestamp, mergeWithExisting: true);
            Assert(filamentResult?.MergedSpool?.Id == existingSpool.Id && filamentResult.AddedSpool is null,
                "Merged purchase should reuse the existing spool entry");
            AssertSequence(existingSpool.SpoolRemainings, 400, 1000, 1000);
            Assert(data.Spools.Count == 1, "Merged purchase should not add a duplicate spool");
            Assert(HistoryOperations.TotalPurchaseSpend(data) == 43.0m, "Merged purchase should still record purchase spend");
            InventoryOperations.UndoShoppingPurchase(data, filamentResult!);
            AssertSequence(existingSpool.SpoolRemainings, 400);
            Assert(data.ShoppingList.Any(s => s.Id == filamentItem.Id), "Undo merged purchase should restore the shopping item");
            Assert(data.History.Count == 0 && HistoryOperations.TotalPurchaseSpend(data) == 0m,
                "Undo merged purchase should remove its history event and totals");

            var nozzleResult = InventoryOperations.ConvertShoppingItemToInventory(data, nozzleItem.Id, timestamp, mergeWithExisting: true);
            Assert(nozzleResult?.MergedNozzle?.Id == existingNozzle.Id && existingNozzle.Quantity == 4,
                "Merged nozzle purchase should add quantity to the existing nozzle");
            Assert(data.Nozzles.Count == 1, "Merged nozzle purchase should not add a duplicate nozzle");
            InventoryOperations.UndoShoppingPurchase(data, nozzleResult!);
            Assert(existingNozzle.Quantity == 1 && data.Nozzles.Count == 1,
                "Undo merged nozzle purchase should restore the previous nozzle quantity");
            Assert(data.ShoppingList.Any(s => s.Id == nozzleItem.Id), "Undo merged nozzle purchase should restore the shopping item");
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

            var weightData = new InventoryData();
            var halfKilo = new Spool
            {
                Brand = "LowBrand",
                Type = "PLA",
                Color = "Red",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 500,
                SpoolRemainings = [100]
            };
            SpoolInventory.Sync(halfKilo);
            weightData.Spools.Add(halfKilo);
            weightData.ShoppingList.Add(new ShoppingItem
            {
                Name = "LowBrand PLA · Red 1 kg",
                Category = "Filament",
                Brand = "LowBrand",
                Type = "PLA",
                Color = "Red",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 1,
                Unit = "spools"
            });
            var weightResult = InventoryOperations.AddLowStockToShoppingList(weightData, new LowStockSettings(), timestamp);
            Assert(weightResult.Added.Count == 1 && weightResult.AlreadyOnList == 0,
                "Different spool weights should not be treated as already listed");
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

        private static void HistoryLifetimeTotals()
        {
            var data = new InventoryData();
            for (var i = 0; i < HistoryOperations.MaxEvents + 5; i++)
            {
                HistoryOperations.Add(data, new HistoryEvent
                {
                    TimestampUtc = HistoryOperations.FormatTimestamp(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(i)),
                    EventType = HistoryOperations.TypeUsed,
                    Grams = 2,
                    Quantity = 1,
                    Summary = "Use " + i
                });
            }
            HistoryOperations.Add(data, new HistoryEvent
            {
                TimestampUtc = HistoryOperations.FormatTimestamp(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
                EventType = HistoryOperations.TypePurchase,
                Quantity = 1,
                Amount = 12.5m,
                Summary = "Purchase"
            });
            Assert(data.History.Count == HistoryOperations.MaxEvents, "Event log should stay capped");
            Assert(HistoryOperations.TotalFilamentUsed(data) == (HistoryOperations.MaxEvents + 5) * 2L,
                "Lifetime filament usage should survive event cap roll-off");
            Assert(HistoryOperations.TotalPurchaseSpend(data) == 12.5m && HistoryOperations.PurchaseCount(data) == 1,
                "Lifetime purchase totals should survive event cap roll-off");
            var usage = HistoryOperations.FilamentUsageByMonth(data);
            Assert(usage.Any(m => m.Month == "2026-01" && m.Grams == (HistoryOperations.MaxEvents + 5) * 2L && m.Events == HistoryOperations.MaxEvents + 5),
                "Monthly usage totals should survive event cap roll-off");
            Assert(usage.Any(m => m.Month == "2026-02") is false, "Months without usage should not appear in usage insights");

            var legacy = new InventoryData();
            legacy.History.Add(new HistoryEvent
            {
                TimestampUtc = HistoryOperations.FormatTimestamp(new DateTime(2026, 3, 5, 0, 0, 0, DateTimeKind.Utc)),
                EventType = HistoryOperations.TypeUsed,
                Grams = 120,
                Quantity = 1,
                Summary = "Legacy use"
            });
            legacy.History.Add(new HistoryEvent
            {
                TimestampUtc = HistoryOperations.FormatTimestamp(new DateTime(2026, 3, 6, 0, 0, 0, DateTimeKind.Utc)),
                EventType = HistoryOperations.TypePurchase,
                Quantity = 1,
                Amount = 20m,
                Summary = "Legacy purchase"
            });
            HistoryOperations.NormalizeTotals(legacy);
            Assert(HistoryOperations.TotalFilamentUsed(legacy) == 120 && HistoryOperations.TotalPurchaseSpend(legacy) == 20m &&
                   HistoryOperations.PurchaseCount(legacy) == 1, "Legacy snapshots should backfill lifetime totals from retained events");

            var withChange = new InventoryData();
            HistoryOperations.RecordChange(withChange, HistoryOperations.TypeAdded, "Filament", "Added test");
            Assert(withChange.History.Count == 1 && HistoryOperations.TotalFilamentUsed(withChange) == 0 &&
                   HistoryOperations.TotalPurchaseSpend(withChange) == 0m && HistoryOperations.PurchaseCount(withChange) == 0,
                "Non-usage/edit events should not change usage or spend totals");
        }

        private static void RemainingValueCalculation()
        {
            var spool = new Spool
            {
                PricePerSpool = 30m,
                SpoolWeightGrams = 1000,
                Quantity = 2,
                SpoolRemainings = [250, 1000]
            };
            SpoolInventory.Sync(spool);
            Assert(InventoryOperations.SpoolRemainingValue(spool) == 37.5m,
                "Spool value should reflect remaining grams instead of full spool price");
            var empty = new Spool { PricePerSpool = 30m, SpoolWeightGrams = 1000, Quantity = 0, SpoolRemainings = [] };
            Assert(InventoryOperations.SpoolRemainingValue(empty) == 0m, "Empty spools should have no remaining value");
            var data = new InventoryData();
            data.Spools.Add(spool);
            data.Nozzles.Add(new NozzleStock { Quantity = 2, PricePerUnit = 9.5m });
            Assert(InventoryOperations.CalculateInventoryValue(data) == 56.5m,
                "Inventory value should combine remaining spool value and nozzle value");
            Assert(InventoryOperations.CalculateInventoryFullValue(data) == 79m,
                "Full inventory value should remain available separately");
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
            Assert(text.IndexOf("EmptyBrand", StringComparison.Ordinal) >= 0, "Text export should include empty filament");
            Assert(text.IndexOf("Empty / used up", StringComparison.Ordinal) >= 0, "Text export should mark empty filament");
            Assert(text.IndexOf("TOTAL INVENTORY VALUE", StringComparison.Ordinal) >= 0, "Text export should include total value");
            var expectedRemainingValue = 29.40m.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture);
            Assert(text.IndexOf("Remaining value: " + expectedRemainingValue, StringComparison.Ordinal) >= 0,
                "Text export should value filament by remaining grams");

            var csv = ExportService.BuildInventoryCsv(data);
            var lines = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert(lines.Length == 4, "CSV should contain a header plus all spool and nozzle rows, got " + lines.Length);
            Assert(lines[0].StartsWith("Category,Brand,Type,Color,Diameter,Material", StringComparison.Ordinal), "CSV should start with the expected header");
            Assert(lines[0].IndexOf("SpoolRemainings", StringComparison.Ordinal) >= 0, "CSV header should include per-spool remaining grams");
            var filamentLine = lines.First(line => line.StartsWith("Filament,ExportBrand,", StringComparison.Ordinal));
            Assert(filamentLine.IndexOf("\"shelf A, box \"\"1\"\"\"", StringComparison.Ordinal) >= 0, "CSV should quote commas and double embedded quotes");
            Assert(filamentLine.StartsWith("Filament,ExportBrand,PETG,Blue,1.75 mm,,1000,2,300;900,300,1200,24.50,29.40,", StringComparison.Ordinal),
                "CSV filament row should include per-spool values, totals, remaining value and prices");
            var nozzleLine = lines.First(line => line.StartsWith("Nozzle,", StringComparison.Ordinal));
            Assert(nozzleLine.StartsWith("Nozzle,Bambu Lab,A1,,0.4 mm,Brass,,2,,,,9.50,19.00,drawer 2", StringComparison.Ordinal),
                "CSV nozzle row should map brand/system/material and price");
            Assert(csv.IndexOf("EmptyBrand", StringComparison.Ordinal) >= 0, "CSV should include empty filament rows");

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

        private static void WindowSizing()
        {
            var laptop = NiasWorkshop.MainForm.ComputeStartupSize(new System.Drawing.Rectangle(0, 0, 1920, 1080));
            Assert(laptop.Width == 1824 && laptop.Height == 1026, $"Startup size should fit a 1920x1080 working area, got {laptop}");
            var large = NiasWorkshop.MainForm.ComputeStartupSize(new System.Drawing.Rectangle(0, 0, 3840, 2160));
            Assert(large.Width == 2240 && large.Height == 1480, $"Startup size should keep the doubled default on large screens, got {large}");
            var tiny = NiasWorkshop.MainForm.ComputeStartupSize(new System.Drawing.Rectangle(0, 0, 800, 500));
            Assert(tiny.Width == 900 && tiny.Height == 600, $"Startup size should never go below the minimum window size, got {tiny}");

            var offscreen = WindowPlacementStore.ClampToWorkingArea(
                new System.Drawing.Rectangle(-100, -100, 3000, 2000),
                new System.Drawing.Rectangle(0, 0, 1920, 1040));
            Assert(offscreen == new System.Drawing.Rectangle(0, 0, 1920, 1040),
                $"Off-screen placement should clamp to the working area, got {offscreen}");
            var shifted = WindowPlacementStore.ClampToWorkingArea(
                new System.Drawing.Rectangle(1800, 900, 1200, 800),
                new System.Drawing.Rectangle(0, 0, 1920, 1040));
            Assert(shifted == new System.Drawing.Rectangle(720, 240, 1200, 800),
                $"Partially visible placement should stay fully on screen, got {shifted}");
        }

        private static void AppInfoMetadata()
        {
            Assert(AppInfo.VersionText().IndexOf("1.6.1", StringComparison.Ordinal) >= 0,
                "Version text should include the app version, got " + AppInfo.VersionText());
            Assert(AppInfo.ReleaseVersion() == "1.6.1",
                "Release version should match the assembly informational version, got " + AppInfo.ReleaseVersion());
            Assert(AppInfo.LatestReleaseApiUrl.StartsWith("https://api.github.com/repos/", StringComparison.Ordinal),
                "Latest release API URL should use api.github.com, got " + AppInfo.LatestReleaseApiUrl);
            Assert(AppInfo.LatestDownloadUrl.EndsWith(
                    "/releases/latest/download/Nias.Workshop.3dPrinting.Filament.and.Supplies.exe",
                    StringComparison.Ordinal),
                "Latest download URL should use the GitHub-normalized executable name, got " + AppInfo.LatestDownloadUrl);
            Assert(AppInfo.RuntimeText().IndexOf(".NET Framework 4.8", StringComparison.Ordinal) >= 0,
                "Runtime text should mention the target framework");
            Assert(!string.IsNullOrWhiteSpace(AppInfo.BuildDateText()), "Build date text should not be blank");
        }

        private static void AboutInfoMetadata()
        {
            Assert(AboutInfo.ProductName == AppInfo.ProductName, "About product name should match AppInfo");
            Assert(AboutInfo.Author.IndexOf("Giampanos", StringComparison.Ordinal) >= 0, "About author should credit GitHub @Giampanos");
            Assert(AboutInfo.LicenseName == "MIT License", "About license should be MIT License");
            Assert(AboutInfo.RepositoryUrl == AppInfo.RepositoryUrl, "About repository URL should match AppInfo");
            Assert(AboutInfo.ReleasesUrl == AppInfo.RepositoryUrl + "/releases/latest",
                "About releases URL should point to the latest release page");
            Assert(AboutInfo.SigningPolicyUrl.EndsWith("/blob/main/CODE_SIGNING_POLICY.md", StringComparison.Ordinal),
                "About signing policy link should point to CODE_SIGNING_POLICY.md");
            Assert(AboutInfo.LicenseUrl.EndsWith("/blob/main/LICENSE", StringComparison.Ordinal),
                "About license link should point to LICENSE");
            var formatted = AboutInfo.FormatVersion("1.5.3", "1.5.3.0");
            Assert(formatted.IndexOf("Version 1.5.3", StringComparison.Ordinal) >= 0 &&
                   formatted.IndexOf("build 1.5.3.0", StringComparison.Ordinal) >= 0,
                "FormatVersion should include version and build number, got " + formatted);
            Assert(AboutInfo.FormatSigning(null).IndexOf("Unsigned", StringComparison.OrdinalIgnoreCase) >= 0,
                "Empty signing subject should describe an unsigned build");
            Assert(AboutInfo.FormatSigning("CN=Nias Workshop").IndexOf("CN=Nias Workshop", StringComparison.Ordinal) >= 0,
                "Signed builds should include the certificate subject");
            var clipboard = AboutInfo.BuildClipboardText("1.5.3", "1.5.3.0", "Unsigned build.");
            Assert(clipboard.IndexOf(AboutInfo.ProductName, StringComparison.Ordinal) >= 0 &&
                   clipboard.IndexOf("Version: 1.5.3 (build 1.5.3.0)", StringComparison.Ordinal) >= 0 &&
                   clipboard.IndexOf("Author: " + AboutInfo.Author, StringComparison.Ordinal) >= 0 &&
                   clipboard.IndexOf("License: MIT License", StringComparison.Ordinal) >= 0 &&
                   clipboard.IndexOf("Repository: " + AboutInfo.RepositoryUrl, StringComparison.Ordinal) >= 0 &&
                   clipboard.IndexOf("Code signing: Unsigned build.", StringComparison.Ordinal) >= 0,
                "Clipboard summary should contain product, version, author, license, repository and signing details");
        }

        private static void UpdateCheckerBehavior()
        {
            Assert(UpdateChecker.NormalizeVersion(" v1.3.4 ") == "1.3.4",
                "NormalizeVersion should trim whitespace and a leading v");
            Assert(UpdateChecker.CompareVersions("1.3.10", "1.3.9") > 0,
                "Version comparison should compare numeric parts");
            Assert(UpdateChecker.CompareVersions("1.3.3.0", "v1.3.3") == 0,
                "Four-part assembly and release versions should compare equal");
            Assert(UpdateChecker.IsNewer("1.3.4", "1.3.3"), "1.3.4 should be newer than 1.3.3");
            Assert(!UpdateChecker.IsNewer("1.3.3", "1.3.3"), "The same version should not be newer");

            const string digest = "b5e49703363719eed467ebbbe0161646c4153832baced8312a275a635b126bd2";
            const string download = "https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/releases/download/v1.3.4/Nias.Workshop.3dPrinting.Filament.and.Supplies.exe";
            var json = "{\"tag_name\":\"v1.3.4\",\"assets\":[" +
                "{\"name\":\"Nias.Workshop.3dPrinting.Filament.and.Supplies.exe.sha256\"," +
                "\"browser_download_url\":\"" + download + ".sha256\"," +
                "\"digest\":\"sha256:4ccd9d3a37e5b3b297bf6cd0b1a2e9442b86f2e9bae0f1a6a3bb35e46719eace\"}," +
                "{\"name\":\"Nias.Workshop.3dPrinting.Filament.and.Supplies.exe\"," +
                "\"browser_download_url\":\"" + download + "\"," +
                "\"digest\":\"sha256:" + digest.ToUpperInvariant() + "\"}]}";
            var release = UpdateChecker.ParseRelease(json);
            Assert(release.TagVersion == "1.3.4", "Parsed release tag should be normalized");
            Assert(release.DownloadUrl == download, "Parser should select the executable asset, got " + release.DownloadUrl);
            Assert(release.Sha256 == digest, "Parser should normalize the executable SHA-256 digest");
            Assert(UpdateChecker.IsAllowedDownloadUrl(release.DownloadUrl), "GitHub HTTPS download URL should be allowed");
            Assert(!UpdateChecker.IsAllowedDownloadUrl("http://github.com/Giampanos/file.exe"),
                "Plain HTTP download URLs should be rejected");
            Assert(!UpdateChecker.IsAllowedDownloadUrl("https://example.com/file.exe"),
                "Non-GitHub download URLs should be rejected");
            Assert(!UpdateChecker.IsAllowedDownloadUrl("https://github.com.evil.example/file.exe"),
                "Lookalike download hosts should be rejected");
            Assert(UpdateChecker.NormalizeSha256("sha256:" + digest.ToUpperInvariant()) == digest,
                "SHA-256 normalization should strip the prefix and lowercase");
            Assert(UpdateChecker.NormalizeSha256("not-a-hash") == "",
                "Invalid SHA-256 digests should be rejected");

            var rejected = false;
            try { UpdateChecker.ParseRelease("{\"tag_name\":\"v1.3.4\",\"assets\":[]}"); }
            catch (FormatException) { rejected = true; }
            Assert(rejected, "A release without an executable asset should be rejected");
        }

        private static void UpdateInstallerValidation()
        {
            var path = UpdateInstaller.BuildDownloadPath("v1.3.4", 1234);
            Assert(Path.GetFileName(path) == "NiasWorkshopUpdate-1.3.4-1234.exe",
                "Download path should include the normalized version and process id, got " + path);
            Assert(string.Equals(Path.GetDirectoryName(path), UpdateInstaller.DownloadFolder,
                    StringComparison.OrdinalIgnoreCase),
                "Download path should live in the update temp folder");
            var weird = UpdateInstaller.BuildDownloadPath("v1:3/4", 7);
            var weirdName = Path.GetFileName(weird);
            Assert(weirdName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0,
                "Generated download file name should be valid, got " + weirdName);

            var temp = Path.Combine(Path.GetTempPath(), "NiasWorkshop-checksum-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                var file = Path.Combine(temp, "payload.bin");
                File.WriteAllBytes(file, new byte[] { 1, 2, 3, 4, 5 });
                var hash = Diagnostics.Sha256File(file);
                Assert(UpdateInstaller.Sha256Matches(file, "sha256:" + hash.ToUpperInvariant()),
                    "Checksum matching should accept the correct digest");
                Assert(!UpdateInstaller.Sha256Matches(file, new string('0', 64)),
                    "Checksum matching should reject a mismatched digest");
                Assert(!UpdateInstaller.Sha256Matches(file, "not-a-hash"),
                    "Checksum matching should reject a malformed digest");
                Assert(!UpdateInstaller.Sha256Matches(Path.Combine(temp, "missing.bin"), hash),
                    "Checksum matching should reject a missing file");
                Assert(UpdateInstaller.Validate(Path.Combine(temp, "missing.bin"), "1.3.4", hash) is not null,
                    "Validation should reject a missing download");
                File.WriteAllBytes(file, new byte[100]);
                Assert(UpdateInstaller.Validate(file, "1.3.4", Diagnostics.Sha256File(file)) is not null,
                    "Validation should reject an incomplete download");
            }
            finally
            {
                Directory.Delete(temp, true);
            }
        }

        private static void UpdateCopyPreservesStreams()
        {
            var temp = Path.Combine(Path.GetTempPath(), "NiasWorkshop-update-copy-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                var source = Path.Combine(temp, "downloaded.exe");
                var target = Path.Combine(temp, "installed.exe");
                var streamPath = target + ":NiasInventoryA";
                File.WriteAllText(source, "new executable bytes");
                File.WriteAllText(target, "old executable bytes");
                WriteAds(streamPath, "inventory stream payload");
                Assert(UpdateInstaller.CopyUpdate(source, target),
                    "CopyUpdate should replace the target executable");
                Assert(File.ReadAllText(target) == "new executable bytes",
                    "Target executable should contain the new version bytes");
                Assert(ReadAds(streamPath) == "inventory stream payload",
                    "Inventory streams must survive the auto-update file copy");
            }
            finally
            {
                Directory.Delete(temp, true);
            }
        }

        private static void DpiScaling()
        {
            Assert(DpiScale.Apply(100, 96) == 100, "96 DPI should leave sizes unchanged");
            Assert(DpiScale.Apply(100, 120) == 125, "125% DPI should scale sizes");
            Assert(DpiScale.Apply(100, 144) == 150, "150% DPI should scale sizes");
            Assert(DpiScale.Apply(100, 192) == 200, "200% DPI should scale sizes");
            Assert(DpiScale.Apply(1, 120) == 1, "Scaled sizes should never drop below one pixel");
            Assert(Math.Abs(DpiScale.Factor(120) - 1.25f) < 0.001f, "DPI factor should be 1.25 at 120 DPI");
            Assert(DpiScale.Factor(0) == 1f, "Invalid DPI should fall back to 1x");
        }

        private static void SaveConflictDetection()
        {
            var loaded = EmbeddedStore.LoadWithStatus();
            var clone = EmbeddedStore.Clone(loaded.Data);
            var saved = EmbeddedStore.SaveIfUnchanged(clone, loaded.Generation);
            Assert(!saved.Conflict, "Matching generation should save without conflict");
            Assert(saved.Generation == loaded.Generation + 1,
                $"Expected generation {loaded.Generation + 1}, got {saved.Generation}");

            var stale = EmbeddedStore.SaveIfUnchanged(clone, loaded.Generation);
            Assert(stale.Conflict, "Stale generation should report a conflict");
            Assert(stale.ConflictGeneration == saved.Generation,
                $"Conflict should report current generation {saved.Generation}, got {stale.ConflictGeneration}");
            Assert(EmbeddedStore.LoadWithStatus().Generation == saved.Generation,
                "A conflicted save must not overwrite the newer stream");
        }

        private static void BackupRecoveryMetadata()
        {
            var status = EmbeddedStore.LoadWithStatus();
            Assert(status.HasStreamData && status.HasInventoryStreams, "Saved test EXE should have inventory stream data");
            var backups = EmbeddedStore.ListBackups();
            Assert(backups.Count > 0, "Earlier saves should leave at least one built-in backup");
            Assert(backups.All(b => b.SavedAtUtc.HasValue), "Every backup should record when it was written");
            Assert(backups.Count == 1 || backups[0].SavedAtUtc >= backups[1].SavedAtUtc,
                "Backups should be ordered newest first");
            var prepared = BackupOperations.PrepareRestore(backups[0]);
            Assert(prepared.Spools.Count == backups[0].Data.Spools.Count,
                "Preparing a restore should preserve the backup contents");
        }

        private static void BackupReminderMaths()
        {
            var now = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
            Assert(!BackupReminder.ShouldRemind(null, 0, 19, 3, now),
                "First reminder should wait for enough saves");
            Assert(BackupReminder.ShouldRemind(null, 0, BackupReminder.FirstExportGeneration, 3, now),
                "First reminder should trigger after the generation threshold");
            Assert(!BackupReminder.ShouldRemind(null, 0, 100, 0, now),
                "An empty inventory should never nag for a backup");
            Assert(!BackupReminder.ShouldRemind(now.AddDays(-13), 100, 120, 3, now),
                "A recent backup with few changes should not remind");
            Assert(BackupReminder.ShouldRemind(now.AddDays(-15), 100, 120, 3, now),
                "A backup older than the reminder window should remind");
            Assert(BackupReminder.ShouldRemind(now.AddDays(-1), 100, 100 + BackupReminder.ReminderChanges, 3, now),
                "Many changes since the last backup should remind");
            Assert(BackupReminder.Describe(null, now).IndexOf("No manual", StringComparison.Ordinal) >= 0,
                "Missing backup text should explain there is no export yet");
            Assert(BackupReminder.Describe(now.AddDays(-3), now).IndexOf("3 days ago", StringComparison.Ordinal) >= 0,
                "Backup description should include the age in days");
        }

        private static void SchemaMigration()
        {
            var legacy = new InventoryData { SchemaVersion = 0 };
            InventoryMigrations.Apply(legacy);
            Assert(legacy.SchemaVersion == InventoryMigrations.CurrentVersion,
                "Legacy snapshots should migrate to the current schema");
            var future = new InventoryData { SchemaVersion = 99 };
            InventoryMigrations.Apply(future);
            Assert(future.SchemaVersion == InventoryMigrations.CurrentVersion,
                "The app should stamp its own schema version on load");
        }

        private static void CsvImportRoundTrip()
        {
            var original = new InventoryData();
            original.Spools.Add(new Spool
            {
                Brand = "ImportBrand",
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
            original.Nozzles.Add(new NozzleStock
            {
                PrinterBrand = "Bambu Lab",
                System = "A1",
                Diameter = "0.4 mm",
                Material = "Brass",
                Quantity = 2,
                PricePerUnit = 9.5m,
                Notes = "drawer 2"
            });

            var parsed = ImportService.Parse(ExportService.BuildInventoryCsv(original));
            Assert(parsed.Errors.Count == 0, "Exported CSV should import without errors: " + string.Join("; ", parsed.Errors));
            Assert(parsed.Spools.Count == 1 && parsed.Nozzles.Count == 1, "Import should read filament and nozzle rows");
            var spool = parsed.Spools[0];
            Assert(spool.Brand == "ImportBrand" && spool.Type == "PETG" && spool.Color == "Blue",
                "Imported filament identity should match the export");
            Assert(spool.Quantity == 2 && spool.PricePerSpool == 24.5m && spool.Notes.Contains("box \"1\""),
                "Imported filament quantity, price and quoted notes should match");
            AssertSequence(spool.SpoolRemainings, 300, 900);
            var nozzle = parsed.Nozzles[0];
            Assert(nozzle.PrinterBrand == "Bambu Lab" && nozzle.System == "A1" && nozzle.Quantity == 2 && nozzle.PricePerUnit == 9.5m,
                "Imported nozzle fields should match the export");

            var target = new InventoryData();
            target.Spools.Add(new Spool
            {
                Brand = "ImportBrand",
                Type = "PETG",
                Color = "Blue",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 1,
                RemainingGrams = 500,
                SpoolRemainings = [500]
            });
            var duplicate = InventoryOperations.FindDuplicateSpool(target, spool);
            Assert(duplicate is not null, "Import should match an existing filament entry");
            InventoryOperations.MergeSpool(duplicate!, spool);
            Assert(duplicate!.Quantity == 3, "Merged import should sum spool quantities");
            Assert(duplicate.PricePerSpool == 24.5m, "Merging should carry over a missing price");

            var rows = ImportService.ParseRows("a,\"b,c\"\r\n\"d\"\"e\",f");
            Assert(rows.Count == 2 && rows[0][1] == "b,c" && rows[1][0] == "d\"e",
                "CSV parser should handle quoted commas and doubled quotes");
            var invalid = ImportService.Parse("Name,Quantity\n");
            Assert(invalid.Errors.Count > 0, "A file without the expected header should report an error");
        }

        private static void InsightsForecast()
        {
            var now = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
            var spool = NewSpool(1, 500);
            spool.Brand = "Acme";
            spool.PricePerSpool = 20m;
            var history = new List<HistoryEvent>
            {
                new() { EventType = HistoryOperations.TypeUsed, Brand = "Acme", Type = "PLA", Color = "Black", Grams = 100, TimestampUtc = now.AddDays(-2).ToString("O") },
                new() { EventType = HistoryOperations.TypeUsed, Brand = "Acme", Type = "PLA", Color = "Black", Grams = 100, TimestampUtc = now.AddDays(-10).ToString("O") },
                new() { EventType = HistoryOperations.TypeUsed, Brand = "Other", Type = "PLA", Color = "Black", Grams = 900, TimestampUtc = now.AddDays(-3).ToString("O") },
                new() { EventType = HistoryOperations.TypeUsed, Brand = "Acme", Type = "PLA", Color = "Black", Grams = 500, TimestampUtc = now.AddDays(-60).ToString("O") }
            };
            var forecast = InsightsService.Forecast(spool, history, now);
            Assert(Math.Abs(forecast.GramsPerDay - 200d / 30d) < 0.01,
                $"Forecast should use the trailing 30 days, got {forecast.GramsPerDay:0.###} g/day");
            Assert(forecast.RemainingGrams == 500, "Forecast should read remaining grams from the spool");
            Assert(forecast.RunOutUtc.HasValue, "A used spool should have a projected run-out date");
            var days = (forecast.RunOutUtc!.Value - now).TotalDays;
            Assert(Math.Abs(days - 75) < 0.5, $"500 g at ~6.7 g/day should run out in about 75 days, got {days:0.#}");
            Assert(InsightsService.RunOutText(forecast).IndexOf("g/day", StringComparison.Ordinal) >= 0,
                "Run-out text should include the daily rate");

            var brands = InsightsService.UsageByBrand(history, now);
            Assert(brands.Count == 2 && brands[0].Brand == "Other" && brands[0].Grams == 900,
                "Usage by brand should group the trailing 90 days and sort by grams");
            var acme = brands.FirstOrDefault(brand => brand.Brand == "Acme");
            Assert(acme is not null && acme.Grams == 700, "Brand grouping should include matching usage only");
            Assert(InsightsService.CostPerGram(spool) == 0.02m, "Cost per gram should divide price by spool weight");
        }

        private static void SpoolLabels()
        {
            var data = new InventoryData();
            data.Spools.Add(new Spool
            {
                Brand = "LabelBrand",
                Type = "PLA",
                Color = "White",
                Diameter = "1.75 mm",
                SpoolWeightGrams = 1000,
                Quantity = 2,
                RemainingGrams = 400,
                SpoolRemainings = [400, 600],
                PricePerSpool = 20m
            });
            data.Spools.Add(new Spool { Brand = "EmptyLabel", Type = "PLA", Color = "Black", Quantity = 0, SpoolRemainings = [] });
            var labels = LabelService.BuildSpoolLabels(data, new DateTime(2026, 12, 16, 9, 30, 0));
            Assert(labels.IndexOf("LabelBrand", StringComparison.Ordinal) >= 0, "Labels should name the filament");
            Assert(labels.IndexOf("spool 1 of 2", StringComparison.Ordinal) >= 0, "Labels should number each physical spool");
            Assert(labels.IndexOf("400 g remaining", StringComparison.Ordinal) >= 0, "Labels should print remaining grams");
            var costText = InsightsService.CostPerGram(data.Spools[0]).ToString("0.000", System.Globalization.CultureInfo.CurrentCulture) + "/g";
            Assert(labels.IndexOf(costText, StringComparison.Ordinal) >= 0, "Labels should print the cost per gram");
            Assert(labels.IndexOf("EmptyLabel", StringComparison.Ordinal) < 0, "Empty spools should not get labels");
            Assert(labels.IndexOf("ID " + LabelService.ShortId(data.Spools[0].Id), StringComparison.Ordinal) >= 0,
                "Labels should include a short spool id");
            var empty = LabelService.BuildSpoolLabels(new InventoryData(), DateTime.Now);
            Assert(empty.IndexOf("No spools are in stock", StringComparison.Ordinal) >= 0,
                "Label report should explain when there is nothing to print");
        }

        private static void HistoryAndShoppingCsv()
        {
            var data = new InventoryData();
            data.History.Add(new HistoryEvent
            {
                TimestampUtc = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc).ToString("O"),
                EventType = HistoryOperations.TypeUsed,
                Category = "Filament",
                Brand = "Acme",
                Type = "PLA",
                Color = "Black",
                Grams = 120,
                Summary = "Used 120 g, shelf A"
            });
            data.ShoppingList.Add(new ShoppingItem
            {
                Name = "PLA, black",
                Category = "Filament",
                Brand = "Acme",
                Type = "PLA",
                Color = "Black",
                Quantity = 2,
                PricePerSpool = 21.5m,
                Unit = "spools",
                Notes = "quote \"1\""
            });

            var historyCsv = ExportService.BuildHistoryCsv(data);
            var historyLines = historyCsv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert(historyLines[0] == ExportService.HistoryCsvHeader, "History CSV should start with its header");
            Assert(historyLines.Length == 2 && historyLines[1].StartsWith("2026-12-15", StringComparison.Ordinal),
                "History CSV should include the recorded event");
            Assert(historyCsv.IndexOf("\"Used 120 g, shelf A\"", StringComparison.Ordinal) >= 0,
                "History CSV should quote values containing commas");

            var historyText = ExportService.BuildHistoryText(data, new DateTime(2026, 12, 16, 12, 0, 0));
            Assert(historyText.IndexOf("USAGE BY BRAND", StringComparison.Ordinal) >= 0,
                "History report should include brand insights");
            Assert(historyText.IndexOf("Used 120 g", StringComparison.Ordinal) >= 0,
                "History report should include recent activity");

            var shoppingCsv = ExportService.BuildShoppingCsv(data);
            var shoppingLines = shoppingCsv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert(shoppingLines[0] == ExportService.ShoppingCsvHeader, "Shopping CSV should start with its header");
            Assert(shoppingLines[1].StartsWith("Filament,\"PLA, black\",Acme,PLA,Black", StringComparison.Ordinal),
                "Shopping CSV should quote names with commas");
        }

        private static void ViewLogicFiltering()
        {
            var data = new InventoryData();
            data.Spools.Add(NewSpool(2, 200, 900));
            data.Spools[0].Brand = "Zeta";
            data.Spools.Add(NewSpool(0));
            data.Spools[1].Brand = "Alpha";
            data.Spools.Add(NewSpool(5, 100, 200, 300, 400, 500));
            data.Spools[2].Brand = "Mid";

            var inStock = ViewLogic.FilterSpools(data.Spools, null, 0, 0);
            Assert(inStock.Count == 2 && inStock[0].Brand == "Mid" && inStock[1].Brand == "Zeta",
                "In-stock view should sort by brand and hide empty spools");
            var empty = ViewLogic.FilterSpools(data.Spools, null, 1, 0);
            Assert(empty.Count == 1 && empty[0].Brand == "Alpha", "Empty view should only list used-up spools");
            var all = ViewLogic.FilterSpools(data.Spools, null, 2, 2);
            Assert(all.Count == 3 && all[0].Brand == "Mid", "All-items view should sort by quantity high to low");
            var search = ViewLogic.FilterSpools(data.Spools, "zet", 2, 0);
            Assert(search.Count == 1 && search[0].Brand == "Zeta", "Search should match part of a brand name");

            data.Nozzles.Add(new NozzleStock { PrinterBrand = "Bambu Lab", System = "A1", Diameter = "0.4 mm", Quantity = 2 });
            data.Nozzles.Add(new NozzleStock { PrinterBrand = "Prusa", System = "MK4", Diameter = "0.6 mm", Quantity = 0 });
            Assert(ViewLogic.FilterNozzles(data.Nozzles, "mk4", 2, 0).Count == 1,
                "Nozzle view should combine search and stock filters");

            data.ShoppingList.Add(new ShoppingItem { Name = "PLA White", Category = "Filament", Quantity = 1 });
            data.ShoppingList.Add(new ShoppingItem { Name = "Nozzle 0.4", Category = "Nozzle", Quantity = 3 });
            Assert(ViewLogic.FilterShopping(data.ShoppingList, "nozzle", 1)[0].Name == "Nozzle 0.4",
                "Shopping search should find nozzle items");
            Assert(ViewLogic.EmptyMessage("filament", "abc", 0).IndexOf("search", StringComparison.Ordinal) >= 0,
                "Empty message should mention search when searching");
            Assert(ViewLogic.EmptyMessage("filament", "", 1).IndexOf("empty", StringComparison.Ordinal) >= 0,
                "Empty message should explain the empty filter");
        }

        private static void StorageLocationWarnings()
        {
            Assert(StorageChecks.DescribeIssue(@"\\server\share\NiasWorkshop.exe", "NTFS")!.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0,
                "UNC paths should warn about network shares");
            Assert(StorageChecks.DescribeIssue(@"C:\Users\me\OneDrive\NiasWorkshop.exe", "NTFS")!.IndexOf("cloud", StringComparison.OrdinalIgnoreCase) >= 0,
                "Cloud-synced folders should warn");
            Assert(StorageChecks.DescribeIssue(@"E:\Apps\NiasWorkshop.exe", "exFAT")!.IndexOf("exFAT", StringComparison.Ordinal) >= 0,
                "Non-NTFS volumes should name the file system");
            Assert(StorageChecks.DescribeIssue(@"C:\Apps\NiasWorkshop.exe", "NTFS") is null,
                "Local NTFS paths should not warn");
            Assert(StorageChecks.DescribeIssue(@"C:\Apps\NiasWorkshop.exe", "ReFS") is null,
                "ReFS paths should not warn");
            Assert(StorageChecks.DescribeIssue("", "NTFS") is null, "Blank paths should not warn");
        }

        private static void ThemePalette()
        {
            Assert(Theme.Ink != Theme.Text, "Theme foreground and background should differ");
            Assert(Theme.Danger != Theme.ProgressMid, "Alert colours should be distinct");
            if (Theme.HighContrast)
            {
                Assert(Theme.Ink == System.Drawing.SystemColors.Window, "High contrast should use system window colour");
                Assert(Theme.Text == System.Drawing.SystemColors.WindowText, "High contrast should use system text colour");
            }
            else
            {
                Assert(Theme.Ink.GetBrightness() < Theme.Text.GetBrightness(), "Dark theme should keep light text on dark ink");
            }
        }

        private static void PageFooterText()
        {
            var footer = PageFooter.Format(3, new DateTime(2026, 12, 16, 14, 5, 0));
            Assert(footer.IndexOf("Page 3", StringComparison.Ordinal) >= 0, "Footer should include the page number");
            Assert(footer.IndexOf("2026-12-16 14:05", StringComparison.Ordinal) >= 0, "Footer should include the print date");
            Assert(footer.IndexOf("Nias Workshop", StringComparison.Ordinal) >= 0, "Footer should name the app");
        }

        private static void ReferenceCatalogFilamentCoverage()
        {
            var requiredBrands = new[]
            {
                "Bambu Lab", "eSUN", "Polymaker", "SUNLU", "Prusament", "Overture", "Hatchbox",
                "Elegoo", "Creality", "Anycubic", "Flashforge", "QIDI Tech", "Raise3D", "Spectrum",
                "Fiberlogy", "FormFutura", "3DXTECH", "AzureFilm", "MatterHackers", "NinjaTek"
            };
            foreach (var brand in requiredBrands)
                Assert(ReferenceCatalog.FilamentBrands.Contains(brand, StringComparer.OrdinalIgnoreCase),
                    "Filament brand list should include " + brand);
            Assert(ReferenceCatalog.FilamentBrands.Length >= 170,
                "Filament catalog should cover the Open Filament Database brand set");
            Assert(ReferenceCatalog.FilamentBrands.Last() == "Other", "Other should be the last filament brand");
            AssertUnique(ReferenceCatalog.FilamentBrands, "filament brands");
            AssertUnique(ReferenceCatalog.FilamentTypes, "fallback filament types");
            Assert(ReferenceCatalog.FilamentTypes.Contains("PLA") &&
                   ReferenceCatalog.FilamentTypes.Contains("PETG") &&
                   ReferenceCatalog.FilamentTypes.Contains("PPS-CF") &&
                   ReferenceCatalog.FilamentTypes.Contains("PEEK") &&
                   ReferenceCatalog.FilamentTypes.Contains("PEI / ULTEM"),
                "Fallback filament types should cover modern material families");

            var totalTypes = 0;
            foreach (var brand in ReferenceCatalog.FilamentBrands)
            {
                var types = ReferenceCatalog.TypesForBrand(brand);
                totalTypes += types.Length;
                Assert(types.Length >= 2, brand + " should have a product-line list");
                Assert(types.Last() == "Other", brand + " should end its type list with Other");
                AssertUnique(types, brand + " filament types");
                foreach (var type in types)
                {
                    Assert(!string.IsNullOrWhiteSpace(type) && type == type.Trim() && !type.Contains("  "),
                        brand + " has an untrimmed blank type");
                    Assert(type.IndexOf('\uFFFD') < 0 && type.IndexOf('?') < 0,
                        brand + " has an unreadable type: " + type);
                }
            }
            Assert(totalTypes >= 2000, "Catalog should list at least 2,000 brand/product-line entries");

            var bambu = ReferenceCatalog.TypesForBrand("Bambu Lab");
            Assert(bambu.Contains("PLA Basic") && bambu.Contains("PLA Matte") &&
                   bambu.Contains("PLA Silk+") && bambu.Contains("PLA Tough+") &&
                   bambu.Contains("PETG HF") && bambu.Contains("ABS-GF") &&
                   bambu.Contains("TPU 95A HF") && bambu.Contains("Support for PLA"),
                "Bambu Lab should have its current named product lines");
            Assert(!bambu.Contains("PLA+", StringComparer.OrdinalIgnoreCase),
                "Bambu Lab should not suggest a PLA+ line it does not sell");
            var esun = ReferenceCatalog.TypesForBrand("eSUN");
            Assert(esun.Contains("PLA Basic") && esun.Contains("PLA+") &&
                   esun.Contains("PLA+ HS") && esun.Contains("ABS+") &&
                   esun.Contains("PETG Basic") && esun.Contains("TPU 95A"),
                "eSUN should include PLA Basic, PLA+ and its common lines");
            Assert(!ReferenceCatalog.TypesForBrand("Cookiecad").Any(t => t.Contains("(purple)")),
                "Normalized catalog names should not keep truncated color suffixes");

            Assert(ReferenceCatalog.DefaultTypeForBrand("Bambu Lab") == "PLA Basic",
                "Bambu Lab should default to PLA Basic");
            Assert(ReferenceCatalog.DefaultTypeForBrand("eSUN") == "PLA Basic",
                "eSUN should default to PLA Basic");
            Assert(ReferenceCatalog.DefaultTypeForBrand("Polymaker") == "PLA",
                "Polymaker should default to PLA");
            Assert(ReferenceCatalog.ColorsForBrand("Bambu Lab")[0] == "Jade White",
                "Bambu Lab should use its published color names");
            Assert(ReferenceCatalog.ColorsForBrand("eSUN").Contains("Fire Engine Red"),
                "eSUN should include its published color names");
            Assert(ReferenceCatalog.ColorsForBrand("SUNLU").Contains("Roasted Chestnut"),
                "SUNLU should include its published color names");
            Assert(ReferenceCatalog.ColorsForBrand("Acme Custom").Contains("Black") &&
                   ReferenceCatalog.ColorsForBrand("Acme Custom").Last() == "Other / custom",
                "Unknown filament brands should fall back to common colors");
        }

        private static void ReferenceCatalogNozzleCoverage()
        {
            Assert(ReferenceCatalog.PrinterBrands.Length >= 34, "Printer brand list should cover modern FDM brands");
            Assert(ReferenceCatalog.PrinterBrands.Last() == "Other", "Other should be the last printer brand");
            AssertUnique(ReferenceCatalog.PrinterBrands, "printer brands");
            AssertUnique(ReferenceCatalog.NozzleSystems, "all nozzle systems");
            AssertUnique(ReferenceCatalog.NozzleVendors, "nozzle vendors");

            foreach (var brand in ReferenceCatalog.PrinterBrands)
            {
                var systems = ReferenceCatalog.NozzleSystemsForBrand(brand);
                Assert(systems.Length >= 2, brand + " should have nozzle system choices");
                Assert(systems.Last() == "Other / custom", brand + " should end with Other / custom");
                AssertUnique(systems, brand + " nozzle systems");
                Assert(systems.Contains(ReferenceCatalog.DefaultNozzleSystemForBrand(brand), StringComparer.OrdinalIgnoreCase),
                    brand + " default nozzle system should be one of its suggestions");
                foreach (var system in systems)
                {
                    Assert(!string.IsNullOrWhiteSpace(system) && system == system.Trim() && !system.Contains("  "),
                        brand + " has an untrimmed blank nozzle system");
                    Assert(system.IndexOf('\uFFFD') < 0 && system.IndexOf('?') < 0,
                        brand + " has an unreadable nozzle system: " + system);
                }
            }

            AssertSystemContains("Bambu Lab", "A1 / A1 mini / A2L", "X1/P1", "H2/P2/X2", "H2C Vortek",
                "H3/P3", "1.75 mm", "2.85 mm", "BIQU Panda Revo", "E3D High Flow ObXidian");
            AssertSystemContains("Creality", "MK8", "Ender-5 Max", "Ender-7", "K1 / K1 Max",
                "Unicorn", "K2 Plus", "K3", "E3D ObXidian High Flow Unicorn");
            AssertSystemContains("Prusa", "Prusa V6", "Nextruder", "V6 adapter", "Bondtech CHT (Nextruder)");
            AssertSystemContains("Anycubic", "Kobra 2 Series", "Kobra 3 / Kobra 3 V2", "Kobra 3 Max V2",
                "Kobra S1", "Kobra 4 / Kobra X", "Kobra Max");
            AssertSystemContains("Elegoo", "Neptune 3", "Neptune 4 / 4 Pro", "Neptune 4 Plus / 4 Max",
                "Centauri Carbon", "OrangeStorm Giga");
            AssertSystemContains("Flashforge", "Adventurer 3", "Adventurer 5M", "Creator 5",
                "Creator 4", "Guider 3 Ultra");
            AssertSystemContains("QIDI", "Q1 Pro / X-Max 3", "Plus4", "Max4", "Q2 / Plus5",
                "X-Max / X-Plus");
            AssertSystemContains("Raise3D", "Raise3D V3", "V3H", "Pro3 HS");
            AssertSystemContains("Sovol", "SV06 / SV06 ACE", "SV06 Plus / SV07", "SV08 / SV08 MAX");
            AssertSystemContains("Artillery", "Volcano", "Sidewinder X1", "Genius Pro");
            AssertSystemContains("Snapmaker", "2.0 / Artisan", "J1 / J1s", "U1");
            AssertSystemContains("Peopoly", "Magneto X", "E3D V6", "E3D SuperVolcano");
            AssertSystemContains("Mingda", "Magician X", "Rock 3", "E3D V6");
            AssertSystemContains("MakerGear", "MakerGear V4", "M2 / M3");
            AssertSystemContains("BCN3D", "Epsilon Hotend Family", "Sigma / Sigmax");
            AssertSystemContains("Voron / custom", "E3D V6", "Volcano", "E3D Revo",
                "Phaetus Dragon / Rapido", "Mellow NF-Crazy / NF-Pro", "Bondtech CHT (V6)");
            AssertSystemContains("FLSUN", "FLSUN V6", "T1 / S1");
            AssertSystemContains("BIQU / BigTreeTech", "Hurakan", "H2 / H2O");

            var vendors = ReferenceCatalog.NozzleVendors;
            foreach (var vendor in new[] { "Bambu Lab", "Creality", "Prusa", "Anycubic", "Elegoo",
                         "Flashforge", "QIDI", "Raise3D", "Peopoly", "MakerGear", "BCN3D",
                         "E3D", "Bondtech", "Micro Swiss", "Phaetus", "Mellow", "Trianglelab",
                         "Slice Engineering", "Olsson Ruby", "DiamondBack" })
                Assert(vendors.Contains(vendor, StringComparer.OrdinalIgnoreCase),
                    "Nozzle vendor list should include " + vendor);
            Assert(vendors.Last() == "Other", "Other should be the last nozzle vendor");

            foreach (var size in new[] { "0.2 mm", "0.25 mm", "0.4 mm", "0.6 mm", "0.8 mm", "1.0 mm" })
                Assert(ReferenceCatalog.NozzleDiameters.Contains(size), "Nozzle diameters should include " + size);
            foreach (var material in new[] { "Brass", "Plated copper", "Hardened steel", "Tungsten carbide", "Ruby / abrasive tip" })
                Assert(ReferenceCatalog.NozzleMaterials.Contains(material), "Nozzle materials should include " + material);
        }

        private static void ReferenceCatalogCustomLookup()
        {
            Assert(ReferenceCatalog.TypesForBrand("Acme Custom Filaments").SequenceEqual(ReferenceCatalog.FilamentTypes),
                "Unknown filament brands should use the general material list");
            Assert(ReferenceCatalog.TypesForBrand(null!).SequenceEqual(ReferenceCatalog.FilamentTypes) &&
                   ReferenceCatalog.TypesForBrand("  ").SequenceEqual(ReferenceCatalog.FilamentTypes),
                "Blank filament brands should use the general material list");
            Assert(ReferenceCatalog.DefaultTypeForBrand("Acme Custom Filaments") == "PLA" &&
                   ReferenceCatalog.DefaultTypeForBrand("Other") == "PLA",
                "Custom filament brands should default to PLA");
            Assert(ReferenceCatalog.ColorsForBrand(null!).SequenceEqual(ReferenceCatalog.ColorsForBrand("Acme Custom")),
                "Null and unknown filament brands should share the common color list");

            Assert(ReferenceCatalog.TypesForBrand("ESUN").SequenceEqual(ReferenceCatalog.TypesForBrand("eSUN")),
                "Filament brand lookup should be case-insensitive");
            Assert(ReferenceCatalog.ColorsForBrand("BAMBU LAB").SequenceEqual(ReferenceCatalog.ColorsForBrand("Bambu Lab")),
                "Color lookup should be case-insensitive");
            Assert(ReferenceCatalog.NozzleSystemsForBrand("bambu lab").SequenceEqual(
                    ReferenceCatalog.NozzleSystemsForBrand("Bambu Lab")),
                "Printer brand lookup should be case-insensitive");

            var allSystems = ReferenceCatalog.NozzleSystems;
            Assert(ReferenceCatalog.NozzleSystemsForBrand("Acme Custom Printer").SequenceEqual(allSystems) &&
                   ReferenceCatalog.NozzleSystemsForBrand("").SequenceEqual(allSystems) &&
                   ReferenceCatalog.NozzleSystemsForBrand(null!).SequenceEqual(allSystems),
                "Unknown or blank printer brands should expose every nozzle system");
            Assert(ReferenceCatalog.DefaultNozzleSystemForBrand("Acme Custom Printer") == "MK8" &&
                   ReferenceCatalog.DefaultNozzleSystemForBrand("Other") == "MK8",
                "Unknown printer brands should default to MK8");

            using var brandCombo = new System.Windows.Forms.ComboBox
            {
                DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDown
            };
            using var systemCombo = new System.Windows.Forms.ComboBox
            {
                DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDown
            };
            brandCombo.Items.AddRange(ReferenceCatalog.PrinterBrands.Cast<object>().ToArray());
            systemCombo.Items.AddRange(ReferenceCatalog.NozzleSystemsForBrand("Anycubic").Cast<object>().ToArray());
            brandCombo.Text = "Anycubic";
            systemCombo.Text = "Anycubic Kobra S1 / Kobra S1 Max";
            NiasWorkshop.MainForm.RebuildNozzleSystemSuggestions(brandCombo, systemCombo);
            Assert(systemCombo.Text == "Anycubic Kobra S1 / Kobra S1 Max",
                "Rebuilding the same printer brand should keep its current nozzle system");

            brandCombo.Text = "Creality";
            NiasWorkshop.MainForm.RebuildNozzleSystemSuggestions(brandCombo, systemCombo);
            Assert(systemCombo.Items.Cast<object>().Any(item => item.ToString()!.Contains("Creality Unicorn")) &&
                   !systemCombo.Items.Cast<object>().Any(item => item.ToString()!.Contains("Kobra S1")),
                "Changing printer brand should replace nozzle systems for the new brand");
            Assert(systemCombo.Text == ReferenceCatalog.DefaultNozzleSystemForBrand("Creality"),
                "Changing printer brand should select its default nozzle system");

            brandCombo.Text = "Acme Custom Printer";
            systemCombo.Text = "Workshop custom hotend";
            var itemCount = systemCombo.Items.Count;
            NiasWorkshop.MainForm.RebuildNozzleSystemSuggestions(brandCombo, systemCombo);
            Assert(systemCombo.Items.Count == itemCount && systemCombo.Text == "Workshop custom hotend",
                "Typing a custom printer brand should leave free-text nozzle systems untouched");
        }

        private static void EntryFormEditableCombos()
        {
            using var form = new NiasWorkshop.EntryForm("Editable fields test");
            var brand = form.AddEditableCombo("Filament brand", ReferenceCatalog.FilamentBrands, "Bambu Lab");
            var type = form.AddEditableCombo("Filament type", ReferenceCatalog.TypesForBrand("Bambu Lab"), "PLA Basic");
            var category = form.AddCombo("Item type", ["Filament", "Nozzle"], "Filament");
            Assert(brand.DropDownStyle == System.Windows.Forms.ComboBoxStyle.DropDown &&
                   type.DropDownStyle == System.Windows.Forms.ComboBoxStyle.DropDown,
                "Suggestion fields should accept custom typed values");
            Assert(category.DropDownStyle == System.Windows.Forms.ComboBoxStyle.DropDownList,
                "Fixed-choice fields should remain drop-down lists");
            brand.Text = "Acme Custom Filaments";
            type.Text = "Custom experimental blend";
            Assert(form.Value("Filament brand") == "Acme Custom Filaments" &&
                   form.Value("Filament type") == "Custom experimental blend",
                "Editable suggestion fields should preserve custom text");
            category.SelectedIndex = 1;
            Assert(form.Value("Item type") == "Nozzle", "Fixed-choice fields should keep their selection");
        }

        private static void ResinBottleInventoryBehavior()
        {
            var legacy = new ResinBottle { BottleWeightGrams = 1000, Quantity = 3, RemainingGrams = 400, BottleRemainings = null! };
            ResinBottleInventory.Normalize(legacy);
            AssertSequence(legacy.BottleRemainings, 400, 400, 400);
            Assert(legacy.Quantity == 3 && legacy.RemainingGrams == 400, "Legacy resin quantities should expand and keep the open remaining grams");

            var empty = new ResinBottle { BottleWeightGrams = 1000, Quantity = 0, RemainingGrams = 500 };
            ResinBottleInventory.Normalize(empty);
            Assert(empty.BottleRemainings.Count == 0 && empty.Quantity == 0 && empty.RemainingGrams == 0,
                "Zero-quantity resin should have no bottles and no remaining grams");

            var expanded = new ResinBottle { BottleWeightGrams = 1000, Quantity = 3, RemainingGrams = 200, BottleRemainings = [800, 200] };
            ResinBottleInventory.Normalize(expanded);
            AssertSequence(expanded.BottleRemainings, 200, 800, 1000);

            ResinBottleInventory.SetQuantity(expanded, 2);
            AssertSequence(expanded.BottleRemainings, 200, 800);
            Assert(expanded.Quantity == 2 && expanded.RemainingGrams == 200, "Reducing resin quantity should trim the fullest bottles");
            ResinBottleInventory.SetQuantity(expanded, 4);
            AssertSequence(expanded.BottleRemainings, 200, 800, 1000, 1000);

            ResinBottleInventory.Consume(expanded, 0, 250);
            AssertSequence(expanded.BottleRemainings, 0, 800, 1000, 1000);
            Assert(expanded.Quantity == 4 && expanded.RemainingGrams == 0, "Consuming the open bottle should sort it as the lowest remaining");
            Assert(ResinBottleInventory.FinishAt(expanded, 99) == false, "Invalid bottle index should not finish a bottle");
            Assert(ResinBottleInventory.FinishAt(expanded, 0), "Finishing a valid bottle should succeed");
            AssertSequence(expanded.BottleRemainings, 800, 1000, 1000);
            Assert(expanded.Quantity == 3 && expanded.RemainingGrams == 800, "Finishing the open bottle should promote the next bottle");

            var edited = new ResinBottle { Brand = "EditBrand", BottleWeightGrams = 500 };
            ResinBottleInventory.ApplyExplicitEdit(edited, [600, 250], 500);
            AssertSequence(edited.BottleRemainings, 250, 500);
            Assert(edited.Quantity == 2 && edited.RemainingGrams == 250 && edited.BottleWeightGrams == 500,
                "Explicit edits should clamp remaining grams to the bottle weight and recompute quantity");
            ResinBottleInventory.ApplyEdit(edited, 3, 100, 500);
            AssertSequence(edited.BottleRemainings, 100, 500, 500);
            Assert(edited.Quantity == 3 && edited.RemainingGrams == 100, "ApplyEdit should update the open bottle and add full bottles");
            ResinBottleInventory.ApplyEdit(edited, 1, 100, 1000);
            AssertSequence(edited.BottleRemainings, 100);
            Assert(edited.Quantity == 1 && edited.BottleWeightGrams == 1000, "ApplyEdit should trim extra bottles and update the bottle weight");
        }

        private static void ReferenceCatalogResinCoverage()
        {
            var requiredBrands = new[]
            {
                "Elegoo", "Anycubic", "Sunlu", "Siraya Tech", "Deeplee", "Resione", "3D Materials",
                "Antinsky", "Inslogic", "Cretbee", "Phrozen", "Jamg He", "AmeraLabs", "Nova3D",
                "GratKit", "ApplyLabWork", "Hatchbox", "Formlabs", "Liqcreate", "LOCTITE", "eSUN",
                "Polymaker", "Prusament", "Creality", "Monocure", "Monoprice", "EPAX", "Peopoly",
                "Voxelab", "Flashforge", "QIDI", "FormFutura", "PrimaCreator", "3D Systems",
                "Copymaster3D", "MatterHackers", "3D Prima"
            };
            foreach (var brand in requiredBrands)
                Assert(ReferenceCatalog.ResinBrands.Contains(brand, StringComparer.OrdinalIgnoreCase),
                    "Resin brand list should include " + brand);
            Assert(ReferenceCatalog.ResinBrands.Length >= 38, "Resin catalog should cover the researched SLA resin brands");
            Assert(ReferenceCatalog.ResinBrands.Last() == "Other", "Other should be the last resin brand");
            AssertUnique(ReferenceCatalog.ResinBrands, "resin brands");
            AssertUnique(ReferenceCatalog.ResinTypes, "fallback resin types");
            Assert(ReferenceCatalog.ResinTypes.Contains("Standard") && ReferenceCatalog.ResinTypes.Contains("ABS-Like") &&
                   ReferenceCatalog.ResinTypes.Contains("Water-Washable") && ReferenceCatalog.ResinTypes.Contains("Castable") &&
                   ReferenceCatalog.ResinTypes.Contains("Dental") && ReferenceCatalog.ResinTypes.Contains("Flexible"),
                "Fallback resin types should cover the common SLA families");

            foreach (var brand in ReferenceCatalog.ResinBrands)
            {
                var types = ReferenceCatalog.TypesForResinBrand(brand);
                Assert(types.Length >= 2, brand + " should have a resin type list");
                Assert(types.Last() == "Other", brand + " should end its resin type list with Other");
                AssertUnique(types, brand + " resin types");
                foreach (var type in types)
                {
                    Assert(!string.IsNullOrWhiteSpace(type) && type == type.Trim() && !type.Contains("  "),
                        brand + " has an untrimmed blank resin type");
                    Assert(type.IndexOf('\uFFFD') < 0 && type.IndexOf('?') < 0,
                        brand + " has an unreadable resin type: " + type);
                }
                var colors = ReferenceCatalog.ResinColorsForBrand(brand);
                Assert(colors.Length >= 5, brand + " should have resin color suggestions");
                Assert(colors.Last() == "Other / custom", brand + " resin colors should end with Other / custom");
                AssertUnique(colors, brand + " resin colors");
                foreach (var color in colors)
                    Assert(!string.IsNullOrWhiteSpace(color) && color == color.Trim() && !color.Contains("  "),
                        brand + " has an untrimmed blank resin color");
            }

            Assert(ReferenceCatalog.TypesForResinBrand("Elegoo").Contains("Water-Washable") &&
                   ReferenceCatalog.TypesForResinBrand("Elegoo").Contains("ABS-Like V3"),
                "Elegoo should list its standard, water-washable and ABS-like lines");
            Assert(ReferenceCatalog.TypesForResinBrand("Anycubic").Contains("Standard V2") &&
                   ReferenceCatalog.TypesForResinBrand("Anycubic").Contains("Water-Wash") &&
                   ReferenceCatalog.TypesForResinBrand("Anycubic").Contains("High Speed 2.0"),
                "Anycubic should list its current resin lines");
            Assert(ReferenceCatalog.TypesForResinBrand("Phrozen").Contains("Aqua 8K") &&
                   ReferenceCatalog.TypesForResinBrand("Phrozen").Contains("Wasabi"),
                "Phrozen should list its Aqua and specialty resin lines");
            Assert(ReferenceCatalog.TypesForResinBrand("Siraya Tech").Contains("Blu Tough") &&
                   ReferenceCatalog.TypesForResinBrand("Siraya Tech").Contains("Fast ABS-Like"),
                "Siraya Tech should list Blu and Fast ABS-Like");
            Assert(ReferenceCatalog.TypesForResinBrand("Prusament").Contains("Resin Model+"),
                "Prusament should list its resin product lines");
            Assert(ReferenceCatalog.TypesForResinBrand("Formlabs").Contains("Tough 2000") &&
                   ReferenceCatalog.TypesForResinBrand("Formlabs").Contains("Dental LT Clear"),
                "Formlabs should list its engineering and dental resin lines");

            Assert(ReferenceCatalog.DefaultResinTypeForBrand("Elegoo") == "Standard" &&
                   ReferenceCatalog.DefaultResinTypeForBrand("Anycubic") == "Standard V2" &&
                   ReferenceCatalog.DefaultResinTypeForBrand("Phrozen") == "Aqua 8K" &&
                   ReferenceCatalog.DefaultResinTypeForBrand("Prusament") == "Resin Model+",
                "Known resin brands should default to their primary product line");
            Assert(ReferenceCatalog.DefaultResinTypeForBrand("Elegoo") != "Other" &&
                   ReferenceCatalog.DefaultResinTypeForBrand("Acme Custom Resin") == "Standard",
                "Unknown resin brands should default to Standard");
            Assert(ReferenceCatalog.TypesForResinBrand("Acme Custom Resin").SequenceEqual(ReferenceCatalog.ResinTypes) &&
                   ReferenceCatalog.TypesForResinBrand(null!).SequenceEqual(ReferenceCatalog.ResinTypes),
                "Unknown or blank resin brands should use the general type list");
            Assert(ReferenceCatalog.TypesForResinBrand("elegOO").SequenceEqual(ReferenceCatalog.TypesForResinBrand("Elegoo")) &&
                   ReferenceCatalog.ResinColorsForBrand("SIRAYA TECH").SequenceEqual(ReferenceCatalog.ResinColorsForBrand("Siraya Tech")),
                "Resin brand lookups should be case-insensitive");
            Assert(ReferenceCatalog.ResinColorsForBrand("Formlabs").Contains("Clear") &&
                   ReferenceCatalog.ResinColorsForBrand("Prusament").Contains("Anthracite Gray"),
                "Resin colors should include published brand color names");
            Assert(ReferenceCatalog.ResinColorsForBrand("Acme Custom Resin").Contains("Black") &&
                   ReferenceCatalog.ResinColorsForBrand("Acme Custom Resin").Last() == "Other / custom",
                "Unknown resin brands should fall back to the common resin colors");
        }

        private static void ResinShoppingPurchase()
        {
            var data = new InventoryData();
            var item = new ShoppingItem
            {
                Name = "Elegoo Standard · Gray",
                Category = "Resin",
                Brand = "Elegoo",
                Type = "Standard",
                Color = "Gray",
                SpoolWeightGrams = 1000,
                Quantity = 2,
                PricePerSpool = 32.5m,
                PricePerUnit = 0m,
                Unit = "bottles",
                Notes = "order #7"
            };
            Assert(InventoryOperations.ShoppingItemUnitPrice(item) == 32.5m,
                "Resin shopping items should price per bottle");
            data.ShoppingList.Add(item);
            var timestamp = new DateTime(2026, 12, 15, 10, 30, 0, DateTimeKind.Utc);

            var purchase = InventoryOperations.ConvertShoppingItemToInventory(data, item.Id, timestamp);
            Assert(purchase?.AddedResin is not null && purchase.AddedSpool is null && purchase.IsResin,
                "Resin purchase should add a resin bottle");
            var bottle = purchase!.AddedResin!;
            Assert(bottle.Brand == "Elegoo" && bottle.Type == "Standard" && bottle.Color == "Gray",
                "Resin purchase should carry brand, type and color");
            Assert(bottle.BottleWeightGrams == 1000 && bottle.Quantity == 2 && bottle.PricePerBottle == 32.5m &&
                   bottle.Notes == "order #7" && bottle.AddedAt == timestamp.ToString("O"),
                "Resin purchase should carry weight, quantity, price, notes and timestamp");
            AssertSequence(bottle.BottleRemainings, 1000, 1000);
            Assert(data.ShoppingList.Count == 0, "Purchased resin should leave the shopping list");
            Assert(data.History.Count == 1 && data.History[0].EventType == HistoryOperations.TypePurchase &&
                   data.History[0].Category == "Resin" && data.History[0].Quantity == 2 &&
                   data.History[0].Brand == "Elegoo" && data.History[0].Amount == 65m,
                "Resin purchase should record a resin purchase event with amount");
            Assert(HistoryOperations.TotalPurchaseSpend(data) == 65m, "Resin purchase spend should be included in totals");

            InventoryOperations.UndoShoppingPurchase(data, purchase);
            Assert(data.ResinBottles.Count == 0 && data.ShoppingList.Any(s => s.Id == item.Id),
                "Undo resin purchase should remove the bottle and restore the shopping item");
            Assert(data.History.Count == 0 && HistoryOperations.TotalPurchaseSpend(data) == 0m,
                "Undo resin purchase should remove its history event and spend");

            var existing = new ResinBottle
            {
                Brand = "Elegoo",
                Type = "Standard",
                Color = "Gray",
                BottleWeightGrams = 1000,
                BottleRemainings = [500],
                Notes = ""
            };
            ResinBottleInventory.Sync(existing);
            data.ResinBottles.Add(existing);
            Assert(InventoryOperations.FindDuplicateResinForPurchase(data, item)?.Id == existing.Id,
                "Matching shopping resin should find the existing bottle");
            var merged = InventoryOperations.ConvertShoppingItemToInventory(data, item.Id, timestamp, mergeWithExisting: true);
            Assert(merged?.MergedResin?.Id == existing.Id && merged.AddedResin is null && existing.Quantity == 3,
                "Merged resin purchase should reuse the existing entry");
            AssertSequence(existing.BottleRemainings, 500, 1000, 1000);
            Assert(existing.PricePerBottle == 32.5m && existing.Notes == "order #7",
                "Merged resin purchase should fill missing price and notes");
            Assert(data.ResinBottles.Count == 1, "Merged resin purchase should not add a duplicate bottle");
            InventoryOperations.UndoShoppingPurchase(data, merged!);
            AssertSequence(existing.BottleRemainings, 500);
            Assert(existing.PricePerBottle == 0m && existing.Notes == "",
                "Undo merged resin purchase should restore the previous price and notes");
            Assert(data.ShoppingList.Any(s => s.Id == item.Id), "Undo merged resin purchase should restore the shopping item");
            Assert(data.History.Count == 0, "Undo merged resin purchase should remove its history event");

            var candidate = new ResinBottle
            {
                Brand = " elegoo ",
                Type = "standard",
                Color = "GRAY",
                BottleWeightGrams = 1000,
                BottleRemainings = [800]
            };
            ResinBottleInventory.Sync(candidate);
            Assert(InventoryOperations.FindDuplicateResinBottle(data, candidate)?.Id == existing.Id,
                "Duplicate resin should match case-insensitively and ignore surrounding spaces");
            Assert(InventoryOperations.FindDuplicateResinBottle(data, new ResinBottle
            {
                Brand = "Elegoo",
                Type = "Standard",
                Color = "Gray",
                BottleWeightGrams = 500
            }) is null, "Different bottle weights should not be treated as duplicates");
            Assert(InventoryOperations.FindDuplicateResinBottle(data, existing) is null,
                "A resin bottle should not match itself when editing");

            var incoming = new ResinBottle
            {
                Brand = "Elegoo",
                Type = "Standard",
                Color = "Gray",
                BottleWeightGrams = 1000,
                BottleRemainings = [1000],
                PricePerBottle = 29m,
                Notes = "sale"
            };
            InventoryOperations.MergeResinBottle(existing, incoming);
            AssertSequence(existing.BottleRemainings, 500, 1000);
            Assert(existing.Quantity == 2 && existing.PricePerBottle == 29m && existing.Notes == "sale",
                "Resin merge should add bottles and fill missing price/notes");
            Assert(incoming.BottleRemainings.Count == 1, "Resin merge should not mutate the incoming bottle");
            existing.PricePerBottle = 35m;
            existing.Notes = "keep";
            InventoryOperations.MergeResinBottle(existing, incoming);
            Assert(existing.Quantity == 3 && existing.PricePerBottle == 35m && existing.Notes == "keep",
                "Resin merge should preserve existing price and notes when already present");
        }

        private static void ResinLowStockShoppingList()
        {
            var data = new InventoryData();
            var lowBottle = new ResinBottle
            {
                Brand = "Anycubic",
                Type = "Standard V2",
                Color = "Gray",
                BottleWeightGrams = 1000,
                BottleRemainings = [100, 100],
                PricePerBottle = 28m
            };
            ResinBottleInventory.Sync(lowBottle);
            var halfKilo = new ResinBottle
            {
                Brand = "Sunlu",
                Type = "Standard",
                Color = "White",
                BottleWeightGrams = 500,
                BottleRemainings = [60],
                PricePerBottle = 19m
            };
            ResinBottleInventory.Sync(halfKilo);
            var healthy = new ResinBottle
            {
                Brand = "Phrozen",
                Type = "Aqua 8K",
                Color = "Gray",
                BottleWeightGrams = 1000,
                BottleRemainings = [900, 900, 900],
                PricePerBottle = 40m
            };
            ResinBottleInventory.Sync(healthy);
            data.ResinBottles.AddRange([lowBottle, halfKilo, healthy]);
            var timestamp = new DateTime(2026, 12, 15, 11, 0, 0, DateTimeKind.Utc);

            var result = InventoryOperations.AddLowStockToShoppingList(data, new LowStockSettings(), timestamp);
            Assert(result.Added.Count == 2 && result.AlreadyOnList == 0,
                $"Expected 2 low-stock resin additions, got {result.Added.Count}/{result.AlreadyOnList}");
            var first = result.Added.FirstOrDefault(item => item.Brand == "Anycubic");
            var second = result.Added.FirstOrDefault(item => item.Brand == "Sunlu");
            Assert(first is not null && first.Category == "Resin" && first.Type == "Standard V2" &&
                   first.Color == "Gray" && first.SpoolWeightGrams == 1000 && first.PricePerSpool == 28m &&
                   first.PricePerUnit == 0m && first.Unit == "bottles" && first.Quantity == 1 &&
                   first.AddedAt == timestamp.ToString("O") && first.Name == "Anycubic Standard V2 · Gray",
                "Low-stock resin should be added as a bottle shopping item with its price and weight");
            Assert(second is not null && second.Category == "Resin" && second.SpoolWeightGrams == 500 &&
                   second.PricePerSpool == 19m && second.Unit == "bottles",
                "Half-kilo low-stock resin should keep its bottle weight");
            Assert(data.ShoppingList.All(item => item.Brand != "Phrozen"),
                "Healthy resin stock should not be added to the shopping list");

            var again = InventoryOperations.AddLowStockToShoppingList(data, new LowStockSettings(), timestamp);
            Assert(again.Added.Count == 0 && again.AlreadyOnList == 2,
                $"Second low-stock run should skip both resin bottles already listed, got {again.Added.Count}/{again.AlreadyOnList}");

            var differentWeight = new ResinBottle
            {
                Brand = "Anycubic",
                Type = "Standard V2",
                Color = "Gray",
                BottleWeightGrams = 500,
                BottleRemainings = [100],
                PricePerBottle = 16m
            };
            ResinBottleInventory.Sync(differentWeight);
            data.ResinBottles.Add(differentWeight);
            var third = InventoryOperations.AddLowStockToShoppingList(data, new LowStockSettings(), timestamp);
            Assert(third.Added.Count == 1 && third.Added[0].SpoolWeightGrams == 500,
                "A different bottle weight should not be treated as already on the shopping list");
        }

        private static void ResinUsageAndHistory()
        {
            var data = new InventoryData();
            var now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
            data.History.Add(new HistoryEvent
            {
                TimestampUtc = now.AddDays(-1).ToString("O"),
                EventType = HistoryOperations.TypeUsed,
                Category = "Filament",
                Brand = "Elegoo",
                Type = "Standard",
                Color = "Gray",
                Grams = 900,
                Summary = "Used 900 g of filament"
            });
            var bottle = new ResinBottle
            {
                Brand = "Elegoo",
                Type = "Standard",
                Color = "Gray",
                BottleWeightGrams = 1000,
                BottleRemainings = [300, 900],
                PricePerBottle = 30m
            };
            ResinBottleInventory.Sync(bottle);
            data.ResinBottles.Add(bottle);

            var use = InventoryOperations.RecordResinUse(data, bottle.Id, 1, 1200, now);
            Assert(use?.GramsUsed == 900 && use.BottleIndex == 1 && use.Bottle?.Id == bottle.Id,
                "Resin usage should clamp to the selected bottle's remaining grams");
            AssertSequence(bottle.BottleRemainings, 0, 300);
            Assert(data.History.Any(entry => entry.EventType == HistoryOperations.TypeUsed &&
                   entry.Category == "Resin" && entry.Grams == 900 && entry.Brand == "Elegoo" &&
                   entry.TimestampUtc == now.ToString("O")), "Resin usage should record a resin history event");
            Assert(InventoryOperations.RecordResinUse(data, bottle.Id, 0, 0, now) is null,
                "Zero resin usage should not record an event");
            Assert(InventoryOperations.RecordResinUse(data, Guid.NewGuid(), 0, 5, now) is null,
                "Unknown resin bottle should not record usage");

            var forecast = InsightsService.Forecast(bottle, data.History, now);
            Assert(forecast.RemainingGrams == 300, "Resin forecast should use all remaining bottle grams");
            Assert(Math.Abs(forecast.GramsPerDay - 30) < 0.001,
                $"Resin forecast should ignore filament usage with the same identity, got {forecast.GramsPerDay:0.###} g/day");
            Assert(forecast.RunOutUtc.HasValue && InsightsService.RunOutText(forecast).Contains("g/day"),
                "Resin forecast should produce a run-out date and text");
            Assert(InsightsService.CostPerGram(bottle) == 0.03m, "Resin cost per gram should use bottle price and weight");
            Assert(HistoryOperations.TotalResinUsed(data) == 900, "Lifetime resin total should count resin usage");
            var resinMonths = HistoryOperations.ResinUsageByMonth(data);
            Assert(resinMonths.Count == 1 && resinMonths[0].Month == "2026-12" &&
                   resinMonths[0].Grams == 900 && resinMonths[0].Events == 1,
                "Resin monthly usage should aggregate resin events only");
            var filamentMonths = HistoryOperations.FilamentUsageByMonth(data);
            Assert(filamentMonths.Count == 1 && filamentMonths[0].Grams == 900,
                "Filament monthly usage should ignore resin usage");

            var finish = InventoryOperations.FinishResinBottleAt(data, bottle.Id, 1, now);
            Assert(finish?.RemainingGrams == 300 && finish.BottleIndex == 1, "FinishResinBottleAt should record the remaining grams");
            Assert(bottle.Quantity == 1 && bottle.BottleRemainings.Count == 1 && bottle.RemainingGrams == 0,
                "Finishing the 300 g bottle should leave the empty open bottle");
            Assert(data.History.Any(entry => entry.EventType == HistoryOperations.TypeBottleFinished &&
                   entry.Category == "Resin" && entry.Grams == 300),
                "Finished resin bottle event should be recorded");
            var finishOpen = InventoryOperations.FinishResinBottleAt(data, bottle.Id, 0, now);
            Assert(finishOpen?.RemainingGrams == 0 && bottle.Quantity == 0 && bottle.BottleRemainings.Count == 0 && bottle.RemainingGrams == 0,
                "Finishing the last resin bottle should empty the entry");
            Assert(InventoryOperations.FinishResinBottleAt(data, bottle.Id, 0, now) is null,
                "Finishing an empty resin entry should not record an event");
            var finished = HistoryOperations.RecentFinishedResin(data, 10);
            Assert(finished.Count == 2 && finished.All(entry => entry.Category == "Resin") &&
                   finished.Any(entry => entry.Summary.IndexOf("Elegoo", StringComparison.Ordinal) >= 0),
                "Recently finished resin should list finished bottle events");
        }

        private static void ResinExportImportRoundTrip()
        {
            var data = new InventoryData();
            var spool = NewSpool(1, 900);
            spool.Brand = "ExportSpool";
            spool.Type = "PLA";
            spool.Color = "Blue";
            spool.Diameter = "1.75 mm";
            spool.PricePerSpool = 20m;
            data.Spools.Add(spool);
            var siraya = new ResinBottle
            {
                Brand = "Siraya Tech",
                Type = "Blu Tough",
                Color = "Clear Blue",
                BottleWeightGrams = 1000,
                BottleRemainings = [800],
                PricePerBottle = 54.5m,
                Notes = "shelf R"
            };
            ResinBottleInventory.Sync(siraya);
            var elegoo = new ResinBottle
            {
                Brand = "Elegoo",
                Type = "Standard",
                Color = "Gray",
                BottleWeightGrams = 1000,
                BottleRemainings = [300, 900],
                PricePerBottle = 30m,
                Notes = ""
            };
            ResinBottleInventory.Sync(elegoo);
            data.ResinBottles.AddRange([siraya, elegoo]);

            var csv = ExportService.BuildInventoryCsv(data);
            var lines = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert(lines.Length == 4, "Inventory CSV should contain a header plus filament and two resin rows, got " + lines.Length);
            Assert(lines[0] == ExportService.InventoryCsvHeader, "Inventory CSV should start with the expected header");
            var elegooLine = lines.First(line => line.StartsWith("Resin,Elegoo,", StringComparison.Ordinal));
            Assert(elegooLine.StartsWith("Resin,Elegoo,Standard,Gray,,,1000,2,300;900,300,1200,30.00,36.00,", StringComparison.Ordinal),
                "Resin CSV row should include per-bottle values, totals, remaining value and price, got " + elegooLine);
            var sirayaLine = lines.First(line => line.StartsWith("Resin,Siraya Tech,", StringComparison.Ordinal));
            Assert(sirayaLine.StartsWith("Resin,Siraya Tech,Blu Tough,Clear Blue,,,1000,1,800,800,800,54.50,43.60,shelf R", StringComparison.Ordinal),
                "Resin CSV row should carry weight, remaining grams, price, value and notes, got " + sirayaLine);

            var parsed = ImportService.Parse(csv);
            Assert(parsed.Errors.Count == 0, "CSV round-trip should not report errors: " + string.Join("; ", parsed.Errors));
            Assert(parsed.Spools.Count == 1 && parsed.ResinBottles.Count == 2 && parsed.Nozzles.Count == 0,
                "CSV round-trip should restore filament and resin rows separately");
            var parsedElegoo = parsed.ResinBottles.FirstOrDefault(b => b.Brand == "Elegoo");
            var parsedSiraya = parsed.ResinBottles.FirstOrDefault(b => b.Brand == "Siraya Tech");
            Assert(parsedElegoo is not null && parsedElegoo.Type == "Standard" && parsedElegoo.Color == "Gray" &&
                   parsedElegoo.BottleWeightGrams == 1000 && parsedElegoo.Quantity == 2 &&
                   parsedElegoo.PricePerBottle == 30m,
                "CSV import should restore resin identity, weight, quantity and price");
            AssertSequence(parsedElegoo!.BottleRemainings, 300, 900);
            Assert(parsedSiraya is not null && parsedSiraya.Color == "Clear Blue" && parsedSiraya.Notes == "shelf R" &&
                   parsedSiraya.BottleWeightGrams == 1000 && parsedSiraya.Quantity == 1 &&
                   parsedSiraya.PricePerBottle == 54.5m,
                "CSV import should restore single-bottle resin details");
            AssertSequence(parsedSiraya!.BottleRemainings, 800);

            var text = ExportService.BuildInventoryText(data, new DateTime(2026, 12, 16, 12, 0, 0));
            Assert(text.IndexOf("RESIN", StringComparison.Ordinal) >= 0 &&
                   text.IndexOf("Siraya Tech · Blu Tough · Clear Blue", StringComparison.Ordinal) >= 0 &&
                   text.IndexOf("Per bottle: 300 g, 900 g", StringComparison.Ordinal) >= 0,
                "Inventory text export should include the resin section with per-bottle remainings");

            InventoryOperations.RecordResinUse(data, elegoo.Id, 1, 450, new DateTime(2026, 12, 16, 11, 0, 0, DateTimeKind.Utc));
            var historyText = ExportService.BuildHistoryText(data, new DateTime(2026, 12, 16, 12, 0, 0));
            Assert(historyText.IndexOf("Resin used in total: 450 g", StringComparison.Ordinal) >= 0 &&
                   historyText.IndexOf("RESIN USED PER MONTH", StringComparison.Ordinal) >= 0 &&
                   historyText.IndexOf("2026-12: 450 g", StringComparison.Ordinal) >= 0,
                "History text export should include resin totals and monthly resin usage");
            var historyCsv = ExportService.BuildHistoryCsv(data);
            Assert(historyCsv.IndexOf("Used,Resin,Elegoo,Standard,Gray,450", StringComparison.Ordinal) >= 0,
                "History CSV should include resin usage with the Resin category");

            var labels = LabelService.BuildInventoryLabels(data, new DateTime(2026, 12, 16, 12, 0, 0));
            Assert(labels.IndexOf("SPOOL LABELS", StringComparison.Ordinal) >= 0 &&
                   labels.IndexOf("RESIN BOTTLE LABELS", StringComparison.Ordinal) >= 0 &&
                   labels.IndexOf("Siraya Tech · Blu Tough · Clear Blue", StringComparison.Ordinal) >= 0 &&
                   labels.IndexOf("ExportSpool", StringComparison.Ordinal) >= 0,
                "Combined inventory labels should cover both spools and resin bottles");
            var resinOnly = new InventoryData();
            resinOnly.ResinBottles.Add(parsedSiraya);
            var resinLabels = LabelService.BuildInventoryLabels(resinOnly, new DateTime(2026, 12, 16, 12, 0, 0));
            Assert(resinLabels.IndexOf("RESIN BOTTLE LABELS", StringComparison.Ordinal) >= 0 &&
                   resinLabels.IndexOf("SPOOL LABELS", StringComparison.Ordinal) < 0 &&
                   resinLabels.IndexOf("Siraya Tech", StringComparison.Ordinal) >= 0,
                "Resin-only inventory labels should omit the spool label header");
        }

        private static void ViewLogicResinFiltering()
        {
            var data = new InventoryData();
            var zeta = NewResinBottle(2, 200, 900);
            zeta.Brand = "Zeta Resin";
            ResinBottleInventory.Sync(zeta);
            data.ResinBottles.Add(zeta);
            var alpha = NewResinBottle(0);
            alpha.Brand = "Alpha Resin";
            ResinBottleInventory.Normalize(alpha);
            data.ResinBottles.Add(alpha);
            var mid = NewResinBottle(5, 100, 200, 300, 400, 500);
            mid.Brand = "Mid Resin";
            mid.Notes = "water washable";
            ResinBottleInventory.Sync(mid);
            data.ResinBottles.Add(mid);

            var inStock = ViewLogic.FilterResinBottles(data.ResinBottles, null, 0, 0);
            Assert(inStock.Count == 2 && inStock[0].Brand == "Mid Resin" && inStock[1].Brand == "Zeta Resin",
                "In-stock resin view should sort by brand and hide empty bottles");
            var empty = ViewLogic.FilterResinBottles(data.ResinBottles, null, 1, 0);
            Assert(empty.Count == 1 && empty[0].Brand == "Alpha Resin", "Empty resin view should only list used-up bottles");
            var all = ViewLogic.FilterResinBottles(data.ResinBottles, null, 2, 2);
            Assert(all.Count == 3 && all[0].Brand == "Mid Resin" && all[2].Brand == "Alpha Resin",
                "All-resin view should sort by quantity high to low");
            var search = ViewLogic.FilterResinBottles(data.ResinBottles, "zet", 2, 0);
            Assert(search.Count == 1 && search[0].Brand == "Zeta Resin", "Resin search should match part of a brand name");
            var noteSearch = ViewLogic.FilterResinBottles(data.ResinBottles, "water", 0, 0);
            Assert(noteSearch.Count == 1 && noteSearch[0].Brand == "Mid Resin", "Resin search should match notes");
            Assert(ViewLogic.EmptyMessage("resin", "", 0).IndexOf("resin", StringComparison.Ordinal) >= 0 &&
                   ViewLogic.EmptyMessage("resin", "abc", 0).IndexOf("search", StringComparison.Ordinal) >= 0,
                "Empty resin messages should explain empty stock and searches");
        }

        private static void GoogleDriveSyncDiscoveryBehavior()
        {
            var root = Path.Combine(Path.GetTempPath(), "NiasWorkshop-sync-discovery-" + Guid.NewGuid().ToString("N"));
            try
            {
                var profile = Path.Combine(root, "profile");
                var driveRoot = Path.Combine(root, "drive");
                var mountedMyDrive = Path.Combine(driveRoot, "My Drive");
                var profileGoogleMyDrive = Path.Combine(profile, "Google Drive", "My Drive");
                var profileMyDrive = Path.Combine(profile, "My Drive");
                Directory.CreateDirectory(mountedMyDrive);
                Directory.CreateDirectory(profileGoogleMyDrive);
                Directory.CreateDirectory(profileMyDrive);
                var existing = new HashSet<string>(
                    [mountedMyDrive, profileGoogleMyDrive, profileMyDrive],
                    StringComparer.OrdinalIgnoreCase);

                var candidates = GoogleDriveSyncDiscovery.CandidateMyDriveRoots(
                    profile, [driveRoot], path => existing.Contains(path));
                Assert(candidates.Count == 3, "Expected three candidate My Drive roots, got " + candidates.Count);
                Assert(candidates[0] == mountedMyDrive && candidates[1] == profileGoogleMyDrive &&
                       candidates[2] == profileMyDrive,
                    "Mounted drive My Drive should be checked before user-profile fallbacks");
                var deduped = GoogleDriveSyncDiscovery.CandidateMyDriveRoots(
                    profile, [driveRoot, driveRoot], path => existing.Contains(path));
                Assert(deduped.Count == 3, "Duplicate drive roots should be removed");

                var syncPath = GoogleDriveSyncDiscovery.CreateDefaultSyncPath(mountedMyDrive);
                Assert(syncPath == Path.Combine(mountedMyDrive, "Nias Workshop", "NiasWorkshop-sync.json"),
                    "Default sync path should be <My Drive>\\Nias Workshop\\NiasWorkshop-sync.json");
                Assert(Directory.Exists(Path.Combine(mountedMyDrive, "Nias Workshop")),
                    "Auto-detect path creation should create the Nias Workshop folder");

                var manualPath = Path.Combine(root, "manual", "Custom", "my-sync.json");
                var prepared = GoogleDriveSyncDiscovery.PrepareManualSyncPath(manualPath);
                Assert(prepared == Path.GetFullPath(manualPath), "Manual path should be normalized");
                Assert(Directory.Exists(Path.GetDirectoryName(prepared)!),
                    "Manual path preparation should create the parent folder");
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
            }
        }

        private static void GoogleDriveSyncSettingsPersistence()
        {
            var original = SettingsStore.LoadGoogleDriveSync();
            try
            {
                var path = Path.Combine(Path.GetTempPath(), "NiasWorkshop-sync-settings.json");
                var stamp = new DateTimeOffset(2026, 12, 24, 10, 11, 12, TimeSpan.Zero).AddTicks(1234567);
                SettingsStore.SaveGoogleDriveSync(new GoogleDriveSyncSettings
                {
                    Enabled = true,
                    AutoSync = false,
                    SyncFilePath = path,
                    LastSyncedUtc = stamp
                });
                var loaded = SettingsStore.LoadGoogleDriveSync();
                Assert(loaded.Enabled, "Enabled flag should persist");
                Assert(!loaded.AutoSync, "Auto-sync false should persist");
                Assert(loaded.SyncFilePath == path, "Sync file path should persist");
                Assert(loaded.LastSyncedUtc.HasValue &&
                       Math.Abs((loaded.LastSyncedUtc.Value - stamp).TotalSeconds) < 1,
                    "Last synced UTC should persist as ISO-8601 UTC");

                SettingsStore.ClearGoogleDriveSync();
                var cleared = SettingsStore.LoadGoogleDriveSync();
                Assert(!cleared.Enabled, "Cleared settings should be disabled");
                Assert(cleared.AutoSync, "Cleared settings should restore AutoSync default true");
                Assert(cleared.SyncFilePath == "" && cleared.LastSyncedUtc is null,
                    "Cleared settings should drop path and last-synced timestamp");
            }
            finally
            {
                SettingsStore.ClearGoogleDriveSync();
                if (original.Enabled || !original.AutoSync || original.SyncFilePath.Length > 0 || original.LastSyncedUtc.HasValue)
                    SettingsStore.SaveGoogleDriveSync(original);
            }
        }

        private static void GoogleDriveSyncJsonCompatibility()
        {
            var data = new InventoryData();
            var spool = NewSpool(1, 800);
            spool.Brand = "SyncSpool";
            spool.Type = "PLA";
            spool.Color = "Black";
            data.Spools.Add(spool);
            var bottle = NewResinBottle(1, 700);
            bottle.Brand = "SyncResin";
            data.ResinBottles.Add(bottle);
            data.Nozzles.Add(new NozzleStock
            {
                PrinterBrand = "Bambu Lab",
                System = "A1",
                Diameter = "0.4 mm",
                Material = "Brass",
                Quantity = 2
            });
            data.ShoppingList.Add(new ShoppingItem { Name = "Sync shopping", Category = "Filament", Quantity = 1 });
            data.History.Add(new HistoryEvent
            {
                TimestampUtc = "2026-12-24T08:00:00.0000000Z",
                EventType = HistoryOperations.TypeRestore,
                Category = "Backup",
                Summary = "Sync compatibility"
            });

            var exportedAt = new DateTimeOffset(2026, 12, 24, 8, 30, 0, TimeSpan.Zero);
            var json = EmbeddedStore.SerializeBackupJson(data, exportedAt);
            Assert(json.IndexOf("\"Format\":\"NiasWorkshopInventoryBackup\"", StringComparison.Ordinal) >= 0,
                "Sync JSON should use the backup format marker");
            Assert(json.IndexOf("\"Version\":1", StringComparison.Ordinal) >= 0,
                "Sync JSON should use backup Version 1");
            Assert(json.IndexOf("\"ExportedAtUtc\":\"2026-12-24T08:30:00.0000000+00:00\"", StringComparison.Ordinal) >= 0 ||
                   json.IndexOf("\"ExportedAtUtc\":\"2026-12-24T08:30:00.0000000Z\"", StringComparison.Ordinal) >= 0,
                "Sync JSON should carry an ISO-8601 UTC export timestamp");
            Assert(json.IndexOf("\"SchemaVersion\":2", StringComparison.Ordinal) >= 0,
                "Sync JSON should use SchemaVersion 2");
            Assert(json.IndexOf("\"ResinBottles\"", StringComparison.Ordinal) >= 0 &&
                   json.IndexOf("\"HistoryTotals\"", StringComparison.Ordinal) >= 0,
                "Sync JSON should include resin and history totals fields");

            var document = EmbeddedStore.ParseBackupJson(json);
            Assert(document.Format == "NiasWorkshopInventoryBackup" && document.Version == 1,
                "Sync document metadata should round-trip");
            Assert(GoogleDriveSyncTime.TryParseUtc(document.ExportedAtUtc, out var parsedExported) &&
                   parsedExported == exportedAt,
                "ExportedAtUtc should parse back to the same UTC instant");
            Assert(document.Data.SchemaVersion == 2 && document.Data.Spools.Count == 1 &&
                   document.Data.ResinBottles.Count == 1 && document.Data.Nozzles.Count == 1 &&
                   document.Data.ShoppingList.Count == 1 && document.Data.History.Count == 1,
                "Sync document should round-trip all inventory categories");

            var withColorHex = json.Replace("\"Color\":\"Black\"", "\"Color\":\"Black\",\"ColorHex\":\"#112233\"");
            Assert(withColorHex.IndexOf("ColorHex", StringComparison.Ordinal) >= 0,
                "Test JSON should contain optional ColorHex");
            var content = GoogleDriveSyncFile.ParseSyncContent(withColorHex);
            Assert(content.Data.Spools.Count == 1 && content.Data.Spools[0].Brand == "SyncSpool",
                "Optional spool ColorHex should be ignored without failing deserialization");
            Assert(!string.IsNullOrWhiteSpace(content.Json), "Parsed sync content should keep the raw JSON for hashing");
        }

        private static void GoogleDriveSyncInPlaceWriteAndRetry()
        {
            var folder = Path.Combine(Path.GetTempPath(), "NiasWorkshop-sync-file-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "NiasWorkshop-sync.json");
            try
            {
                GoogleDriveSyncFile.WriteInPlace(path, "{\"a\":1}");
                Assert(File.ReadAllText(path) == "{\"a\":1}", "In-place write should create the target file");
                Assert(!File.Exists(path + ".tmp"), "In-place write should not create a .tmp file");
                GoogleDriveSyncFile.WriteInPlace(path, "{\"a\":2}");
                Assert(File.ReadAllText(path) == "{\"a\":2}", "In-place write should overwrite an existing file");
                Assert(!File.Exists(path + ".tmp"), "In-place overwrite should not create a .tmp file");

                var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                var release = new Thread(() =>
                {
                    Thread.Sleep(150);
                    locked.Dispose();
                });
                release.Start();
                try
                {
                    GoogleDriveSyncFile.WriteInPlace(path, "{\"a\":3}");
                }
                finally
                {
                    release.Join();
                }
                Assert(File.ReadAllText(path) == "{\"a\":3}",
                    "In-place write should retry a transient IOException lock and succeed");
                Assert(!File.Exists(path + ".tmp"), "Retry success should not create a .tmp file");

                Assert(GoogleDriveSyncTime.TryParseUtc("2026-12-24T10:11:12.1234567+00:00", out var offsetStamp) &&
                       offsetStamp.Offset == TimeSpan.Zero, "Offset ISO-8601 UTC timestamps should parse");
                Assert(GoogleDriveSyncTime.TryParseUtc("2026-12-24T10:11:12Z", out var zuluStamp) &&
                       zuluStamp.Offset == TimeSpan.Zero, "Zulu ISO-8601 UTC timestamps should parse");
                Assert(!GoogleDriveSyncTime.TryParseUtc("", out _) &&
                       !GoogleDriveSyncTime.TryParseUtc("not a timestamp", out _),
                    "Blank or malformed timestamps should not parse");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
        }

        private static void GoogleDriveSyncServiceBehavior()
        {
            var folder = Path.Combine(Path.GetTempPath(), "NiasWorkshop-sync-service-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "NiasWorkshop-sync.json");
            try
            {
                using var service = new GoogleDriveSyncService();
                var local = new InventoryData();
                var localSpool = NewSpool(1, 800);
                localSpool.Brand = "Local";
                local.Spools.Add(localSpool);
                DateTimeOffset? lastSynced = null;
                DateTimeOffset? localChanged = null;
                InventoryData? imported = null;
                Task<bool> Apply(InventoryData incoming)
                {
                    imported = incoming;
                    return Task.FromResult(true);
                }

                // Missing sync file -> push current local data.
                var first = RunSync(() => service.SmartSyncAsync(path, () => EmbeddedStore.Clone(local),
                    () => lastSynced, () => localChanged, Apply));
                Assert(first.Kind == GoogleDriveSyncResultKind.Pushed && first.Success && first.LastSyncedUtc.HasValue,
                    "Missing sync file should push local data");
                Assert(File.Exists(path) && !File.Exists(path + ".tmp"),
                    "Push should create NiasWorkshop-sync.json in place");
                var pushedContent = GoogleDriveSyncFile.ReadSyncFile(path);
                Assert(pushedContent.Data.Spools.Count == 1 && pushedContent.Data.Spools[0].Brand == "Local",
                    "Pushed file should contain the local inventory");
                Assert(service.IsRecentSelfWrite(File.ReadAllText(path)),
                    "Service should recognise its own recent write");

                // Existing remote newer than null last-synced -> pull.
                var remote = new InventoryData();
                var remoteSpool = NewSpool(1, 500);
                remoteSpool.Brand = "Remote";
                remote.Spools.Add(remoteSpool);
                var remoteTime = DateTimeOffset.UtcNow.AddSeconds(10);
                GoogleDriveSyncFile.WriteInPlace(path, EmbeddedStore.SerializeBackupJson(remote, remoteTime));
                imported = null;
                var pulled = RunSync(() => service.SmartSyncAsync(path, () => EmbeddedStore.Clone(local),
                    () => lastSynced, () => localChanged, Apply));
                Assert(pulled.Kind == GoogleDriveSyncResultKind.Pulled && imported is not null &&
                       imported.Spools.Count == 1 && imported.Spools[0].Brand == "Remote",
                    "Newer remote export should be imported");
                Assert(pulled.LastSyncedUtc.HasValue && pulled.LastSyncedUtc.Value >= remoteTime,
                    "Pull should advance last-synced to cover the remote timestamp");
                lastSynced = pulled.LastSyncedUtc;

                // Same remote and no local change -> no-op.
                var unchanged = RunSync(() => service.SmartSyncAsync(path, () => EmbeddedStore.Clone(local),
                    () => lastSynced, () => localChanged, Apply));
                Assert(unchanged.Kind == GoogleDriveSyncResultKind.None,
                    "Unchanged remote and local data should be a no-op");

                // Local change after last-synced -> push (remote export is older than last sync).
                var newerLocal = new InventoryData();
                var newerSpool = NewSpool(1, 650);
                newerSpool.Brand = "Local2";
                newerLocal.Spools.Add(newerSpool);
                lastSynced = DateTimeOffset.UtcNow.AddSeconds(-30);
                GoogleDriveSyncFile.WriteInPlace(path,
                    EmbeddedStore.SerializeBackupJson(remote, lastSynced.Value.AddSeconds(-5)));
                localChanged = lastSynced.Value.AddSeconds(5);
                var repushed = RunSync(() => service.SmartSyncAsync(path, () => EmbeddedStore.Clone(newerLocal),
                    () => lastSynced, () => localChanged, Apply));
                Assert(repushed.Kind == GoogleDriveSyncResultKind.Pushed &&
                       repushed.LastSyncedUtc.HasValue && repushed.LastSyncedUtc.Value > lastSynced.Value,
                    "Local change after last-synced should push");
                lastSynced = repushed.LastSyncedUtc;
                var updatedContent = GoogleDriveSyncFile.ReadSyncFile(path);
                Assert(updatedContent.Data.Spools.Count == 1 && updatedContent.Data.Spools[0].Brand == "Local2",
                    "Pushed file should contain the newer local inventory");

                // Watcher auto-pull ignores our own recent write.
                imported = null;
                var ignored = RunSync(() => service.PullIfChangedAsync(path, () => lastSynced, Apply));
                Assert(ignored.Kind == GoogleDriveSyncResultKind.None && imported is null,
                    "Watcher auto-pull should ignore this PC's own write");

                // Watcher auto-pull imports a genuinely newer remote file.
                var remoteTime2 = lastSynced!.Value.AddSeconds(10);
                GoogleDriveSyncFile.WriteInPlace(path, EmbeddedStore.SerializeBackupJson(remote, remoteTime2));
                imported = null;
                var autoPulled = RunSync(() => service.PullIfChangedAsync(path, () => lastSynced, Apply));
                Assert(autoPulled.Kind == GoogleDriveSyncResultKind.Pulled && imported is not null &&
                       imported.Spools.Count == 1 && imported.Spools[0].Brand == "Remote",
                    "Watcher auto-pull should import a newer remote change");
                Assert(autoPulled.LastSyncedUtc.HasValue && autoPulled.LastSyncedUtc.Value >= remoteTime2,
                    "Auto-pull should advance last-synced");

                // Malformed JSON returns a non-throwing error result.
                File.WriteAllText(path, "{not valid json");
                var malformed = RunSync(() => service.SmartSyncAsync(path, () => EmbeddedStore.Clone(local),
                    () => autoPulled.LastSyncedUtc, () => localChanged, Apply));
                Assert(malformed.Kind == GoogleDriveSyncResultKind.Error &&
                       !string.IsNullOrWhiteSpace(malformed.Message),
                    "Malformed sync JSON should return an error result without throwing");
                var malformedAuto = RunSync(() => service.PullIfChangedAsync(path, () => autoPulled.LastSyncedUtc, Apply));
                Assert(malformedAuto.Kind == GoogleDriveSyncResultKind.Error,
                    "Watcher auto-pull should return an error for malformed JSON");

                service.ConfigureWatcher(path);
                service.Dispose();
                service.Dispose();
                var afterDispose = RunSync(() => service.PushNowAsync(path, () => EmbeddedStore.Clone(local)));
                Assert(afterDispose.Kind == GoogleDriveSyncResultKind.Error,
                    "Disposed service should not perform sync operations");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
        }

        private static void AssertSystemContains(string printerBrand, params string[] expectedFragments)
        {
            var systems = ReferenceCatalog.NozzleSystemsForBrand(printerBrand);
            foreach (var fragment in expectedFragments)
                Assert(systems.Any(system => system.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0),
                    printerBrand + " nozzle systems should include " + fragment);
        }

        private static void AssertUnique(IEnumerable<string> values, string label)
        {
            var list = values.ToList();
            Assert(list.All(value => !string.IsNullOrWhiteSpace(value)), label + " should not contain blanks");
            Assert(list.Distinct(StringComparer.OrdinalIgnoreCase).Count() == list.Count,
                label + " should not contain case-insensitive duplicates");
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

        private static string ReadAds(string path)
        {
            using var handle = CreateFileW(path, 0x80000000u, 0x00000007u, IntPtr.Zero, 3u, 0x00000080u, IntPtr.Zero);
            if (handle.IsInvalid)
                throw new IOException("Could not open test ADS (Win32 error " + Marshal.GetLastWin32Error() + ")");
            using var stream = new FileStream(handle, FileAccess.Read);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
        private static extern SafeFileHandle CreateFileW(string fileName, uint desiredAccess, uint shareMode,
            IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);
    }
}
