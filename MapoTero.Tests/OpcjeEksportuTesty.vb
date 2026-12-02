'Copyright (C) <2015-2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Imports System
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class OpcjeEksportuTesty

    <Fact>
    Public Sub OpisyFormatow_ObejmujaWszystkieRodzajeEksportuBezDuplikatow()
        Dim opisy = OpcjeEksportuUi.OpisyFormatow()
        Dim wszystkieRodzaje = [Enum].GetValues(GetType(RodzajEksportu)).Cast(Of RodzajEksportu)().ToList()

        Assert.Equal(wszystkieRodzaje.Count, opisy.Count)
        Assert.Equal(wszystkieRodzaje.Count, opisy.Select(Function(o) o.Rodzaj).Distinct().Count())

        For Each rodzaj In wszystkieRodzaje
            Dim opis = OpcjeEksportuUi.OpisFormatu(rodzaj)
            Assert.Equal(rodzaj, opis.Rodzaj)
            Assert.False(String.IsNullOrWhiteSpace(opis.Nazwa))
            Assert.False(String.IsNullOrWhiteSpace(opis.Podtytul))
            Assert.False(String.IsNullOrWhiteSpace(opis.Wskazowka))
            Assert.False(String.IsNullOrWhiteSpace(opis.Tooltip))
        Next
    End Sub

    <Fact>
    Public Sub CzyUzywaJpeg_PoprawneDlaPngBezstratnegoGeoTiffIJpeg()
        'Arkusz: JPEG używają tylko GeoTiffJpeg i Jpeg
        Assert.False(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.GeoTiff, FormatArkusza.GeoTiff, False, False))
        Assert.False(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.GeoTiff, FormatArkusza.Png, False, False))
        Assert.True(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.GeoTiff, FormatArkusza.GeoTiffJpeg, False, False))
        Assert.True(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.GeoTiff, FormatArkusza.Jpeg, False, False))

        'Piramidy kafelkowe: PNG lub nakładka wyłączają kompresję JPEG
        Assert.True(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.MBTiles, FormatArkusza.GeoTiff, False, False))
        Assert.False(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.MBTiles, FormatArkusza.GeoTiff, True, False))
        Assert.False(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.GeoPackage, FormatArkusza.GeoTiff, False, True))

        'KMZ: nakładka wymusza PNG
        Assert.True(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.KmzGarmin, FormatArkusza.GeoTiff, False, False))
        Assert.False(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.KmzGarmin, FormatArkusza.GeoTiff, False, True))

        'JNX i TrekBuddy zawsze kodują kafelki w JPEG
        Assert.True(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.Jnx, FormatArkusza.GeoTiff, True, True))
        Assert.True(OpcjeEksportuUi.CzyUzywaJpeg(RodzajEksportu.TrekBuddy, FormatArkusza.GeoTiff, True, True))
    End Sub

    <Fact>
    Public Sub CzyObslugujeNakladke_WylaczoneDlaJnxTrekBuddyIArkuszaJpeg_WlaczoneDlaGeoTiffBezstratnegoIPng()
        Assert.False(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.Jnx, FormatArkusza.GeoTiff))
        Assert.False(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.TrekBuddy, FormatArkusza.GeoTiff))
        Assert.False(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.GeoTiff, FormatArkusza.GeoTiffJpeg))
        Assert.False(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.GeoTiff, FormatArkusza.Jpeg))

        Assert.True(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.GeoTiff, FormatArkusza.GeoTiff))
        Assert.True(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.GeoTiff, FormatArkusza.Png))
        Assert.True(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.MBTiles, FormatArkusza.GeoTiff))
        Assert.True(OpcjeEksportuUi.CzyObslugujeNakladke(RodzajEksportu.KmzGarmin, FormatArkusza.GeoTiff))
    End Sub

    <Fact>
    Public Sub CzyObslugujeSiatkiIRamke_ZgodneZJednoskalowymiFormatami()
        For Each rodzaj In [Enum].GetValues(GetType(RodzajEksportu)).Cast(Of RodzajEksportu)()
            Dim oczekiwaneSiatki = (rodzaj = RodzajEksportu.GeoTiff OrElse rodzaj = RodzajEksportu.KmzGarmin OrElse rodzaj = RodzajEksportu.Kmz)
            Dim oczekiwanaRamka = (rodzaj = RodzajEksportu.GeoTiff)
            Assert.Equal(oczekiwaneSiatki, OpcjeEksportuUi.CzyObslugujeSiatki(rodzaj))
            Assert.Equal(oczekiwanaRamka, OpcjeEksportuUi.CzyObslugujeRamkeArkusza(rodzaj))
        Next
    End Sub

    <Fact>
    Public Sub EtykietaWysylki_RozpoznajeGarminaKmzITelefon()
        Assert.Equal("Wyślij na Garmina…", OpcjeEksportuUi.EtykietaWysylki("C:\mapy\tatry.jnx"))
        Assert.Equal("Wyślij na urządzenie…", OpcjeEksportuUi.EtykietaWysylki("C:\mapy\tatry.kmz"))
        Assert.Equal("Wyślij na telefon…", OpcjeEksportuUi.EtykietaWysylki("C:\mapy\tatry.mbtiles"))
        Assert.Equal("Wyślij na telefon…", OpcjeEksportuUi.EtykietaWysylki(""))
    End Sub

End Class
