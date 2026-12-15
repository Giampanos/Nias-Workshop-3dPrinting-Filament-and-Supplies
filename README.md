# Nias Workshop – 3D Printing Filament & Supplies

A small, single-file Windows desktop app for tracking 3D-printing filament, spare nozzles and a shopping list. It is built for .NET Framework 4.8 and ships as one portable EXE (~192 KB).

## Highlights

- **Filament inventory** with brand/type/color/diameter suggestions, quantity, price per spool, spool weight and notes.
- **Per-spool tracking** for every filament entry:
  - Each physical spool has its own remaining-grams value, edited explicitly in the **Edit filament** dialog (one editable row per physical spool, plus **Add full spool** and **Remove** controls).
  - The lowest remaining spool is treated as the open spool.
  - **Use…** deducts grams from a chosen spool (or the open spool when only one exists).
  - **Finish spool** lets you choose which spool to finish when multiple spools exist, removes only that spool, and can be undone.
  - Multiple spools are summarized as open remaining plus grouped per-spool values, e.g. `open 400 g · 1×400 g, 2×1000 g`.
- **Nozzle inventory** with printer brand, system, diameter, material, quantity and price per nozzle.
- **Shopping list** with filament/nozzle fields, quantities, optional per-spool/per-nozzle prices, and **Mark as purchased** to move an item into inventory with its price.
- **Duplicate merge** when adding a matching filament or nozzle: merge into the existing entry or add a separate entry.
- **Add low-stock to list** action on the Overview tab that adds low-stock filament/nozzles to the shopping list without duplicating items already listed.
- **Overview, search, filters, sorting, view modes, low-stock alerts and progress bars** for filament usage.
- **Configurable low-stock thresholds** from **Settings…** on the Overview tab: filament quantity threshold, filament remaining-percent threshold and nozzle quantity threshold.
- **Inventory total value** and a status bar summarizing low-stock counts and value.
- **History tab** with insights and a bounded event log:
  - **Filament used per month** and total grams used.
  - **Spend history** by month and total recorded purchase spend (from **Mark as purchased** conversions).
  - **Recently finished spools** and recent activity including restores/imports.
  - Events are recorded for filament use, finished spools, purchases and backup restores/imports. The log keeps the latest 500 events inside the EXE’s inventory data and is included in backups.
- **Undo** covers all inventory and shopping-list changes — add, edit or delete filament/nozzle/shopping items, quantity changes, clear shopping list, mark purchased, use grams, finish spool, add low-stock items, and restore/import backup — up to 20 steps per session.
- **Automatic backups** and one-click restore from the Overview tab.
- **Manual backup export/import** to a user-chosen `.json` file from the Overview tab (not a sidecar file).
- **Missing-data warning** if a copied or replaced EXE appears to have lost its inventory streams compared with the last known inventory location.
- **Text and CSV list export** from the Overview tab.
- **Copy list** and **Print list** buttons on the Shopping list tab.
- **About** dialog showing app version, build date, runtime and storage notes.
- Keyboard shortcuts: `Ctrl+F` search, `Ctrl+N` add item for active tab, `Ctrl+Z` undo, `Ctrl+1`–`Ctrl+5` switch tabs (Filament, Nozzles, Overview, Shopping list, History).

## Inventory storage: one EXE, no sidecar files

Inventory is **not** stored next to the app in a JSON/TXT/database file. It is stored inside the EXE itself in the NTFS alternate data streams:

- `NiasWorkshop.exe:NiasInventoryA`
- `NiasWorkshop.exe:NiasInventoryB`

Saves alternate between the two inventory streams so an interrupted write leaves the newest valid generation intact.

Before each save, the previous persisted generation is copied into a rotating ring of 10 backup streams (`:NiasBackup0` … `:NiasBackup9`). Each backup stores the generation, save timestamp (UTC) and full inventory snapshot. **Backups…** on the Overview tab lists them and restores a selected backup; the current inventory is backed up first, and a restore can be undone.

**Export backup…** writes a restorable snapshot to any `.json` file you choose, and **Import backup…** validates and restores such a file. These files are only created/chosen manually through dialogs — the app never creates automatic sidecar data files. Import replaces the current inventory, backs it up first, and can be undone.

The bounded usage-history event log (latest 500 events) is part of the same inventory snapshot stored in the EXE’s inventory streams, rotating backups and exported backup files — no extra sidecar files are created.

The app stores a tiny last-known inventory summary in `HKCU\Software\NiasWorkshop` (EXE path and item counts, no inventory contents) plus the low-stock threshold settings. If a copied or replaced EXE opens with no data streams while that summary remembers non-empty inventory elsewhere, it shows a warning instead of silently appearing empty. The warning is suppressed for the same EXE path after it is shown once.

