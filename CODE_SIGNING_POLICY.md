# Code Signing Policy

This document describes how official release binaries of **MapoTero** are built, verified, and signed.

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

> **Policy status:** This policy has been prepared for the MapoTero application to the SignPath Foundation and applies starting with the first release built and signed after project acceptance. Existing releases published prior to acceptance are unsigned and include SHA-256 checksums and VirusTotal scan links in [GitHub Releases](https://github.com/Eksploracja/MapoTero/releases).

## Overview

MapoTero is a free, open-source Windows desktop GIS application licensed under the [GNU General Public License v3.0 or later (GPL-3.0-or-later)](LICENSE). All source code is publicly hosted in the [Eksploracja/MapoTero](https://github.com/Eksploracja/MapoTero) repository, and official releases are distributed exclusively through [GitHub Releases](https://github.com/Eksploracja/MapoTero/releases).

## What is Signed

* Only the official single-file executable `MapoTero.exe` (Windows x64, .NET 10) produced by the automated release workflow is submitted for Authenticode signing.
* Signed binaries are built strictly from immutable version tags (`v*`) on GitHub-hosted `windows-latest` runners from the public repository.
* Binaries built locally on developer machines are never signed.
* No third-party or unrelated executables are signed under this policy.
* `MapoTero.exe` is a framework-dependent .NET 10 single-file bundle that embeds the open-source libraries listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) (restored from nuget.org during CI builds; the native `SQLite.Interop.dll` library is extracted to `%TEMP%\.net\MapoTero` at runtime).

## Team Roles (Solo Maintainer)

MapoTero is developed and maintained by a single project lead:

* **Authors / Committers:** Kazimierz Niecikowski ([@Eksploracja](https://github.com/Eksploracja))
* **Reviewers:** Kazimierz Niecikowski ([@Eksploracja](https://github.com/Eksploracja)) — reviews all external pull requests and performs pre-release verification before tagging.
* **Approvers:** Kazimierz Niecikowski ([@Eksploracja](https://github.com/Eksploracja)) — manually reviews and approves every signing request in SignPath.

Multi-factor authentication (2FA/MFA) is enforced on the repository maintainer's GitHub account and will be enabled on the SignPath account upon onboarding.

## Build and Release Pipeline

1. A maintainer pushes an immutable version tag (`v*`) to the public GitHub repository.
2. The `kompilacja` (build) job of the release workflow runs on a GitHub-hosted `windows-latest` runner with a read-only `GITHUB_TOKEN` (`contents: read`) and no access to release secrets. It restores NuGet packages in locked mode from the committed `packages.lock.json` files (exact versions and content hashes), uses the .NET 10 SDK selected by `global.json`, runs the unit tests and builds the single-file `MapoTero.exe`. The output is uploaded as a workflow artifact with `actions/upload-artifact`.
3. The `wydanie` (release) job runs only after a successful build, in the protected `release` environment (deployments restricted to `v*` tags). It downloads the build artifact; this job alone has write permissions.
4. The unsigned artifact is submitted to SignPath.io via the official SignPath GitHub Action.
5. The designated **Approver** manually reviews and approves the signing request in the SignPath dashboard (manual approval gate).
6. SignPath signs `MapoTero.exe` using keys stored in a Hardware Security Module (HSM) with an RFC 3161 timestamp.
7. The workflow verifies the Authenticode signature, packages `MapoTero.exe` with the `warstwy/` map layer definitions and `Readme.txt`, computes SHA-256 checksums, creates a signed build provenance attestation for `MapoTero.exe` and the ZIP archive (`actions/attest-build-provenance`, Sigstore), and publishes the release to GitHub Releases.

All third-party GitHub Actions are pinned to full-length commit SHAs (enforced by a repository setting). Steps 4-6 are added to the workflow once the SignPath Foundation application is approved; until then releases are published unsigned, with the same build, checksum and attestation steps.

## Privacy Policy

> **This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.**

MapoTero collects no telemetry, analytics, crash reports, or personal data, includes no advertising, and does not perform automatic background update checks. MapoTero runs in portable mode without an installer or Windows Registry modifications. To uninstall it completely, delete the program folder and optionally `%LocalAppData%\MapoTero` (settings and map caches) and `%TEMP%\.net\MapoTero` (native `SQLite.Interop.dll` extracted by .NET). Versions up to 3.20 stored the base map tile cache in the shared `%LocalAppData%\GMap.NET` folder.

Network connections made by the application occur solely in direct response to user actions or map display:

* **Map tile and raster services (WMS, WMTS, XYZ/TMS):** fetching map tiles and raster segments from user-selected public or custom map servers (OpenStreetMap base map tiles rendered in the main map view, and optionally Google Maps or Bing Satellite base maps only if selected by the user).
* **Geographic search and elevation services:** querying Komoot Photon, OpenStreetMap Nominatim, GUGiK ULDK, EZiUDP, WFS GUGiK, Geoportal service catalog, or GUGiK NMT elevation service only when the user explicitly triggers a location, parcel, historical orthophoto, elevation profile, or server search.
* **Local Wi-Fi QR transfer server:** an optional local-network HTTP transfer server started explicitly by the user to send an exported map file directly to a mobile device.
* **Local layer gallery bridge:** a loopback-only listener bound exclusively to `127.0.0.1` used to open a layer definition from the online documentation gallery on user click.

### Third-Party Service Privacy Policies

* **OpenStreetMap Foundation** (default base map tiles loaded in the map view and fallback Nominatim geocoding): [OpenStreetMap Foundation Privacy Policy](https://osmfoundation.org/wiki/Privacy_Policy)
* **Komoot (Photon geocoding API)** (optional address and place search when triggered by the user): [Komoot Privacy Policy](https://www.komoot.com/privacy)
* **GUGiK / Geoportal.gov.pl** (Polish public WMS, WMTS, WFS, ULDK, EZiUDP, and NMT elevation services): [Geoportal.gov.pl Privacy Policy](https://www.geoportal.gov.pl/pl/o-geoportalu/polityka-prywatnosci/)
* **Google / Microsoft** (optional Google Maps or Bing Satellite base maps, used only if explicitly selected by the user): [Google Privacy Policy](https://policies.google.com/privacy), [Microsoft Privacy Statement](https://privacy.microsoft.com/privacystatement)

Other public map services (such as PIG-PIB, GDOŚ, State Forests, or neighboring national mapping agencies) and any custom map servers added by the user are governed by the privacy policies of their respective operators.

Build metadata (such as commit SHA and artifact hash) is processed by SignPath.io exclusively to execute and audit signing requests.

## Verification

You can verify the digital signature of a signed `MapoTero.exe` binary in Windows:

1. Right-click `MapoTero.exe` -> **Properties** -> **Digital Signatures**, and confirm the signer is **SignPath Foundation**.
2. Or run in PowerShell:

```powershell
Get-AuthenticodeSignature .\MapoTero.exe | Format-List
```

To check that a downloaded file was built by the official GitHub Actions workflow from this repository, verify its build provenance attestation (releases from version 3.21 on) with the [GitHub CLI](https://cli.github.com/):

```powershell
gh attestation verify .\MapoTero.exe --repo Eksploracja/MapoTero
```
