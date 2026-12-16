# Nias Workshop – 3D Printing Filament & Supplies

A small, single-file Windows desktop app for tracking 3D-printing filament, spare nozzles and a shopping list. It is built for .NET Framework 4.8 and ships as one portable EXE (~246 KB).

## Highlights

- **Filament inventory** with brand/type/color/diameter suggestions, quantity, price per spool, spool weight and notes.
- **Per-spool tracking** for every filament entry:
  - Each physical spool has its own remaining-grams value, edited explicitly in the **Edit filament** dialog (one editable row per physical spool, plus **Add full spool** and **Remove** controls).
  - The lowest remaining spool is treated as the open spool.
  - **Use…** deducts grams from a chosen spool (or the open spool when only one exists).
  - **Finish spool** lets you choose which spool to finish when multiple spools exist, removes only that spool, and can be undone.
  - Multiple spools are summarized as open remaining plus grouped per-spool values, e.g. `open 400 g · 1×400 g, 2×1000 g`.
- **Nozzle inventory** with printer brand, system, diameter, material, quantity and price per nozzle.
- **Shopping list** with filament/nozzle fields, quantities, optional per-spool/per-nozzle prices, and **Mark as purchased** to move an item into inventory with its price. If matching stock already exists, you can merge it into the existing entry or add a separate entry, and undo restores the merged stock.
- **Duplicate merge** when adding a matching filament or nozzle: merge into the existing entry or add a separate entry.
- **Add low-stock to list** action on the Overview tab that adds low-stock filament/nozzles to the shopping list without duplicating items already listed (spool weight is part of the match).
- **Overview, search, filters, sorting, view modes, low-stock alerts and progress bars** for filament usage. Filter controls are hidden on tabs they do not affect, and each tab remembers its own search, sort and stock filter between launches.
- **Forecasts and insights**: low-stock rows show a trailing-30-day usage rate and projected run-out date, plus cost per gram; the History tab adds usage by brand (last 90 days) and a projected run-out list.
- **Configurable low-stock thresholds** from **Settings…** on the Overview tab: filament quantity threshold, filament remaining-percent threshold and nozzle quantity threshold.
- **Inventory remaining value** (partially used filament is valued by remaining grams) and a status bar summarizing low-stock counts and value.
- **History tab** with insights and a bounded event log:
  - **Filament used per month** and lifetime total grams used.
  - **Spend history** by month and lifetime recorded purchase spend (from **Mark as purchased** conversions).
  - **Recently finished spools** and recent activity including restores/imports.
  - Events are recorded for filament use, finished spools, purchases, filament/nozzle/shopping add-edit-delete and backup restores/imports. The event log keeps the latest 500 events inside the EXE’s inventory data and is included in backups, while lifetime and monthly usage/spend totals are stored separately so they stay accurate after old events roll off.
  - **Export history CSV** and **Print history** use the same 500-event log.
- **Undo** covers all inventory and shopping-list changes — add, edit or delete filament/nozzle/shopping items, quantity changes, clear shopping list, mark purchased, use grams, finish spool, add low-stock items, import CSV, and restore/import backup — up to 20 steps per session.
- **Automatic backups**, one-click restore and startup recovery: if the inventory streams are missing or unreadable but built-in backups exist, the app offers to restore the newest backup instead of starting empty.
- **Backup reminder** on the Overview tab when the last manual export is older than 14 days or 40 saves behind; backup files are written atomically (temp file + replace).
- **Manual backup export/import** to a user-chosen `.json` file from the Overview tab (not a sidecar file).
- **Missing-data warning** if a copied or replaced EXE appears to have lost its inventory streams compared with the last known inventory location, including the last recorded manual backup export time.
- **Storage-location warning** banner when the EXE is on a network path, cloud-synced folder or non-NTFS volume.
- **Single instance per EXE location** and save-conflict detection: if another copy saves first, you choose to reload the newer inventory or overwrite it instead of silently losing data.
- **Bulk CSV import** from the Overview tab using the same header as the inventory CSV export (quoted CSV, filament/nozzle rows, duplicates merged); a CSV template is available from the import dialog.
- **Text, CSV, shopping-list CSV and history CSV exports**, plus **Print list**, **Print labels** and **Print history** with print preview and a page-number/date footer. Each physical spool gets a printable label with its remaining grams, price per gram and short ID.
- **Window placement** is remembered as the window is moved or resized, and the default 2240 × 1480 size is clamped to the available screen working area.
- **Accessibility**: Per-Monitor V2 DPI awareness, DPI-scaled layout, high-contrast theme support, screen-reader names on controls and visible keyboard focus cues.
- **Crash reporting**: unexpected errors show a themed dialog with **Copy details** and append the report to `%LOCALAPPDATA%\NiasWorkshop\error.log`.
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

The app stores a tiny last-known inventory summary in `HKCU\Software\NiasWorkshop` (EXE path and item counts, no inventory contents), the low-stock threshold settings, the last backup-export time/generation and each tab’s search/sort/filter state. If a copied or replaced EXE opens with no data streams while that summary remembers non-empty inventory elsewhere, it shows a warning instead of silently appearing empty. The warning is suppressed for the same EXE path after it is shown once.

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

