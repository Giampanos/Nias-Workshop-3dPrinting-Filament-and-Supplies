Nias Workshop — Native Trial
============================

This is an isolated native Windows trial. It does not read or write the
current app's EXE data streams or inventory.

Trial data is stored separately at:
%LOCALAPPDATA%\NiasWorkshopNativeTrial.tsv

It has separate Filament, Nozzles, Overview, and Shopping list pages; native
add/edit forms; quantity updates; delete confirmation; and a dark interface
based on the current app. The native implementation is still being brought up
to full feature parity, so keep using the regular app for important inventory.

To build on this PC, run build.bat. It produces:
build\NiasWorkshopNativeTrial.exe

The build uses static MSVC runtime linking (/MT), native Windows controls, and
the filament app icon. No .NET runtime is required to run the trial EXE.

Important: the trial inventory is completely separate from the existing
Nias Workshop inventory. Do not remove the current app or its data.
