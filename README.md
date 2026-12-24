# Nias Workshop – 3D Printing Filament & Supplies

[![Download for Windows](https://img.shields.io/badge/Download-EXE-2ea44f?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/releases/latest/download/Nias.Workshop.3dPrinting.Filament.and.Supplies.exe)
[![Android APK](https://img.shields.io/badge/Android-APK-3ddc84?style=for-the-badge&logo=android&logoColor=white)](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies-Android)
[![Latest release](https://img.shields.io/badge/release-v1.6.1-blue?style=for-the-badge)](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](LICENSE)
[![Donate with PayPal](https://img.shields.io/badge/Donate-PayPal-0070ba?style=for-the-badge&logo=paypal&logoColor=white)](https://paypal.me/NiasWorkshop?locale.x=en_US&country.x=GR)
[![build](https://img.shields.io/badge/build-passing-brightgreen?style=for-the-badge&logo=githubactions&logoColor=white)](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/actions)

A small, portable Windows desktop app for tracking 3D-printing filament, SLA
resin bottles, spare nozzles and a shopping list. It keeps per-spool and
per-bottle remaining grams, low-stock alerts, usage history and run-out
forecasts, and produces plain-text, CSV and printable lists — all from one
single-file executable.

Version **1.6.1**. No installer, no telemetry and no sidecar data files:
inventory is stored inside the EXE itself in NTFS alternate data streams.

Source code is maintained on the [`source`](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/tree/source) branch.

## Screenshots

![Filament inventory page in a dark sidebar-and-workspace layout showing five filament entries with low-stock markers, remaining percentages, run-out forecasts, and Use, Finish, Edit and Delete controls, with the Add filament button above the FILAMENT heading](screenshots/filament-inventory.png)

*Filament: per-spool remaining grams, low-stock warnings, run-out forecasts and quick actions, with **Add filament** above the list.*

![Resin inventory page in a dark sidebar-and-workspace layout showing SLA resin bottles with remaining percentages, low-stock markers, run-out forecasts, and Use, Finish bottle, Edit and Delete controls, with the Add resin button above the RESIN heading](screenshots/resin-inventory.png)

*Resin: SLA resin bottles with remaining grams, low-stock warnings, run-out forecasts and quick actions, with **Add resin** above the list.*

![Nozzle inventory page in a dark sidebar-and-workspace layout showing spare nozzles with quantities and Edit and Delete controls, with the Add nozzle button above the NOZZLES heading](screenshots/nozzles.png)

*Nozzles: spare nozzle stock with quantities and quick actions, with **Add nozzle** above the list.*

![Overview page showing filament rows and resin rows with low-stock markers, remaining percentages, forecasts and Use, Finish, Edit and Delete controls, above a toolbar with export, print, low-stock and settings actions](screenshots/overview.png)

*Overview: filament, resin and nozzle stock together, with export, print, low-stock and settings actions. Backups and Google Drive sync live on the Backups & File Sync tab.*

![History page showing Export history CSV above Print history, each with an explanatory note, above lifetime filament and resin used, spend history, monthly filament usage and projected run-out](screenshots/history.png)

*History: usage and spend insights stored inside the EXE with the inventory.*

![Shopping list page showing filament, nozzle and resin items with quantities, prices and Bought controls, and the Add shopping item button first in the toolbar](screenshots/shopping-list.png)

*Shopping list: filament, resin and nozzle restock items with prices that move into inventory when purchased.*

![Backups & File Sync tab showing Google Drive Sync, Backups, Import Backup and Export Backup actions above backup status, rotating backup and Google Drive sync status cards](screenshots/backups-sync.png)

*Backups & File Sync: Google Drive sync for the companion Android app, rotating automatic backups, and manual **Import Backup** / **Export Backup**.*

![About tab showing the app identity card, application details, update controls, privacy and safety notes and project links](screenshots/about.png)

*About: version and build details, update checks and startup preference, privacy notes and project links.*

## Highlights

- **Dark sidebar workspace** in the style of the companion Nias Workshop
  Crash Diagnostic Tool: a fixed navigation sidebar, page header, filter row,
  flat surface cards with mint accents, page toolbars that sit directly above
  each section heading, and dark dialogs, combo boxes and scrollbars (system
  colours are kept in high-contrast mode). On short windows the sidebar
  tightens its brand block and privacy note and makes the navigation list
  scrollable so all eight tabs stay reachable.
- **Filament inventory** with 176 embedded brand suggestions and
  about 2,490 brand-specific product-line choices, plus color and diameter
  suggestions, quantity, price per spool, spool weight and notes. The offline
  catalog includes Bambu Lab named lines, eSUN PLA Basic and many other vendor
  catalogs; suggestion fields also accept any custom typed brand, line, color
  or size.
- **Resin inventory** under Filament, with **38 embedded SLA/MSLA brand
  choices** (37 named makers plus **Other**), **285 brand-specific resin type
  and product-line suggestions**, and color suggestions including dedicated
  palettes for Anycubic, Elegoo, eSUN, Formlabs, Phrozen, Prusament, Siraya
  Tech and SUNLU. Brand, type, color, bottle weight, price per bottle and notes
  stay editable, and changing a known brand rebuilds its type and color
  suggestions.
- **Per-spool tracking** for every filament entry: each physical spool has its
  own remaining-grams value, the lowest remaining spool is treated as open,
  **Use…** deducts from a chosen spool, and **Finish spool** removes only the
  selected spool and can be undone.
- **Per-bottle resin tracking:** each resin entry has one remaining-grams row
  per physical bottle in the **Add resin** / **Edit resin** dialog, with
  **Add full bottle** and **Remove** controls. The lowest remaining bottle is
  treated as open; **Use…** deducts from a chosen bottle, and **Finish bottle**
  removes only the selected bottle and can be undone.
- **Nozzle inventory** with printer brand, system, diameter, material, quantity
  and price per nozzle. Printer brands cover 30+ FDM manufacturers plus
  **Other**, and choosing a brand filters the **Nozzle system** suggestions to
  its model/hotend families (including Bambu Lab A1/X1/H2/H3, Creality
  MK8/Unicorn/K2/K3, Prusa V6/Nextruder and more) and compatible aftermarket
  systems from E3D, Bondtech, Micro Swiss, Phaetus, Mellow, Trianglelab and
  others. Custom brands and systems remain free text.
- **Shopping list** with filament/resin/nozzle item types, quantities, optional
  per-spool, per-bottle or per-nozzle prices, **Mark as purchased**, merge or
  add-separate handling for matching stock, and undo.
- **Overview, search, filters, sorting, view modes, low-stock alerts and
  progress bars.** Each tab remembers its own search, sort and stock filter.
- **Forecasts and insights:** low-stock rows show a trailing-30-day usage rate
  and projected run-out date plus cost per gram; the History tab adds usage by
  brand (last 90 days) and a projected run-out list.
- **Configurable low-stock thresholds** from **Settings**: filament quantity,
  filament remaining percent, resin quantity, resin remaining percent and
  nozzle quantity.
- **Remaining inventory value** (partially used filament and resin are valued
  by remaining grams) and a status bar summarizing low-stock counts and value.
- **History tab** with lifetime filament and resin usage, spend history,
  recently finished spools and bottles, filament and resin usage by month,
  filament usage by brand, projected filament and resin run-out, and up to 500
  recent events.
- **About tab** at the bottom of the sidebar, below Backups & File Sync, with
  the brand mark, version/build, author, MIT license, copyright, platform and
  code-signing details, update controls, privacy notes and links to GitHub,
  the latest release, the signing policy and the license, plus **Copy version
  info**.
- **Undo** for all inventory and shopping-list changes (up to 20 steps per
  session) with an action-specific Undo tooltip.
- **Backups & File Sync tab** above About groups **Google Drive Sync**,
  **Backups**, **Import Backup** and **Export Backup**.
- **Automatic backups**, one-click restore and startup recovery, a backup
  reminder, and manual atomic **Export Backup** / **Import Backup** to a
  `.json` file you choose.
- **Google Drive sync (Android + Windows)** through the JSON file that Google
  Drive for Desktop keeps in `My Drive\Nias Workshop\NiasWorkshop-sync.json`:
  auto-detect or pick a file, smart startup/`Sync now` sync, debounced
  auto-push after local changes and auto-pull after Drive updates, plus manual
  **Pull from Drive** / **Push to Drive**. No Google sign-in, OAuth or API key
  is needed in the app.
- **Missing-data and storage-location warnings** for copied/replaced EXEs and
  for network, cloud-synced or non-NTFS volumes.
- **Single instance per EXE location** with save-conflict detection.
- **Startup update check:** on launch (when **Check for updates when the app
  starts** is enabled on the About tab, on by default) the app asks GitHub for
  the latest release. If a newer version exists it offers to download and
  install it; choose **No** to keep using the current version. Accepted
  updates are verified with the release's SHA-256 digest, installed in place
  (keeping the inventory NTFS streams) and restart the app. The About tab can
  also check on demand and show the download button when an update is found.
- Text, CSV, shopping-list CSV and history CSV exports, printable lists,
  history, per-spool/per-bottle labels and combined inventory labels.
- **Accessibility:** Per-Monitor V2 DPI awareness, DPI-scaled layout,
  high-contrast support, screen-reader names and visible focus cues.
- **Branding:** the blue filament-spool logo is used everywhere — the `.exe`
  file’s Explorer icon, the running app’s window, taskbar and title-bar
  icons — with a transparent background so it blends with the Windows
  surface, and the About tab shows the same brand mark. The window title
  bar follows the app’s dark surface colour (system colours are kept in
  high-contrast mode).
- **Crash reporting:** a themed dialog with **Copy details** and a rolling log
  in `%LOCALAPPDATA%\NiasWorkshop\error.log`.
- **Keyboard shortcuts:** `Ctrl+F` search, `Ctrl+N` add item for the active
  tab, `Ctrl+Z` undo, `Ctrl+1`–`Ctrl+8` switch tabs.

## Contents

- [Screenshots](#screenshots)
- [Highlights](#highlights)
- [Download](#download)
- [Code signing policy](#code-signing-policy)
- [Requirements](#requirements)
- [Quick start](#quick-start)
- [Inventory storage: one EXE, no sidecar files](#inventory-storage-one-exe-no-sidecar-files)
- [Per-spool tracking](#per-spool-tracking)
- [Resin tracking](#resin-tracking)
- [Shopping list and purchases](#shopping-list-and-purchases)
- [Overview, search and filters](#overview-search-and-filters)
- [Forecasts and history](#forecasts-and-history)
- [Undo, backups and recovery](#undo-backups-and-recovery)
- [Google Drive sync (Android + Windows)](#google-drive-sync-android--windows)
- [Import, export and printing](#import-export-and-printing)
- [Settings and About](#settings-and-about)
- [Keyboard shortcuts](#keyboard-shortcuts)
- [Accessibility and crash reporting](#accessibility-and-crash-reporting)
- [Privacy](#privacy)
- [Build](#build)
- [Tests](#tests)
- [Continuous integration and releases](#continuous-integration-and-releases)
- [Project layout](#project-layout)
- [Limitations](#limitations)
- [License](#license)

## Download

**[Download Nias Workshop 3dPrinting Filament and Supplies.exe](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/releases/latest/download/Nias.Workshop.3dPrinting.Filament.and.Supplies.exe)**

The link always points to the executable attached to the latest GitHub release.
GitHub replaces spaces with dots in release-asset download filenames, so the
saved file is `Nias.Workshop.3dPrinting.Filament.and.Supplies.exe`; the release
page label and local build output keep the spaced name. The app is free and
open source under the [MIT License](LICENSE); no installer and no account are
needed. Verify downloads with the
`Nias Workshop 3dPrinting Filament and Supplies.exe.sha256` checksum attached
to the same release.

**Code signing:** Nias Workshop uses free code signing provided by
[SignPath.io](https://about.signpath.io), certificate by
[SignPath Foundation](https://signpath.org), for official release builds.
SignPath Foundation onboarding is in progress; until it completes, released
executables are unsigned, so verify downloads with the attached
`Nias Workshop 3dPrinting Filament and Supplies.exe.sha256` checksum and see
the [Code signing policy](CODE_SIGNING_POLICY.md).

## Code signing policy

Official release builds are produced by GitHub Actions and are being onboarded
to free code signing provided by [SignPath.io](https://about.signpath.io),
certificate by [SignPath Foundation](https://signpath.org). Free code signing
provided by SignPath.io, certificate by SignPath Foundation. Until SignPath
signing is enabled, official release builds are unsigned and Windows may show
an unknown publisher or SmartScreen warning; release downloads can be verified
with the attached `Nias Workshop 3dPrinting Filament and Supplies.exe.sha256`
checksum. Optional Authenticode signing runs when repository signing secrets
are configured. See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md) for what
gets signed, the build and signing process, team roles (author, reviewer,
approver), and privacy details.

## Requirements

- Windows 10 or Windows 11.
- The .NET Framework 4.8 runtime, which is included with modern Windows.
- An **NTFS** drive for the folder that holds the EXE. Alternate data streams
  are an NTFS feature; FAT32/exFAT and many network shares cannot store them.

## Quick start

1. Put `Nias Workshop 3dPrinting Filament and Supplies.exe` in a normal folder
   on an NTFS drive and run it.
2. Open the **Filament** tab and choose **＋ Add filament** above the FILAMENT
   heading to add a spool. Switch to **Resin** and choose **＋ Add resin** to
   add SLA resin bottles.
3. On the **Nozzles** tab, choose **＋ Add nozzle** above NOZZLES for spare nozzles.
4. Record filament or resin use with **Use…** on a row, finish a spool with
   **Finish spool** or a bottle with **Finish bottle**, or pick a tab's button
   to add and edit stock.
5. Add restock items on the **Shopping list** tab (filament, resin or nozzle)
   and use **Bought** to move a purchased item into inventory and record its
   spend.
6. Open **Overview** for the combined stock list and export/print actions,
   **Backups & File Sync** for backups and Google Drive sync, and **History**
   for usage and spend insights.
7. Occasionally choose **Export Backup** on **Backups & File Sync** to keep a
   restorable `.json` snapshot somewhere safe.

## Inventory storage: one EXE, no sidecar files

Inventory is **not** stored next to the app in a JSON/TXT/database file. It is
stored inside the EXE itself in NTFS alternate data streams:

```text
Nias Workshop 3dPrinting Filament and Supplies.exe:NiasInventoryA
Nias Workshop 3dPrinting Filament and Supplies.exe:NiasInventoryB
```

Saves alternate between the two inventory streams so an interrupted write
leaves the newest valid generation intact. Before each save, the previous
persisted generation is copied into a rotating ring of 10 backup streams
(`:NiasBackup0` … `:NiasBackup9`). Each backup stores the generation, save
timestamp (UTC) and full inventory snapshot. **Backups** on the
**Backups & File Sync** tab lists them and restores a selected backup; the
current inventory is backed up first, and a restore can be undone.

**Export Backup** writes a restorable snapshot to any `.json` file you choose,
and **Import Backup** validates and restores such a file. These files are only
created or chosen manually through dialogs — the app never creates automatic
sidecar data files. Import replaces the current inventory, backs it up first,
and can be undone. Backup files are written atomically (temp file + replace)
and are capped at 50 MB.

The bounded usage-history event log (latest 500 events) is part of the same
inventory snapshot stored in the EXE's inventory streams, rotating backups and
exported backup files — no extra sidecar files are created. Lifetime and
monthly usage/spend totals are stored separately so they stay accurate after
old events roll off the 500-event cap.

The automatic updater replaces the EXE's program bytes in place instead of
deleting or recreating the file, so the inventory, history and backup streams
stay attached to the updated EXE.

The app stores a tiny last-known inventory summary in
`HKCU\Software\NiasWorkshop` (EXE path and item counts, no inventory contents),
the low-stock threshold settings, the **Check for updates when the app starts**
preference, window placement, the last backup-export time/generation, and
each tab's search/sort/filter state. If a copied or replaced EXE opens with no
data streams while that summary remembers non-empty inventory elsewhere, it
shows a warning instead of silently appearing empty. The warning is suppressed
for the same EXE path after it is shown once. If inventory streams are missing
or unreadable but built-in backups exist, the app offers to restore the newest
backup at startup instead of starting empty.

Undo history is kept in memory only (up to 20 steps) for the current app
session. The Undo button and tooltip show the specific action that will be
undone, and every inventory/shopping-list mutation is snapshotted before it is
saved.

## Per-spool tracking

- Each filament entry has one editable row per physical spool in the
  **Edit filament** dialog, plus **Add full spool** and **Remove** controls.
- The lowest remaining spool is treated as the open spool.
- **Use…** deducts grams from a chosen spool (or the open spool when only one
  exists).
- **Finish spool** lets you choose which spool to finish when multiple spools
  exist, removes only that spool, and can be undone.
- Multiple spools are summarized as open remaining plus grouped per-spool
  values, e.g. `open 400 g · 1×400 g, 2×1000 g`.
- Spool edits clamp remaining grams to each spool's weight and keep quantity,
  open spool and progress bars in sync.

## Resin tracking

- The **Resin** tab sits directly under **Filament** and mirrors its layout:
  its own toolbar with **＋ Add resin**, heading, search/sort/stock-filter
  controls, status-bar low-stock counts and undo support.
- Resin entries track **Brand**, **Resin type**, **Color**, **Bottle weight
  (grams)**, **Price per bottle** and **Notes**, with bottle quantity and
  remaining grams per physical bottle.
- The **Add resin** / **Edit resin** dialog shows one editable remaining-grams
  row per bottle, plus **Add full bottle** and **Remove** controls. The lowest
  remaining bottle is treated as the open bottle.
- **Use…** deducts grams from a chosen bottle (or the open bottle when only one
  exists); **Finish bottle** lets you choose which bottle to finish, removes
  only that bottle and can be undone.
- Resin edits clamp remaining grams to each bottle's weight and keep quantity,
  open bottle, progress bars and remaining inventory value in sync.
- Offline resin suggestions cover 38 brand choices, 285 brand-specific type
  choices, a 30-item general type fallback and dedicated color palettes for
  eight major brands; see [RESEARCH.md](RESEARCH.md) for the brand, type and
  color tables and sources.

## Shopping list and purchases

- Shopping-list items can be filament, resin or nozzles, with brand, type,
  color, diameter, material, quantities and optional per-spool, per-bottle or
  per-nozzle prices.
- **Mark as purchased** moves an item into inventory with its price. If
  matching stock already exists, you can merge it into the existing entry or
  add a separate entry; undo restores the merged stock.
- When adding a duplicate filament, resin bottle or nozzle, choose whether to
  merge into the existing entry or add a separate entry.
- **Add low-stock to list** on the Overview tab adds low-stock filaments, resin
  bottles and nozzles to the shopping list without duplicating items already
  listed; container weight (spool or bottle weight) is part of the match.
- **Add shopping item**, **Copy list**, **Export CSV**, **Print list** and
  **Clear all** share the shopping-list toolbar above the **SHOPPING LIST**
  heading.

## Overview, search and filters

- The **Overview** tab combines filament, resin and nozzle stock, toolbar
  actions and any storage/backup notices in one scrollable list.
- Search, sort and stock-filter controls apply to the tab you are on; controls
  that do not affect a tab are hidden there.
- Each tab remembers its own search text, sort order and stock filter between
  launches.
- Low-stock thresholds are configurable from **Settings** on the Overview tab:
  filament quantity, filament remaining-percent, resin quantity, resin
  remaining-percent and nozzle quantity thresholds.
- Low-stock rows show a warning label, progress bar and (when there is enough
  usage history) a trailing-30-day usage rate, projected run-out date and cost
  per gram.

## Forecasts and history

- **History** shows lifetime filament and resin used, lifetime recorded
  purchase spend, filament and resin used per month, spend history by month,
  recently finished spools and bottles, filament usage by brand over the last
  90 days, projected filament and resin run-out lists and recent activity.
- Run-out forecasts use trailing usage from the event log; low-stock rows and
  the History tab share the same calculations.
- Events are recorded for filament and resin use, finished spools and bottles,
  purchases, filament/resin/nozzle/shopping add-edit-delete and backup
  restores/imports. The event log keeps the latest 500 events inside the
  inventory snapshot.
- **Export history CSV** sits above **Print history** with the same button style;
  each has a short explanatory note. Both use the same event log, and printouts
  include a page-number/date footer.

## Undo, backups and recovery

- **Undo** covers all inventory and shopping-list changes — add, edit or delete
  filament/resin/nozzle/shopping items, quantity changes, clear shopping list,
  mark purchased, use grams, finish spool or bottle, add low-stock items, and
  restore/import backup — up to 20 steps per session.
- Automatic rotating backups (10 slots) are taken before each save.
- **Backup reminder** on the Overview tab appears when the last manual export
  is older than 14 days or 40 saves behind, with an **Export Backup** shortcut.
- **Storage-location warning** banner appears when the EXE is on a network
  path, cloud-synced folder or non-NTFS volume.
- **Single instance per EXE location** prevents two copies from opening at
  once. If another copy saves first, you choose to reload the newer inventory
  or overwrite it instead of silently losing data.
- **Crash recovery:** unreadable data with a newer valid generation falls back
  to the intact stream; missing streams with built-in backups offer restore at
  startup.

## Google Drive sync (Android + Windows)

- Open the **Backups & File Sync** tab (`Ctrl+7`) and choose **Google Drive
  Sync** to keep this PC and the companion Android app in sync through the same
  `NiasWorkshopInventoryBackup` JSON format (`Version: 1`, `SchemaVersion: 2`,
  with `Spools`, `ResinBottles`, `Nozzles`, `ShoppingList`, `History` and
  `HistoryTotals`). The app only reads and writes a local synced file managed
  by Google Drive for Desktop; it has no Google sign-in, OAuth, API key or
  cloud SDK.
- Target file: `My Drive\Nias Workshop\NiasWorkshop-sync.json`. **Auto-detect &
  Enable** checks ready drives for `<Drive>:\My Drive`, then
  `%USERPROFILE%\Google Drive\My Drive` and `%USERPROFILE%\My Drive`, and
  creates the `Nias Workshop` folder when missing. **Choose file...** lets you
  pick or create any `.json` sync file instead. The path, enabled flag,
  auto-sync flag and last-synced UTC timestamp are saved under
  `HKCU\Software\NiasWorkshop`.
- **Smart sync** runs at startup and from **Sync now**: if the sync file is
  missing the local inventory is pushed; if the remote `ExportedAtUtc` is more
  than 2 seconds newer than the last sync the remote data is imported; if local
  inventory changed after the last sync the local data is pushed. Every push
  sets `ExportedAtUtc` to the current UTC time in ISO-8601 format.
- **Auto-sync** (on by default when enabled) debounces local saves by about
  2 seconds before pushing and watches the sync file with `FileSystemWatcher`
  to pull remote updates after about 1.5 seconds. Incoming imports go through
  the normal inventory save/backup path and undo history, and are suppressed
  from triggering an immediate push. Optional extra fields such as `ColorHex`
  on Android spools are ignored safely.
- Writes overwrite `NiasWorkshop-sync.json` in place with `FileMode.Create`
  and `FileShare.Read` so Google Drive keeps the same file ID and the Android
  app's `drive.file` scope can keep reading it. The app retries transient
  `IOException` locks up to 3 times with a 300 ms delay and ignores its own
  recent writes with a hash/timestamp guard. Malformed JSON shows a
  non-blocking status error and leaves local inventory untouched.
- The dialog also has **Pull from Drive**, **Push to Drive** and **Disconnect**;
  disconnecting clears this PC's sync settings and leaves the JSON file in
  Google Drive untouched. Manual **Export Backup** / **Import Backup** are
  unchanged.

## Export and printing

- **Export list** writes a readable text inventory of the whole list,
  including empty/used-up spools, resin bottles and nozzles (marked
  `Empty / used up`); **Export CSV** writes all filament, resin and nozzle rows
  in the same format.
- **Shopping list CSV** and **History CSV** export their respective data.
- **Print list**, **Print labels** and **Print history** open a print preview
  with a page-number/date footer.
- Each physical spool and resin bottle gets a printable label showing its
  remaining grams, price per gram and a short ID; **Print labels** prints the
  combined spool and resin-bottle label report when both are stocked.

## Settings and About

- **Settings** on the Overview tab edits the five low-stock thresholds
  (filament quantity/remaining percent, resin quantity/remaining percent and
  nozzle quantity) and saves them to `HKCU\Software\NiasWorkshop`.
- Window placement is remembered as the window is moved or resized, and the
  default 2240 × 1480 size is clamped to the available screen working area.
- The **About** tab (below Backups & File Sync, `Ctrl+8`) shows the app brand
  mark, full
  product name, version and build number, author, MIT license, copyright,
  platform and code-signing status (read from the EXE's Authenticode
  certificate, with unsigned-build wording when none is present), plus
  privacy notes and links to the GitHub repository, latest release, code
  signing policy and MIT license. **Copy version info** copies a plain-text
  summary to the clipboard.
- **Check for updates when the app starts** (on by default) is saved as the
  `CheckForUpdates` value under `HKCU\Software\NiasWorkshop`. When enabled, the
  app checks the public GitHub Releases API for a newer version on startup
  without blocking the window and prompts only when a newer release exists;
  network errors are ignored silently so offline use is unaffected. When
  disabled, startup makes no GitHub request. **Check for updates** on the
  About tab checks GitHub only when clicked, keeps the status inline and shows
  **Download latest version** when a newer release exists.
- Updates downloaded from either prompt or the About tab are verified against
  the published SHA-256 digest and installed in place, keeping inventory
  streams attached.

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+F` | Focus search (switches to Filament if search is hidden) |
| `Ctrl+N` | Add item for the active tab (Filament, Resin, Nozzles or Shopping list) |
| `Ctrl+Z` | Undo the last inventory change |
| `Ctrl+1` – `Ctrl+8` | Switch to Filament, Resin, Nozzles, Overview, Shopping list, History, Backups & File Sync, About |

## Accessibility and crash reporting

- Per-Monitor V2 DPI awareness, DPI-scaled layout and high-contrast theme
  support through `Theme`.
- Screen-reader names on controls and visible keyboard focus cues.
- Unexpected errors show a themed dialog with **Copy details** and append the
  report to `%LOCALAPPDATA%\NiasWorkshop\error.log`.
- A `--smoke-test` startup flag opens the main window and closes it shortly
  afterwards for automated verification, and `--no-update-check` skips the
  startup GitHub update check.

## Privacy

- Inventory, history, backups and print data stay local; the app has no
  accounts, telemetry, analytics or background services.
- On each normal launch, when **Check for updates when the app starts** is
  enabled (the default) and the app was not started with `--no-update-check`,
  the app sends an unauthenticated HTTPS request to GitHub's public Releases
  API for this repository to read the latest version tag and executable
  digest. If you choose **Yes** in the update prompt, it downloads the release
  EXE from GitHub and verifies it against the published SHA-256 digest.
  Choosing **No** performs no download, and network errors are ignored
  silently. Like any GitHub request, this shares your IP address and the app
  version in the User-Agent with GitHub.
- **Check for updates** on the About tab contacts GitHub only when you click
  it; the link buttons on that tab open pages in your default browser only
  when clicked, and **Copy version info** writes only the displayed summary to
  the local clipboard.
- Update downloads are temporary files under `%TEMP%\NiasWorkshopUpdate`;
  downloads older than a day are removed automatically on a later launch.
- Inventory stays inside the EXE on your own PC. Backup and export files are
  written only when you choose **Export Backup** (or export a list/CSV), and
  print previews stay local.
- Google Drive sync is off until you enable it and only reads/writes the JSON
  file you choose (normally inside your Google Drive for Desktop folder), which
  Google Drive then uploads under its own account and settings. The app itself
  makes no Google network requests.
- The only registry data is the small settings/memory key described under
  [Inventory storage](#inventory-storage-one-exe-no-sidecar-files).

## Build

Requirements on Windows:

- .NET Framework 4.8 (runtime and reference assemblies)
- Visual Studio 2022 Build Tools (for the Roslyn `csc.exe` compiler)

From the `source` branch root (`git switch source`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -NoDesktopCopy
```

This produces `dist\Nias Workshop 3dPrinting Filament and Supplies.exe` and
writes `dist\Nias Workshop 3dPrinting Filament and Supplies.exe.sha256` with
the EXE's SHA-256 checksum.

Run without `-NoDesktopCopy` to also copy the built EXE to your Desktop as
`Nias Workshop 3dPrinting Filament and Supplies.exe`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Before compiling or copying to the Desktop, `build.ps1` checks whether the
target EXE contains `NiasInventoryA`/`NiasInventoryB` inventory streams and
refuses to overwrite inventory-bearing EXEs unless you pass `-Force` (move or
back up the inventory-bearing EXE instead). Optional Authenticode signing runs
when `NIAS_SIGN_CERT` (and optionally `NIAS_SIGN_PASSWORD`) points to a `.pfx`
certificate and `signtool.exe` is available; the checksum is generated after
signing.

The script searches common Visual Studio 2022 install paths and falls back to
`vswhere.exe` for Roslyn.

## Tests

The test suite is a small .NET Framework console harness compiled against all
app sources (59 tests). It covers per-spool operations, EXE stream storage and
backup ring retention, backup file export/import validation, shopping purchase
conversion and merge/undo, duplicate filament/resin/nozzle merging, configurable
low-stock thresholds, low-stock-to-shopping-list behavior (including
spool-weight matching), usage history events, monthly history insights, the
500-event cap and lifetime totals beyond the cap, remaining-value calculation,
text/CSV/shopping/history export formats, CSV import round-trip and quoted
parsing, run-out forecasting and brand usage, spool and resin label text,
per-tab view
filtering/sorting, storage-location warnings, DPI scaling, backup-reminder
maths, schema migration, theme/high-contrast resolution, page footers,
startup-size and window-placement clamping, About metadata and clipboard
summary, update version comparison/release parsing, update checksum/path
validation, in-place update copying with NTFS stream preservation, the
missing-stream warning decision logic, offline filament catalog coverage and
normalization, printer/nozzle compatibility coverage, custom-brand lookup and
brand-filtered nozzle rebuild behavior, editable suggestion fields, per-bottle
resin operations, resin catalog brand/type/color coverage, resin shopping
purchase and low-stock-to-list behavior, resin usage history and insights,
resin export/import round-trip, and resin view filtering/sorting.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
```

Tests use a temporary test EXE under `tests\bin` and exercise real NTFS
alternate data streams, so run them on an NTFS drive.

After building, a smoke test launches the EXE from a throwaway temp copy with
`--smoke-test`, checks that the main window opens, and verifies it closes
cleanly:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke-test.ps1 -Exe '.\dist\Nias Workshop 3dPrinting Filament and Supplies.exe'
```

## Continuous integration and releases

GitHub Actions workflow `.github/workflows/ci.yml` runs on Windows for pushes
to the `source` branch, pull requests and manual dispatches:

1. Runs `tests\run-tests.ps1`.
2. Builds the single EXE with `build.ps1 -NoDesktopCopy`.
3. Runs `tests\smoke-test.ps1` against the built EXE.
4. Uploads `dist\Nias Workshop 3dPrinting Filament and Supplies.exe` and
   `dist\Nias Workshop 3dPrinting Filament and Supplies.exe.sha256` as
   workflow artifacts.

Tag-based releases use `.github/workflows/release.yml`: pushing a tag such as
`v1.6.1` verifies the tag matches the version in `Program.cs`, runs the tests,
builds the EXE, optionally signs it when repository secrets
`NIAS_SIGN_CERT_BASE64` and `NIAS_SIGN_CERT_PASSWORD` are configured, and
creates a GitHub Release with the built
`Nias Workshop 3dPrinting Filament and Supplies.exe` and its `.sha256`
checksum attached.

## Project layout

```text
Models.cs               Inventory, filament, resin-bottle, nozzle, shopping-list and history data models
ReferenceCatalog.cs     Filament/resin/printer/nozzle suggestions, brand filtering and compatibility maps
CatalogData.cs          Embedded offline filament and SLA resin brand, product-line and color snapshot
SpoolInventory.cs       Per-spool remaining-grams operations
ResinBottleInventory.cs Per-bottle resin remaining-grams operations
Settings.cs             Low-stock thresholds and update preferences, window placement, per-tab view state, backup reminder
EmbeddedStore.cs        EXE alternate-data-stream store, backup ring/file format, save conflicts
InventoryOperations.cs  Purchase conversion, duplicate merge, low-stock-to-list, sorting, backups
HistoryOperations.cs    Bounded history event log and monthly/insight aggregations
InsightsService.cs      Run-out forecasts, usage by brand and cost per gram
ImportService.cs        Quoted CSV parsing for inventory CSV files
ExportService.cs        Text/CSV inventory, shopping-list and history export formatting
LabelService.cs         Printable per-spool, per-bottle and combined inventory label text
ViewLogic.cs            UI-free per-tab filtering, sorting and empty-state text
AboutInfo.cs            About tab metadata, signing wording and clipboard summary
Theme.cs                Dark palette, cached fonts, themed controls (combo boxes, buttons) and DPI scaling helpers
StorageChecks.cs        NTFS/network/cloud storage-location warnings
Diagnostics.cs          Crash dialog and rolling error log
PrintService.cs         Print preview, page splitting/footer and printing helper
UpdateChecker.cs        GitHub latest-release check, digest parsing and version comparison
UpdateDialog.cs         Update download progress dialog and integrity verification UI
UpdateInstaller.cs      Update download, validation and in-place EXE update preserving NTFS streams
Program.cs              Entry point, update-apply helper, single-instance mutex, version metadata and app info
MainForm.cs             WinForms shell, navigation, DPI scaling, responsive sidebar and startup
MainForm.About.cs       About tab cards, update check, links and clipboard actions
MainForm.Update.cs      Startup update prompt and download/restart flow
WindowAppearance.cs     Embedded multi-resolution app icon and dark themed Windows title bar
MainForm.View.cs        Tab views, search/filter state and list rows
MainForm.InventoryActions.cs   Inventory/shopping actions and undo hooks
MainForm.DialogActions.cs      Backup, import/export and settings dialogs
EntryForm.cs            Generic add/edit dialog
SpoolEditForm.cs        Explicit per-spool filament editor
ResinEditForm.cs        Explicit per-bottle resin editor
BackupForm.cs           Built-in backup browser and restore dialog
NiasWorkshop.csproj     .NET Framework 4.8 project file
app.manifest            Per-Monitor V2 DPI and Windows compatibility manifest
build.ps1               Roslyn build script (outputs dist\Nias Workshop 3dPrinting Filament and Supplies.exe and .sha256)
assets\filament.ico     Multi-resolution blue filament-spool app icon, transparent background (EXE, window, taskbar and title bar)
assets\filament-icon.png 512px transparent-background source preview of the app icon
assets\brand-mark.png  256px brand mark embedded in the EXE and shown in the sidebar and About tab
screenshots\            README screenshots
tests\run-tests.ps1     Runs the 59-test unit harness
tests\                  Test harness, PowerShell test runner and EXE smoke test
.github\workflows\ci.yml         Build, test, smoke test and artifact upload
.github\workflows\release.yml    Tag-based GitHub Release with EXE and checksum
.github\FUNDING.yml     PayPal donation link
Nias Workshop 3dPrinting Filament and Supplies.exe     Packaged EXE copy kept in the repository
RESEARCH.md             Offline filament, SLA resin and nozzle catalog research, compatibility table and sources
LICENSE                 MIT License
CODE_SIGNING_POLICY.md  Code signing status, SignPath Foundation policy, process, roles and privacy statement
```

## Limitations

- **NTFS only.** Alternate data streams require NTFS. Copying the EXE with
  normal Windows Explorer/file copy on NTFS preserves streams, but many
  uploads, archives, email attachments, cloud-sync workflows and non-NTFS
  filesystems strip them.
- **Keep the inventory-bearing EXE safe.** A fresh build, repo or Desktop copy
  has no embedded inventory. Put your real inventory-bearing EXE somewhere safe
  and keep using that file, and occasionally use **Export Backup** to keep a
  restorable file elsewhere. Exporting a text/CSV list from Overview is a
  snapshot, not a restorable backup.
- **Moving the EXE.** To move or back up an inventory safely, keep using the
  same EXE on NTFS (or copy it with a stream-aware tool). Because the app
  remembers its last inventory location, a copied EXE that arrives without its
  streams shows a missing-data warning.
- **Automatic updates need internet access and a writable EXE location.** On
  startup the app checks the public GitHub release feed and offers newer
  versions. If the folder containing the EXE is not writable (for example
  `Program Files` without elevation) or GitHub is unreachable, the app keeps
  running on the current version; download a new release manually in that case.
- **Signing in progress.** SignPath Foundation onboarding is in progress for
  official releases; until it completes, release builds and local builds are
  unsigned unless you configure `NIAS_SIGN_CERT`, and Windows SmartScreen may
  warn. Verify release downloads with the attached `.sha256` checksum.
- Forecasts and low-stock alerts are estimates based on recorded usage and the
  configured thresholds. Saves can conflict when two copies edit the same
  inventory; the app asks which side to keep rather than merging automatically.
- The filament, resin and nozzle catalogs are an offline reference snapshot
  (see [RESEARCH.md](RESEARCH.md)), not a live availability or price feed.
  Product lines, colors and printer/hotend revisions change; verify the exact
  material or part before ordering.

## License

This project is licensed under the [MIT License](LICENSE).

If this tool is useful to you, you can [donate via PayPal](https://paypal.me/NiasWorkshop?locale.x=en_US&country.x=GR).
