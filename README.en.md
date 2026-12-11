**English** · [Polski](README.md)

# MapoTero

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue?style=flat-square)](LICENSE)
[![Platform](https://img.shields.io/badge/.NET-10-purple?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Build and tests](https://img.shields.io/github/actions/workflow/status/Eksploracja/MapoTero/kompilacja.yml?style=flat-square&label=Build%20%26%20tests)](https://github.com/Eksploracja/MapoTero/actions/workflows/kompilacja.yml)
[![Downloads](https://img.shields.io/github/downloads/Eksploracja/MapoTero/total?style=flat-square&label=Downloads&color=orange)](https://github.com/Eksploracja/MapoTero/releases)

**MapoTero** is a free, open-source Windows desktop GIS application for downloading raster maps from **WMS, WMTS, and XYZ/TMS** services. It lets you combine orthophotos, LiDAR hillshading/DEM, topographic, historical, and cadastral maps and export ready-to-use offline maps for mobile apps, Garmin handhelds, GIS tools, printable PDF atlases, and CAD drawings.

## Key Capabilities

* **Offline mobile maps:** export single-layer or multi-scale **MBTiles**, **OGC GeoPackage (`.gpkg`)**, **SQLiteDB**, and **OruxMaps** (for Locus Map, OsmAnd, QField, Mergin Maps, Avenza Maps).
* **Garmin devices:** export **Garmin BirdsEye (`.jnx`)** and **Garmin Custom Maps (`.kmz`)** with multi-volume splitting, z-order control, and direct USB copy.
* **GIS, print, and CAD:** tiled **GeoTIFF (COG)**, merged JPEG/PNG sheets, printable **PDF Atlas (A4)** with coordinate/hex grids, plus **DXF**, **SCR**, and **LISP** overlays for AutoCAD, BricsCAD, and ZWCAD.
* **Layer compositing & Quick Map Wizard (`Ctrl+K`):** mix WMS, WMTS, and XYZ layers with opacity sliders, blend modes, live preview, GPX/KML/KMZ/GPKG corridor selection, coordinate transformations (PL-1992, PL-2000, UTM, WGS84), and local Wi-Fi QR transfer to a phone.

## Download & Requirements

MapoTero is distributed as a portable single-file executable (`MapoTero.exe`) packaged in a ZIP archive alongside the `warstwy/` layer definitions folder and `Readme.txt`:

* **Latest release:** [GitHub Releases](https://github.com/Eksploracja/MapoTero/releases/latest)
* **User manual (Polish):** [Online documentation](https://eksploracja.github.io/MapoTero/pomoc/) & [Layer gallery](https://eksploracja.github.io/MapoTero/pomoc/galeria-warstw/)

**System requirements:**
* Windows (64-bit)
* [.NET Desktop Runtime 10 (x64)](https://dotnet.microsoft.com/download/dotnet/10.0)

**Uninstall:** MapoTero is portable, uses no installer, and does not write to the Windows Registry. To remove it completely, delete the application folder and optionally `%LocalAppData%\MapoTero` (settings, base map tile cache, and gallery cache) and `%TEMP%\.net\MapoTero` (native `SQLite.Interop.dll` extracted by .NET). Versions up to 3.20 stored the tile cache in `%LocalAppData%\GMap.NET`; you can delete that folder if no other GMap.NET-based program uses it.

## Building from Source

**Requirements:** **.NET 10 SDK** or **Visual Studio 2026 (18.0+)**.

```powershell
# Build (Release)
dotnet build MapoTero.App/MapoTero_v3.vbproj -c Release

# Run unit tests
powershell -NoProfile -File MapoTero.Tests/uruchom.ps1

# Publish the single-file release executable
dotnet publish MapoTero.App/MapoTero_v3.vbproj -c Release -o MapoTero_SingleFile
```

## Security, Privacy & Code Signing

* MapoTero does not collect telemetry, analytics, or personal data, and does not run automatic background update checks.
* **Vulnerability reporting:** see [SECURITY.md](SECURITY.md).
* **Signing & privacy details:** see our [Code signing policy](CODE_SIGNING_POLICY.md).

## Maintainer & License

* Originally created by **pajakt** (2009–2014). Developed and maintained since 2015 by **Kazimierz Niecikowski** ([@Eksploracja](https://github.com/Eksploracja)).
* Licensed under the **GNU General Public License v3.0 (GPLv3)** — see [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
