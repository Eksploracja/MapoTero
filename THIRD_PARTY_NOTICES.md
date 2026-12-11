# Third-Party Notices

**MapoTero** is licensed under the [GNU General Public License v3.0 (GPLv3)](LICENSE). All third-party dependencies used by the application are distributed under OSI-approved open-source licenses or dedicated to the public domain. MapoTero contains no proprietary components.

## Runtime Dependencies (Bundled in `MapoTero.exe`)

| Component | Version | License | Purpose |
| --- | --- | --- | --- |
| `GMap.NET.WinForms` / `GMap.NET.Core` | `2.1.7` | MIT License | Map control for base map display |
| `BitMiracle.LibTiff.NET` | `2.4.660` | BSD-3-Clause | GeoTIFF reading and tiled writing |
| `BitMiracle.LibJpeg.NET` | `1.5.324` | BSD-3-Clause | Streaming JPEG writing for large map sheets |
| `System.Data.SQLite.Core` | `1.0.115.5` | Public Domain | SQLite storage for MBTiles, GeoPackage, SQLiteDB, and OruxMaps |
| `System.Drawing.Common` | `10.0.0` | MIT License | Raster image processing |
| `.NET 10 Runtime` | `10.0.x` | MIT License | Target application framework and runtime libraries |

## Test-Only Dependencies (`MapoTero.Tests`, not included in `MapoTero.exe`)

| Component | Version | License | Purpose |
| --- | --- | --- | --- |
| `xUnit` | `2.9.2` | Apache-2.0 | Unit test framework |
| `xunit.runner.visualstudio` | `2.8.2` | Apache-2.0 | Test runner integration |
| `Microsoft.NET.Test.Sdk` | `17.11.1` | MIT License | .NET test host and execution |
