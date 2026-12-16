Imports System.Globalization
Imports System.Text

''' <summary>
''' Opis obszaru georeferencyjnego (Viewport) na pojedynczej stronie pliku PDF
''' zgodnego ze standardem ISO 32000 (GeoPDF: /Viewport, /Measure /GEO, /GCS).
''' </summary>
Public NotInheritable Class ObszarGeoPdf
    Public Property Nazwa As String = "Mapa"
    Public Property SzerokoscStronyPt As Double
    Public Property WysokoscStronyPt As Double
    Public Property LewyPt As Double
    Public Property DolnyPt As Double
    Public Property PrawyPt As Double
    Public Property GornyPt As Double
    Public Property Uklad As UkladWspolrzednych
    Public Property LewyDolny As PunktGeo
    Public Property LewyGorny As PunktGeo
    Public Property PrawyGorny As PunktGeo
    Public Property PrawyDolny As PunktGeo
End Class

''' <summary>
''' Generator słowników georeferencyjnych PDF zgodnych z ISO 32000 (PDF 1.7 ExtensionLevel 3).
''' </summary>
Public NotInheritable Class GeoreferencjaPdf
    Public Const PunktyNaCal As Double = 72.0
    Public Const MilimetryNaCal As Double = 25.4
    Public Const MaksWymiarStronyPt As Double = 14400.0

    Private Sub New()
    End Sub

    ''' <summary>Przelicza milimetry na punkty PDF (1 pt = 1/72 cala).</summary>
    Public Shared Function MmNaPunkty(mm As Double) As Double
        Return mm * PunktyNaCal / MilimetryNaCal
    End Function

    ''' <summary>
    ''' Tworzy obszar GeoPDF, przeliczając prostokąt pola mapy ze współrzędnych pikseli obrazu GDI+
    ''' (początek w lewym górnym rogu, oś Y w dół) na układ PDF /BBox (początek w lewym dolnym rogu, oś Y w górę).
    ''' </summary>
    Public Shared Function ZPikseliStrony(nazwa As String,
                                          szerokoscStronyPt As Double, wysokoscStronyPt As Double,
                                          stronaSzerPx As Double, stronaWysPx As Double,
                                          poleLewoPx As Double, poleGoraPx As Double,
                                          polePrawoPx As Double, poleDolPx As Double,
                                          uklad As UkladWspolrzednych,
                                          lewyDolny As PunktGeo, lewyGorny As PunktGeo,
                                          prawyGorny As PunktGeo, prawyDolny As PunktGeo) As ObszarGeoPdf
        If stronaSzerPx <= 0 OrElse stronaWysPx <= 0 Then
            Throw New ArgumentOutOfRangeException(NameOf(stronaSzerPx), "Wymiary strony w pikselach muszą być dodatnie.")
        End If
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))

        ' Liczymy proporcjonalnie do wymiarów bitmapy strony, aby uniknąć rozjazdu po zaokrągleniach Px(...).
        Dim llx = (poleLewoPx / stronaSzerPx) * szerokoscStronyPt
        Dim urx = (polePrawoPx / stronaSzerPx) * szerokoscStronyPt
        Dim lly = ((stronaWysPx - poleDolPx) / stronaWysPx) * wysokoscStronyPt
        Dim ury = ((stronaWysPx - poleGoraPx) / stronaWysPx) * wysokoscStronyPt

        Return New ObszarGeoPdf With {
            .Nazwa = If(String.IsNullOrWhiteSpace(nazwa), "Mapa", nazwa),
            .SzerokoscStronyPt = szerokoscStronyPt,
            .WysokoscStronyPt = wysokoscStronyPt,
            .LewyPt = llx,
            .DolnyPt = lly,
            .PrawyPt = urx,
            .GornyPt = ury,
            .Uklad = uklad,
            .LewyDolny = lewyDolny,
            .LewyGorny = lewyGorny,
            .PrawyGorny = prawyGorny,
            .PrawyDolny = prawyDolny
        }
    End Function

    ''' <summary>
    ''' Tworzy obszar GeoPDF dla <see cref="ArkuszAtlasu"/> (obsługuje również arkusze obrócone wzdłuż trasy).
    ''' </summary>
    Public Shared Function ZArkusza(nazwa As String,
                                     szerokoscStronyPt As Double, wysokoscStronyPt As Double,
                                     stronaSzerPx As Double, stronaWysPx As Double,
                                     poleLewoPx As Double, poleGoraPx As Double,
                                     polePrawoPx As Double, poleDolPx As Double,
                                     arkusz As ArkuszAtlasu, uklad As UkladWspolrzednych) As ObszarGeoPdf
        If arkusz Is Nothing Then Throw New ArgumentNullException(NameOf(arkusz))
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))

        ' ArkuszAtlasu.Narozniki() zwraca kolejno: {LG, PG, PD, LD}
        Dim nar = arkusz.Narozniki()
        Return ZPikseliStrony(
            nazwa,
            szerokoscStronyPt, wysokoscStronyPt,
            stronaSzerPx, stronaWysPx,
            poleLewoPx, poleGoraPx, polePrawoPx, poleDolPx,
            uklad,
            lewyDolny:=uklad.DoWgs84(nar(3)),
            lewyGorny:=uklad.DoWgs84(nar(0)),
            prawyGorny:=uklad.DoWgs84(nar(1)),
            prawyDolny:=uklad.DoWgs84(nar(2)))
    End Function

    ''' <summary>
    ''' Tworzy obszar GeoPDF dla nieobróconego zasięgu w zadanym układzie współrzędnych.
    ''' </summary>
    Public Shared Function ZeZasiegu(nazwa As String,
                                     szerokoscStronyPt As Double, wysokoscStronyPt As Double,
                                     stronaSzerPx As Double, stronaWysPx As Double,
                                     poleLewoPx As Double, poleGoraPx As Double,
                                     polePrawoPx As Double, poleDolPx As Double,
                                     zasieg As Zasieg, uklad As UkladWspolrzednych) As ObszarGeoPdf
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))

        Return ZPikseliStrony(
            nazwa,
            szerokoscStronyPt, wysokoscStronyPt,
            stronaSzerPx, stronaWysPx,
            poleLewoPx, poleGoraPx, polePrawoPx, poleDolPx,
            uklad,
            lewyDolny:=uklad.DoWgs84(zasieg.LewyDolny),
            lewyGorny:=uklad.DoWgs84(zasieg.LewyGorny),
            prawyGorny:=uklad.DoWgs84(zasieg.PrawyGorny),
            prawyDolny:=uklad.DoWgs84(zasieg.PrawyDolny))
    End Function

    ''' <summary>Buduje słownik obiektu /Viewport wskazującego na /Measure.</summary>
    Public Shared Function SlownikViewport(obszar As ObszarGeoPdf, nrMeasure As Integer) As String
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        Dim ci = CultureInfo.InvariantCulture
        Dim llx = obszar.LewyPt.ToString("0.#####", ci)
        Dim lly = obszar.DolnyPt.ToString("0.#####", ci)
        Dim urx = obszar.PrawyPt.ToString("0.#####", ci)
        Dim ury = obszar.GornyPt.ToString("0.#####", ci)
        Dim nazwa = EscapujTekstPdf(obszar.Nazwa)
        Return String.Format(ci,
            "<< /Type /Viewport /Name ({0}) /BBox [{1} {2} {3} {4}] /Measure {5} 0 R >>",
            nazwa, llx, lly, urx, ury, nrMeasure)
    End Function

    ''' <summary>
    ''' Buduje słownik obiektu /Measure (/Subtype /GEO) z punktami kontrolnymi /GPTS w kolejności lat, lon (WGS84).
    ''' </summary>
    Public Shared Function SlownikMeasure(obszar As ObszarGeoPdf, nrGcs As Integer) As String
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        Dim ci = CultureInfo.InvariantCulture
        Dim fmt = "0.########"
        Dim gpts = String.Join(" ", {
            obszar.LewyDolny.Szerokosc.ToString(fmt, ci), obszar.LewyDolny.Dlugosc.ToString(fmt, ci),
            obszar.LewyGorny.Szerokosc.ToString(fmt, ci), obszar.LewyGorny.Dlugosc.ToString(fmt, ci),
            obszar.PrawyGorny.Szerokosc.ToString(fmt, ci), obszar.PrawyGorny.Dlugosc.ToString(fmt, ci),
            obszar.PrawyDolny.Szerokosc.ToString(fmt, ci), obszar.PrawyDolny.Dlugosc.ToString(fmt, ci)
        })
        Return String.Format(ci,
            "<< /Type /Measure /Subtype /GEO /Bounds [0 0 0 1 1 1 1 0] /LPTS [0 0 0 1 1 1 1 0] /GPTS [{0}] /GCS {1} 0 R /PDU [/M /SQM /DEG] >>",
            gpts, nrGcs)
    End Function

    ''' <summary>Buduje słownik układu współrzędnych (/PROJCS lub /GEOGCS) z kodem EPSG i definicją WKT.</summary>
    Public Shared Function SlownikGcs(uklad As UkladWspolrzednych) As String
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))
        Dim typ = If(uklad.Geograficzny, "/GEOGCS", "/PROJCS")
        Dim wkt = EscapujTekstPdf(uklad.Wkt)
        Return String.Format(CultureInfo.InvariantCulture,
            "<< /Type {0} /EPSG {1} /WKT ({2}) >>",
            typ, uklad.Epsg, wkt)
    End Function

    ''' <summary>
    ''' Przygotowuje tekst do umieszczenia w literale PDF (...): eskejpuje \, (, )
    ''' oraz sprowadza znaki spoza ASCII 32..126 do bezpiecznej reprezentacji ASCII.
    ''' </summary>
    Public Shared Function EscapujTekstPdf(tekst As String) As String
        If String.IsNullOrEmpty(tekst) Then Return ""
        Dim sb As New StringBuilder(tekst.Length)
        Dim znormalizowany = tekst.Normalize(NormalizationForm.FormD)
        For Each ch In znormalizowany
            Dim kat = CharUnicodeInfo.GetUnicodeCategory(ch)
            If kat = UnicodeCategory.NonSpacingMark Then Continue For

            Select Case ch
                Case "\"c : sb.Append("\\")
                Case "("c : sb.Append("\(")
                Case ")"c : sb.Append("\)")
                Case "ł"c : sb.Append("l"c)
                Case "Ł"c : sb.Append("L"c)
                Case Else
                    Dim kod = AscW(ch)
                    If kod >= 32 AndAlso kod <= 126 Then
                        sb.Append(ch)
                    ElseIf ch = vbCr OrElse ch = vbLf OrElse ch = vbTab Then
                        sb.Append(" "c)
                    Else
                        sb.Append("?"c)
                    End If
            End Select
        Next
        Return sb.ToString()
    End Function
End Class
