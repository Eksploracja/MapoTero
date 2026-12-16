'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports MapoTero.Core
Imports Xunit

Public Class PlanCzyszczeniaTesty

    <Fact>
    Public Sub ZbudujPlan_ChroniSegmentySesjeMapyWarstwyJsonIBazeIndeksu()
        Dim miniatury = "C:\Cache\biblioteka\prof1\miniatury"
        Dim galeria = "C:\Cache\galeria_cache"

        Dim zrodla = {
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = Path.Combine(miniatury, "1.png"), .KategoriaPliku = KategoriaPlikuMapy.Biblioteka, .RozmiarBajty = 100},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = "C:\Cache\biblioteka\prof1\biblioteka.sqlite", .KategoriaPliku = KategoriaPlikuMapy.Biblioteka, .RozmiarBajty = 200},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = Path.Combine(galeria, "warstwy.json"), .KategoriaPliku = KategoriaPlikuMapy.Galeria, .RozmiarBajty = 300},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = Path.Combine(galeria, "probka.webp"), .KategoriaPliku = KategoriaPlikuMapy.Galeria, .RozmiarBajty = 400},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = "D:\Sesja\_kafle_wmts\15\1.png", .KategoriaPliku = KategoriaPlikuMapy.KaflePomocnicze, .RozmiarBajty = 500, .CzySesjaZakonczonaINieaktywna = True},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = "D:\SesjaAktywna\_kafle_wmts\15\2.png", .KategoriaPliku = KategoriaPlikuMapy.KaflePomocnicze, .RozmiarBajty = 600, .CzySesjaZakonczonaINieaktywna = False},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = "D:\Sesja\Sleza_01_01.jpg", .KategoriaPliku = KategoriaPlikuMapy.SegmentSesji, .RozmiarBajty = 700},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = "D:\Sesja\conf.txt", .KategoriaPliku = KategoriaPlikuMapy.KonfiguracjaSesji, .RozmiarBajty = 800},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = "D:\Mapy\gotowa.mbtiles", .KategoriaPliku = KategoriaPlikuMapy.GotoweOpracowanie, .RozmiarBajty = 900},
            New ZrodloKandydataCzyszczenia With {.PelnaSciezka = "D:\Mapy\prywatny.docx", .KategoriaPliku = KategoriaPlikuMapy.Nierozpoznany, .RozmiarBajty = 1000}
        }

        Dim plan = PlanCzyszczenia.ZbudujPlan(zrodla, miniatury, galeria, True, True, True, True)

        Assert.Equal(3, plan.Count)
        Assert.Contains(plan, Function(p) p.PelnaSciezka.EndsWith("1.png") AndAlso p.Kategoria = KategoriaCzyszczeniaBufora.MiniaturyBiblioteki)
        Assert.Contains(plan, Function(p) p.PelnaSciezka.EndsWith("probka.webp") AndAlso p.Kategoria = KategoriaCzyszczeniaBufora.GaleriaCache)
        Assert.Contains(plan, Function(p) p.PelnaSciezka.EndsWith("D:\Sesja\_kafle_wmts\15\1.png"))
    End Sub

End Class
