'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports MapoTero.Core

''' <summary>
''' Wspólny, wielowątkowy renderer własnych nakładek wektorowych (<see cref="ZestawNakladekWektorowych"/>) na bitmapie
''' arkusza, strony Atlasu PDF, kafla KMZ i kafla piramidy. Cały stan rysowania (pióra, pędzle, czcionki, ścieżki,
''' lista zajętych miejsc na etykiety) powstaje lokalnie w jednym wywołaniu - metody statyczne nie współdzielą
''' żadnych zmiennych, więc <see cref="Naloz"/> można wołać równolegle (<c>Parallel.For</c> w eksporcie piramidy).
''' </summary>
Public NotInheritable Class RendererNakladekWektorowych

    ''' <summary>
    ''' Margines (px) wokół obrazu, do którego przycinane są łamane i pierścienie poligonów. Duży, żeby przycięcie nie zmieniało
    ''' widocznych pikseli (w tym fazy kreskowania linii przerywanych), a jednocześnie współrzędne dla GDI+ były bezpieczne (MT-060).
    ''' </summary>
    Friend Const MarginesPrzycinaniaPx As Single = 8000.0F

    ''' <summary>Bufor (px przy skali 1) dla obiektów wystających poza kadr: ikony, etykiety i dymki z sąsiedniego kafla.</summary>
    Friend Const BuforKadruPx As Double = 120.0

    ''' <summary>Najdłuższa rysowana etykieta (dłuższy tekst kończy się wielokropkiem).</summary>
    Private Const MaksZnakowEtykiety As Integer = 60

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Rysuje widoczne warstwy zestawu na bitmapie.
    ''' </summary>
    ''' <param name="cel">Bitmapa celu (kafel, arkusz albo pas arkusza).</param>
    ''' <param name="zestaw">Zestaw nakładek (tylko do odczytu - nie jest zmieniany).</param>
    ''' <param name="zakresWgs84">Zasięg bitmapy w WGS84 (Wschod = długość, Polnoc = szerokość); służy do wstępnego odsiewania obiektów.</param>
    ''' <param name="naObraz">Przeliczenie punktu WGS84 na piksel CAŁEGO obrazu (także dla pasa - patrz <paramref name="offsetY"/>).</param>
    ''' <param name="skalaStylu">Mnożnik grubości, rozmiarów ikon i czcionek (np. dpi / 150).</param>
    ''' <param name="offsetY">Wiersz całego obrazu, od którego zaczyna się bitmapa (rysowanie pasami).</param>
    ''' <param name="poziomZoom">Powiększenie kafla (0 - brak, etykiety zawsze); poniżej <c>MinZoomEtykiet</c> warstwy bez etykiet.</param>
    ''' <param name="kontrolujKolizjeEtykiet">Pomijanie etykiet nachodzących na już narysowane (tylko całe arkusze i strony).</param>
    Public Shared Sub Naloz(cel As Bitmap, zestaw As ZestawNakladekWektorowych, zakresWgs84 As ZakresAABB,
                            naObraz As Func(Of PunktGeo, PointF),
                            Optional skalaStylu As Single = 1.0F,
                            Optional offsetY As Integer = 0,
                            Optional poziomZoom As Integer = 0,
                            Optional kontrolujKolizjeEtykiet As Boolean = False)
        If cel Is Nothing OrElse zestaw Is Nothing OrElse naObraz Is Nothing Then Return
        If Not zestaw.MaAktywne Then Return
        Using g = Graphics.FromImage(cel)
            RysujNaGraphics(g, zestaw, zakresWgs84, naObraz, cel.Width, cel.Height, skalaStylu, offsetY, poziomZoom, kontrolujKolizjeEtykiet)
        End Using
    End Sub

    ''' <summary>
    ''' To samo co <see cref="Naloz"/>, ale na istniejącym <see cref="Graphics"/> (np. strona Atlasu PDF wewnątrz obcięcia do pola mapy).
    ''' Przesunięcie pasa uwzględniane jest we współrzędnych punktów, a nie w transformacji, żeby przycinanie łamanych
    ''' działało na małych liczbach niezależnie od wysokości całego obrazu.
    ''' </summary>
    Public Shared Sub RysujNaGraphics(g As Graphics, zestaw As ZestawNakladekWektorowych, zakresWgs84 As ZakresAABB,
                                      naObraz As Func(Of PunktGeo, PointF), szerokoscPx As Integer, wysokoscPx As Integer,
                                      Optional skalaStylu As Single = 1.0F,
                                      Optional offsetY As Integer = 0,
                                      Optional poziomZoom As Integer = 0,
                                      Optional kontrolujKolizjeEtykiet As Boolean = False)
        If g Is Nothing OrElse zestaw Is Nothing OrElse naObraz Is Nothing Then Return
        If Not zestaw.MaAktywne Then Return
        Dim skala = If(Single.IsFinite(skalaStylu) AndAlso skalaStylu > 0.0F, skalaStylu, 1.0F)
        Dim stareWygladzanie = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Try
            Dim kontekst As New KontekstRysowania(g, naObraz, szerokoscPx, wysokoscPx, skala, offsetY, poziomZoom, kontrolujKolizjeEtykiet)
            kontekst.Rysuj(zestaw, zakresWgs84)
        Finally
            g.SmoothingMode = stareWygladzanie
        End Try
    End Sub

    ''' <summary>Zasięg powiększony o bufor: min. 25% wymiaru oraz odpowiednik ~120 px (przeliczony na stopnie).</summary>
    Friend Shared Function ZasiegZBuforem(z As ZakresAABB, szerokoscPx As Integer, wysokoscPx As Integer, skala As Single) As ZakresAABB
        Dim dx = Math.Abs(z.MaxWschod - z.MinWschod)
        Dim dy = Math.Abs(z.MaxPolnoc - z.MinPolnoc)
        Dim mx = Math.Max(dx * 0.25, If(szerokoscPx > 0, dx / szerokoscPx * BuforKadruPx * skala, 0.0))
        Dim my = Math.Max(dy * 0.25, If(wysokoscPx > 0, dy / wysokoscPx * BuforKadruPx * skala, 0.0))
        Return New ZakresAABB(Math.Min(z.MinWschod, z.MaxWschod) - mx, Math.Min(z.MinPolnoc, z.MaxPolnoc) - my,
                              Math.Max(z.MinWschod, z.MaxWschod) + mx, Math.Max(z.MinPolnoc, z.MaxPolnoc) + my)
    End Function

    ''' <summary>
    ''' Zasięg, z którego etykieta o danym tekście może sięgnąć obrazu. Długi napis jest szerszy niż bufor ikon, więc bez tego
    ''' kafel obok nie rysował jego dalszej części i etykieta była ucięta na granicy kafli.
    ''' </summary>
    Private Shared Function ZasiegDlaEtykiety(z As ZakresAABB, bufor As ZakresAABB, szerokoscPx As Integer, wysokoscPx As Integer,
                                              skala As Single, tekst As String, styl As StylWarstwyWektorowej) As ZakresAABB
        If szerokoscPx <= 0 OrElse wysokoscPx <= 0 OrElse String.IsNullOrWhiteSpace(tekst) Then Return bufor
        Dim czcionkaPx = Math.Max(5.0, styl.RozmiarCzcionkiPt * 96.0 / 72.0)
        Dim ikonaPx = 2.0 * Math.Max(4.0, styl.RozmiarIkonyPx) + 20.0
        ' szerokość z góry: znak nie jest szerszy niż wysokość czcionki; w pionie dymek notatki ma do 3 wierszy
        Dim mx = (Math.Min(tekst.Length, MaksZnakowEtykiety) * czcionkaPx + ikonaPx) * skala * (z.MaxWschod - z.MinWschod) / szerokoscPx
        Dim my = (4.5 * czcionkaPx + ikonaPx) * skala * (z.MaxPolnoc - z.MinPolnoc) / wysokoscPx
        Return New ZakresAABB(Math.Min(bufor.MinWschod, z.MinWschod - mx), Math.Min(bufor.MinPolnoc, z.MinPolnoc - my),
                              Math.Max(bufor.MaxWschod, z.MaxWschod + mx), Math.Max(bufor.MaxPolnoc, z.MaxPolnoc + my))
    End Function

    ''' <summary>Przycina pierścień poligonu do prostokąta (Sutherland-Hodgman) - do wypełnień, które muszą pozostać zamknięte.</summary>
    Friend Shared Function PrzytnijPierscien(punkty As IList(Of PointF), granice As RectangleF) As PointF()
        Dim wynik As List(Of (X As Double, Y As Double)) = punkty.Select(Function(p) (X:=CDbl(p.X), Y:=CDbl(p.Y))).ToList()
        wynik = PrzytnijDoPolplaszczyzny(wynik, True, granice.Left, True)
        wynik = PrzytnijDoPolplaszczyzny(wynik, True, granice.Right, False)
        wynik = PrzytnijDoPolplaszczyzny(wynik, False, granice.Top, True)
        wynik = PrzytnijDoPolplaszczyzny(wynik, False, granice.Bottom, False)
        Return wynik.Select(Function(p) New PointF(CSng(p.X), CSng(p.Y))).ToArray()
    End Function

    Private Shared Function PrzytnijDoPolplaszczyzny(wejscie As List(Of (X As Double, Y As Double)), os As Boolean,
                                                     granica As Double, zachowajWieksze As Boolean) As List(Of (X As Double, Y As Double))
        Dim wyjscie As New List(Of (X As Double, Y As Double))
        If wejscie.Count = 0 Then Return wyjscie
        Dim wartosc = Function(p As (X As Double, Y As Double)) If(os, p.X, p.Y)
        Dim wewnatrz = Function(p As (X As Double, Y As Double)) If(zachowajWieksze, wartosc(p) >= granica, wartosc(p) <= granica)
        Dim przeciecie = Function(a As (X As Double, Y As Double), b As (X As Double, Y As Double)) As (X As Double, Y As Double)
                             Dim t = (granica - wartosc(a)) / (wartosc(b) - wartosc(a))
                             If os Then Return (granica, a.Y + t * (b.Y - a.Y))
                             Return (a.X + t * (b.X - a.X), granica)
                         End Function
        Dim poprzedni = wejscie(wejscie.Count - 1)
        For Each biezacy In wejscie
            Dim wb = wewnatrz(biezacy), wp = wewnatrz(poprzedni)
            If wb Then
                If Not wp Then wyjscie.Add(przeciecie(poprzedni, biezacy))
                wyjscie.Add(biezacy)
            ElseIf wp Then
                wyjscie.Add(przeciecie(poprzedni, biezacy))
            End If
            poprzedni = biezacy
        Next
        Return wyjscie
    End Function

