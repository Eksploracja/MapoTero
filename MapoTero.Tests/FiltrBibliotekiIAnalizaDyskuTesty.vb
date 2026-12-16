'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core
Imports Xunit

Public Class FiltrBibliotekiIAnalizaDyskuTesty

    <Fact>
    Public Sub FiltrBiblioteki_RozpoznajePolskieZnakiIZasiegPrzestrzenny()
        Dim poz As New PozycjaFiltruBiblioteki With {
            .Nazwa = "Ślęża – Ortofotomapa",
            .WarstwyTekst = "Ortofotomapa standardowa",
            .Format = "MBTiles",
            .Rodzaj = 1,
            .ZasiegWgs84 = New ProstokatGeo(50.9, 50.8, 16.8, 16.6)
        }

        Assert.True(FiltrBiblioteki.Pasuje(poz, New KryteriaFiltruBiblioteki With {.SzukanyTekst = "sleza"}))
        Assert.True(FiltrBiblioteki.Pasuje(poz, New KryteriaFiltruBiblioteki With {.PunktGeo = New PunktGeo(50.85, 16.7)}))
        Assert.False(FiltrBiblioteki.Pasuje(poz, New KryteriaFiltruBiblioteki With {.PunktGeo = New PunktGeo(52.0, 21.0)}))
    End Sub

    <Fact>
    Public Sub AnalizaDysku_GrupujeZasobyIPozostalePlikiDlaWoluminu()
        Dim raport As New RaportSkanowaniaMap With {
            .Pliki = {
                New WpisZeskanowanegoPliku With {
                    .PelnaSciezka = "D:\Mapy\a.mbtiles",
                    .RozmiarBajty = 2000,
                    .Klasyfikacja = New WynikKlasyfikacjiPliku With {
                        .Kategoria = KategoriaPlikuMapy.GotoweOpracowanie,
                        .KategoriaZajetosci = KategoriaZajetosciDysku.GotoweMapy
                    }
                },
                New WpisZeskanowanegoPliku With {
                    .PelnaSciezka = "D:\Mapy\prywatny.txt",
                    .RozmiarBajty = 500,
                    .Klasyfikacja = New WynikKlasyfikacjiPliku With {
                        .Kategoria = KategoriaPlikuMapy.Nierozpoznany,
                        .KategoriaZajetosci = KategoriaZajetosciDysku.Pozostale
                    }
                }
            }
        }

        Dim woluminy = AnalizaDysku.ZbudujRaportWoluminow(raport, Function(k) (10000L, 50000L))
        Assert.Single(woluminy)
        Assert.Equal(2000L, woluminy(0).RozpoznaneZasobyMapoTeroBajty)
        Assert.Equal(500L, woluminy(0).PozostalePlikiWBadanychFolderachBajty)
        Assert.Equal(10000L, woluminy(0).WolneMiejsceBajty.Value)
    End Sub

End Class
