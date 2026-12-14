'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Drawing
Imports System.Windows.Forms
Imports Xunit

Public Class NazwyWybranychWarstwTesty
    <Fact>
    Public Sub PodzialZachowujeSkaleIUklad()
        Using obraz As New Bitmap(320, 80), g = Graphics.FromImage(obraz), pismo As New Font("Segoe UI", 9.25F)
            For Each rok In {"1942", "1965", "1992"}
                Dim nazwa = "1:10 000, układ " & rok
                Dim wynik = MapoTero.ListaWarstw.LinieNazwy(g, nazwa, pismo, 80, True)
                Assert.Equal("1:10 000,", wynik.Gora)
                Assert.Equal("układ " & rok, wynik.Dol)
                Assert.Equal(nazwa, MapoTero.ListaWarstw.LinieNazwy(g, nazwa, pismo, 300, False).Gora)
            Next
        End Using
    End Sub

    <Fact>
    Public Sub SkrotMiesciSieIZachowujeKoniec()
        Using obraz As New Bitmap(320, 80), g = Graphics.FromImage(obraz), pismo As New Font("Segoe UI", 9.25F)
            Const nazwa = "Ortofotomapa o wysokiej rozdzielczości z nalotu 2025"
            For Each dwie In {False, True}
                Dim wynik = MapoTero.ListaWarstw.LinieNazwy(g, nazwa, pismo, 92, dwie)
                Assert.StartsWith("Orto", wynik.Gora)
                Assert.Contains("…", wynik.Gora & wynik.Dol)
                Assert.EndsWith("2025", wynik.Gora & wynik.Dol)
                For Each linia In {wynik.Gora, wynik.Dol}
                    Assert.True(TextRenderer.MeasureText(g, linia, pismo, Size.Empty,
                        TextFormatFlags.NoPadding Or TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix).Width <= 92)
                Next
            Next
        End Using
    End Sub
End Class
