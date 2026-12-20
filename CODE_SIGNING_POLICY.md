# Code signing policy

Nias Workshop – 3D Printing Filament & Supplies is a free, open-source (MIT)
Windows desktop application. Official release executables are built from this
repository's source code on a GitHub-hosted Windows runner.

## Signing status

No code-signing certificate is currently configured for official release
builds, so release executables are unsigned and Windows may show an unknown
publisher or a SmartScreen warning. Downloads can still be verified with the
`Nias Workshop 3dPrinting Filament and Supplies.exe.sha256` checksum attached
to every GitHub Release.

Optional Authenticode signing is supported by the release workflow. When the
repository secrets `NIAS_SIGN_CERT_BASE64` and `NIAS_SIGN_CERT_PASSWORD` are
configured, the certificate is written to a temporary file on the GitHub-hosted
runner, used by `build.ps1` with `signtool.exe`, and deleted after the build.

## What gets signed

- **Release executable:** `Nias Workshop 3dPrinting Filament and Supplies.exe`,
  built from this repository's
  [`source`](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/tree/source)
  branch by the GitHub Actions workflow
  [`.github/workflows/release.yml`](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/blob/source/.github/workflows/release.yml)
  on a GitHub-hosted Windows runner.
- Only automated builds produced by that workflow are eligible for signing.
- No other binaries, installers, or third-party files are signed under this
  project.
- Signed (or unsigned) executables are distributed on
  [GitHub Releases](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/releases).

Until signing is configured, only the SHA-256 checksum can confirm that a
downloaded executable matches the artifact produced by the release workflow.

## Build and signing process

- Source code, build scripts, tests, and CI configuration live on the
  [`source`](https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies/tree/source)
  branch.
- GitHub Actions compiles the application with `build.ps1 -NoDesktopCopy`
  (Roslyn `csc.exe` for .NET Framework 4.8) after running the 48-test harness
  with `tests\run-tests.ps1` and runs `tests\smoke-test.ps1` against the built
  EXE.
- When signing secrets are present, the release workflow passes the `.pfx`
  certificate and password to `build.ps1` for Authenticode signing after
  compilation. The `.sha256` checksum is generated after signing.
- No private signing key is stored in this repository or in committed CI
  configuration.

## Team roles

This is a single-maintainer project. All maintainers use multi-factor
authentication (MFA) for GitHub access.

- **Authors** (trusted to modify the source code without additional reviews):
  [@Giampanos](https://github.com/Giampanos) (repository owner and sole
  committer).
- **Reviewers** (review changes proposed by people who are not committers):
  [@Giampanos](https://github.com/Giampanos). Every pull request or other
  external contribution must be reviewed by the maintainer before it is merged.
- **Approvers** (approve each release and any signing configuration):
  [@Giampanos](https://github.com/Giampanos).

If the team grows, these roles and their members will be updated on this page.

## Privacy

This program will not transfer any inventory, history, backup or usage data to
other networked systems. On startup, when the About tab's **Check for updates
when the app starts** preference is enabled (on by default), it contacts
GitHub's public Releases API over HTTPS to check whether a newer version
exists (skip with `--no-update-check` or by turning the preference off); the
About tab can also check on demand. If you accept an update prompt or click
**Download latest version**, it downloads the release executable and verifies
its published SHA-256 digest. The application has no
accounts, telemetry or analytics; see the
[Privacy section](README.md#privacy) of the README. Inventory and history stay
inside the EXE on the user's own NTFS volume, and backup or export files are
written only when the user explicitly chooses an export or backup action. It
uses only the in-box .NET Framework 4.8 runtime and includes no third-party
components or services that collect or transmit inventory data.
