'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Drawing
Imports System.Threading.Tasks
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>Renderer nakładek wektorowych: poligony z otworami, ślady, ikony POI, etykiety, notatki, pasy i równoległość.</summary>
Public Class RendererNakladekWektorowychTesty

    ' obraz 200x200 px = 10 x 10 stopni: x = długość * 20, y = (10 - szerokość) * 20
    Private Shared ReadOnly Zakres As New ZakresAABB(0, 0, 10, 10)

    Private Shared Function NaObraz(p As PunktGeo) As PointF
        Return New PointF(CSng(p.Dlugosc * 20.0), CSng((10.0 - p.Szerokosc) * 20.0))
    End Function

    Private Shared Function Pkt(szerokosc As Double, dlugosc As Double) As PunktGeo
        Return New PunktGeo(szerokosc, dlugosc)
    End Function

    Private Shared Function Biala(Optional szer As Integer = 200, Optional wys As Integer = 200) As Bitmap
        Dim bmp As New Bitmap(szer, wys, Imaging.PixelFormat.Format32bppArgb)
        Using g = Graphics.FromImage(bmp)
            g.Clear(Color.White)
        End Using
        Return bmp
    End Function

    Private Shared Function Zestaw(warstwa As WarstwaWektorowa) As ZestawNakladekWektorowych
        warstwa.PrzeliczAabb()
        Dim z As New ZestawNakladekWektorowych()
        z.Warstwy.Add(warstwa)
        Return z
    End Function

    Private Shared Function Rozni(a As Bitmap, b As Bitmap, tlo As Color) As Integer
        Dim n = 0
        For y = 0 To a.Height - 1
            For x = 0 To a.Width - 1
                If a.GetPixel(x, y).ToArgb() <> b.GetPixel(x, y).ToArgb() Then n += 1
            Next
        Next
        Return n
    End Function

    Private Shared Function LiczbaNieTla(bmp As Bitmap, tlo As Color) As Integer
        Dim n = 0
        For y = 0 To bmp.Height - 1
            For x = 0 To bmp.Width - 1
                If bmp.GetPixel(x, y).ToArgb() <> tlo.ToArgb() Then n += 1
            Next
        Next
        Return n
    End Function

    Private Shared Function StylBezObwodek() As StylWarstwyWektorowej
        Return New StylWarstwyWektorowej With {
            .KolorLiniiArgb = &HFFFF0000, .GruboscLiniiPx = 2.5F, .ObwodkaLinii = False,
            .KolorWypelnieniaArgb = &HFF00AA00, .KrycieWypelnieniaProcent = 100,
            .PokazujEtykiety = False}
    End Function

    <Fact>
    Public Sub Poligon_ZOtworem_OtworZostajePusty()
        Dim w As New WarstwaWektorowa() With {.Styl = StylBezObwodek()}
        Dim otwor = New List(Of PunktGeo) From {Pkt(4, 4), Pkt(4, 6), Pkt(6, 6), Pkt(6, 4)}
        w.Poligony.Add(New PoligonWektorowy(
            New List(Of PunktGeo) From {Pkt(1, 1), Pkt(1, 9), Pkt(9, 9), Pkt(9, 1)},
            New List(Of IEnumerable(Of PunktGeo)) From {otwor}, "", Nothing, Nothing))
        Using bmp = Biala()
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Assert.Equal(Color.White.ToArgb(), bmp.GetPixel(100, 100).ToArgb()) ' środek otworu
            Assert.Equal(Color.FromArgb(255, 0, &HAA, 0).ToArgb(), bmp.GetPixel(50, 50).ToArgb()) ' pierścień
            Assert.Equal(Color.White.ToArgb(), bmp.GetPixel(5, 5).ToArgb()) ' poza poligonem
        End Using
    End Sub

    <Fact>
    Public Sub Poligon_PrzykrywajacyCalyObraz_WypelniaWszystko()
        Dim w As New WarstwaWektorowa() With {.Styl = StylBezObwodek()}
        w.Poligony.Add(New PoligonWektorowy(
            New List(Of PunktGeo) From {Pkt(-500, -500), Pkt(-500, 500), Pkt(500, 500), Pkt(500, -500)}, Nothing, "", Nothing, Nothing))
        Using bmp = Biala()
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Assert.Equal(Color.FromArgb(255, 0, &HAA, 0).ToArgb(), bmp.GetPixel(0, 0).ToArgb())
            Assert.Equal(Color.FromArgb(255, 0, &HAA, 0).ToArgb(), bmp.GetPixel(199, 199).ToArgb())
        End Using
    End Sub

    <Fact>
    Public Sub Slad_ZKolorem_ZPunktamiDalekoPozaKadrem_NieRzucaWyjatku()
        Dim styl = StylBezObwodek()
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        ' 5 stopni = 100 px; punkty w +-50 stopni to +-1 mld px (współrzędne, które wcześniej przepełniały GDI+)
        Dim f = Function(p As PunktGeo) New PointF(CSng(p.Dlugosc * 2.0E+7), CSng((10.0 - p.Szerokosc) * 20.0))
        w.Linie.Add(New LiniaWektorowa(New List(Of PunktGeo) From {Pkt(5, 0.000001), Pkt(1.0E+9, 1.0E+9)}, "", Nothing, Nothing))
        w.Linie.Add(New LiniaWektorowa(New List(Of PunktGeo) From {Pkt(5, -50), Pkt(5, 50)}, "", &HFF0000FF, Nothing))
        Using bmp = Biala()
            Dim wyjatek = Record.Exception(Sub() RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), New ZakresAABB(-100, -100, 100, 100), f))
            Assert.Null(wyjatek)
            ' ślad z pliku (niebieski) przechodzi przez cały obraz na wysokości y = 100
            Assert.Equal(Color.FromArgb(255, 0, 0, 255).ToArgb(), bmp.GetPixel(100, 100).ToArgb())
            Assert.Equal(Color.FromArgb(255, 0, 0, 255).ToArgb(), bmp.GetPixel(3, 100).ToArgb())
        End Using
    End Sub

    <Fact>
    Public Sub Slad_KolorWarstwy_GdyWylaczonoKoloryZPliku()
        Dim styl = StylBezObwodek()
        styl.UzyjKolorowZPliku = False
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        w.Linie.Add(New LiniaWektorowa(New List(Of PunktGeo) From {Pkt(5, 0), Pkt(5, 10)}, "", &HFF0000FF, Nothing))
        Using bmp = Biala()
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Assert.Equal(Color.FromArgb(255, 255, 0, 0).ToArgb(), bmp.GetPixel(100, 100).ToArgb())
        End Using
    End Sub

    <Fact>
    Public Sub Ikona_WystajacaPozaKadr_JestNarysowanaDziekiBuforowi()
        Dim styl = StylBezObwodek()
        styl.KolorIkonyArgb = &HFF123456
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        ' środek kropki 3 px na lewo od obrazu (zakres kafla = obraz): kropka o promieniu 7 px zachodzi na x = 0..3
        w.Punkty.Add(New PunktWektorowy(Pkt(5, -3.0 / 20.0), "", "", IkonaPoi.Kropka, Nothing, Nothing))
        ' punkt w całości poza buforem nie może nic narysować
        w.Punkty.Add(New PunktWektorowy(Pkt(1, 100), "", "", IkonaPoi.Kropka, Nothing, Nothing))
        Using bmp = Biala()
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Assert.Equal(Color.FromArgb(255, &H12, &H34, &H56).ToArgb(), bmp.GetPixel(1, 100).ToArgb())
        End Using
    End Sub

    <Fact>
    Public Sub Ikona_Kropka_MaBialaObwodke()
        Dim styl = StylBezObwodek()
        styl.RozmiarIkonyPx = 14.0F
        styl.KolorIkonyArgb = &HFF000000
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        w.Punkty.Add(New PunktWektorowy(Pkt(5, 5), "", "", IkonaPoi.Kropka, Nothing, Nothing))
        Using bmp As New Bitmap(200, 200, Imaging.PixelFormat.Format32bppArgb)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.DarkGreen)
            End Using
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Assert.Equal(Color.Black.ToArgb(), bmp.GetPixel(100, 100).ToArgb())
            Dim obwodka = bmp.GetPixel(108, 100) ' GDI+: piksel 108 obejmuje 107,5..108,5, a obwódka sięga 8,2 px od środka
            Assert.True(obwodka.R > 100 AndAlso obwodka.G > 150 AndAlso obwodka.B > 100, "Brak białej obwódki ikony: " & obwodka.ToString())
            Assert.Equal(Color.DarkGreen.ToArgb(), bmp.GetPixel(115, 100).ToArgb())
        End Using
    End Sub

    <Theory>
    <InlineData(IkonaPoi.Kropka)>
    <InlineData(IkonaPoi.Pinezka)>
    <InlineData(IkonaPoi.Flaga)>
    <InlineData(IkonaPoi.Namiot)>
    <InlineData(IkonaPoi.Parking)>
    <InlineData(IkonaPoi.Schronisko)>
    <InlineData(IkonaPoi.Szczyt)>
    <InlineData(IkonaPoi.Zrodlo)>
    <InlineData(IkonaPoi.Uwaga)>
    <InlineData(IkonaPoi.Notatka)>
    Public Sub Ikona_Kazda_RysujeWidoczneKolorowePiksele(ikona As IkonaPoi)
        Dim styl = StylBezObwodek()
        styl.RozmiarIkonyPx = 20.0F
        styl.KolorIkonyArgb = &HFFC00000
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        w.Punkty.Add(New PunktWektorowy(Pkt(5, 5), "", "", ikona, Nothing, Nothing))
        Using bmp = Biala()
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Dim kolorowe = 0
            For y = 0 To 199
                For x = 0 To 199
                    If bmp.GetPixel(x, y).ToArgb() = Color.FromArgb(255, &HC0, 0, 0).ToArgb() Then kolorowe += 1
                Next
            Next
            Assert.True(kolorowe > 20, ikona.ToString() & ": za mało pikseli ikony (" & kolorowe & ")")
        End Using
    End Sub

    <Fact>
    Public Sub Etykieta_Poligonu_MaHaloIPomijanaPonizejMinZoom()
        Dim styl = StylBezObwodek()
        styl.KolorWypelnieniaArgb = 0
        styl.PokazujEtykiety = True
        styl.ObwodkaTekstu = True
        styl.RozmiarCzcionkiPt = 12.0F
        styl.MinZoomEtykiet = 12
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        w.Poligony.Add(New PoligonWektorowy(
            New List(Of PunktGeo) From {Pkt(3, 3), Pkt(3, 7), Pkt(7, 7), Pkt(7, 3)}, Nothing, "123/4", Nothing, Nothing))
        Dim zestawW = Zestaw(w)
        Using bmp = Biala(), bmpZoom = Biala(), bmpDaleko = Biala()
            RendererNakladekWektorowych.Naloz(bmp, zestawW, Zakres, AddressOf NaObraz)
            RendererNakladekWektorowych.Naloz(bmpZoom, zestawW, Zakres, AddressOf NaObraz, poziomZoom:=14)
            RendererNakladekWektorowych.Naloz(bmpDaleko, zestawW, Zakres, AddressOf NaObraz, poziomZoom:=8)
            ' obrys poligonu leży na krawędziach (x=60..140); środek 80..120 to tylko etykieta
            Dim wnetrze = New Rectangle(70, 70, 60, 60)
            Dim ciemne = 0, biale = 0
            For y = wnetrze.Top To wnetrze.Bottom - 1
                For x = wnetrze.Left To wnetrze.Right - 1
                    Dim c = bmp.GetPixel(x, y)
                    If c.R < 100 AndAlso c.G < 100 Then ciemne += 1
                Next
            Next
            Assert.True(ciemne > 15, "Etykieta numeru działki nie została narysowana")
            Assert.Equal(0, Rozni(bmp, bmpZoom, Color.White))
            Dim obrysDaleko = LiczbaNieTla(bmpDaleko, Color.White)
            Dim obrysZEtykieta = LiczbaNieTla(bmp, Color.White)
            Assert.True(obrysZEtykieta > obrysDaleko, "Poniżej MinZoomEtykiet etykieta powinna być pominięta")
            biale = obrysDaleko
        End Using
    End Sub

    <Fact>
    Public Sub Notatka_RysujeDymekNadIkona()
        Dim styl = StylBezObwodek()
        styl.PokazujEtykiety = True
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        w.Punkty.Add(New PunktWektorowy(Pkt(5, 5), "", "Sprawdzić studnię przy drodze polnej", IkonaPoi.Notatka, Nothing, Nothing))
        Using bmp = Biala()
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Dim nadIkona = 0
            For y = 50 To 90
                For x = 20 To 180
                    If bmp.GetPixel(x, y).ToArgb() <> Color.White.ToArgb() Then nadIkona += 1
                Next
            Next
            Assert.True(nadIkona > 100, "Dymek notatki nie został narysowany nad ikoną")
        End Using
    End Sub

    <Fact>
    Public Sub WarstwaNiewidoczna_NicNieRysuje()
        Dim w As New WarstwaWektorowa() With {.Styl = StylBezObwodek(), .Widoczna = False}
        w.Linie.Add(New LiniaWektorowa(New List(Of PunktGeo) From {Pkt(5, 0), Pkt(5, 10)}, "", Nothing, Nothing))
        Using bmp = Biala()
            RendererNakladekWektorowych.Naloz(bmp, Zestaw(w), Zakres, AddressOf NaObraz)
            Assert.Equal(0, LiczbaNieTla(bmp, Color.White))
        End Using
    End Sub

    Private Shared Function BogataWarstwa() As ZestawNakladekWektorowych
        Dim styl As New StylWarstwyWektorowej With {
            .GruboscLiniiPx = 3.0F, .StylLinii = StylLiniiWektorowej.Przerywana, .ObwodkaLinii = True,
            .KolorWypelnieniaArgb = &HFF3366CC, .KrycieWypelnieniaProcent = 30,
            .PokazujEtykiety = True, .RozmiarCzcionkiPt = 10.0F, .RozmiarIkonyPx = 18.0F}
        Dim w As New WarstwaWektorowa() With {.Styl = styl}
        ' poligon z otworem przecinający granicę pasów (y = 100 px czyli szerokość 5)
        w.Poligony.Add(New PoligonWektorowy(
            New List(Of PunktGeo) From {Pkt(8, 1.3), Pkt(8, 8.1), Pkt(2.2, 8.1), Pkt(2.2, 1.3)},
            New List(Of IEnumerable(Of PunktGeo)) From {New List(Of PunktGeo) From {Pkt(6.1, 3.3), Pkt(6.1, 4.9), Pkt(4.3, 4.9), Pkt(4.3, 3.3)}},
            "17/2", Nothing, Nothing))
        w.Linie.Add(New LiniaWektorowa(New List(Of PunktGeo) From {Pkt(9.5, 0.5), Pkt(5.05, 4.5), Pkt(3.1, 9.5)}, "Szlak", &HFF008800, Nothing))
        Dim ikony() As IkonaPoi = {IkonaPoi.Pinezka, IkonaPoi.Flaga, IkonaPoi.Namiot, IkonaPoi.Parking, IkonaPoi.Schronisko,
                                   IkonaPoi.Szczyt, IkonaPoi.Zrodlo, IkonaPoi.Uwaga, IkonaPoi.Notatka, IkonaPoi.Kropka}
        For i = 0 To ikony.Length - 1
            w.Punkty.Add(New PunktWektorowy(Pkt(5.1 + (i Mod 3) * 0.15 - 0.3, 1.0 + i * 0.9), "P" & i, "Notatka numer " & i & " z dłuższym opisem", ikony(i), Nothing, Nothing))
        Next
        Return Zestaw(w)
    End Function

    <Fact>
    Public Sub Pasy_DajaTenSamObrazCoCalyObraz()
        Dim zestawW = BogataWarstwa()
        Using calosc = Biala(), gora = Biala(200, 100), dol = Biala(200, 100)
            RendererNakladekWektorowych.Naloz(calosc, zestawW, Zakres, AddressOf NaObraz)
            RendererNakladekWektorowych.Naloz(gora, zestawW, Zakres, AddressOf NaObraz, offsetY:=0)
            RendererNakladekWektorowych.Naloz(dol, zestawW, Zakres, AddressOf NaObraz, offsetY:=100)
            Assert.True(LiczbaNieTla(calosc, Color.White) > 1000, "Test musi coś narysować")
            Dim roznice = 0
            For y = 0 To 99
                For x = 0 To 199
                    If calosc.GetPixel(x, y).ToArgb() <> gora.GetPixel(x, y).ToArgb() Then roznice += 1
                    If calosc.GetPixel(x, y + 100).ToArgb() <> dol.GetPixel(x, y).ToArgb() Then roznice += 1
                Next
            Next
            Assert.Equal(0, roznice)
        End Using
    End Sub

    <Fact>
    Public Sub Rownolegle_16Bitmap_TenSamZestaw_BezWyjatkowIZTymSamymWynikiem()
        Dim zestawW = BogataWarstwa()
        Dim wzorzec = Biala()
        RendererNakladekWektorowych.Naloz(wzorzec, zestawW, Zakres, AddressOf NaObraz, kontrolujKolizjeEtykiet:=True)
        Dim wyniki(15) As Bitmap
        Try
            Parallel.For(0, 16, Sub(i)
                                    Dim bmp = Biala()
                                    RendererNakladekWektorowych.Naloz(bmp, zestawW, Zakres, AddressOf NaObraz, kontrolujKolizjeEtykiet:=True)
                                    wyniki(i) = bmp
                                End Sub)
            For Each b In wyniki
                Assert.Equal(0, Rozni(wzorzec, b, Color.White))
            Next
        Finally
            wzorzec.Dispose()
            For Each b In wyniki
                If b IsNot Nothing Then b.Dispose()
            Next
        End Try
    End Sub


    ''' <summary>
    ''' Długa etykieta przechodzi na sąsiedni kafel, choć jej obiekt leży dalej od krawędzi niż bufor ikon.
    ''' Prawy kafel musi wyglądać tak jak prawa połowa obrazu narysowanego w całości.
    ''' </summary>
    <Theory>
    <InlineData("punkt")>
    <InlineData("poligon")>
    <InlineData("linia")>
    Public Sub DlugaEtykieta_NieJestUcietaNaGranicyKafli(rodzaj As String)
        Const tekst As String = "Rezerwat przyrody Wielki Las nad Wartą i okolice Wronek"
        Dim w As New WarstwaWektorowa()
        w.Styl.RozmiarCzcionkiPt = 12.0F
        Select Case rodzaj
            Case "punkt" : w.Punkty.Add(New PunktWektorowy(Pkt(5, 5), tekst, "", IkonaPoi.Kropka, Nothing, Nothing))
            Case "poligon" : w.Poligony.Add(New PoligonWektorowy({Pkt(4.8, 5), Pkt(5.2, 5), Pkt(5.2, 6), Pkt(4.8, 6)}, Nothing, tekst, Nothing, Nothing))
            Case Else : w.Linie.Add(New LiniaWektorowa({Pkt(5, 5), Pkt(5, 6)}, tekst, Nothing, Nothing))
        End Select
        Dim z = Zestaw(w)
        Using calosc = Biala(512, 200), kafel = Biala(256, 200)
            RendererNakladekWektorowych.Naloz(calosc, z, New ZakresAABB(0, 0, 25.6, 10), AddressOf NaObraz)
            RendererNakladekWektorowych.Naloz(kafel, z, New ZakresAABB(12.8, 0, 25.6, 10),
                Function(p) New PointF(CSng(p.Dlugosc * 20.0 - 256.0), CSng((10.0 - p.Szerokosc) * 20.0)))
            Using prawa = calosc.Clone(New Rectangle(256, 0, 256, 200), Imaging.PixelFormat.Format32bppArgb)
                Dim oczekiwane = LiczbaNieTla(prawa, Color.White)
                Assert.True(oczekiwane > 100, "etykieta powinna wchodzić na prawy kafel")
                Assert.InRange(LiczbaNieTla(kafel, Color.White), CInt(oczekiwane * 0.9), CInt(oczekiwane * 1.1))
            End Using
        End Using
    End Sub
End Class
