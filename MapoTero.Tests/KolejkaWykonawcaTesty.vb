'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class KolejkaWykonawcaTesty

    Private Shared Function NowyFolder() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_WykonawcaTesty_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Sub UsunFolder(sciezka As String)
        If Not Directory.Exists(sciezka) Then Return
        Try
            Directory.Delete(sciezka, recursive:=True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            SQLiteConnection.ClearAllPools()
            GC.Collect()
            GC.WaitForPendingFinalizers()
            Try
                Directory.Delete(sciezka, recursive:=True)
            Catch
            End Try
        End Try
    End Sub

    Private Shared Sub UtworzSesje2x2(folderSesji As String, kolor As Color)
        Directory.CreateDirectory(folderSesji)
        For w = 1 To 2
            For k = 1 To 2
                Using bmp As New Bitmap(256, 256, PixelFormat.Format24bppRgb)
                    Using g = Graphics.FromImage(bmp)
                        g.Clear(kolor)
                    End Using
                    Dim plik = Path.Combine(folderSesji, $"_{w:D2}_{k:D2}.jpg")
                    bmp.Save(plik, ImageFormat.Jpeg)
                End Using
            Next
        Next
    End Sub

    Private Shared Function UtworzZadanieEksportu(nazwa As String, folderSesji As String, plikDocelowy As String) As DefinicjaZadaniaKolejki
        Dim z As New DefinicjaZadaniaKolejki With {
            .Nazwa = nazwa,
            .RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje,
            .FolderSesji = folderSesji
        }
        z.Obszar = New ParametryObszaruKolejki With {
            .KodEpsg = 2180,
            .XDol = 487000,
            .XGora = 487512,
            .YLewy = 637000,
            .YPrawy = 637512,
            .PikselMetry = 1.0,
            .BokSegmentuPiksele = 256,
            .NumeracjaTekst = "y_x"
        }
        z.Pobieranie = New ParametryPobieraniaKolejki With {
            .FormatObrazu = "jpeg",
            .Prefiks = "_"
        }
        z.Eksport = New ParametryEksportuKolejki With {
            .Rodzaj = RodzajEksportu.MBTiles,
            .TrybWykonania = RodzajWykonaniaEksportu.Standardowy,
            .NazwaMapy = nazwa,
            .PlikDocelowy = plikDocelowy,
            .PoziomMin = 15,
            .PoziomMax = 16,
            .JakoscJpeg = 85,
            .PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
        }
        Return z
    End Function

    <Fact>
    Public Sub MagazynKolejki_PoRestarcieZamieniaStanyAktywneNaWstrzymaneLubWymagaDecyzji()
        Dim folder = NowyFolder()
        Try
            Dim sciezkaBazy = MagazynKolejki.DomyslnaSciezka(folder)
            Dim m1 As New MagazynKolejki(sciezkaBazy)

            Dim z1 = UtworzZadanieEksportu("Pobierane", Path.Combine(folder, "s1"), Path.Combine(folder, "a.mbtiles"))
            z1.Stan = StanZadaniaKolejki.Pobieranie
            Dim z2 = UtworzZadanieEksportu("Zatwierdzane", Path.Combine(folder, "s2"), Path.Combine(folder, "b.mbtiles"))
            z2.Stan = StanZadaniaKolejki.Zatwierdzanie
            Dim z3 = UtworzZadanieEksportu("Oczekujace", Path.Combine(folder, "s3"), Path.Combine(folder, "c.mbtiles"))
            z3.Stan = StanZadaniaKolejki.Oczekuje

            m1.Dodaj(z1)
            m1.Dodaj(z2)
            m1.Dodaj(z3)

            ' Symulacja ponownego uruchomienia programu.
            Dim m2 As New MagazynKolejki(sciezkaBazy)
            Dim odczyt = m2.PobierzWszystkie()

            Assert.Equal(3, odczyt.Count)
            Assert.Equal(StanZadaniaKolejki.Wstrzymane, odczyt(0).Stan)
            Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, odczyt(1).Stan)
            Assert.Equal(StanZadaniaKolejki.Oczekuje, odczyt(2).Stan)
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Async Function WykonawcaKolejki_EksportujeDwieLokalneSesjeMbtilesBezSieci() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesjaA = Path.Combine(folder, "sesjaA")
            Dim sesjaB = Path.Combine(folder, "sesjaB")
            UtworzSesje2x2(sesjaA, Color.Red)
            UtworzSesje2x2(sesjaB, Color.Blue)

            Dim wynikA = Path.Combine(folder, "wynik", "mapa_a.mbtiles")
            Dim wynikB = Path.Combine(folder, "wynik", "mapa_b.mbtiles")

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            Dim zadA = UtworzZadanieEksportu("Mapa A", sesjaA, wynikA)
            Dim zadB = UtworzZadanieEksportu("Mapa B", sesjaB, wynikB)
            magazyn.Dodaj(zadA)
            magazyn.Dodaj(zadB)

            Dim wykonawca As New WykonawcaKolejki(magazyn)
            Dim podsumowanie = Await wykonawca.UruchomAsync()

            Assert.Equal(2, podsumowanie.WykonaneZadania)
            Assert.Equal(2, podsumowanie.Gotowe)
            Assert.Equal(0, podsumowanie.Bledy)
            Assert.True(File.Exists(wynikA))
            Assert.True(File.Exists(wynikB))

            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zadA.Id).Stan)
            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zadB.Id).Stan)
            Assert.Single(magazyn.PobierzWyniki(zadA.Id))
            Assert.Single(magazyn.PobierzWyniki(zadB.Id))
            Assert.Single(magazyn.PobierzProby(zadA.Id))
            Assert.Single(magazyn.PobierzProby(zadB.Id))

            Dim infoA As New CzytnikMbtiles(wynikA)
            Dim infoB As New CzytnikMbtiles(wynikB)
            Assert.Contains(15, infoA.Poziomy)
            Assert.Contains(16, infoA.Poziomy)
            Assert.True(infoA.Obszar.Poprawny)
            Assert.Contains(15, infoB.Poziomy)
            Assert.Contains(16, infoB.Poziomy)
            Assert.True(infoB.Obszar.Poprawny)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Async Function WykonawcaKolejki_KonfliktPlikuNieNadpisujeIstniejacegoIPozwalaWznowicPoZmianieNazwy() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesjaA = Path.Combine(folder, "sesjaA")
            Dim sesjaB = Path.Combine(folder, "sesjaB")
            UtworzSesje2x2(sesjaA, Color.Green)
            UtworzSesje2x2(sesjaB, Color.Yellow)

            Dim folderWyniku = Path.Combine(folder, "wynik")
            Directory.CreateDirectory(folderWyniku)
            Dim wynikA = Path.Combine(folderWyniku, "mapa_a.mbtiles")
            Dim wynikB = Path.Combine(folderWyniku, "mapa_b.mbtiles")
            File.WriteAllText(wynikB, "istniejacy plik uzytkownika")

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            Dim zadA = UtworzZadanieEksportu("Mapa A", sesjaA, wynikA)
            Dim zadB = UtworzZadanieEksportu("Mapa B", sesjaB, wynikB)
            magazyn.Dodaj(zadA)
            magazyn.Dodaj(zadB)

            Dim wykonawca As New WykonawcaKolejki(magazyn)
            Dim podsumowanie1 = Await wykonawca.UruchomAsync()

            Assert.Equal(1, podsumowanie1.Gotowe)
            Assert.Equal(1, podsumowanie1.WymagajaDecyzji)
            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zadA.Id).Stan)
            Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, magazyn.Pobierz(zadB.Id).Stan)
            Assert.Equal("istniejacy plik uzytkownika", File.ReadAllText(wynikB))

            ' Użytkownik zmienia ścieżkę wyniku B i wznawia tylko B.
            Dim wynikBNowy = Path.Combine(folderWyniku, "mapa_b_02.mbtiles")
            Dim zB = magazyn.Pobierz(zadB.Id)
            zB.Eksport.PlikDocelowy = wynikBNowy
            magazyn.Zaktualizuj(zB)
            Assert.True(wykonawca.WznowZadanie(zadB.Id))

            Dim podsumowanie2 = Await wykonawca.UruchomAsync()
            Assert.Equal(1, podsumowanie2.WykonaneZadania)
            Assert.Equal(1, podsumowanie2.Gotowe)
            Assert.True(File.Exists(wynikBNowy))
            Assert.Equal("istniejacy plik uzytkownika", File.ReadAllText(wynikB))
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Async Function WykonawcaKolejki_BlokujePodwojneUruchomienieIWstrzymujePoZadaniu() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesjaA = Path.Combine(folder, "sesjaA")
            Dim sesjaB = Path.Combine(folder, "sesjaB")
            UtworzSesje2x2(sesjaA, Color.Red)
            UtworzSesje2x2(sesjaB, Color.Blue)

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            Dim zadA = UtworzZadanieEksportu("A", sesjaA, Path.Combine(folder, "a.mbtiles"))
            Dim zadB = UtworzZadanieEksportu("B", sesjaB, Path.Combine(folder, "b.mbtiles"))
            magazyn.Dodaj(zadA)
            magazyn.Dodaj(zadB)

            Dim startPierwszego As New ManualResetEventSlim(False)
            Dim wykonawca As WykonawcaKolejki = Nothing
            wykonawca = New WykonawcaKolejki(
                magazyn,
                Function(def, postep, ct)
                    If def.Id = zadA.Id Then
                        startPierwszego.Set()
                        wykonawca.Wstrzymaj(TrybZatrzymaniaKolejki.PoZadaniu)
                        Thread.Sleep(50)
                    End If
                    File.WriteAllText(def.Eksport.PlikDocelowy, "ok")
                    Return {def.Eksport.PlikDocelowy}
                End Function)

            Dim zadanieUruchomienia = wykonawca.UruchomAsync()
            Assert.True(startPierwszego.Wait(TimeSpan.FromSeconds(5)))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() wykonawca.UruchomAsync())

            Dim podsumowanie = Await zadanieUruchomienia
            Assert.True(podsumowanie.PrzerwanoPrzebieg)
            Assert.Equal(1, podsumowanie.Gotowe)
            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zadA.Id).Stan)
            Assert.Equal(StanZadaniaKolejki.Oczekuje, magazyn.Pobierz(zadB.Id).Stan)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Async Function WykonawcaKolejki_PobierzIEksportuj_RealizujeObieFazyBezSieci() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesja = Path.Combine(folder, "sesja_pob")
            Dim wynik = Path.Combine(folder, "wynik", "pobrana.mbtiles")
            Dim zad = UtworzZadanieEksportu("Pobrana", sesja, wynik)
            zad.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj
            zad.Warstwy.Add(New WarstwaZadaniaKolejki With {
                .Zbior = "Orto",
                .Nazwa = "Orto",
                .Adres = "https://example.invalid/wms",
                .Krycie = 100
            })

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            magazyn.Dodaj(zad)

            Dim wykonawca As New WykonawcaKolejki(
                magazyn,
                wykonajPobieranie:=Function(def, postep, ct)
                                       UtworzSesje2x2(def.FolderSesji, Color.ForestGreen)
                                       postep?.Report(New PostepPobierania With {.Pobrane = 4, .Wszystkie = 4})
                                       Return Task.FromResult(New WynikPobierania With {.Wszystkie = 4})
                                   End Function)

            Dim podsumowanie = Await wykonawca.UruchomAsync()
            Assert.Equal(1, podsumowanie.Gotowe)
            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zad.Id).Stan)
            Assert.True(File.Exists(wynik))

            Dim info As New CzytnikMbtiles(wynik)
            Assert.Contains(15, info.Poziomy)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Async Function WykonawcaKolejki_NiekompletnaSesjaZatrzymujeEksportStanemWymagaDecyzji() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesja = Path.Combine(folder, "sesja_niepelna")
            UtworzSesje2x2(sesja, Color.Orange)
            File.Delete(Path.Combine(sesja, "_02_02.jpg"))

            Dim wynik = Path.Combine(folder, "wynik", "niepelna.mbtiles")
            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            Dim zad = UtworzZadanieEksportu("Niepełna", sesja, wynik)
            magazyn.Dodaj(zad)

            Dim wykonawca As New WykonawcaKolejki(magazyn)
            Dim podsumowanie = Await wykonawca.UruchomAsync()

            Assert.Equal(1, podsumowanie.WymagajaDecyzji)
            Assert.Equal(StanZadaniaKolejki.WymagaDecyzji, magazyn.Pobierz(zad.Id).Stan)
            Assert.False(File.Exists(wynik))
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Sub PrzygotowanieZadania_UtworzZadaniePobierania_NieCzytaGlobalnejNumeracji()
        Dim poprzednia = UstawieniaSilnika.NumeracjaDomyslna
        Try
            UstawieniaSilnika.NumeracjaDomyslna = Function() "y_x"
            Dim zad = UtworzZadanieEksportu("Test", "D:\Sesje\T", "D:\Mapy\T.mbtiles")
            zad.Obszar.NumeracjaTekst = "1_2_3"
            zad.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Z", .Nazwa = "W", .Adres = "https://example.invalid/wms"})

            Dim pob = PrzygotowanieZadania.UtworzZadaniePobierania(zad)
            Assert.Equal(StylNumeracji.Kolejny, pob.Numeracja)
        Finally
            UstawieniaSilnika.NumeracjaDomyslna = poprzednia
        End Try
    End Sub

    <Fact>
    Public Sub GeneratorRaportuKolejki_BudujePodsumowanieBezPelnychSciezek()
        Dim z1 = UtworzZadanieEksportu("Góry Sowie", "D:\Tajne\Sesja", "D:\Mapy\gory.mbtiles")
        z1.Stan = StanZadaniaKolejki.Gotowe
        Dim z2 = UtworzZadanieEksportu("Ślęża", "D:\Tajne\Sesja2", "D:\Mapy\sleza.mbtiles")
        z2.Stan = StanZadaniaKolejki.WymagaDecyzji
        z2.KomunikatStanu = "Brakuje 2 segmentów."

        Dim rozmiary As New System.Collections.Generic.Dictionary(Of String, Long) From {
            {z1.Id, 2048L * 1024L}
        }
        Dim raport = GeneratorRaportuKolejki.Zbuduj({z1, z2}, rozmiary, TimeSpan.FromMinutes(12))
        Dim tekst = GeneratorRaportuKolejki.FormatujTekst(raport)

        Assert.Equal(1, raport.Gotowe)
        Assert.Equal(1, raport.WymagajaDecyzji)
        Assert.Single(raport.WymagajaceUwagi)
        Assert.Contains("Góry Sowie", tekst)
        Assert.Contains("Ślęża", tekst)
        Assert.DoesNotContain("D:\Tajne", tekst)
    End Sub

    <Fact>
    Public Async Function WykonawcaKolejki_RownoleglyEksportIRenderowanieBitmap_NieGubiZasobow() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesja = Path.Combine(folder, "sesja_obciazenie")
            UtworzSesje2x2(sesja, Color.CornflowerBlue)
            Dim wynik = Path.Combine(folder, "wynik", "obciazenie.mbtiles")

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            Dim zad = UtworzZadanieEksportu("Obciążenie", sesja, wynik)
            magazyn.Dodaj(zad)

            Dim wykonawca As New WykonawcaKolejki(magazyn)
            Dim zadanieKolejki = wykonawca.UruchomAsync()

            ' Równoległa symulacja renderowania i anulowania podglądów podczas eksportu w tle.
            Dim zadaniePodgladu = Task.Run(
                Sub()
                    For i = 1 To 16
                        Using podklad As New Bitmap(512, 512, PixelFormat.Format32bppArgb)
                            Using nakladka As New Bitmap(512, 512, PixelFormat.Format32bppArgb)
                                Using g1 = Graphics.FromImage(podklad)
                                    g1.Clear(Color.LightGray)
                                End Using
                                Using g2 = Graphics.FromImage(nakladka)
                                    g2.Clear(Color.FromArgb(128, Color.DarkGreen))
                                End Using
                                Using g = Graphics.FromImage(podklad)
                                    g.DrawImageUnscaled(nakladka, 0, 0)
                                End Using
                            End Using
                        End Using
                    Next
                End Sub)

            Await Task.WhenAll(zadanieKolejki, zadaniePodgladu)
            Dim podsumowanie = Await zadanieKolejki
            Assert.Equal(1, podsumowanie.Gotowe)
            Assert.True(File.Exists(wynik))

            Dim info As New CzytnikMbtiles(wynik)
            Assert.Contains(15, info.Poziomy)
            Assert.Contains(16, info.Poziomy)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Async Function WykonawcaKolejki_AnulowanieJednegoZadaniaKontynuujeKolejneNiezalezne() As Task
        Dim folder = NowyFolder()
        Try
            Dim sesjaA = Path.Combine(folder, "sesjaA")
            Dim sesjaB = Path.Combine(folder, "sesjaB")
            UtworzSesje2x2(sesjaA, Color.Red)
            UtworzSesje2x2(sesjaB, Color.Blue)

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            Dim zadA = UtworzZadanieEksportu("A", sesjaA, Path.Combine(folder, "a.mbtiles"))
            Dim zadB = UtworzZadanieEksportu("B", sesjaB, Path.Combine(folder, "b.mbtiles"))
            magazyn.Dodaj(zadA)
            magazyn.Dodaj(zadB)

            Dim wykonawca As WykonawcaKolejki = Nothing
            wykonawca = New WykonawcaKolejki(
                magazyn,
                Function(def, postep, ct)
                    If def.Id = zadA.Id Then
                        wykonawca.AnulujZadanie(zadA.Id)
                        ct.ThrowIfCancellationRequested()
                    End If
                    File.WriteAllText(def.Eksport.PlikDocelowy, "ok")
                    Return {def.Eksport.PlikDocelowy}
                End Function)

            Dim podsumowanie = Await wykonawca.UruchomAsync()

            Assert.False(podsumowanie.PrzerwanoPrzebieg)
            Assert.Equal(1, podsumowanie.Anulowane)
            Assert.Equal(1, podsumowanie.Gotowe)
            Assert.Equal(StanZadaniaKolejki.Anulowane, magazyn.Pobierz(zadA.Id).Stan)
            Assert.Equal(StanZadaniaKolejki.Gotowe, magazyn.Pobierz(zadB.Id).Stan)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Sub MagazynKolejki_OdrzucaUszkodzonyPlikBezNadpisania()
        Dim folder = NowyFolder()
        Try
            Dim sciezka = MagazynKolejki.DomyslnaSciezka(folder)
            Directory.CreateDirectory(Path.GetDirectoryName(sciezka))
            File.WriteAllText(sciezka, "to nie jest baza sqlite")

            Assert.ThrowsAny(Of Exception)(Function() New MagazynKolejki(sciezka))
            Assert.Equal("to nie jest baza sqlite", File.ReadAllText(sciezka))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

End Class
