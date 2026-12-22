'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Security.AccessControl
Imports System.Security.Principal
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

''' <summary>Błędy znalezione w przeglądzie kodu 2026-12-22, paczka 1 (docs-ai/audyt/rejestr.md, PB-01…PB-05).</summary>
Public Class UsuwanieIBlokadyTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_UsuwanieTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    ''' <summary>Pobieranie blokuje folder sesji, a nie _kafle_wmts, więc czyszczenie musi respektować blokadę sesji.</summary>
    <Fact>
    Public Sub WykonajPlan_NieUsuwaKafliSesjiZablokowanejPrzezPobieranie()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim sesja = Path.Combine(root, "sesja")
            Dim kafle = Path.Combine(sesja, "_kafle_wmts")
            Directory.CreateDirectory(kafle)
            Dim kafel = Path.Combine(kafle, "12_1_2.png")
            File.WriteAllBytes(kafel, {1, 2, 3})
            Dim plan = {
                New KandydatDoCzyszczenia With {
                    .PelnaSciezka = kafel,
                    .Kategoria = KategoriaCzyszczeniaBufora.KafleWmtsZakonczonychSesji,
                    .RozmiarBajty = 3,
                    .ModyfikacjaUtc = File.GetLastWriteTimeUtc(kafel),
                    .DozwolonyKatalogBazowy = kafle
                }
            }

            Using pobieranie = BlokadyZasobow.SprobujUzyskac(sesja, TrybBlokadyZasobu.Wylaczny)
                Assert.NotNull(pobieranie)
                Dim wynik = CzyszczenieBuforow.WykonajPlan(plan)
                Assert.Equal(0, wynik.UsunietePliki)
                Assert.Equal(1, wynik.PominietePliki)
                Assert.True(File.Exists(kafel))
            End Using

            Assert.Equal(1, CzyszczenieBuforow.WykonajPlan(plan).UsunietePliki)
            Assert.False(File.Exists(kafel))
        Finally
            Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    ''' <summary>Plik blokady zostaje po czyszczeniu, więc bez wyjątku okno stale proponowałoby usunięcie 1 pliku (0 B).</summary>
    <Fact>
    Public Sub ZbudujPlan_PomijaPlikBlokadyProgramu()
        Dim baza = Path.Combine(Path.GetTempPath(), "MapoTero_PlanBlokady")
        Dim galeria = Path.Combine(baza, "galeria_cache")
        Dim plan = PlanCzyszczenia.ZbudujPlan(
            {
                New ZrodloKandydataCzyszczenia With {
                    .PelnaSciezka = Path.Combine(galeria, BlokadyZasobow.NazwaPlikuBlokady), .KategoriaPliku = KategoriaPlikuMapy.Galeria},
                New ZrodloKandydataCzyszczenia With {
                    .PelnaSciezka = Path.Combine(galeria, "a.webp"), .KategoriaPliku = KategoriaPlikuMapy.Galeria, .RozmiarBajty = 5}
            },
            Path.Combine(baza, "miniatury"), galeria, True, True, True, True)
        Dim nazwy = plan.Select(Function(p) Path.GetFileName(p.PelnaSciezka)).ToArray()
        Assert.Equal({"a.webp"}, nazwy)
    End Sub

    ''' <summary>Eksport z sesji w folderze tylko do odczytu potrzebuje samego odczytu, więc brak prawa zapisu nie może go zatrzymać.</summary>
    <Fact>
    Public Sub BlokadaWspoldzielona_DzialaWFolderzeBezPrawaZapisu()
        Dim root = UtworzFolderTymczasowy()
        Dim info As New DirectoryInfo(root)
        Dim zakaz As New FileSystemAccessRule(WindowsIdentity.GetCurrent().User, FileSystemRights.CreateFiles, AccessControlType.Deny)
        Dim prawa = info.GetAccessControl()
        prawa.AddAccessRule(zakaz)
        info.SetAccessControl(prawa)
        Try
            Using odczyt = BlokadyZasobow.SprobujUzyskacSzczegolowo(root, TrybBlokadyZasobu.Wspoldzielony)
                Assert.True(odczyt.CzySukces, odczyt.Opis)
            End Using
            Using zapis = BlokadyZasobow.SprobujUzyskacSzczegolowo(root, TrybBlokadyZasobu.Wylaczny)
                Assert.Equal(StanUzyskaniaBlokady.BrakDostepu, zapis.Stan)
            End Using
        Finally
            prawa.RemoveAccessRule(zakaz)
            info.SetAccessControl(prawa)
            Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    ''' <summary>Okno biblioteki i eksport mają osobne obiekty rejestru, a CLI działa w osobnym procesie.</summary>
    <Fact>
    Public Sub Rejestr_RownoczesneZapisyZDwochObiektowNieGubiaPowiazan()
        Dim root = UtworzFolderTymczasowy()
        Try
            Const LiczbaNaRejestr As Integer = 20
            Dim rejestry = {New RejestrPowiazanEksportow(root), New RejestrPowiazanEksportow(root)}
            Dim zadania = Enumerable.Range(0, 2).Select(
                Function(nr) Task.Run(
                    Sub()
                        For i = 1 To LiczbaNaRejestr
                            rejestry(nr).ZapiszRecznePowiazanie(Path.Combine(root, $"mapa_{nr}_{i}.mbtiles"), "MBTiles", {root})
                        Next
                    End Sub)).ToArray()
            Task.WaitAll(zadania)

            Assert.Equal(2 * LiczbaNaRejestr, rejestry(0).WczytajWszystkie().Count)
        Finally
            Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub Rejestr_UszkodzonyPlikZostajeWKopiiPrzedNowymZapisem()
        Dim root = UtworzFolderTymczasowy()
        Try
            Const Uszkodzony As String = "[{""SciezkaWyniku"":""C:\\Mapy\\a.mbtiles"","
            File.WriteAllText(Path.Combine(root, "powiazania.json"), Uszkodzony)
            Dim mapa = Path.Combine(root, "nowa.mbtiles")
            File.WriteAllBytes(mapa, {1})

            Dim rejestr As New RejestrPowiazanEksportow(root)
            Assert.True(rejestr.SprobujZarejestrowacUdanyEksport(mapa, "MBTiles", {root}))

            Assert.Single(rejestr.WczytajWszystkie())
            Dim kopie = Directory.GetFiles(root, "powiazania.uszkodzony-*.json")
            Assert.Single(kopie)
            Assert.Equal(Uszkodzony, File.ReadAllText(kopie(0)))
        Finally
            Directory.Delete(root, recursive:=True)
        End Try
    End Sub

End Class
