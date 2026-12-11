# Third-Party Notices

**MapoTero** is licensed under the [GNU General Public License v3.0 or later (GPL-3.0-or-later)](LICENSE). All third-party dependencies used by the application are distributed under OSI-approved open-source licenses or dedicated to the public domain. MapoTero contains no proprietary components.

## Runtime Dependencies (Bundled in `MapoTero.exe`)

| Component | Version | License | Purpose |
| --- | --- | --- | --- |
| `GMap.NET.WinForms` / `GMap.NET.Core` | `2.1.7` | MIT License | Map control for base map display |
| `Newtonsoft.Json` | `13.0.1` | MIT License | Transitive dependency of `GMap.NET.Core` |
| `BitMiracle.LibTiff.NET` | `2.4.660` | BSD-3-Clause | GeoTIFF reading and tiled writing |
| `BitMiracle.LibJpeg.NET` | `1.5.324` | BSD-3-Clause | Streaming JPEG writing for large map sheets |
| `System.Data.SQLite.Core` | `1.0.119` (SQLite engine `3.46.1`) | Public Domain | SQLite storage (`System.Data.SQLite.dll` and native `SQLite.Interop.dll`) for MBTiles, GeoPackage, SQLiteDB, and OruxMaps |

## External Runtime Requirement (Not Bundled in `MapoTero.exe`)

| Component | Version | License | Purpose |
| --- | --- | --- | --- |
| `.NET 10 Desktop Runtime` | `10.0.x` | MIT License | Required on the target Windows x64 system (`SelfContained=false`); provides Windows Forms and `System.Drawing.Common` at runtime (`MapoTero.Silnik` references `System.Drawing.Common` `10.0.0` [MIT] at build time to stay independent of WinForms) |

## Test-Only Dependencies (`MapoTero.Tests`, not included in `MapoTero.exe`)

| Component | Version | License | Purpose |
| --- | --- | --- | --- |
| `xUnit` | `2.9.2` | Apache-2.0 | Unit test framework |
| `xunit.runner.visualstudio` | `2.8.2` | Apache-2.0 | Test runner integration |
| `Microsoft.NET.Test.Sdk` | `17.11.1` | MIT License | .NET test host and execution |
