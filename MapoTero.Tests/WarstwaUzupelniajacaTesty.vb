'Copyright (C) <2015>  pajakt
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Linq
Imports MapoTero.Core
Imports Xunit

''' <summary>Tryb „8 Tylko w lukach”: warstwa uzupełniająca pobierana tylko pod lukami warstwy leżącej nad nią.</summary>
Public Class WarstwaUzupelniajacaTesty

    Private Const Nieprzezroczysty As Integer = &HFF00FF00
    Private Const Przezroczysty As Integer = &H0
    Private Const Polprzezroczysty As Integer = &H8000FF00

    <Fact>
    Public Sub MaLuki_NieprzezroczystyObrazBezLuk()
        Assert.False(LukiWarstwy.MaLuki({Nieprzezroczysty, Nieprzezroczysty, &HFFFFFFFF}))
    End Sub

    <Fact>
    Public Sub MaLuki_PrzezroczystyLubPolprzezroczystyPikselToLuka()
        Assert.True(LukiWarstwy.MaLuki({Nieprzezroczysty, Przezroczysty}))
        Assert.True(LukiWarstwy.MaLuki({Nieprzezroczysty, Polprzezroczysty}))
    End Sub

    <Fact>
    Public Sub MaLuki_BrakObrazuToLukaNaCalymSegmencie()
        Assert.True(LukiWarstwy.MaLuki(Nothing))
        Assert.True(LukiWarstwy.MaLuki(New Integer() {}))
        Assert.Equal(1.0, LukiWarstwy.UdzialLuk(Nothing))
    End Sub

    <Fact>
    Public Sub UdzialLuk_LiczyPikseleZPrzezroczystoscia()
        Assert.Equal(0.5, LukiWarstwy.UdzialLuk({Nieprzezroczysty, Przezroczysty, Polprzezroczysty, Nieprzezroczysty}))
    End Sub

    <Fact>
    Public Sub TrybUzupelnijLuki_NazwaIOdczytZTekstuIConf()
        Assert.Equal("8 Tylko w lukach", TrybMieszaniaRozszerzenia.NazwaWyswietlana(TrybMieszania.UzupelnijLuki))
        Assert.Equal(TrybMieszania.UzupelnijLuki, TrybMieszaniaRozszerzenia.ZTekstu("8 Tylko w lukach"))
        Assert.Contains("8 Tylko w lukach", TrybMieszaniaRozszerzenia.WszystkieNazwy)
        'indeks nazwy na liście odpowiada wartości trybu (lista trybów w oknie krycia)
        Assert.Equal(CInt(TrybMieszania.UzupelnijLuki), Array.IndexOf(TrybMieszaniaRozszerzenia.WszystkieNazwy, "8 Tylko w lukach"))
        'pozostałe nazwy nie są przez pomyłkę czytane jako nowy tryb
        For Each nazwa In TrybMieszaniaRozszerzenia.WszystkieNazwy.Take(CInt(TrybMieszania.UzupelnijLuki))
            Assert.NotEqual(TrybMieszania.UzupelnijLuki, TrybMieszaniaRozszerzenia.ZTekstu(nazwa))
        Next

        Dim z As New ZestawWarstw()
        z.Dodaj("podklad", 100, "http://a", "A", trybMieszania:=TrybMieszania.UzupelnijLuki)
        z.Dodaj("glowna", 100, "http://b", "B")
        Assert.Equal("7;0", z.TekstTrybowMieszania())
        Assert.Equal({TrybMieszania.UzupelnijLuki, TrybMieszania.Zwykly}, ZestawWarstw.TrybyMieszaniaZTekstu("7;0", 2).ToArray())
    End Sub

    <Fact>
    Public Sub GrupyZapytan_UzupelniajacaOsobnoIUzupelniaGrupeNadNia()
        'ten sam serwer: bez trybu warstwy trafiłyby do jednego zapytania, a uzupełniająca musi być pobierana osobno
        Dim z As New ZestawWarstw()
        z.Dodaj("podklad", 100, "http://a", "A", trybMieszania:=TrybMieszania.UzupelnijLuki)
        z.Dodaj("glowna", 100, "http://a", "A")
        z.Dodaj("opisy", 100, "http://a", "A")
        Dim g = z.GrupyZapytan()
        Assert.Equal(2, g.Count)
        Assert.True(g(0).Uzupelniajaca)
        Assert.Equal({"glowna", "opisy"}, g(1).Warstwy.ToArray())
        Assert.True(GrupaZapytania.CzyUzupelnienie(g, 0))
        Assert.False(GrupaZapytania.CzyUzupelnienie(g, 1))
    End Sub

    <Fact>
    Public Sub CzyUzupelnienie_NaWierzchuLubPodInnaUzupelniajacaNie()
        Dim z As New ZestawWarstw()
        z.Dodaj("a", 100, "http://a", "A", trybMieszania:=TrybMieszania.UzupelnijLuki)
        z.Dodaj("b", 100, "http://b", "B", trybMieszania:=TrybMieszania.UzupelnijLuki)
        Dim g = z.GrupyZapytan()
        'pod inną uzupełniającą - jeden poziom uzupełniania; na wierzchu - nie ma czego uzupełniać
        Assert.False(GrupaZapytania.CzyUzupelnienie(g, 0))
        Assert.False(GrupaZapytania.CzyUzupelnienie(g, 1))
        Assert.False(GrupaZapytania.CzyUzupelnienie(Nothing, 0))
    End Sub

    <Fact>
    Public Sub Naloz_TrybUzupelnijLukiDzialaJakZwykly()
        Dim celZwykly = {&HFFFF0000, &HFFFF0000}
        Dim celLuki = {&HFFFF0000, &HFFFF0000}
        Dim warstwa = {Nieprzezroczysty, Polprzezroczysty}
        NakladanieWarstw.Naloz(celZwykly, warstwa, 100, TrybMieszania.Zwykly)
        NakladanieWarstw.Naloz(celLuki, warstwa, 100, TrybMieszania.UzupelnijLuki)
        Assert.Equal(celZwykly, celLuki)
    End Sub
End Class