The build writes `dist\NiasWorkshop.exe.sha256` with the EXE's SHA-256 checksum. Before compiling or copying to the Desktop, `build.ps1` checks whether the target EXE contains `NiasInventoryA`/`NiasInventoryB` inventory streams and refuses to overwrite inventory-bearing EXEs unless you pass `-Force` (move or back up the inventory-bearing EXE instead). Optional Authenticode signing runs when `NIAS_SIGN_CERT` (and optionally `NIAS_SIGN_PASSWORD`) points to a `.pfx` certificate and `signtool.exe` is available; the checksum is generated after signing. Desktop copy happens after compilation and checksum generation.

The script searches common Visual Studio 2022 install paths and falls back to `vswhere.exe` for Roslyn.

## Tests

The test suite is a small .NET Framework console harness compiled against all app sources. It covers per-spool operations (legacy normalization, add/trim quantity, consume, finish open/selected spool, explicit per-spool editing, edit clamping), EXE stream storage (save generations, automatic backup snapshots, 10-slot backup ring, clone isolation, legacy ADS JSON compatibility, save-conflict generation checks), manual backup file export/import validation, backup selection/restore metadata, shopping purchase conversion and merge/undo, duplicate filament/nozzle merging, configurable low-stock thresholds, low-stock-to-shopping-list behavior (including spool-weight matching), usage history events, monthly history insights, the 500-event cap and lifetime totals beyond the cap, remaining-value calculation, text/CSV/shopping/history export formats, CSV import round-trip and quoted parsing, run-out forecasting and brand usage, spool label text, per-tab view filtering/sorting, storage-location warnings, DPI scaling, backup-reminder maths, schema migration, theme/high-contrast resolution, page footers, startup-size and window-placement clamping, About metadata and the missing-stream warning decision logic.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
```

Tests use a temporary test EXE under `tests\bin` and exercise real NTFS alternate data streams, so run them on an NTFS drive.

After building, a smoke test launches the EXE from a throwaway temp copy with `--smoke-test`, checks that the main window opens, and verifies it closes cleanly:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke-test.ps1 -Exe .\dist\NiasWorkshop.exe
```

## Continuous integration

GitHub Actions workflow `.github/workflows/ci.yml` runs on Windows for pushes and pull requests:

1. Runs `tests\run-tests.ps1`.
2. Builds the single EXE with `build.ps1 -NoDesktopCopy`.
3. Runs `tests\smoke-test.ps1` against the built EXE.
4. Uploads `dist\NiasWorkshop.exe` and `dist\NiasWorkshop.exe.sha256` as workflow artifacts.

Tag-based releases use `.github/workflows/release.yml`: pushing a tag such as `v1.3.0` verifies the tag matches the version in `Program.cs`, runs the tests, builds the EXE, optionally signs it when repository secrets `NIAS_SIGN_CERT_BASE64` and `NIAS_SIGN_CERT_PASSWORD` are configured, and creates a GitHub Release with the built `NiasWorkshop.exe` and its `.sha256` checksum attached.

## Repository layout

| Path | Purpose |
| --- | --- |
| `Models.cs` | Inventory, filament, nozzle, shopping-list and history-event data models plus schema migration |
| `ReferenceCatalog.cs` | Brand/type/color/nozzle reference lists |
| `SpoolInventory.cs` | Per-spool remaining-grams operations |
| `Settings.cs` | Low-stock settings, window placement, per-tab view state and backup-reminder logic |
| `EmbeddedStore.cs` | EXE alternate-data-stream store, backup ring/file format, save conflicts, missing-stream warning memory |
| `InventoryOperations.cs` | Purchase conversion, duplicate matching/merge, low-stock-to-list, sorting, backup selection/restore, usage/finish history hooks |
| `HistoryOperations.cs` | Bounded history event log and monthly/insight aggregations |
| `InsightsService.cs` | Run-out forecasts, usage by brand and cost per gram |
| `ImportService.cs` | Quoted CSV parsing and import template |
| `LabelService.cs` | Printable per-spool label text |
| `ExportService.cs` | Text/CSV inventory, shopping-list and history export formatting |
| `ViewLogic.cs` | UI-free per-tab filtering, sorting and empty-state text |
| `Theme.cs` | Dark palette, high-contrast system colours and DPI scale helper |
| `StorageChecks.cs` | NTFS/network/cloud storage-location warnings |
| `Diagnostics.cs` | Crash dialog and rolling error log |
| `Program.cs` | Entry point, single-instance mutex, assembly/version metadata and app info |
| `MainForm.cs` / `MainForm.View.cs` / `MainForm.InventoryActions.cs` / `MainForm.DialogActions.cs` | WinForms shell, views with lazy per-tab refresh and scroll/focus preservation, inventory handlers and backup/import/export/settings dialogs |
| `EntryForm.cs`, `SpoolEditForm.cs`, `BackupForm.cs`, `AboutForm.cs` | Dialog forms (generic fields, explicit per-spool filament editor, backups, About) |
| `PrintService.cs` | Print preview, page splitting/footer and printing helper |
| `NiasWorkshop.csproj` | .NET Framework 4.8 project file |
| `build.ps1` | Roslyn build script (outputs `dist\NiasWorkshop.exe` and `.sha256`, protects inventory-bearing EXEs) |
| `app.manifest` | Per-Monitor V2 DPI/manifest settings |
| `assets\filament.ico` | Application icon |
| `tests\` | Test harness, PowerShell test runner and EXE smoke test |
| `.github\workflows\ci.yml` | GitHub Actions build/test/smoke workflow |
| `.github\workflows\release.yml` | Tag-based GitHub Release workflow |
| `NiasWorkshop-v2.exe` | Packaged v2 EXE |
| `RESEARCH.md` | Filament/nozzle reference notes |
