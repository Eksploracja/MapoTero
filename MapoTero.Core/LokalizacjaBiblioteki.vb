'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text

''' <summary>Stan dostępności obserwowanej lokalizacji biblioteki map.</summary>
Public Enum StanLokalizacji
    Dostepna = 0
    Odlaczona = 1
    Niedostepna = 2
    WymagaPotwierdzenia = 3
End Enum

''' <summary>Informacje o zamontowanym woluminie systemu plików.</summary>
Public NotInheritable Class InformacjaOWoluminie
    Public Property SciezkaKorzenia As String = ""
    Public Property IdWoluminu As String = ""
    Public Property NumerSeryjny As Long?
    Public Property NazwaWoluminu As String = ""
    Public Property TypDysku As DriveType = DriveType.Unknown
End Class

''' <summary>Abstrakcja odczytu informacji o woluminach (umożliwia testy zmiany litery i podmiany nośnika).</summary>
Public Interface IDostawcaWoluminow
    Function PobierzInformacjeDlaSciezki(sciezka As String) As InformacjaOWoluminie
    Function PobierzDostepneWoluminy() As IReadOnlyList(Of InformacjaOWoluminie)
End Interface

''' <summary>Domyślna implementacja odczytu woluminów oparta o API Windows oraz DriveInfo.</summary>
Public NotInheritable Class DostawcaWoluminowSystemowy
    Implements IDostawcaWoluminow

    <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function GetVolumeNameForVolumeMountPointW(
        lpszVolumeMountPoint As String,
        lpszVolumeName As StringBuilder,
        cchBufferLength As UInteger) As Boolean
    End Function

    <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function GetVolumeInformationW(
        lpRootPathName As String,
        lpVolumeNameBuffer As StringBuilder,
        nVolumeNameSize As UInteger,
        ByRef lpVolumeSerialNumber As UInteger,
        ByRef lpMaximumComponentLength As UInteger,
        ByRef lpFileSystemFlags As UInteger,
        lpFileSystemNameBuffer As StringBuilder,
        nFileSystemNameSize As UInteger) As Boolean
    End Function

    Public Function PobierzInformacjeDlaSciezki(sciezka As String) As InformacjaOWoluminie Implements IDostawcaWoluminow.PobierzInformacjeDlaSciezki
        If String.IsNullOrWhiteSpace(sciezka) Then Return Nothing
        Dim pelna = ZarzadcaLokalizacji.NormalizujSciezke(sciezka)
        Dim korzen = Path.GetPathRoot(pelna)
        If String.IsNullOrWhiteSpace(korzen) Then Return Nothing
        Return PobierzDlaKorzenia(korzen)
    End Function

    Public Function PobierzDostepneWoluminy() As IReadOnlyList(Of InformacjaOWoluminie) Implements IDostawcaWoluminow.PobierzDostepneWoluminy
        Dim wynik As New List(Of InformacjaOWoluminie)()
        Try
            For Each d In DriveInfo.GetDrives()
                Try
                    If Not d.IsReady Then Continue For
                    Dim info = PobierzDlaKorzenia(d.RootDirectory.FullName, d)
                    If info IsNot Nothing Then wynik.Add(info)
                Catch
                End Try
            Next
        Catch
        End Try
        Return wynik
    End Function

    Private Shared Function PobierzDlaKorzenia(korzen As String, Optional driveInfo As DriveInfo = Nothing) As InformacjaOWoluminie
        Dim znormalizowanyKorzen = korzen
        If Not znormalizowanyKorzen.EndsWith(Path.DirectorySeparatorChar) Then
            znormalizowanyKorzen &= Path.DirectorySeparatorChar
        End If

        Dim wynik As New InformacjaOWoluminie With {
            .SciezkaKorzenia = ZarzadcaLokalizacji.NormalizujSciezke(znormalizowanyKorzen)
        }

        If driveInfo IsNot Nothing Then
            wynik.TypDysku = driveInfo.DriveType
            Try
                wynik.NazwaWoluminu = If(driveInfo.VolumeLabel, "")
            Catch
            End Try
        ElseIf znormalizowanyKorzen.StartsWith("\\", StringComparison.Ordinal) Then
            wynik.TypDysku = DriveType.Network
        Else
            Try
                Dim di As New DriveInfo(znormalizowanyKorzen)
                wynik.TypDysku = di.DriveType
                If di.IsReady Then wynik.NazwaWoluminu = If(di.VolumeLabel, "")
            Catch
            End Try
        End If

        If OperatingSystem.IsWindows() AndAlso Not znormalizowanyKorzen.StartsWith("\\", StringComparison.Ordinal) Then
            Dim sbGuid As New StringBuilder(64)
            If GetVolumeNameForVolumeMountPointW(znormalizowanyKorzen, sbGuid, CUInt(sbGuid.Capacity)) Then
                wynik.IdWoluminu = sbGuid.ToString().TrimEnd(ChrW(0))
            End If

            Dim sbNazwa As New StringBuilder(261)
            Dim sbFs As New StringBuilder(64)
            Dim serial As UInteger = 0
            Dim maxComp As UInteger = 0
            Dim flags As UInteger = 0
            If GetVolumeInformationW(znormalizowanyKorzen, sbNazwa, CUInt(sbNazwa.Capacity), serial, maxComp, flags, sbFs, CUInt(sbFs.Capacity)) Then
                If serial <> 0UI Then wynik.NumerSeryjny = CLng(serial)
                If String.IsNullOrEmpty(wynik.NazwaWoluminu) Then
                    wynik.NazwaWoluminu = sbNazwa.ToString().TrimEnd(ChrW(0))
                End If
            End If
        End If

        Return wynik
    End Function
