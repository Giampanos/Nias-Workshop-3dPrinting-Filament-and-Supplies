# Nias Workshop – 3D Printing Filament & Supplies

A small, single-file Windows desktop app for tracking 3D-printing filament, spare nozzles and a shopping list. It is built for .NET Framework 4.8 and ships as one portable EXE (~134 KB).

## Highlights

- **Filament inventory** with brand/type/color/diameter suggestions, quantity, price per spool, spool weight and notes.
- **Per-spool tracking** for every filament entry:
  - Each physical spool has its own remaining-grams value.
  - The lowest remaining spool is treated as the open spool.
  - **Use…** deducts grams from a chosen spool (or the open spool when only one exists).
  - **Finish spool** removes the open spool from the count and can be undone.
  - Multiple spools are summarized as open remaining plus grouped per-spool values, e.g. `open 400 g · 1×400 g, 2×1000 g`.
- **Nozzle inventory** with printer brand, system, diameter, material, quantity and price per nozzle.
- **Shopping list** with filament/nozzle fields, quantities and **Mark as purchased** to move an item into inventory.
- **Overview, search, filters, sorting, view modes, low-stock alerts and progress bars** for filament usage.
- **Inventory total value** and a status bar summarizing low-stock counts and value.
- **Undo** for destructive actions (delete items, clear shopping list, mark purchased, use grams, finish spool, restore backup).
- **Automatic backups** and one-click restore from the Overview tab.
- **Text list export** from the Overview tab.
- Keyboard shortcuts: `Ctrl+F` search, `Ctrl+N` add item for active tab, `Ctrl+Z` undo, `Ctrl+1`–`Ctrl+4` switch tabs.

## Inventory storage: one EXE, no sidecar files

Inventory is **not** stored next to the app in a JSON/TXT/database file. It is stored inside the EXE itself in the NTFS alternate data streams:

- `NiasWorkshop.exe:NiasInventoryA`
- `NiasWorkshop.exe:NiasInventoryB`

Saves alternate between the two inventory streams so an interrupted write leaves the newest valid generation intact.

Before each save, the previous persisted generation is copied into a rotating ring of 10 backup streams (`:NiasBackup0` … `:NiasBackup9`). Each backup stores the generation, save timestamp (UTC) and full inventory snapshot. **Backups…** on the Overview tab lists them and restores a selected backup; the current inventory is backed up first, and a restore can be undone.

Undo history is kept in memory only (up to 20 steps) for the current app session.

### Important caveats

- Alternate data streams require **NTFS**. Copying the EXE with normal Windows Explorer/file copy on NTFS preserves streams, but many uploads, archives, email attachments, cloud-sync workflows and non-NTFS filesystems strip them.
- To move or back up an inventory safely, keep using the same EXE on NTFS (or copy it with a stream-aware tool). Exporting a list from Overview is a plain-text snapshot, not a restorable backup.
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

The test suite is a small .NET Framework console harness compiled against the app sources. It covers per-spool operations (legacy normalization, add/trim quantity, consume, finish open spool, edit clamping) and EXE stream storage (save generations, automatic backup snapshots, 10-slot backup ring, clone isolation, legacy ADS JSON compatibility).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
```

Tests use a temporary test EXE under `tests\bin` and exercise real NTFS alternate data streams, so run them on an NTFS drive.

## Continuous integration

GitHub Actions workflow `.github/workflows/ci.yml` runs on Windows for pushes and pull requests:

1. Runs `tests\run-tests.ps1`.
2. Builds the single EXE with `build.ps1 -NoDesktopCopy`.
3. Uploads `dist\NiasWorkshop.exe` as a workflow artifact.

## Repository layout

| Path | Purpose |
| --- | --- |
| `Program.cs` | Data models, per-spool logic, EXE alternate-data-stream store, backup ring |
| `MainForm.cs` | WinForms UI, inventory/shopping logic, undo, backup dialog, export |
| `NiasWorkshop.csproj` | .NET Framework 4.8 project file |
| `build.ps1` | Roslyn build script (outputs `dist\NiasWorkshop.exe`) |
| `app.manifest` | DPI/manifest settings |
| `assets\filament.ico` | Application icon |
| `tests\` | Test harness and PowerShell runner |
| `.github\workflows\ci.yml` | GitHub Actions build/test workflow |
| `NiasWorkshop-v2.exe` | Packaged v2 EXE |
| `RESEARCH.md` | Filament/nozzle reference notes |