Undo history is kept in memory only (up to 20 steps) for the current app session. The Undo button and tooltip show the specific action that will be undone, and every inventory/shopping-list mutation is snapshotted before it is saved.

### Important caveats

- Alternate data streams require **NTFS**. Copying the EXE with normal Windows Explorer/file copy on NTFS preserves streams, but many uploads, archives, email attachments, cloud-sync workflows and non-NTFS filesystems strip them.
- To move or back up an inventory safely, keep using the same EXE on NTFS (or copy it with a stream-aware tool), and occasionally use **Export backup…** to keep a restorable file elsewhere. Exporting a text/CSV list from Overview is a snapshot, not a restorable backup.
- A fresh build/repo/Desktop copy has no embedded inventory. Put your real inventory-bearing EXE somewhere safe and keep using that file.

## Build

Requirements on Windows:

- .NET Framework 4.8 (runtime and reference assemblies)
- Visual Studio 2022 Build Tools (for the Roslyn `csc.exe` compiler)

From the repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -NoDesktopCopy
```

This produces `dist\NiasWorkshop.exe`.

Run without `-NoDesktopCopy` to also copy the built EXE to your Desktop as `NiasWorkshop.exe`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

The script searches common Visual Studio 2022 install paths and falls back to `vswhere.exe` for Roslyn.

## Tests

The test suite is a small .NET Framework console harness compiled against all app sources. It covers per-spool operations (legacy normalization, add/trim quantity, consume, finish open/selected spool, explicit per-spool editing, edit clamping), EXE stream storage (save generations, automatic backup snapshots, 10-slot backup ring, clone isolation, legacy ADS JSON compatibility), manual backup file export/import validation, backup selection/restore, shopping purchase conversion, duplicate filament/nozzle merging, configurable low-stock thresholds, low-stock-to-shopping-list behavior, usage history events, monthly history insights and the 500-event cap, history persistence/clone isolation, text/CSV/shopping-list export formats, About metadata and the missing-stream warning decision logic.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
```

Tests use a temporary test EXE under `tests\bin` and exercise real NTFS alternate data streams, so run them on an NTFS drive.

## Continuous integration

GitHub Actions workflow `.github/workflows/ci.yml` runs on Windows for pushes and pull requests:

1. Runs `tests\run-tests.ps1`.
2. Builds the single EXE with `build.ps1 -NoDesktopCopy`.
3. Uploads `dist\NiasWorkshop.exe` as a workflow artifact.

Tag-based releases use `.github/workflows/release.yml`: pushing a tag such as `v1.2.0` runs the tests, builds the EXE and creates a GitHub Release with the built `NiasWorkshop.exe` attached and release notes generated.

## Repository layout

| Path | Purpose |
| --- | --- |
| `Models.cs` | Inventory, filament, nozzle, shopping-list and history-event data models |
| `ReferenceCatalog.cs` | Brand/type/color/nozzle reference lists |
| `SpoolInventory.cs` | Per-spool remaining-grams operations |
| `Settings.cs` | Low-stock threshold settings model and registry persistence |
| `EmbeddedStore.cs` | EXE alternate-data-stream store, backup ring/file format, missing-stream warning memory |
| `InventoryOperations.cs` | Purchase conversion, duplicate matching/merge, low-stock-to-list, sorting, backup selection/restore, usage/finish history hooks |
| `HistoryOperations.cs` | Bounded history event log and monthly/insight aggregations |
| `ExportService.cs` | Text/CSV inventory export and shopping-list formatting |
| `Program.cs` | Entry point, assembly/version metadata and app info |
| `MainForm.cs` / `MainForm.View.cs` / `MainForm.InventoryActions.cs` / `MainForm.DialogActions.cs` | WinForms shell, views, inventory handlers and backup/export/settings dialogs |
| `EntryForm.cs`, `SpoolEditForm.cs`, `BackupForm.cs`, `AboutForm.cs` | Dialog forms (generic fields, explicit per-spool filament editor, backups, About) |
| `PrintService.cs` | Shopping-list printing helper |
| `NiasWorkshop.csproj` | .NET Framework 4.8 project file |
| `build.ps1` | Roslyn build script (outputs `dist\NiasWorkshop.exe`) |
| `app.manifest` | DPI/manifest settings |
| `assets\filament.ico` | Application icon |
| `tests\` | Test harness and PowerShell runner |
| `.github\workflows\ci.yml` | GitHub Actions build/test workflow |
| `.github\workflows\release.yml` | Tag-based GitHub Release workflow |
| `NiasWorkshop-v2.exe` | Packaged v2 EXE |
| `RESEARCH.md` | Filament/nozzle reference notes |

> Repository history still contains an older large EXE from before the v2 single-file rewrite. Cleaning that from history would reduce clone size but requires coordinated history rewriting; it has not been done automatically.
