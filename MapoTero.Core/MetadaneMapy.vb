'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq

''' <summary>
''' Opis mapy zapisywany w plikach eksportu (MBTiles, KMZ, OruxMaps): nazwa z datą pobrania, źródło danych
''' i opis warstw - na telefonie z kilkunastoma mapami pozwala odróżnić np. ortofotomapy pobrane w różnych latach.
''' </summary>
Public Class MetadaneMapy

    ''' <summary>Nazwa zbioru map i warstwa (np. "ortofotomapa Raster").</summary>
    Public Property Tytul As String = ""
    ''' <summary>Data pobrania segmentów (Nothing - nieznana, np. sesja z poprzednich wersji programu).</summary>
    Public Property DataPobrania As Date?
    ''' <summary>Źródła danych (instytucje lub serwery) wszystkich warstw mapy.</summary>
    Public ReadOnly Property Zrodla As New List(Of String)
    ''' <summary>Opisy warstw (zbiór map i warstwa) - pierwsza warstwa podkładowa, kolejne nakładane na nią.</summary>
    Public ReadOnly Property Warstwy As New List(Of String)

    ''' <summary>Data w formacie zapisywanym w conf.txt (rrrr-mm-dd).</summary>
    Public Shared Function TekstDaty(data As Date) As String
        Return data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Data z conf.txt (rrrr-mm-dd); Nothing, gdy pole jest puste lub niepoprawne.</summary>
    Public Shared Function DataZTekstu(tekst As String) As Date?
        Dim d As Date
        If Date.TryParseExact(If(tekst, "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, d) Then Return d
        Return Nothing
    End Function

    ''' <summary>Dodaje źródło (bez powtórzeń).</summary>
    Public Sub DodajZrodlo(zrodlo As String)
        If String.IsNullOrWhiteSpace(zrodlo) Then Exit Sub
        For Each z In Zrodla
            If String.Equals(z, zrodlo, StringComparison.OrdinalIgnoreCase) Then Exit Sub
        Next
        Zrodla.Add(zrodlo)
    End Sub

    ''' <summary>Nazwa mapy widoczna w aplikacji: tytuł i data pobrania, np. "ortofotomapa Raster (2026-10-19)".</summary>
    Public ReadOnly Property Nazwa As String
        Get
            Dim t As String = If(Tytul.Trim() = "", "Mapa MapoTero", Tytul.Trim())
            If DataPobrania.HasValue Then t &= " (" & TekstDaty(DataPobrania.Value) & ")"
            Return t
        End Get
    End Property

    ''' <summary>Źródła danych w jednym wierszu, np. "Źródło: Główny Urząd Geodezji i Kartografii (geoportal.gov.pl)".</summary>
    Public ReadOnly Property Atrybucja As String
        Get
            If Zrodla.Count = 0 Then Return ""
            Return If(Zrodla.Count = 1, "Źródło: ", "Źródła: ") & String.Join("; ", Zrodla)
        End Get
    End Property

    ''' <summary>Pełny opis mapy: warstwy, data pobrania, źródła i program.</summary>
    Public ReadOnly Property Opis As String
        Get
            Dim cz As New List(Of String)
            If Warstwy.Count = 1 Then
                cz.Add("Warstwa: " & Warstwy(0))
            ElseIf Warstwy.Count > 1 Then
                cz.Add("Warstwy (od dołu): " & String.Join(" + ", Warstwy))
            End If
            cz.Add("Data pobrania: " & If(DataPobrania.HasValue, TekstDaty(DataPobrania.Value), "nieznana"))
            If Atrybucja <> "" Then cz.Add(Atrybucja)
            cz.Add("Mapa utworzona programem MapoTero")
            Return String.Join(". ", cz) & "."
        End Get
    End Property

    ''' <summary>Nazwy parametrów adresu, których wartość jest kluczem, tokenem albo hasłem.</summary>
    Private Const NazwaParametruZSekretem As String =
        "(?:[\w.\-]*(?:key|token|secret|signature|password|passwd|pwd|haslo|hasło|klucz)|pass|auth|sig|app_id|app_code|client_id)"

    ''' <summary>
    ''' Klucze i hasła występujące w adresie: wartości parametrów, hasło sprzed znaku @ i długie losowe człony ścieżki.
    ''' Serwery powtarzają je w treści błędów bez nazwy parametru, więc samo maskowanie adresów ich nie usuwa.
    ''' </summary>
    Public Shared Function SekretyZAdresu(adres As String) As List(Of String)
        Dim wynik As New HashSet(Of String)(StringComparer.Ordinal)
        If String.IsNullOrWhiteSpace(adres) Then Return wynik.ToList()
        Dim dodaj = Sub(wartosc As String)
                        For Each w In {wartosc, Uri.UnescapeDataString(wartosc), Uri.UnescapeDataString(wartosc.Replace("+"c, " "c))}
                            If w.Trim().Length >= 4 Then wynik.Add(w)
                        Next
                    End Sub
        For Each m As System.Text.RegularExpressions.Match In System.Text.RegularExpressions.Regex.Matches(
            adres, "[?&]" & NazwaParametruZSekretem & "=([^&#\s]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            dodaj(m.Groups(1).Value)
        Next
        Dim logowanie = System.Text.RegularExpressions.Regex.Match(adres, "://[^:@/\s]+:([^@/\s]+)@")
        If logowanie.Success Then dodaj(logowanie.Groups(1).Value)
        Dim sciezka = System.Text.RegularExpressions.Regex.Match(adres, "://[^/?#]+(/[^?#]*)")
        If sciezka.Success Then
            For Each czlon In sciezka.Groups(1).Value.Split("/"c)
                If czlon.Length >= 20 AndAlso czlon.Any(AddressOf Char.IsDigit) AndAlso czlon.Any(AddressOf Char.IsLetter) AndAlso
                   czlon.All(Function(c) Char.IsLetterOrDigit(c) OrElse c = "-"c OrElse c = "_"c) Then dodaj(czlon)
            Next
        End If
        Return wynik.ToList()
    End Function

    ''' <summary>Zastępuje podane teksty (najdłuższe najpierw) znakiem zastępczym, bez rozróżniania wielkości liter.</summary>
    Public Shared Function UkryjTeksty(tekst As String, ukrywane As IEnumerable(Of String), Optional zastepczy As String = "***") As String
        If String.IsNullOrEmpty(tekst) OrElse ukrywane Is Nothing Then Return If(tekst, "")
        For Each u In ukrywane.Where(Function(x) Not String.IsNullOrWhiteSpace(x)).OrderByDescending(Function(x) x.Length)
            tekst = tekst.Replace(u, zastepczy, StringComparison.OrdinalIgnoreCase)
        Next
        Return tekst
    End Function

    ''' <summary>Maskuje klucze API i tokeny w adresie URL przed zapisaniem do logów lub raportów błędów.</summary>
    Public Shared Function MaskujSekrety(adres As String) As String
        If String.IsNullOrWhiteSpace(adres) Then Return ""
        Dim wynik As String = System.Text.RegularExpressions.Regex.Replace(
            adres,
            "([?&]" & NazwaParametruZSekretem & "=)([^&\s]+)",
            "$1***",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase)
        wynik = System.Text.RegularExpressions.Regex.Replace(
            wynik,
            "(https?://[^:@/\s]+:)([^@/\s]+)(@)",
            "$1***$3",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase)
        Return wynik
    End Function

    ''' <summary>
    ''' Krótki opis źródła danych do umieszczenia w opisie mapy (np. Copyright w KMZ/MBTiles).
    ''' Dla polskich urzędów zwraca nazwę instytucji, dla OSM - wymagane uznanie autorstwa,
    ''' a dla pozostałych - nazwa serwera. Pusty tekst, gdy adres jest pusty.
    ''' </summary>
    Public Shared Function ZrodloDanych(adres As String) As String
        Return ZrodloDanych(adres, Nothing)
    End Function

    ''' <summary>Zwraca jawny tekst atrybucji jeśli podano, a w przeciwnym razie wyprowadza go z adresu serwera.</summary>
    Public Shared Function ZrodloDanych(adres As String, atrybucja As String) As String
        If Not String.IsNullOrWhiteSpace(atrybucja) Then Return atrybucja.Trim()
        Dim host As String = Serwer(adres)
        If host = "" Then Return ""
        Dim h As String = host.ToLowerInvariant()
        If CzyDomenaLubSubdomena(h, "geoportal.gov.pl") OrElse CzyDomenaLubSubdomena(h, "gugik.gov.pl") Then
            Return "Główny Urząd Geodezji i Kartografii (geoportal.gov.pl)"
        ElseIf CzyDomenaLubSubdomena(h, "gdos.gov.pl") Then
            Return "Generalna Dyrekcja Ochrony Środowiska"
        ElseIf CzyDomenaLubSubdomena(h, "pgi.gov.pl") Then
            Return "Państwowy Instytut Geologiczny - PIB"
        ElseIf CzyDomenaLubSubdomena(h, "lasy.gov.pl") Then
            Return "Bank Danych o Lasach"
        ElseIf CzyDomenaLubSubdomena(h, "zabytek.gov.pl") Then
            Return "Narodowy Instytut Dziedzictwa"
        ElseIf CzyDomenaLubSubdomena(h, "waymarkedtrails.org") Then
            Return "Waymarked Trails / © autorzy OpenStreetMap"
        ElseIf CzyDomenaLubSubdomena(h, "openstreetmap.pl") OrElse CzyDomenaLubSubdomena(h, "osmapa.pl") Then
            Return "OSMapa.pl / © autorzy OpenStreetMap"
        ElseIf CzyDomenaLubSubdomena(h, "ump.waw.pl") Then
            Return "© UMP-pcPL"
        ElseIf CzyDomenaLubSubdomena(h, "terrestris.de") OrElse h.Contains("openstreetmap") Then
            Return "© autorzy OpenStreetMap"
        ElseIf CzyDomenaLubSubdomena(h, "cenagis.edu.pl") Then
            Return "pastmaps.cenagis.edu.pl"
        End If
        Return host
    End Function

    Private Shared Function CzyDomenaLubSubdomena(host As String, domena As String) As Boolean
        Return host.Equals(domena, StringComparison.Ordinal) OrElse host.EndsWith("." & domena, StringComparison.Ordinal)
    End Function

    ''' <summary>Nazwa serwera z adresu (bez protokołu, portu i ścieżki).</summary>
    Public Shared Function Serwer(adres As String) As String
        Dim a As String = If(adres, "").Trim().Trim(""""c)
        If a = "" Then Return ""
        Dim i As Integer = a.IndexOf("://", StringComparison.Ordinal)
        If i >= 0 Then a = a.Substring(i + 3)
        For Each znak In {"/"c, "?"c, ":"c}
            Dim j As Integer = a.IndexOf(znak)
            If j >= 0 Then a = a.Substring(0, j)
        Next
        Return a
    End Function

End Class
