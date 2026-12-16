'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class CzyszczenieBuforowTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_CzyszczenieTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    <Fact>
    Public Sub WykonajPlan_PomijaPodmienionyPlikIObslugujeBlokadeDrugiejInstancji()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim katMiniatur = Path.Combine(root, "miniatury")
            Dim katGalerii = Path.Combine(root, "galeria_cache")
            Directory.CreateDirectory(katMiniatur)
            Directory.CreateDirectory(katGalerii)

            Dim plikOk = Path.Combine(katMiniatur, "ok.png")
            Dim plikPodmieniony = Path.Combine(katMiniatur, "podmieniony.png")
            Dim plikZablokowany = Path.Combine(katGalerii, "zablokowany.webp")
            Dim plikChroniony = Path.Combine(root, "chroniony_segment.jpg")

            File.WriteAllBytes(plikOk, {1, 2, 3})
            File.WriteAllBytes(plikPodmieniony, {4, 5, 6})
            File.WriteAllBytes(plikZablokowany, {7, 8, 9})
            File.WriteAllBytes(plikChroniony, {10, 11, 12})

            Dim plan = {
                New KandydatDoCzyszczenia With {
                    .PelnaSciezka = plikOk,
                    .Kategoria = KategoriaCzyszczeniaBufora.MiniaturyBiblioteki,
                    .RozmiarBajty = 3,
                    .ModyfikacjaUtc = File.GetLastWriteTimeUtc(plikOk),
                    .DozwolonyKatalogBazowy = katMiniatur
                },
                New KandydatDoCzyszczenia With {
                    .PelnaSciezka = plikPodmieniony,
                    .Kategoria = KategoriaCzyszczeniaBufora.MiniaturyBiblioteki,
                    .RozmiarBajty = 3,
                    .ModyfikacjaUtc = File.GetLastWriteTimeUtc(plikPodmieniony),
                    .DozwolonyKatalogBazowy = katMiniatur
                },
                New KandydatDoCzyszczenia With {
                    .PelnaSciezka = plikZablokowany,
                    .Kategoria = KategoriaCzyszczeniaBufora.GaleriaCache,
                    .RozmiarBajty = 3,
                    .ModyfikacjaUtc = File.GetLastWriteTimeUtc(plikZablokowany),
                    .DozwolonyKatalogBazowy = katGalerii
                }
            }

            ' Podmiana pliku po analizie (zmiana długości).
            File.WriteAllBytes(plikPodmieniony, {4, 5, 6, 7, 8})

            ' Symulacja drugiej instancji trzymającej współdzielony uchwyt w katalogu galerii.
            Using blokadaDrugiejInstancji = BlokadyZasobow.SprobujUzyskac(katGalerii, TrybBlokadyZasobu.Wspoldzielony)
                Assert.NotNull(blokadaDrugiejInstancji)
                Dim wynik = CzyszczenieBuforow.WykonajPlan(plan)

                Assert.Equal(1, wynik.UsunietePliki)
                Assert.Equal(3L, wynik.UsunieteBajty)
                Assert.Equal(2, wynik.PominietePliki)
            End Using

            Assert.False(File.Exists(plikOk))
            Assert.True(File.Exists(plikPodmieniony))
            Assert.True(File.Exists(plikZablokowany))
            Assert.True(File.Exists(plikChroniony))
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub ZlecenieGMapPrzyStarcie_CzysciBuforRazIUsuwaPlikZlecenia()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim konf = Path.Combine(root, "konf")
            Dim bufor = Path.Combine(root, "GMap.NET")
            Directory.CreateDirectory(bufor)
            Dim kafel = Path.Combine(bufor, "Data.gmdb")
            File.WriteAllBytes(kafel, New Byte(1023) {})

            CzyszczenieBuforow.ZaplanujCzyszczenieGMapPrzyStarcie(konf, bufor)
            Dim wynik = CzyszczenieBuforow.WykonajZlecenieGMapPrzyStarcie(konf, bufor)

            Assert.Equal(1, wynik.UsunietePliki)
            Assert.Equal(1024L, wynik.UsunieteBajty)
            Assert.False(File.Exists(kafel))

            ' Drugie uruchomienie nie wykonuje już nic, bo zlecenie było jednorazowe.
            Dim wynik2 = CzyszczenieBuforow.WykonajZlecenieGMapPrzyStarcie(konf, bufor)
            Assert.Equal(0, wynik2.UsunietePliki)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

End Class
