'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core
Imports Xunit

Public Class KlasyfikacjaPlikowMapTesty

    <Fact>
    Public Sub KlasyfikujPlik_RozrozniaSegmentTiffOdPrywatnegoTiffaWSesji()
        Dim kontekst As New KontekstSesjiKlasyfikacji With {
            .SciezkaFolderuSesji = "D:\Mapy\Sleza",
            .CzyJestSesja = True,
            .PrefiksSegmentow = "Sleza",
            .StylNumeracji = StylNumeracji.WierszKolumna,
            .RozszerzenieSegmentu = ".tif"
        }

        Dim segment = KlasyfikacjaPlikowMap.KlasyfikujPlik("D:\Mapy\Sleza\Sleza_01_02.tif", kontekst)
        Assert.Equal(KategoriaPlikuMapy.SegmentSesji, segment.Kategoria)
        Assert.Equal(KategoriaZajetosciDysku.SegmentySesji, segment.KategoriaZajetosci)
        Assert.True(segment.CzyChroniony)
        Assert.False(segment.CzySporny)

        Dim prywatnyTiff = KlasyfikacjaPlikowMap.KlasyfikujPlik("D:\Mapy\Sleza\prywatna_ortofoto.tif", kontekst)
        Assert.Equal(KategoriaPlikuMapy.Nierozpoznany, prywatnyTiff.Kategoria)
        Assert.Equal(KategoriaZajetosciDysku.Pozostale, prywatnyTiff.KategoriaZajetosci)
        Assert.True(prywatnyTiff.CzyChroniony)
        Assert.True(prywatnyTiff.CzySporny)
    End Sub

    <Fact>
    Public Sub KlasyfikujPlik_PotwierdzonyEksportTiffWSesjiJestGotowymOpracowaniem()
        Dim kontekst As New KontekstSesjiKlasyfikacji With {
            .SciezkaFolderuSesji = "D:\Mapy\Sleza",
            .CzyJestSesja = True,
            .PrefiksSegmentow = "Sleza",
            .StylNumeracji = StylNumeracji.WierszKolumna,
            .RozszerzenieSegmentu = ".jpg"
        }
        kontekst.PotwierdzoneEksporty.Add("D:\Mapy\Sleza\Sleza_scalona.tif")

        Dim arkusz = KlasyfikacjaPlikowMap.KlasyfikujPlik("D:\Mapy\Sleza\Sleza_scalona.tif", kontekst)
        Assert.Equal(KategoriaPlikuMapy.GotoweOpracowanie, arkusz.Kategoria)
        Assert.Equal(KategoriaZajetosciDysku.GotoweMapy, arkusz.KategoriaZajetosci)
        Assert.True(arkusz.CzyChroniony)
        Assert.False(arkusz.CzySporny)
    End Sub

    <Fact>
    Public Sub KlasyfikujPlik_ChroniPlikiUzytkownikaIKonfiguracje()
        Dim dok = KlasyfikacjaPlikowMap.KlasyfikujPlik("D:\Mapy\notatki.docx")
        Assert.Equal(KategoriaPlikuMapy.Nierozpoznany, dok.Kategoria)
        Assert.Equal(KategoriaZajetosciDysku.Pozostale, dok.KategoriaZajetosci)
        Assert.True(dok.CzyChroniony)
        Assert.False(dok.CzyDaneMapowe)

        Dim conf = KlasyfikacjaPlikowMap.KlasyfikujPlik("D:\Mapy\Sleza\conf.txt")
        Assert.Equal(KategoriaPlikuMapy.KonfiguracjaSesji, conf.Kategoria)
        Assert.Equal(KategoriaZajetosciDysku.KonfiguracjaIGeoreferencja, conf.KategoriaZajetosci)
        Assert.True(conf.CzyChroniony)

        Dim tfw = KlasyfikacjaPlikowMap.KlasyfikujPlik("D:\Mapy\Sleza\Sleza_01_01.tfw")
        Assert.Equal(KategoriaPlikuMapy.Georeferencja, tfw.Kategoria)
        Assert.True(tfw.CzyChroniony)
    End Sub

    <Fact>
    Public Sub KlasyfikujPlik_RozpoznajeBuforyIKaflePomocnicze()
        Dim kafel = KlasyfikacjaPlikowMap.KlasyfikujPlik("D:\Mapy\Sleza\_kafle_wmts\15\100\200.png")
        Assert.Equal(KategoriaPlikuMapy.KaflePomocnicze, kafel.Kategoria)
        Assert.Equal(KategoriaZajetosciDysku.KaflePomocnicze, kafel.KategoriaZajetosci)
        Assert.False(kafel.CzyChroniony)

        Dim podklad = KlasyfikacjaPlikowMap.KlasyfikujPlik(
            "C:\Dane\GMap.NET\TileDBv5\pl\Data.gmdb",
            sciezkaBuforaPodkladu:="C:\Dane\GMap.NET")
        Assert.Equal(KategoriaPlikuMapy.BuforPodkladu, podklad.Kategoria)
        Assert.Equal(KategoriaZajetosciDysku.PodkladMapy, podklad.KategoriaZajetosci)
    End Sub

End Class
