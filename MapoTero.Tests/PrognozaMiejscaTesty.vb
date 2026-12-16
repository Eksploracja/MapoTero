'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class PrognozaMiejscaTesty

    <Fact>
    Public Sub Oblicz_DwaWoluminyPrzykladTestowy3E_NieSumujeWolnegoMiejsca()
        Const GB As Long = 1024L * 1024L * 1024L
        Dim zadanie As New ZadanieZapotrzebowaniaMiejsca With {
            .FolderSesji = "D:\MapoTero\download\Sleza",
            .SciezkaPlikuWynikowego = "C:\Mapy\Sleza.mbtiles",
            .FolderRoboczy = "C:\Mapy",
            .NoweSegmentyBajty = 2L * GB,
            .KaflePomocniczeBajty = GB \ 2L,
            .PlikWynikowyBajty = (12L * GB) \ 10L,
            .PlikiRoboczeBajty = (4L * GB) \ 10L
        }

        Dim wyniki = PrognozaMiejsca.Oblicz(
            zadanie,
            Function(korzen)
                If korzen.StartsWith("D:", StringComparison.OrdinalIgnoreCase) Then Return 3L * GB
                If korzen.StartsWith("C:", StringComparison.OrdinalIgnoreCase) Then Return 1L * GB
                Return Nothing
            End Function)

        Dim d = wyniki.Single(Function(w) w.KorzenWoluminu.StartsWith("D:", StringComparison.OrdinalIgnoreCase))
        Dim c = wyniki.Single(Function(w) w.KorzenWoluminu.StartsWith("C:", StringComparison.OrdinalIgnoreCase))

        Assert.False(d.CzyNiedobor)
        Assert.Equal(GB \ 2L, d.PrzewidywanyZapasBajty.Value)

        Assert.True(c.CzyNiedobor)
        Assert.Equal(1L * GB - ((12L * GB) \ 10L + (4L * GB) \ 10L), c.PrzewidywanyZapasBajty.Value)
    End Sub

    <Fact>
    Public Sub Oblicz_UwzgledniaKopiePodmianyIObslugujeBrakPomiaru()
        Dim zadanie As New ZadanieZapotrzebowaniaMiejsca With {
            .FolderSesji = "D:\Sesja",
            .SciezkaPlikuWynikowego = "D:\Wynik\mapa.mbtiles",
            .PlikWynikowyBajty = 1000,
            .PlikiRoboczeBajty = 500,
            .KopiaPodmianyBajty = 800,
            .CzyPodmianaIstniejacego = True
        }

        Dim wyniki = PrognozaMiejsca.Oblicz(zadanie, Function(k) Nothing)
        Assert.Single(wyniki)
        Assert.True(wyniki(0).CzyBrakPomiaru)
        Assert.Equal(2300L, wyniki(0).SzczytDodatkowegoZapotrzebowaniaBajty)
    End Sub

End Class
