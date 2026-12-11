Imports System.Reflection
Imports System.Resources
Imports System.Runtime.InteropServices

' General Information about an assembly is controlled through the following 
' set of attributes. Change these attribute values to modify the information
' associated with an assembly.

' Review the values of the assembly attributes

<Assembly: AssemblyTitle("MapoTero")>
<Assembly: AssemblyDescription("Program do pobierania rastrowych map z serwerów WMS, WMTS i XYZ." & vbCrLf & vbCrLf &
                               "Program stworzył i w latach 2009-2014 rozwijał pajakt." & vbCrLf &
                               "Od 2015 roku program rozwija Kazimierz Niecikowski." & vbCrLf & vbCrLf &
                               "Podziękowania za pomoc: Paweł_gdn, AAA222 oraz Edward Zadorski (moduł przeliczania współrzędnych).")>
<Assembly: AssemblyCompany("Pomorskie Forum Eksploracyjne")>
<Assembly: AssemblyProduct("MapoTero")>
<Assembly: AssemblyCopyright("Copyright © 2009-2014 pajakt, 2015-2026 Kazimierz Niecikowski. Licencja GNU GPL v3")>

<Assembly: AssemblyTrademark("MapoTero")>

<Assembly: ComVisible(True)>

'The following GUID is for the ID of the typelib if this project is exposed to COM
<Assembly: Guid("5EECBBEF-ED0C-4518-A4A1-3C917E98384D")>

' Version information for an assembly consists of the following four values:
'
'      Major Version
'      Minor Version 
'      Build Number
'      Revision
'
' You can specify all the values or you can default the Build and Revision Numbers 
' by using the '*' as shown below:
' <Assembly: AssemblyVersion("1.0.*")> 

'CLR zawsze przechowuje 4 składowe wersji zestawu (dopisywane zera ucina MapoTero.Core.WersjaProgramu);
'AssemblyFileVersion i AssemblyInformationalVersion odpowiadają za krótką wersję we właściwościach pliku exe.
<Assembly: AssemblyVersion("3.20")>
<Assembly: AssemblyFileVersion("3.20")>
<Assembly: AssemblyInformationalVersion("3.20")>

<Assembly: NeutralResourcesLanguageAttribute("pl-PL")>
<Assembly: System.CLSCompliant(true)>

'program dla Windows (w .NET 8 atrybut generowany automatycznie tylko przy GenerateAssemblyInfo)
#If NETCOREAPP Then
<Assembly: System.Runtime.Versioning.SupportedOSPlatform("windows7.0")>
#End If

<Assembly: System.Runtime.CompilerServices.InternalsVisibleTo("MapoTero.Tests")>