#Region "Geometria ikon"

    Private Shared Function Wielokat(ParamArray punkty() As PointF) As GraphicsPath
        Dim sciezka As New GraphicsPath(FillMode.Winding)
        sciezka.AddPolygon(punkty)
        Return sciezka
    End Function

    Private Shared Function Elipsa(cx As Double, cy As Double, r As Double) As GraphicsPath
        Dim sciezka As New GraphicsPath()
        sciezka.AddEllipse(CSng(cx - r), CSng(cy - r), CSng(2.0 * r), CSng(2.0 * r))
        Return sciezka
    End Function

    Private Shared Function ProstokatZaokraglony(l As Single, t As Single, w As Single, h As Single, r As Single) As GraphicsPath
        Dim sciezka As New GraphicsPath()
        Dim d = Math.Min(2.0F * r, Math.Min(w, h))
        sciezka.AddArc(l, t, d, d, 180.0F, 90.0F)
        sciezka.AddArc(l + w - d, t, d, d, 270.0F, 90.0F)
        sciezka.AddArc(l + w - d, t + h - d, d, d, 0.0F, 90.0F)
        sciezka.AddArc(l, t + h - d, d, d, 90.0F, 90.0F)
        sciezka.CloseFigure()
        Return sciezka
    End Function

    ''' <summary>Kropla (szpic + łuk 280 stopni): pinezka (szpic w dół, <paramref name="katStart"/> = 130) albo kropla wody (szpic w górę, -50).</summary>
    Private Shared Function Kropla(cx As Double, cy As Double, r As Double, szpicX As Double, szpicY As Double, katStart As Double) As GraphicsPath
        Dim punkty As New List(Of PointF) From {New PointF(CSng(szpicX), CSng(szpicY))}
        For i = 0 To 28
            Dim kat = (katStart + i * 10.0) * Math.PI / 180.0
            punkty.Add(New PointF(CSng(cx + r * Math.Cos(kat)), CSng(cy + r * Math.Sin(kat))))
        Next
        Return Wielokat(punkty.ToArray())
    End Function

    ''' <summary>
    ''' Wektorowa ikona POI wokół punktu (x, y): <paramref name="korpus"/> - figury z kolorem i białą obwódką,
    ''' <paramref name="detale"/> - białe szczegóły na korpusie. Pinezka i flaga stoją czubkiem/podstawą na punkcie, reszta jest wyśrodkowana.
    ''' </summary>
    Private Shared Sub BudujIkone(ikona As IkonaPoi, x As Single, y As Single, rozmiar As Single,
                                  korpus As List(Of GraphicsPath), detale As List(Of GraphicsPath))
        Dim p = Function(dx As Double, dy As Double) New PointF(CSng(x + dx * rozmiar), CSng(y + dy * rozmiar))
        Dim prost = Function(dx As Double, dy As Double, w As Double, h As Double) Wielokat(p(dx, dy), p(dx + w, dy), p(dx + w, dy + h), p(dx, dy + h))
        Select Case ikona
            Case IkonaPoi.Pinezka
                korpus.Add(Kropla(x, y - 0.55 * rozmiar, 0.42 * rozmiar, x, y, 130.0))
                detale.Add(Elipsa(x, y - 0.55 * rozmiar, 0.16 * rozmiar))
            Case IkonaPoi.Flaga
                korpus.Add(prost(-0.07, -1.2, 0.14, 1.2))
                korpus.Add(Wielokat(p(0.0, -1.2), p(0.85, -0.95), p(0.0, -0.65)))
            Case IkonaPoi.Namiot
                korpus.Add(Wielokat(p(-0.6, 0.45), p(0.0, -0.5), p(0.6, 0.45)))
                detale.Add(Wielokat(p(-0.15, 0.45), p(0.0, 0.0), p(0.15, 0.45)))
            Case IkonaPoi.Parking
                korpus.Add(ProstokatZaokraglony(CSng(x - 0.5 * rozmiar), CSng(y - 0.5 * rozmiar), rozmiar, rozmiar, CSng(0.12 * rozmiar)))
                detale.Add(Wielokat(p(-0.2, -0.32), p(0.1, -0.32), p(0.25, -0.2), p(0.25, 0.02), p(0.1, 0.14), p(-0.08, 0.14), p(-0.08, 0.32), p(-0.2, 0.32)))
            Case IkonaPoi.Schronisko
                korpus.Add(Wielokat(p(-0.55, -0.05), p(0.0, -0.55), p(0.55, -0.05), p(0.4, -0.05), p(0.4, 0.5), p(-0.4, 0.5), p(-0.4, -0.05)))
                detale.Add(prost(-0.1, 0.15, 0.2, 0.35))
            Case IkonaPoi.Szczyt
                korpus.Add(Wielokat(p(-0.6, 0.45), p(-0.05, -0.5), p(0.6, 0.45)))
                detale.Add(Wielokat(p(-0.05, -0.5), p(-0.22, -0.2), p(0.12, -0.2)))
            Case IkonaPoi.Zrodlo
                korpus.Add(Kropla(x, y + 0.2 * rozmiar, 0.42 * rozmiar, x, y - 0.35 * rozmiar, -50.0))
                detale.Add(Elipsa(x - 0.14 * rozmiar, y + 0.28 * rozmiar, 0.08 * rozmiar))
            Case IkonaPoi.Uwaga
                korpus.Add(Wielokat(p(-0.6, 0.5), p(0.0, -0.55), p(0.6, 0.5)))
                detale.Add(prost(-0.05, -0.2, 0.1, 0.38))
                detale.Add(prost(-0.06, 0.24, 0.12, 0.12))
            Case IkonaPoi.Notatka
                korpus.Add(ProstokatZaokraglony(CSng(x - 0.45 * rozmiar), CSng(y - 0.45 * rozmiar), CSng(0.9 * rozmiar), CSng(0.9 * rozmiar), CSng(0.1 * rozmiar)))
                detale.Add(prost(-0.28, -0.22, 0.56, 0.1))
                detale.Add(prost(-0.28, -0.03, 0.56, 0.1))
                detale.Add(prost(-0.28, 0.16, 0.35, 0.1))
            Case Else ' Kropka
                korpus.Add(Elipsa(x, y, 0.5 * rozmiar))
        End Select
    End Sub

#End Region

    ''' <summary>Stan jednego wywołania rysowania - tworzony lokalnie, nigdy współdzielony między wątkami.</summary>
    Private NotInheritable Class KontekstRysowania
        Private ReadOnly _g As Graphics
        Private ReadOnly _naObraz As Func(Of PunktGeo, PointF)
        Private ReadOnly _szerokoscPx As Integer
        Private ReadOnly _wysokoscPx As Integer
        Private ReadOnly _skala As Single
        Private ReadOnly _offsetY As Single
        Private ReadOnly _poziomZoom As Integer
        Private ReadOnly _kolizje As Boolean
        Private ReadOnly _granice As RectangleF
        Private ReadOnly _zajete As New List(Of RectangleF)

        Public Sub New(g As Graphics, naObraz As Func(Of PunktGeo, PointF), szerokoscPx As Integer, wysokoscPx As Integer,
                       skala As Single, offsetY As Integer, poziomZoom As Integer, kolizje As Boolean)
            _g = g
            _naObraz = naObraz
            _szerokoscPx = szerokoscPx
            _wysokoscPx = wysokoscPx
            _skala = skala
            _offsetY = offsetY
            _poziomZoom = poziomZoom
            _kolizje = kolizje
            _granice = New RectangleF(-MarginesPrzycinaniaPx, -MarginesPrzycinaniaPx,
                                      szerokoscPx + 2.0F * MarginesPrzycinaniaPx, wysokoscPx + 2.0F * MarginesPrzycinaniaPx)
        End Sub

        Public Sub Rysuj(zestaw As ZestawNakladekWektorowych, zakresWgs84 As ZakresAABB)
            Dim bufor = ZasiegZBuforem(zakresWgs84, _szerokoscPx, _wysokoscPx, _skala)
            Dim warstwy = zestaw.Warstwy.Where(Function(w) w IsNot Nothing AndAlso w.Widoczna AndAlso w.LiczbaObiektow > 0 AndAlso
                                                   (Not w.Aabb.HasValue OrElse w.Aabb.Value.Przecina(bufor))).ToList()
            ' etykieta sięga dalej niż ikona, więc warstwy do etykiet odsiewa zasięg najdłuższego możliwego napisu
            Dim najdluzszy As New String("W"c, MaksZnakowEtykiety)
            Dim warstwyEtykiet = zestaw.Warstwy.Where(Function(w) w IsNot Nothing AndAlso w.Widoczna AndAlso w.LiczbaObiektow > 0 AndAlso
                                                          (Not w.Aabb.HasValue OrElse w.Aabb.Value.Przecina(ZasiegDlaEtykiety(
                                                              zakresWgs84, bufor, _szerokoscPx, _wysokoscPx, _skala, najdluzszy, w.Styl)))).ToList()

            ' przebieg 1: poligony (wypełnienie, potem obrys)
            For Each w In warstwy
                For Each pg In w.Poligony
                    If pg.Zewnetrzny.Length >= 3 AndAlso pg.Aabb.Przecina(bufor) Then RysujPoligon(w.Styl, pg)
                Next
            Next
            ' przebieg 2: linie i ślady
            For Each w In warstwy
                For Each l In w.Linie
                    If l.Punkty.Length >= 2 AndAlso l.Aabb.Przecina(bufor) Then RysujLinie(w.Styl, l)
                Next
            Next
            ' przebieg 3: ikony POI
            Dim dlaEtykiety = Function(tekst As String, styl As StylWarstwyWektorowej) _
                ZasiegDlaEtykiety(zakresWgs84, bufor, _szerokoscPx, _wysokoscPx, _skala, tekst, styl)
            Dim ikony As New List(Of (Warstwa As WarstwaWektorowa, Punkt As PunktWektorowy, Ikona As IkonaPoi, Obrys As RectangleF, Kolor As Color, Piksel As PointF))
            For Each w In warstwyEtykiet
                Dim zEtykietami = EtykietyDozwolone(w.Styl)
                For Each pt In w.Punkty
                    Dim zasieg = bufor
                    If zEtykietami Then
                        Dim opis = w.TekstEtykiety(pt.Etykieta, pt.Atrybuty)
                        zasieg = dlaEtykiety(If(String.IsNullOrWhiteSpace(opis), pt.Opis, opis), w.Styl)
                    End If
                    If Not zasieg.ZawieraPunkt(New Punkt2D(pt.Pozycja.Dlugosc, pt.Pozycja.Szerokosc)) Then Continue For
                    Dim piksel = NaPiksel(pt.Pozycja)
                    If Not piksel.HasValue OrElse Not _granice.Contains(piksel.Value) Then Continue For
                    Dim ikona = If(pt.Ikona.HasValue, pt.Ikona.Value, w.Styl.DomyslnaIkona)
                    Dim kolor = Color.FromArgb(If(w.Styl.UzyjKolorowZPliku AndAlso pt.KolorArgb.HasValue, pt.KolorArgb.Value, w.Styl.KolorIkonyArgb))
                    Dim obrys = RysujIkone(ikona, piksel.Value, Math.Max(4.0F, w.Styl.RozmiarIkonyPx) * _skala, kolor)
                    ikony.Add((w, pt, ikona, obrys, kolor, piksel.Value))
                    Zajmij(obrys)
                Next
            Next
            ' przebieg 4: etykiety i notatki (na wierzchu)
            For Each w In warstwyEtykiet
                If Not EtykietyDozwolone(w.Styl) Then Continue For
                For Each pg In w.Poligony
                    If pg.Zewnetrzny.Length < 3 Then Continue For
                    Dim tekst = w.TekstEtykiety(pg.Etykieta, pg.Atrybuty)
                    If String.IsNullOrWhiteSpace(tekst) OrElse Not pg.Aabb.Przecina(dlaEtykiety(tekst, w.Styl)) Then Continue For
                    Dim piksel = NaPiksel(pg.PunktEtykiety)
                    If piksel.HasValue AndAlso _granice.Contains(piksel.Value) Then RysujEtykiete(tekst, piksel.Value, True, w.Styl)
                Next
                For Each l In w.Linie
                    If l.Punkty.Length < 2 Then Continue For
                    Dim tekst = w.TekstEtykiety(l.Etykieta, l.Atrybuty)
                    If String.IsNullOrWhiteSpace(tekst) OrElse Not l.Aabb.Przecina(dlaEtykiety(tekst, w.Styl)) Then Continue For
                    Dim srodek = SrodekLinii(l)
                    If srodek.HasValue AndAlso _granice.Contains(srodek.Value) Then RysujEtykiete(tekst, srodek.Value, True, w.Styl)
                Next
            Next
            For Each i In ikony
                If Not EtykietyDozwolone(i.Warstwa.Styl) Then Continue For
                If i.Ikona = IkonaPoi.Notatka Then
                    Dim tresc = If(String.IsNullOrWhiteSpace(i.Punkt.Opis), i.Warstwa.TekstEtykiety(i.Punkt.Etykieta, i.Punkt.Atrybuty), i.Punkt.Opis)
                    RysujDymek(tresc, i.Obrys, i.Piksel.X, i.Kolor, i.Warstwa.Styl)
                Else
                    Dim tekst = i.Warstwa.TekstEtykiety(i.Punkt.Etykieta, i.Punkt.Atrybuty)
                    RysujEtykiete(tekst, New PointF(i.Obrys.Right + 4.0F * _skala, i.Obrys.Top + i.Obrys.Height / 2.0F), False, i.Warstwa.Styl)
                End If
            Next
        End Sub

        Private Function EtykietyDozwolone(styl As StylWarstwyWektorowej) As Boolean
            If Not styl.PokazujEtykiety Then Return False
            Return Not (_poziomZoom > 0 AndAlso _poziomZoom < styl.MinZoomEtykiet)
        End Function

        ''' <summary>Piksel w układzie bitmapy (z odjętym przesunięciem pasa); Nothing dla wartości nieskończonych i NaN.</summary>
        Private Function NaPiksel(p As PunktGeo) As PointF?
            Dim q = _naObraz(p)
            If Not Single.IsFinite(q.X) OrElse Not Single.IsFinite(q.Y) Then Return Nothing
            Return New PointF(q.X, q.Y - _offsetY)
        End Function

        Private Function Piksele(punkty As PunktGeo()) As List(Of PointF)
            Dim lista As New List(Of PointF)(punkty.Length)
            For Each p In punkty
                Dim q = NaPiksel(p)
                If q.HasValue Then lista.Add(q.Value)
            Next
            Return lista
        End Function

        Private Function SrodekLinii(l As LiniaWektorowa) As PointF?
            Dim pkt = Piksele(l.Punkty)
            If pkt.Count = 0 Then Return Nothing
            If pkt.Count = 1 Then Return pkt(0)
            Dim dlugosc As Double = 0
            For i = 1 To pkt.Count - 1
                dlugosc += Math.Sqrt(Math.Pow(pkt(i).X - pkt(i - 1).X, 2) + Math.Pow(pkt(i).Y - pkt(i - 1).Y, 2))
            Next
            Dim polowa = dlugosc / 2.0
            Dim suma As Double = 0
            For i = 1 To pkt.Count - 1
                Dim d = Math.Sqrt(Math.Pow(pkt(i).X - pkt(i - 1).X, 2) + Math.Pow(pkt(i).Y - pkt(i - 1).Y, 2))
                If d > 0 AndAlso suma + d >= polowa Then
                    Dim t = CSng((polowa - suma) / d)
                    Return New PointF(pkt(i - 1).X + t * (pkt(i).X - pkt(i - 1).X), pkt(i - 1).Y + t * (pkt(i).Y - pkt(i - 1).Y))
                End If
                suma += d
            Next
            Return pkt(pkt.Count - 1)
        End Function

        Private Shared Function KolorObiektu(styl As StylWarstwyWektorowej, kolorZPliku As Integer?) As Color
            Return Color.FromArgb(If(styl.UzyjKolorowZPliku AndAlso kolorZPliku.HasValue, kolorZPliku.Value, styl.KolorLiniiArgb))
        End Function

        Private Shared Function StylPiora(styl As StylLiniiWektorowej) As DashStyle
            Select Case styl
                Case StylLiniiWektorowej.Przerywana : Return DashStyle.Dash
                Case StylLiniiWektorowej.Kropkowana : Return DashStyle.Dot
                Case Else : Return DashStyle.Solid
            End Select
        End Function

        Private Function NowePioro(kolor As Color, grubosc As Single, dash As DashStyle) As Pen
            Dim pioro As New Pen(kolor, Math.Max(0.5F, grubosc)) With {.LineJoin = LineJoin.Round, .DashCap = DashCap.Flat}
            If dash = DashStyle.Solid Then
                pioro.StartCap = LineCap.Round
                pioro.EndCap = LineCap.Round
            Else
                pioro.DashStyle = dash
            End If
            Return pioro
        End Function

        ''' <summary>Rysuje przycięte części łamanej: najpierw halo, potem właściwa linia.</summary>
        Private Sub RysujLamane(czesci As List(Of PointF()), kolor As Color, grubosc As Single, dash As DashStyle, halo As Boolean)
            If czesci.Count = 0 Then Return
            If halo Then
                Using pioroHalo = NowePioro(Color.FromArgb(230, 255, 255, 255), grubosc + 2.0F * _skala, dash)
                    For Each c In czesci
                        If c.Length >= 2 Then _g.DrawLines(pioroHalo, c)
                    Next
                End Using
            End If
            Using pioro = NowePioro(kolor, grubosc, dash)
                For Each c In czesci
                    If c.Length >= 2 Then _g.DrawLines(pioro, c)
                Next
            End Using
        End Sub

        Private Sub RysujLinie(styl As StylWarstwyWektorowej, l As LiniaWektorowa)
            Dim pkt = Piksele(l.Punkty)
            If pkt.Count < 2 Then Return
            Dim czesci = RendererNakladekWydruku.PrzytnijLamanaDoObrazu(pkt, _granice)
            RysujLamane(czesci, KolorObiektu(styl, l.KolorArgb), styl.GruboscLiniiPx * _skala, StylPiora(styl.StylLinii), styl.ObwodkaLinii)
        End Sub

        Private Sub RysujPoligon(styl As StylWarstwyWektorowej, pg As PoligonWektorowy)
            Dim zewnetrzny = Piksele(pg.Zewnetrzny)
            If zewnetrzny.Count < 3 Then Return
            Dim pierscienie As New List(Of List(Of PointF)) From {zewnetrzny}
            For Each otwor In pg.Otwory
                If otwor Is Nothing Then Continue For
                Dim o = Piksele(otwor)
                If o.Count >= 3 Then pierscienie.Add(o)
            Next

            ' wypełnienie: pierścienie przycięte do bezpiecznego prostokąta, FillMode.Alternate - otwory zostają puste
            If styl.KolorWypelnieniaArgb <> 0 AndAlso styl.KrycieWypelnieniaProcent > 0 Then
                Dim rgb = If(styl.UzyjKolorowZPliku AndAlso pg.KolorArgb.HasValue, pg.KolorArgb.Value, styl.KolorWypelnieniaArgb) And &HFFFFFF
                Dim alfa = CInt(Math.Round(255.0 * Math.Min(100, styl.KrycieWypelnieniaProcent) / 100.0))
                Using sciezka As New GraphicsPath(FillMode.Alternate),
                      pedzel As New SolidBrush(Color.FromArgb((alfa << 24) Or rgb))
                    Dim jestZewnetrzny = False
                    For idx = 0 To pierscienie.Count - 1
                        Dim przyciety = PrzytnijPierscien(pierscienie(idx), _granice)
                        If przyciety.Length < 3 Then
                            If idx = 0 Then Exit For ' obrys całkiem poza obrazem
                            Continue For
                        End If
                        If idx = 0 Then jestZewnetrzny = True
                        sciezka.StartFigure()
                        sciezka.AddPolygon(przyciety)
                    Next
                    If jestZewnetrzny Then _g.FillPath(pedzel, sciezka)
                End Using
            End If

            ' obrys wszystkich pierścieni, przycinany jak łamana (ochrona przed przepełnieniem GDI+, MT-060)
            Dim kolor = KolorObiektu(styl, pg.KolorArgb)
            Dim czesci As New List(Of PointF())
            For Each r In pierscienie
                Dim zamkniety As New List(Of PointF)(r) From {r(0)}
                czesci.AddRange(RendererNakladekWydruku.PrzytnijLamanaDoObrazu(zamkniety, _granice))
            Next
            RysujLamane(czesci, kolor, styl.GruboscLiniiPx * _skala, StylPiora(styl.StylLinii), styl.ObwodkaLinii)
        End Sub

        ''' <summary>Rysuje ikonę z białą obwódką i zwraca jej prostokąt (do ustawienia etykiety i kolizji).</summary>
        Private Function RysujIkone(ikona As IkonaPoi, p As PointF, rozmiar As Single, kolor As Color) As RectangleF
            Dim korpus As New List(Of GraphicsPath)
            Dim detale As New List(Of GraphicsPath)
            Try
                BudujIkone(ikona, p.X, p.Y, rozmiar, korpus, detale)
                Dim obrys As RectangleF = korpus(0).GetBounds()
                For i = 1 To korpus.Count - 1
                    obrys = RectangleF.Union(obrys, korpus(i).GetBounds())
                Next
                Using pioroObwodki As New Pen(Color.White, 2.4F * _skala) With {.LineJoin = LineJoin.Round},
                      pedzel As New SolidBrush(kolor),
                      pedzelDetali As New SolidBrush(Color.White)
                    For Each f In korpus
                        _g.DrawPath(pioroObwodki, f)
                    Next
                    For Each f In korpus
                        _g.FillPath(pedzel, f)
                    Next
                    For Each f In detale
                        _g.FillPath(pedzelDetali, f)
                    Next
                End Using
                obrys.Inflate(1.2F * _skala, 1.2F * _skala)
                Return obrys
            Finally
                For Each f In korpus
                    f.Dispose()
                Next
                For Each f In detale
                    f.Dispose()
                Next
            End Try
        End Function

        Private Function Wolne(r As RectangleF) As Boolean
            If Not _kolizje Then Return True
            Dim sprawdzany = r
            sprawdzany.Inflate(2.0F * _skala, 2.0F * _skala)
            For Each z In _zajete
                If z.IntersectsWith(sprawdzany) Then Return False
            Next
            Return True
        End Function

        Private Sub Zajmij(r As RectangleF)
            If _kolizje Then _zajete.Add(r)
        End Sub

        Private Shared Function OczyscTekst(tekst As String, maksimum As Integer) As String
            If String.IsNullOrWhiteSpace(tekst) Then Return String.Empty
            Dim wynik = String.Join(" ", tekst.Split(New Char() {ControlChars.Cr, ControlChars.Lf, ControlChars.Tab, " "c}, StringSplitOptions.RemoveEmptyEntries))
            If wynik.Length > maksimum Then wynik = wynik.Substring(0, maksimum - 1) & ChrW(&H2026)
            Return wynik
        End Function

        Private Shared Function NowaRodzina() As FontFamily
            Try
                Return New FontFamily("Segoe UI")
            Catch ex As ArgumentException
                Return FontFamily.GenericSansSerif
            End Try
        End Function

        Private Function RozmiarCzcionkiPx(styl As StylWarstwyWektorowej) As Single
            Return Math.Max(5.0F, styl.RozmiarCzcionkiPt * 96.0F / 72.0F * _skala)
        End Function

        ''' <summary>Etykieta z halo (AddString + DrawPath + FillPath). <paramref name="wysrodkuj"/>: punkt jest środkiem tekstu, inaczej lewą krawędzią i środkiem pionowym.</summary>
        Private Sub RysujEtykiete(tekst As String, punkt As PointF, wysrodkuj As Boolean, styl As StylWarstwyWektorowej)
            Dim t = OczyscTekst(tekst, MaksZnakowEtykiety)
            If t.Length = 0 Then Return
            Dim px = RozmiarCzcionkiPx(styl)
            Using familia = NowaRodzina(),
                  font As New Font(familia, px, FontStyle.Regular, GraphicsUnit.Pixel),
                  sf = StringFormat.GenericTypographic
                Dim rozmiar = _g.MeasureString(t, font, PointF.Empty, sf)
                Dim lewo = If(wysrodkuj, punkt.X - rozmiar.Width / 2.0F, punkt.X)
                Dim gora = punkt.Y - rozmiar.Height / 2.0F
                Dim prostokat As New RectangleF(lewo, gora, rozmiar.Width, rozmiar.Height)
                If Not Wolne(prostokat) Then Return
                Zajmij(prostokat)
                Using sciezka As New GraphicsPath(),
                      pedzel As New SolidBrush(Color.FromArgb(styl.KolorTekstuArgb))
                    sciezka.AddString(t, familia, CInt(FontStyle.Regular), px, New PointF(lewo, gora), sf)
                    If styl.ObwodkaTekstu Then
                        Using halo As New Pen(Color.FromArgb(235, 255, 255, 255), 3.0F * _skala) With {.LineJoin = LineJoin.Round}
                            _g.DrawPath(halo, sciezka)
                        End Using
                    End If
                    _g.FillPath(pedzel, sciezka)
                End Using
            End Using
        End Sub

        ''' <summary>Dymek krótkiej notatki nad ikoną: zaokrąglona, półprzezroczysta ramka z ogonkiem, tekst zawinięty do 3 linii.</summary>
        Private Sub RysujDymek(tresc As String, obrysIkony As RectangleF, srodekX As Single, kolor As Color, styl As StylWarstwyWektorowej)
            Dim t = OczyscTekst(tresc, 200)
            If t.Length = 0 Then Return
            Dim px = RozmiarCzcionkiPx(styl)
            Dim margines = 4.0F * _skala
            Using familia = NowaRodzina(),
                  font As New Font(familia, px, FontStyle.Regular, GraphicsUnit.Pixel),
                  sf As New StringFormat(StringFormatFlags.LineLimit) With {.Trimming = StringTrimming.EllipsisWord}
                Dim wysokoscLinii = font.Height
                Dim limit As New SizeF(150.0F * _skala, 3.0F * wysokoscLinii)
                Dim zmierzony = _g.MeasureString(t, font, limit, sf)
                Dim szerTekstu = CSng(Math.Ceiling(Math.Min(zmierzony.Width, limit.Width))) + 1.0F
                Dim wysTekstu = CSng(Math.Ceiling(Math.Min(zmierzony.Height, limit.Height)))
                Dim promien = 5.0F * _skala
                Dim polowaOgonka = 4.0F * _skala
                Dim szer = Math.Max(szerTekstu + 2.0F * margines, 2.0F * promien + 2.0F * polowaOgonka + 2.0F * _skala)
                Dim wys = wysTekstu + 2.0F * margines
                Dim wysOgonka = 6.0F * _skala
                Dim lewo = srodekX - szer / 2.0F
                Dim dol = obrysIkony.Top - wysOgonka
                Dim gora = dol - wys
                Dim prawo = lewo + szer
                Dim calosc = New RectangleF(lewo, gora, szer, wys) ' ogonek zostaje poza testem kolizji (dotyka własnej ikony)
                If Not Wolne(calosc) Then Return
                Zajmij(calosc)

                Using sciezka As New GraphicsPath()
                    Dim d = 2.0F * promien
                    sciezka.AddArc(lewo, gora, d, d, 180.0F, 90.0F)
                    sciezka.AddArc(prawo - d, gora, d, d, 270.0F, 90.0F)
                    sciezka.AddArc(prawo - d, dol - d, d, d, 0.0F, 90.0F)
                    sciezka.AddLine(srodekX + polowaOgonka, dol, srodekX, obrysIkony.Top)
                    sciezka.AddLine(srodekX, obrysIkony.Top, srodekX - polowaOgonka, dol)
                    sciezka.AddArc(lewo, dol - d, d, d, 90.0F, 90.0F)
                    sciezka.CloseFigure()
                    Using tlo As New SolidBrush(Color.FromArgb(225, 255, 255, 255)),
                          ramka As New Pen(kolor, Math.Max(1.0F, _skala)) With {.LineJoin = LineJoin.Round}
                        _g.FillPath(tlo, sciezka)
                        _g.DrawPath(ramka, sciezka)
                    End Using
                End Using

                Using sciezkaTekstu As New GraphicsPath(),
                      pedzelTekstu As New SolidBrush(Color.FromArgb(styl.KolorTekstuArgb))
                    sciezkaTekstu.AddString(t, familia, CInt(FontStyle.Regular), px,
                                            New RectangleF(lewo + margines, gora + margines, szerTekstu, wysTekstu), sf)
                    _g.FillPath(pedzelTekstu, sciezkaTekstu)
                End Using
            End Using
        End Sub
    End Class
End Class
