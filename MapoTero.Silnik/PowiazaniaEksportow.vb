'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Serialization
Imports System.Threading
Imports MapoTero.Core

''' <summary>Trwały wpis relacji wiele-do-wielu między gotowym wynikiem eksportu a sesjami źródłowymi.</summary>
Public NotInheritable Class PowiazanieEksportu
    Public Property IdPowiazania As String = Guid.NewGuid().ToString("N")
    Public Property IdOperacji As String = ""
    Public Property SciezkaWyniku As String = ""
    Public Property Format As String = ""
    Public Property RozmiarWynikuBajty As Long
    Public Property ModyfikacjaWynikuUtc As DateTime
    Public Property FolderySesjiZrodlowych As New List(Of String)()
    Public Property Status As StatusPowiazaniaEksportu = StatusPowiazaniaEksportu.Automatyczne
    Public Property DataUtworzeniaUtc As DateTime = DateTime.UtcNow

    ''' <summary>Wynik weryfikacji na dysku podczas odczytu (niezapisywany w JSON).</summary>
    <JsonIgnore>
    Public Property CzyPlikWynikuIstnieje As Boolean = True

    ''' <summary>Czy plik wynikowy istnieje i zgadza się z zarejestrowanym rozmiarem oraz czasem modyfikacji.</summary>
    <JsonIgnore>
    Public Property CzyPlikAktualny As Boolean = True
End Class

''' <summary>
''' Rejestr powiązań eksportów z sesjami przechowywany w trwałej konfiguracji biblioteki (powiazania.json).
''' </summary>
Public NotInheritable Class RejestrPowiazanEksportow

    Private Shared ReadOnly OpcjeJson As New JsonSerializerOptions With {.WriteIndented = True}
    Private ReadOnly _sciezkaPliku As String
    ' Muteks nazwany ścieżką pliku, a nie SyncLock na obiekcie: okno biblioteki i eksport mają osobne rejestry,
    ' a CLI i druga instancja osobne procesy - każdy zapis nadpisuje cały plik, więc gubiłyby nawzajem swoje wpisy.
    Private ReadOnly _nazwaMuteksu As String

    ''' <summary>Globalny punkt rejestracji udanych eksportów (ustawiany przy starcie aplikacji; opcjonalny).</summary>
    Public Shared Property DomyslnyRejestr As RejestrPowiazanEksportow

    Public Sub New(folderKonfiguracjiBiblioteki As String)
        If String.IsNullOrWhiteSpace(folderKonfiguracjiBiblioteki) Then
            Throw New ArgumentException("Folder konfiguracji nie może być pusty.", NameOf(folderKonfiguracjiBiblioteki))
        End If
        _sciezkaPliku = Path.Combine(ZarzadcaLokalizacji.NormalizujSciezke(folderKonfiguracjiBiblioteki), "powiazania.json")
        _nazwaMuteksu = "MapoTero_Powiazania_" & Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(_sciezkaPliku.ToLowerInvariant())))
    End Sub

    Public Function WczytajWszystkie() As List(Of PowiazanieEksportu)
        Try
            Dim lista As List(Of PowiazanieEksportu) = Nothing
            PodBlokada(Sub() lista = Odczytaj())
            Return lista
        Catch
            Return New List(Of PowiazanieEksportu)()
        End Try
    End Function

    Private Function Odczytaj() As List(Of PowiazanieEksportu)
        If Not File.Exists(_sciezkaPliku) Then Return New List(Of PowiazanieEksportu)()
        Dim lista = JsonSerializer.Deserialize(Of List(Of PowiazanieEksportu))(File.ReadAllText(_sciezkaPliku))
        Return If(lista, New List(Of PowiazanieEksportu)())
    End Function

    ''' <summary>
    ''' Odczyt przed zapisem całego pliku. Błąd dostępu przerywa zapis, bo pusta lista skasowałaby wszystkie powiązania;
    ''' plik nieczytelny jako JSON jest najpierw odkładany do kopii.
    ''' </summary>
    Private Function OdczytajDoZmiany() As List(Of PowiazanieEksportu)
        Try
            Return Odczytaj()
        Catch ex As JsonException
            Dim kopia = Path.Combine(Path.GetDirectoryName(_sciezkaPliku),
                                     $"powiazania.uszkodzony-{DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture)}.json")
            File.Move(_sciezkaPliku, kopia)
            Return New List(Of PowiazanieEksportu)()
        End Try
    End Function

    Private Sub PodBlokada(akcja As Action)
        Using mtx As New Mutex(False, _nazwaMuteksu)
            Dim przejeto As Boolean
            Try
                przejeto = mtx.WaitOne(TimeSpan.FromSeconds(5))
            Catch ex As AbandonedMutexException
                przejeto = True
            End Try
            If Not przejeto Then Throw New IOException("Rejestr powiązań map jest zajęty przez inną operację programu. Spróbuj ponownie za chwilę.")
            Try
                akcja()
            Finally
                mtx.ReleaseMutex()
            End Try
        End Using
    End Sub

    ''' <summary>Tworzy lub aktualizuje ręczne powiązanie gotowej mapy z jedną lub wieloma sesjami.</summary>
    Public Function ZapiszRecznePowiazanie(sciezkaWyniku As String,
                                           format As String,
                                           folderySesji As IEnumerable(Of String)) As PowiazanieEksportu
        Return ZapiszWpis(sciezkaWyniku, format, folderySesji, StatusPowiazaniaEksportu.Reczne)
    End Function

    ''' <summary>Usuwa powiązanie dla wskazanego pliku wynikowego.</summary>
    Public Sub UsunPowiazanieDlaWyniku(sciezkaWyniku As String)
        Dim zWynik = ZarzadcaLokalizacji.NormalizujSciezke(sciezkaWyniku)
        PodBlokada(
            Sub()
                Dim lista = OdczytajDoZmiany()
                lista.RemoveAll(Function(p) String.Equals(ZarzadcaLokalizacji.NormalizujSciezke(p.SciezkaWyniku), zWynik, StringComparison.OrdinalIgnoreCase))
                ZapiszListe(lista)
            End Sub)
    End Sub

    ''' <summary>
    ''' Rejestruje wynik po udanym zatwierdzeniu eksportu. Błąd zapisu rejestru nie przerywa ani nie unieważnia mapy.
    ''' </summary>
    Public Function SprobujZarejestrowacUdanyEksport(sciezkaWyniku As String,
                                                     format As String,
                                                     folderySesji As IEnumerable(Of String),
                                                     Optional idOperacji As String = "") As Boolean
        Try
            If String.IsNullOrWhiteSpace(sciezkaWyniku) OrElse Not File.Exists(sciezkaWyniku) Then Return False
            ZapiszWpis(sciezkaWyniku, format, folderySesji, StatusPowiazaniaEksportu.Automatyczne, idOperacji)
            Return True
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Bezpieczna globalna rejestracja dla dowolnej ścieżki eksportu w Silniku lub CLI.</summary>
    Public Shared Sub ZarejestrujGlobalnieJesliDostepny(sciezkaWyniku As String,
                                                        format As String,
                                                        ParamArray folderySesji As String())
        Dim r = DomyslnyRejestr
        If r Is Nothing Then Return
        r.SprobujZarejestrowacUdanyEksport(sciezkaWyniku, format, folderySesji)
    End Sub

    ''' <summary>Bezpieczna globalna rejestracja wielu wyników jednej operacji (ze wspólnym identyfikatorem operacji).</summary>
    Public Shared Sub ZarejestrujOperacjeGlobalnie(sciezkiWynikow As IEnumerable(Of String),
                                                   format As String,
                                                   idOperacji As String,
                                                   ParamArray folderySesji As String())
        Dim r = DomyslnyRejestr
        If r Is Nothing OrElse sciezkiWynikow Is Nothing Then Return
        Dim op = If(String.IsNullOrWhiteSpace(idOperacji), Guid.NewGuid().ToString("N"), idOperacji)
        For Each sciezka In sciezkiWynikow
            r.SprobujZarejestrowacUdanyEksport(sciezka, format, folderySesji, op)
        Next
    End Sub

    ''' <summary>Zwraca powiązanie dla wyniku wraz z weryfikacją, czy plik istnieje i nie został podmieniony od czasu rejestracji.</summary>
    Public Function PobierzDlaWyniku(sciezkaWyniku As String) As PowiazanieEksportu
        Dim zWynik = ZarzadcaLokalizacji.NormalizujSciezke(sciezkaWyniku)
        Dim wpis = WczytajWszystkie().FirstOrDefault(
            Function(p) String.Equals(ZarzadcaLokalizacji.NormalizujSciezke(p.SciezkaWyniku), zWynik, StringComparison.OrdinalIgnoreCase))
        If wpis Is Nothing Then Return Nothing
        Return ZweryfikujWpis(wpis)
    End Function

    ''' <summary>Zwraca listę wyników powiązanych z podanym folderem sesji wraz z weryfikacją istnienia i aktualności plików wynikowych.</summary>
    Public Function PobierzDlaSesji(folderSesji As String) As List(Of PowiazanieEksportu)
        Dim zSesja = ZarzadcaLokalizacji.NormalizujSciezke(folderSesji)
        Return WczytajWszystkie() _
            .Where(Function(p) p.FolderySesjiZrodlowych.Any(Function(s) String.Equals(ZarzadcaLokalizacji.NormalizujSciezke(s), zSesja, StringComparison.OrdinalIgnoreCase))) _
            .Select(AddressOf ZweryfikujWpis) _
            .ToList()
    End Function

    Private Shared Function ZweryfikujWpis(wpis As PowiazanieEksportu) As PowiazanieEksportu
        If wpis Is Nothing Then Return Nothing
        Dim zWynik = ZarzadcaLokalizacji.NormalizujSciezke(wpis.SciezkaWyniku)
        If File.Exists(zWynik) Then
            wpis.CzyPlikWynikuIstnieje = True
            Dim fi As New FileInfo(zWynik)
            If fi.Length <> wpis.RozmiarWynikuBajty OrElse fi.LastWriteTimeUtc <> wpis.ModyfikacjaWynikuUtc Then
                wpis.CzyPlikAktualny = False
                wpis.Status = StatusPowiazaniaEksportu.Niepotwierdzone
            Else
                wpis.CzyPlikAktualny = True
                If wpis.FolderySesjiZrodlowych.Count > 0 AndAlso Not wpis.FolderySesjiZrodlowych.All(AddressOf Directory.Exists) Then
                    wpis.Status = StatusPowiazaniaEksportu.SesjaNiedostepna
                End If
            End If
        Else
            wpis.CzyPlikWynikuIstnieje = False
            wpis.CzyPlikAktualny = False
            wpis.Status = StatusPowiazaniaEksportu.Niepotwierdzone
        End If
        Return wpis
    End Function

    Private Function ZapiszWpis(sciezkaWyniku As String,
                                format As String,
                                folderySesji As IEnumerable(Of String),
                                status As StatusPowiazaniaEksportu,
                                Optional idOperacji As String = "") As PowiazanieEksportu
        Dim zWynik = ZarzadcaLokalizacji.NormalizujSciezke(sciezkaWyniku)
        Dim fi As New FileInfo(zWynik)
        Dim sesje = If(folderySesji, Enumerable.Empty(Of String)()) _
            .Where(Function(s) Not String.IsNullOrWhiteSpace(s)) _
            .Select(AddressOf ZarzadcaLokalizacji.NormalizujSciezke) _
            .Distinct(StringComparer.OrdinalIgnoreCase) _
            .ToList()

        Dim wpis As New PowiazanieEksportu With {
            .IdPowiazania = Guid.NewGuid().ToString("N"),
            .IdOperacji = If(idOperacji, ""),
            .SciezkaWyniku = zWynik,
            .Format = If(format, ""),
            .RozmiarWynikuBajty = If(fi.Exists, fi.Length, 0L),
            .ModyfikacjaWynikuUtc = If(fi.Exists, fi.LastWriteTimeUtc, DateTime.UtcNow),
            .FolderySesjiZrodlowych = sesje,
            .Status = status,
            .DataUtworzeniaUtc = DateTime.UtcNow
        }

        PodBlokada(
            Sub()
                Dim lista = OdczytajDoZmiany()
                lista.RemoveAll(Function(p) String.Equals(ZarzadcaLokalizacji.NormalizujSciezke(p.SciezkaWyniku), zWynik, StringComparison.OrdinalIgnoreCase))
                lista.Add(wpis)
                ZapiszListe(lista)
            End Sub)

        Return wpis
    End Function

    Private Sub ZapiszListe(lista As List(Of PowiazanieEksportu))
        Dim dir = Path.GetDirectoryName(_sciezkaPliku)
        If Not String.IsNullOrEmpty(dir) Then Directory.CreateDirectory(dir)
        ZapisAtomowy.Bajty(_sciezkaPliku, JsonSerializer.SerializeToUtf8Bytes(lista, OpcjeJson))
    End Sub

End Class
