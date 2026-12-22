'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Text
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

    <Fact>
    Public Sub KonfiguracjaSesji_SprawdzFolderSesji_WykrywaBrakFolderuBrakConfIUszkodzonyPlik()
        Dim kat = Path.Combine(Path.GetTempPath(), "mapotero_test_sesja_" & Guid.NewGuid().ToString("N"))
        Dim kod = Encoding.UTF8
        Dim conf As KonfiguracjaSesji = Nothing
        Dim blad As String = ""

        Try
            Assert.False(KonfiguracjaSesji.SprawdzFolderSesji(kat, kod, conf, blad))
            Assert.Null(conf)
            Assert.False(String.IsNullOrWhiteSpace(blad))

            Directory.CreateDirectory(kat)
            Assert.False(KonfiguracjaSesji.SprawdzFolderSesji(kat, kod, conf, blad))
            Assert.Null(conf)
            Assert.Contains("conf.txt", blad, StringComparison.OrdinalIgnoreCase)

            File.WriteAllText(Path.Combine(kat, "conf.txt"), """tylko_jedno_pole", kod)
            Assert.False(KonfiguracjaSesji.SprawdzFolderSesji(kat, kod, conf, blad))
            Assert.Null(conf)
            Assert.False(String.IsNullOrWhiteSpace(blad))

            Dim poprawna As New KonfiguracjaSesji With {
                .Folder = kat & Path.DirectorySeparatorChar,
                .RodzajMapy = "Orto",
                .XDol = "500000",
                .YLewy = "500000",
                .XGora = "501000",
                .YPrawy = "501000",
                .BokSegmentuPx = "1000",
                .RozmiarPiksela = "0.5",
                .LiczbaWarstw = 1,
                .Format = "png"
            }
            poprawna.Warstwy(0) = "Raster"
            poprawna.Zapisz(Path.Combine(kat, "conf.txt"), kod)

            Assert.True(KonfiguracjaSesji.SprawdzFolderSesji(kat, kod, conf, blad))
            Assert.NotNull(conf)
            Assert.Equal("", blad)
            Assert.Equal("Orto", conf.RodzajMapy)
        Finally
            If Directory.Exists(kat) Then Directory.Delete(kat, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub FiltrBiblioteki_ZnajdzIndeksPoId_ZachowujeZaznaczenieLubZwracaMinusJeden()
        Dim widoczne = New String() {"id-1", "id-2", "id-3"}

        Assert.Equal(1, FiltrBiblioteki.ZnajdzIndeksPoId("id-2", widoczne))
        Assert.Equal(-1, FiltrBiblioteki.ZnajdzIndeksPoId("id-99", widoczne))
        Assert.Equal(-1, FiltrBiblioteki.ZnajdzIndeksPoId("", widoczne))
        Assert.Equal(-1, FiltrBiblioteki.ZnajdzIndeksPoId("id-1", Nothing))
    End Sub

    <Fact>
    Public Sub OpisKategoriiZajetosciDysku_ZwracaPolskaNazweDlaKazdejKategorii()
        Dim opisy As New HashSet(Of String)(StringComparer.Ordinal)
        For Each kat As KategoriaZajetosciDysku In [Enum].GetValues(GetType(KategoriaZajetosciDysku))
            Dim opis = LogikaStanuBiblioteki.OpisKategoriiZajetosciDysku(kat)
            Assert.False(String.IsNullOrWhiteSpace(opis))
            Assert.NotEqual(kat.ToString(), opis)
            Assert.True(opisy.Add(opis), $"Zduplikowany opis kategorii: {opis}")
        Next
    End Sub

End Class
