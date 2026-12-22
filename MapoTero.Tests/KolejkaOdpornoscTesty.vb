'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

''' <summary>Kolejka zadań: druga instancja programu, przerwania, uszkodzone dane i zmiany zadań w trakcie pracy.</summary>
Public Class KolejkaOdpornoscTesty
    Implements IDisposable

    Private ReadOnly _folder As String = Path.Combine(Path.GetTempPath(), "MapoTero_KolejkaOdpornosc_" & Guid.NewGuid().ToString("N"))
    Private ReadOnly _baza As String

    Public Sub New()
        Directory.CreateDirectory(_folder)
        _baza = MagazynKolejki.DomyslnaSciezka(_folder)
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        Try
            Directory.Delete(_folder, recursive:=True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
        End Try
    End Sub

    Private Function UtworzSesje(nazwa As String) As String
        Dim sesja = Path.Combine(_folder, nazwa)
        Directory.CreateDirectory(sesja)
        For w = 1 To 2
            For k = 1 To 2
                Using bmp As New Bitmap(256, 256, PixelFormat.Format24bppRgb)
                    bmp.Save(Path.Combine(sesja, $"_{w:D2}_{k:D2}.jpg"), ImageFormat.Jpeg)
                End Using
            Next
        Next
        Return sesja
    End Function

    Private Function Zadanie(nazwa As String, sesja As String) As DefinicjaZadaniaKolejki
        Dim z As New DefinicjaZadaniaKolejki With {
            .Nazwa = nazwa, .RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje, .FolderSesji = sesja,
            .Obszar = New ParametryObszaruKolejki With {
                .KodEpsg = 2180, .XDol = 487000, .XGora = 487512, .YLewy = 637000, .YPrawy = 637512,
                .PikselMetry = 1.0, .BokSegmentuPiksele = 256, .NumeracjaTekst = "y_x"}
        }
        z.Eksport.NazwaMapy = nazwa
        z.Eksport.PlikDocelowy = Path.Combine(_folder, "wynik", nazwa & ".mbtiles")
        Return z
    End Function

    Private Shared Function ZapiszWynikTestowy(def As DefinicjaZadaniaKolejki) As String()
        File.WriteAllText(def.Eksport.PlikDocelowy, "ok")
        Return {def.Eksport.PlikDocelowy}
    End Function

    Private Sub WykonajSql(sql As String)
        Using pol As New SQLiteConnection($"Data Source={_baza};Version=3;Pooling=False;")
            pol.Open()
            Using cmd = pol.CreateCommand()
                cmd.CommandText = sql
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    ''' <summary>Uruchamia akcję w chwili, gdy zadanie jest eksportowane przez działający wykonawca.</summary>
    Private Async Function WTrakcieEksportu(magazyn As MagazynKolejki, akcja As Action) As Task
        Using rozpoczeto As New ManualResetEventSlim(False), dokoncz As New ManualResetEventSlim(False)
            Dim wykonawca As New WykonawcaKolejki(magazyn,
                Function(def, postep, ct)
                    rozpoczeto.Set()
                    dokoncz.Wait(TimeSpan.FromSeconds(30))
                    Return ZapiszWynikTestowy(def)
                End Function)
            Dim przebieg = wykonawca.UruchomAsync()
            Try
                Assert.True(rozpoczeto.Wait(TimeSpan.FromSeconds(30)))
                akcja()
            Finally
                dokoncz.Set()
            End Try
            Await przebieg
        End Using
    End Function

    <Fact>
    Public Async Function DrugaInstancja_NieZmieniaStanuZadaniaWykonywanegoPrzezPierwsza() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim z = Zadanie("A", UtworzSesje("a"))
        magazyn.Dodaj(z)

        Await WTrakcieEksportu(magazyn,
            Sub()
                Dim drugi As New MagazynKolejki(_baza)
                Assert.Equal(StanZadaniaKolejki.Eksport, drugi.Pobierz(z.Id).Stan)
            End Sub)
        Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(z.Id).Stan)
    End Function

    <Fact>
    Public Async Function DrugaInstancja_NieAnulujeZadaniaWykonywanegoPrzezPierwsza() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim z = Zadanie("A", UtworzSesje("a"))
        magazyn.Dodaj(z)
        Dim obcyWykonawca As New WykonawcaKolejki(New MagazynKolejki(_baza))

        Await WTrakcieEksportu(magazyn,
            Sub()
                Assert.False(obcyWykonawca.AnulujZadanie(z.Id))
                Assert.Equal(StanZadaniaKolejki.Eksport, magazyn.Pobierz(z.Id).Stan)
            End Sub)
    End Function

    <Fact>
    Public Async Function ZmianaIUsuniecieWTrakciePracy_NieCofajaStanuZadania() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim z = Zadanie("A", UtworzSesje("a"))
        magazyn.Dodaj(z)
        Dim otwarteWOknieEdycji = magazyn.Pobierz(z.Id)
        otwarteWOknieEdycji.Nazwa = "Zmieniona"

        Await WTrakcieEksportu(magazyn,
            Sub()
                magazyn.Zaktualizuj(otwarteWOknieEdycji)
                Assert.Equal(StanZadaniaKolejki.Eksport, magazyn.Pobierz(z.Id).Stan)
                magazyn.Usun(z.Id)
                Assert.NotNull(magazyn.Pobierz(z.Id))
            End Sub)

        'okno edycji zatwierdzone dopiero po ukończeniu zadania - dawniej zadanie wracało do oczekujących
        magazyn.Zaktualizuj(otwarteWOknieEdycji)
        Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(z.Id).Stan)
    End Function

    <Fact>
    Public Async Function Uruchomienie_PrzywracaZadaniePozostawioneWStanieAktywnym() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim z = Zadanie("Przerwane", UtworzSesje("a"))
        z.Stan = StanZadaniaKolejki.Pobieranie
        magazyn.Dodaj(z)

        Await New WykonawcaKolejki(magazyn).UruchomAsync()

        Assert.Equal(StanZadaniaKolejki.Wstrzymane, magazyn.Pobierz(z.Id).Stan)
    End Function

    <Fact>
    Public Async Function Postep_JestZglaszanyPrzedZakonczeniemKroku() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        magazyn.Dodaj(Zadanie("A", UtworzSesje("a")))
        Dim watekZdarzenia = -1, watekEksportu = -2
        Dim wykonawca As New WykonawcaKolejki(magazyn,
            Function(def, postep, ct)
                watekEksportu = Environment.CurrentManagedThreadId
                postep.Report(42)
                Return ZapiszWynikTestowy(def)
            End Function)
        AddHandler wykonawca.PostepZmieniony, Sub(s, e) If e.ProcentZadania = 42 Then watekZdarzenia = Environment.CurrentManagedThreadId

        Await wykonawca.UruchomAsync()

        Assert.Equal(watekEksportu, watekZdarzenia)
    End Function

    <Fact>
    Public Async Function KontrolaMiejsca_NieLiczySegmentowJuzPobranych() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim z = Zadanie("Wznawiana", Path.Combine(_folder, "wznawiana"))
        z.RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty
        z.Obszar.XGora = 487000 + 256 * 20
        z.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Orto", .Adres = "https://example.invalid/wms"})
        magazyn.Dodaj(z)
        Directory.CreateDirectory(z.FolderSesji)
        Assert.Equal("", PrzygotowanieZadania.PrzygotujFolderSesji(z))
        For Each nazwa In PrzygotowanieZadania.SprawdzKompletnosc(z).NazwyBrakujacych
            File.WriteAllText(Path.Combine(z.FolderSesji, nazwa), "segment")
        Next

        Dim wykonawca As New WykonawcaKolejki(magazyn,
            wykonajPobieranie:=Function(def, postep, ct) Task.FromResult(New WynikPobierania With {.Wszystkie = 40}))
        wykonawca.DostawcaWolnegoMiejsca = Function(korzen) 1048576L
        Await wykonawca.UruchomAsync()

        Dim odczyt = magazyn.Pobierz(z.Id)
        Assert.True(odczyt.Stan = StanZadaniaKolejki.Gotowe, odczyt.KomunikatStanu)
    End Function

    <Fact>
    Public Async Function EksportSesji_InnaMapaWFolderze_WymagaDecyzji() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim z = Zadanie("A", UtworzSesje("a"))
        magazyn.Dodaj(z)
        'po dodaniu zadania użytkownik pobrał do tego samego folderu mapę sąsiedniego terenu
        Dim inna = z.Kopia()
        inna.Obszar.YLewy += 512
        inna.Obszar.YPrawy += 512
        inna.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Orto", .Adres = "https://example.invalid/wms"})
        Dim dane = PrzygotowanieZadania.UtworzKonfiguracjeSesji(inna)
        GeometriaSesji.ZapiszPareSesjiAtomowo(z.FolderSesji, dane.Konfiguracja, NarzedziaTekstu.KodowanieSystemowe(), dane.Obszar)

        Await New WykonawcaKolejki(magazyn, Function(def, postep, ct) ZapiszWynikTestowy(def)).UruchomAsync()

        Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, magazyn.Pobierz(z.Id).Stan)
        Assert.False(File.Exists(z.Eksport.PlikDocelowy))
    End Function

    <Fact>
    Public Async Function EksportSesji_TaSamaMapaZConf_WykonujeSie() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim z = Zadanie("A", UtworzSesje("a"))
        magazyn.Dodaj(z)
        Dim ta = z.Kopia()
        ta.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Orto", .Adres = "https://example.invalid/wms"})
        Dim dane = PrzygotowanieZadania.UtworzKonfiguracjeSesji(ta)
        GeometriaSesji.ZapiszPareSesjiAtomowo(z.FolderSesji, dane.Konfiguracja, NarzedziaTekstu.KodowanieSystemowe(), dane.Obszar)

        Await New WykonawcaKolejki(magazyn, Function(def, postep, ct) ZapiszWynikTestowy(def)).UruchomAsync()

        Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(z.Id).Stan)
    End Function

    <Fact>
    Public Sub NieczytelnaDefinicja_NieBlokujePozostalychZadan()
        Dim magazyn As New MagazynKolejki(_baza)
        Dim dobre = Zadanie("Dobre", Path.Combine(_folder, "a"))
        Dim zle = Zadanie("Zle", Path.Combine(_folder, "b"))
        zle.Stan = StanZadaniaKolejki.Eksport
        magazyn.Dodaj(dobre)
        magazyn.Dodaj(zle)
        WykonajSql($"UPDATE Zadania SET konfiguracja_json = '{{""RodzajOperacji"": ""NieznanaOperacja""}}' WHERE id = '{zle.Id}'")

        Dim ponownie As New MagazynKolejki(_baza)
        Dim lista = ponownie.PobierzWszystkie()

        Assert.Equal({dobre.Id, zle.Id}, lista.Select(Function(z) z.Id))
        Assert.Equal("Dobre", lista(0).Nazwa)
        Assert.Equal(StanZadaniaKolejki.Anulowane, lista(1).Stan)
        ponownie.Usun(zle.Id)
        Assert.Single(ponownie.PobierzWszystkie())
    End Sub

    <Fact>
    Public Sub ZamianaKolejnosci_DzialaDlaZadanOTymSamymNumerzeIOdrzucaWykonywane()
        Dim magazyn As New MagazynKolejki(_baza)
        Dim a = Zadanie("A", Path.Combine(_folder, "a"))
        Dim b = Zadanie("B", Path.Combine(_folder, "b"))
        Dim aktywne = Zadanie("C", Path.Combine(_folder, "c"))
        a.Kolejnosc = 1
        b.Kolejnosc = 1
        aktywne.Stan = StanZadaniaKolejki.Eksport
        magazyn.Dodaj(a)
        magazyn.Dodaj(b)
        magazyn.Dodaj(aktywne)
        Dim przed = magazyn.PobierzWszystkie().Select(Function(z) z.Id).ToArray()

        Assert.True(magazyn.ZamienKolejnosc(przed(0), przed(1)))
        Assert.False(magazyn.ZamienKolejnosc(przed(0), aktywne.Id))

        Assert.Equal({przed(1), przed(0), aktywne.Id}, magazyn.PobierzWszystkie().Select(Function(z) z.Id))
    End Sub

    <Fact>
    Public Sub UszkodzonyPlikKolejki_PodajeSciezkeIPowod()
        Directory.CreateDirectory(Path.GetDirectoryName(_baza))
        File.WriteAllText(_baza, New String("x"c, 4096))

        Dim ex = Assert.Throws(Of InvalidDataException)(Function() New MagazynKolejki(_baza))

        Assert.Contains(_baza, ex.Message)
        Assert.Equal(New String("x"c, 4096), File.ReadAllText(_baza))
    End Sub

    <Fact>
    Public Async Function UsuniecieGotowegoZadaniaNadrzednego_NieBlokujeEksportu() As Task
        Dim magazyn As New MagazynKolejki(_baza)
        Dim sesja = UtworzSesje("a")
        Dim rodzic = Zadanie("Pobranie", sesja)
        rodzic.Stan = StanZadaniaKolejki.Gotowe
        Dim eksport = Zadanie("Eksport", sesja)
        eksport.IdZadaniaNadrzednego = rodzic.Id
        magazyn.Dodaj(rodzic)
        magazyn.Dodaj(eksport)

        magazyn.Usun(rodzic.Id)
        Await New WykonawcaKolejki(magazyn, Function(def, postep, ct) ZapiszWynikTestowy(def)).UruchomAsync()

        Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(eksport.Id).Stan)
    End Function

End Class
