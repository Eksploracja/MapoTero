'Copyright (C) <2015-2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Logika poprawek z paczki A przeglądu interfejsu (docs-ai/audyt/09-interfejs.md, rozdz. 7):
''' „Usuń pobrane” (IN-G04), nadpisywanie plików eksportu CAD (UI-01) i profil NMT bez danych (UI-05).
''' </summary>
Public Class PrzegladInterfejsuATesty

    <Fact>
    Public Sub UsunPobrane_WybieraTylkoSegmentyIPlikiSesji()
        Dim folder = "D:\GIS\Projekt"
        Dim pliki = {"_01_02.jpg", "_01_02.jgw", "_01_02.map", "_01_02.jpg.aux.xml", "_12_100.png",
                     "conf.txt", "korytarz.txt", "error.txt", "siatka_kilometrowa.txt",
                     "raport.docx", "_notatki.txt", "_1.jpg", "mapa.kmz", "Projekt.qgz", "_01_02"}.
            Select(Function(n) Path.Combine(folder, n)).ToList()

        Dim wynik = KonfiguracjaSesji.PlikiPobranejSesji(pliki, "_", StylNumeracji.WierszKolumna).
            Select(Function(p) Path.GetFileName(p)).ToList()

        Assert.Equal({"_01_02.jpg", "_01_02.jgw", "_01_02.map", "_01_02.jpg.aux.xml", "_12_100.png",
                      "conf.txt", "korytarz.txt", "error.txt", "siatka_kilometrowa.txt"}, wynik)
    End Sub

    <Fact>
    Public Sub UsunPobrane_NumeracjaKolejnaITrekBuddy()
        Dim pliki = {"seg1.jpg", "seg07.tab", "seg_0_512.png", "seg_0_512.map", "segA.jpg", "seg.jpg", "inny1.jpg", "seg1"}

        Dim wynik = KonfiguracjaSesji.PlikiPobranejSesji(pliki, "seg", StylNumeracji.Kolejny)

        Assert.Equal({"seg1.jpg", "seg07.tab", "seg_0_512.png", "seg_0_512.map"}, wynik)
    End Sub

    <Fact>
    Public Sub UsunPobrane_PustaListaINothing()
        Assert.Empty(KonfiguracjaSesji.PlikiPobranejSesji(Nothing, "_", StylNumeracji.WierszKolumna))
        Assert.Empty(KonfiguracjaSesji.PlikiPobranejSesji({"zdjecie.jpg"}, Nothing, StylNumeracji.WierszKolumna))
    End Sub

    <Fact>
    Public Sub EksportCad_PotwierdzonyDxfNieZwalniaSkryptow()
        Dim istniejace As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"C:\cad\Mapa.dxf", "C:\cad\Mapa.scr"}
        Dim istnieje As Func(Of String, Boolean) = Function(p) istniejace.Contains(p)

        'okno zapisu potwierdziło Mapa.dxf - istniejący Mapa.scr nadal wymaga pytania
        Assert.Equal({"C:\cad\Mapa.scr"},
                     EksportCad.PlikiDoNadpisania("C:\cad\Mapa.dxf", True, True, True, dxfPotwierdzony:=True, istnieje:=istnieje))
        Assert.Equal({"C:\cad\Mapa.dxf", "C:\cad\Mapa.scr"},
                     EksportCad.PlikiDoNadpisania("C:\cad\Mapa.dxf", True, True, False, dxfPotwierdzony:=False, istnieje:=istnieje))
        'niezaznaczony format nie jest nadpisywany
        Assert.Empty(EksportCad.PlikiDoNadpisania("C:\cad\Mapa.dxf", False, False, True, dxfPotwierdzony:=False, istnieje:=istnieje))
    End Sub

    Private Shared Function Punkty(n As Integer) As List(Of PunktGeo)
        Return Enumerable.Range(0, n).Select(Function(i) New PunktGeo(50.0 + i * 0.001, 20.0)).ToList()
    End Function

    <Fact>
    Public Sub ProfilNmt_SameBrakiDanych_BezZapisu()
        Dim st = ProfilNmt.ObliczStatystyki(Punkty(3), {Double.NaN, Double.NaN, Double.NaN})
        Assert.False(st.MaDane)
        Assert.Equal(0, st.PunktyZDanymi)
        Assert.Contains("żadnego punktu", st.OpisPokrycia())
    End Sub

    <Fact>
    Public Sub ProfilNmt_CzescioweIPelnePokrycie()
        Dim czesc = ProfilNmt.ObliczStatystyki(Punkty(3), {120.0, Double.NaN, 125.0})
        Assert.True(czesc.MaDane)
        Assert.Equal(2, czesc.PunktyZDanymi)
        Assert.Contains("2 z 3", czesc.OpisPokrycia())

        Dim pelne = ProfilNmt.ObliczStatystyki(Punkty(3), {120.0, 121.0, 125.0})
        Assert.True(pelne.MaDane)
        Assert.Null(pelne.OpisPokrycia())
    End Sub

End Class