End Class

''' <summary>Obserwowany folder biblioteki wraz z tożsamością woluminu i ścieżką względną.</summary>
Public NotInheritable Class LokalizacjaBiblioteki
    Public Property IdLokalizacji As String = Guid.NewGuid().ToString("N")
    Public Property IdWoluminu As String = ""
    Public Property NumerSeryjny As Long?
    Public Property NazwaWoluminu As String = ""
    Public Property SciezkaWzgledna As String = ""
    Public Property OstatniaSciezka As String = ""
    Public Property OstatniSkanUtc As DateTime?
    Public Property Stan As StanLokalizacji = StanLokalizacji.Dostepna
    Public Property CzyGlownyFolderPobierania As Boolean
End Class

''' <summary>Normalizacja ścieżek, deduplikacja zagnieżdżonych korzeni oraz rozpoznawanie woluminów.</summary>
Public NotInheritable Class ZarzadcaLokalizacji

    Private ReadOnly _dostawca As IDostawcaWoluminow

    Public Sub New(Optional dostawca As IDostawcaWoluminow = Nothing)
        _dostawca = If(dostawca, New DostawcaWoluminowSystemowy())
    End Sub

    ''' <summary>Zwraca pełną ścieżkę bez końcowego separatora (z zachowaniem separatora dla korzenia dysku np. C:\).</summary>
    Public Shared Function NormalizujSciezke(sciezka As String) As String
        If String.IsNullOrWhiteSpace(sciezka) Then Return ""
        Dim pelna = Path.GetFullPath(sciezka.Trim())
        Dim korzen = Path.GetPathRoot(pelna)
        If Not String.IsNullOrEmpty(korzen) AndAlso String.Equals(pelna, korzen, StringComparison.OrdinalIgnoreCase) Then
            Return korzen
        End If
        Return Path.TrimEndingDirectorySeparator(pelna)
    End Function

    ''' <summary>Sprawdza, czy <paramref name="kandydat"/> jest równy <paramref name="rodzic"/> lub leży wewnątrz niego z zachowaniem granic katalogów.</summary>
    Public Shared Function CzyZagniezdzona(kandydat As String, rodzic As String) As Boolean
        Dim k = NormalizujSciezke(kandydat)
        Dim r = NormalizujSciezke(rodzic)
        If k = "" OrElse r = "" Then Return False
        Dim porownanie = If(OperatingSystem.IsWindows(), StringComparison.OrdinalIgnoreCase, StringComparison.Ordinal)
        If String.Equals(k, r, porownanie) Then Return True
        Dim prefiks = If(r.EndsWith(Path.DirectorySeparatorChar), r, r & Path.DirectorySeparatorChar)
        Return k.StartsWith(prefiks, porownanie)
    End Function

    ''' <summary>Usuwa ścieżki podrzędne zawarte w innych wskazanych korzeniach oraz duplikaty.</summary>
    Public Shared Function UsunNakladajaceSieSciezki(sciezki As IEnumerable(Of String)) As List(Of String)
        Dim wynik As New List(Of String)()
        If sciezki Is Nothing Then Return wynik

        Dim unikalne As New List(Of String)()
        Dim porownanie = If(OperatingSystem.IsWindows(), StringComparison.OrdinalIgnoreCase, StringComparison.Ordinal)
        For Each s In sciezki
            Dim z = NormalizujSciezke(s)
            If z = "" Then Continue For
            If Not unikalne.Any(Function(u) String.Equals(u, z, porownanie)) Then
                unikalne.Add(z)
            End If
        Next

        ' Sortowanie od najkrótszej ścieżki gwarantuje, że rodzic zostanie sprawdzony przed dzieckiem.
        unikalne.Sort(Function(a, b) a.Length.CompareTo(b.Length))
        For Each s In unikalne
            If Not wynik.Any(Function(r) CzyZagniezdzona(s, r)) Then
                wynik.Add(s)
            End If
        Next
        Return wynik
    End Function

    ''' <summary>Tworzy nową lokalizację biblioteki dla wskazanego folderu.</summary>
    Public Function UtworzLokalizacje(sciezka As String, Optional czyGlownyFolderPobierania As Boolean = False) As LokalizacjaBiblioteki
        Dim z = NormalizujSciezke(sciezka)
        If z = "" Then Throw New ArgumentException("Ścieżka lokalizacji nie może być pusta.", NameOf(sciezka))

        Dim info = _dostawca.PobierzInformacjeDlaSciezki(z)
        Dim korzen = If(info IsNot Nothing AndAlso info.SciezkaKorzenia <> "", info.SciezkaKorzenia, NormalizujSciezke(Path.GetPathRoot(z)))
        Dim wzgledna = ObliczSciezkeWzglednaOdKorzenia(korzen, z)

        Return New LokalizacjaBiblioteki With {
            .IdLokalizacji = Guid.NewGuid().ToString("N"),
            .IdWoluminu = If(info?.IdWoluminu, ""),
            .NumerSeryjny = info?.NumerSeryjny,
            .NazwaWoluminu = If(info?.NazwaWoluminu, ""),
            .SciezkaWzgledna = wzgledna,
            .OstatniaSciezka = z,
            .Stan = StanLokalizacji.Dostepna,
            .CzyGlownyFolderPobierania = czyGlownyFolderPobierania
        }
    End Function

    ''' <summary>Oblicza ścieżkę pliku względną do lokalizacji biblioteki.</summary>
    Public Shared Function SciezkaWzglednaDlaPliku(lokalizacja As LokalizacjaBiblioteki, pelnaSciezkaPliku As String) As String
        If lokalizacja Is Nothing Then Throw New ArgumentNullException(NameOf(lokalizacja))
        Dim baza = NormalizujSciezke(lokalizacja.OstatniaSciezka)
        Dim plik = NormalizujSciezke(pelnaSciezkaPliku)
        If baza = "" OrElse plik = "" Then Return ""
        If Not CzyZagniezdzona(plik, baza) Then
            Throw New ArgumentException("Plik nie znajduje się w obrębie wskazanej lokalizacji.", NameOf(pelnaSciezkaPliku))
        End If
        Return Path.GetRelativePath(baza, plik)
    End Function

    ''' <summary>Odtwarza pełną ścieżkę pliku na podstawie aktualnej lokalizacji i ścieżki względnej.</summary>
    Public Shared Function PelnaSciezkaDlaPliku(lokalizacja As LokalizacjaBiblioteki, sciezkaWzglednaPliku As String) As String
        If lokalizacja Is Nothing Then Throw New ArgumentNullException(NameOf(lokalizacja))
        If String.IsNullOrWhiteSpace(lokalizacja.OstatniaSciezka) Then Return ""
        If String.IsNullOrWhiteSpace(sciezkaWzglednaPliku) OrElse sciezkaWzglednaPliku = "." Then
            Return NormalizujSciezke(lokalizacja.OstatniaSciezka)
        End If
        Return NormalizujSciezke(Path.Combine(lokalizacja.OstatniaSciezka, sciezkaWzglednaPliku))
    End Function

    ''' <summary>
    ''' Dopasowuje zapamiętaną lokalizację do aktualnie podłączonych woluminów.
    ''' Rozpoznaje zmianę litery tego samego woluminu po IdWoluminu i zapobiega utożsamieniu innego dysku pod tą samą literą.
    ''' </summary>
    Public Function OdswiezStanLokalizacji(lokalizacja As LokalizacjaBiblioteki,
                                           Optional sprawdzIstnienieKatalogu As Func(Of String, Boolean) = Nothing) As StanLokalizacji
        If lokalizacja Is Nothing Then Throw New ArgumentNullException(NameOf(lokalizacja))
        Dim istniejeKatalog = If(sprawdzIstnienieKatalogu, New Func(Of String, Boolean)(AddressOf Directory.Exists))

        Dim dostepne = _dostawca.PobierzDostepneWoluminy()
        Dim infoPodOstatnia = If(String.IsNullOrWhiteSpace(lokalizacja.OstatniaSciezka), Nothing, _dostawca.PobierzInformacjeDlaSciezki(lokalizacja.OstatniaSciezka))

        ' 1. Najpierw sprawdzamy jednoznaczną tożsamość woluminu po IdWoluminu (GUID).
        If Not String.IsNullOrWhiteSpace(lokalizacja.IdWoluminu) Then
            Dim dopasowanyWolumin = dostepne.FirstOrDefault(
                Function(w) Not String.IsNullOrWhiteSpace(w.IdWoluminu) AndAlso
                            String.Equals(w.IdWoluminu, lokalizacja.IdWoluminu, StringComparison.OrdinalIgnoreCase))

            If dopasowanyWolumin IsNot Nothing Then
                Dim docelowa = ZbudujSciezkeNaWoluminie(dopasowanyWolumin.SciezkaKorzenia, lokalizacja.SciezkaWzgledna)
                lokalizacja.OstatniaSciezka = docelowa
                If Not String.IsNullOrWhiteSpace(dopasowanyWolumin.NazwaWoluminu) Then
                    lokalizacja.NazwaWoluminu = dopasowanyWolumin.NazwaWoluminu
                End If
                lokalizacja.Stan = If(istniejeKatalog(docelowa), StanLokalizacji.Dostepna, StanLokalizacji.Niedostepna)
                Return lokalizacja.Stan
            End If

            ' Znany wolumin (ma IdWoluminu) nie jest zamontowany. Sprawdzamy, czy pod starą literą nie siedzi inny dysk.
            If infoPodOstatnia IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(infoPodOstatnia.IdWoluminu) AndAlso
               Not String.Equals(infoPodOstatnia.IdWoluminu, lokalizacja.IdWoluminu, StringComparison.OrdinalIgnoreCase) Then
                lokalizacja.Stan = StanLokalizacji.Odlaczona
                Return lokalizacja.Stan
            End If

            lokalizacja.Stan = StanLokalizacji.Odlaczona
            Return lokalizacja.Stan
        End If

        ' 2. Gdy brak IdWoluminu (np. udział sieciowy UNC albo środowisko bez GUID woluminu):
        If infoPodOstatnia Is Nothing Then
            lokalizacja.Stan = StanLokalizacji.Odlaczona
            Return lokalizacja.Stan
        End If

        If lokalizacja.NumerSeryjny.HasValue AndAlso infoPodOstatnia.NumerSeryjny.HasValue AndAlso
           lokalizacja.NumerSeryjny.Value <> infoPodOstatnia.NumerSeryjny.Value Then
            lokalizacja.Stan = StanLokalizacji.WymagaPotwierdzenia
            Return lokalizacja.Stan
        End If

        lokalizacja.Stan = If(istniejeKatalog(lokalizacja.OstatniaSciezka), StanLokalizacji.Dostepna, StanLokalizacji.Niedostepna)
        Return lokalizacja.Stan
    End Function

    Private Shared Function ObliczSciezkeWzglednaOdKorzenia(korzen As String, pelna As String) As String
        If String.IsNullOrWhiteSpace(korzen) Then Return pelna
        Dim zKorzen = NormalizujSciezke(korzen)
        Dim porownanie = If(OperatingSystem.IsWindows(), StringComparison.OrdinalIgnoreCase, StringComparison.Ordinal)
        If String.Equals(zKorzen, pelna, porownanie) Then Return "."
        If CzyZagniezdzona(pelna, zKorzen) Then
            Return Path.GetRelativePath(zKorzen, pelna)
        End If
        Return pelna
    End Function

    Private Shared Function ZbudujSciezkeNaWoluminie(korzenWoluminu As String, sciezkaWzgledna As String) As String
        If String.IsNullOrWhiteSpace(sciezkaWzgledna) OrElse sciezkaWzgledna = "." Then
            Return NormalizujSciezke(korzenWoluminu)
        End If
        Return NormalizujSciezke(Path.Combine(korzenWoluminu, sciezkaWzgledna))
    End Function

End Class
