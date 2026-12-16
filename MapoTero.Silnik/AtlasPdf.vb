Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.IO
Imports System.Text
Imports System.Threading
Imports MapoTero.Core

Public Enum FormatZapisuAtlasu
    Pdf = 0
    Jpeg = 1
    Png = 2
End Enum

Public NotInheritable Class AtlasPdf
    Private Const Dpi As Double = 150

    Public Shared Sub Zapisz(plik As String, zadanie As ZadanieEksportu, plan As PlanAtlasu, uklad As UkladWspolrzednych,
                             trasa As IReadOnlyList(Of List(Of PunktXY)), postep As IProgress(Of Integer), token As CancellationToken,
                             Optional zeSkorowidzem As Boolean = False, Optional dpi As Integer = 150,
                             Optional wybraneArkusze As IReadOnlyList(Of Integer) = Nothing)
        Dim doceloweDpi = Math.Clamp(dpi, 72, 600)
        Dim jakosc = If(doceloweDpi >= 250, 92, 90)
        Dim numery = WybraneNumery(plan, wybraneArkusze)
        Dim tmp = plik & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            Using strumien = File.Create(tmp)
                Dim pdf As New DokumentAtlasuPdf(strumien, plan)
                Dim warstwy = zadanie.WarstwyRenderowania()
                Dim zrodla = String.Join(", ", zadanie.Metadane.Zrodla)
                Dim zapisane = 0
                If zeSkorowidzem Then
                    token.ThrowIfCancellationRequested()
                    Using strona = RysujStrone(plan, Nothing, uklad, warstwy, trasa, zrodla, zadanie.KorekcjaMip, doceloweDpi, wektory:=zadanie.NakladkiWektorowe)
                        Dim geo = GeoreferencjaStrony(plan, Nothing, uklad, strona.Width, strona.Height, doceloweDpi)
                        pdf.DodajStrone(EksportMapy.Koduj(strona, False, jakosc), strona.Width, strona.Height, geo)
                    End Using
                    zapisane += 1
                    postep?.Report(zapisane)
                End If
                For Each nr In numery
                    token.ThrowIfCancellationRequested()
                    Using strona = RysujStrone(plan, plan.Arkusze(nr - 1), uklad, warstwy, trasa, zrodla, zadanie.KorekcjaMip, doceloweDpi, heksy:=zadanie.SiatkaHeksagonalna, siatkaKm:=zadanie.SiatkaKilometrowa, wektory:=zadanie.NakladkiWektorowe)
                        Dim geo = GeoreferencjaStrony(plan, plan.Arkusze(nr - 1), uklad, strona.Width, strona.Height, doceloweDpi)
                        pdf.DodajStrone(EksportMapy.Koduj(strona, False, jakosc), strona.Width, strona.Height, geo)
                    End Using
                    zapisane += 1
                    postep?.Report(zapisane)
                Next
                pdf.Zakoncz()
            End Using
            token.ThrowIfCancellationRequested()
            File.Move(tmp, plik, overwrite:=True)
        Finally
            File.Delete(tmp)
        End Try
    End Sub

    Public Shared Function ZapiszObrazy(folder As String, bazaNazwy As String, format As FormatZapisuAtlasu,
                                        zadanie As ZadanieEksportu, plan As PlanAtlasu, uklad As UkladWspolrzednych,
                                        trasa As IReadOnlyList(Of List(Of PunktXY)), postep As IProgress(Of Integer), token As CancellationToken,
                                        Optional zeSkorowidzem As Boolean = False, Optional dpi As Integer = 150,
                                        Optional wybraneArkusze As IReadOnlyList(Of Integer) = Nothing) As IReadOnlyList(Of String)
        If format <> FormatZapisuAtlasu.Jpeg AndAlso format <> FormatZapisuAtlasu.Png Then
            Throw New ArgumentOutOfRangeException(NameOf(format))
        End If
        Dim doceloweDpi = Math.Clamp(dpi, 72, 600)
        Dim jakosc = If(doceloweDpi >= 250, 92, 90)
        Dim czyPng = (format = FormatZapisuAtlasu.Png)
        Dim ext = If(czyPng, ".png", ".jpg")
        Dim baza = If(bazaNazwy, "").Trim()
        For Each z In Path.GetInvalidFileNameChars()
            baza = baza.Replace(z, "_"c)
        Next
        baza = baza.Trim(" "c, "_"c)
        If baza = "" Then baza = "Atlas"
        Directory.CreateDirectory(folder)
        Dim numery = WybraneNumery(plan, wybraneArkusze)
        Dim cyfry = Math.Max(2, plan.Arkusze.Count.ToString(CultureInfo.InvariantCulture).Length)
        Dim warstwy = zadanie.WarstwyRenderowania()
        Dim zrodla = String.Join(", ", zadanie.Metadane.Zrodla)
        Dim pliki As New List(Of String)
        Dim zapisane = 0
        If zeSkorowidzem Then
            token.ThrowIfCancellationRequested()
            Dim sciezka = Path.Combine(folder, $"{baza}_00_skorowidz{ext}")
            ZapiszObrazStrony(sciezka, plan, Nothing, uklad, warstwy, trasa, zrodla, zadanie.KorekcjaMip, doceloweDpi, czyPng, jakosc, wektory:=zadanie.NakladkiWektorowe)
            pliki.Add(sciezka)
            zapisane += 1
            postep?.Report(zapisane)
        End If
        For Each nr In numery
            token.ThrowIfCancellationRequested()
            Dim sciezka = Path.Combine(folder, $"{baza}_{nr.ToString("D" & cyfry, CultureInfo.InvariantCulture)}{ext}")
            ZapiszObrazStrony(sciezka, plan, plan.Arkusze(nr - 1), uklad, warstwy, trasa, zrodla, zadanie.KorekcjaMip, doceloweDpi, czyPng, jakosc, zadanie.SiatkaHeksagonalna, zadanie.SiatkaKilometrowa, zadanie.NakladkiWektorowe)
            pliki.Add(sciezka)
            zapisane += 1
            postep?.Report(zapisane)
        Next
        Return pliki.AsReadOnly()
    End Function

    Private Shared Sub ZapiszObrazStrony(sciezka As String, plan As PlanAtlasu, arkusz As ArkuszAtlasu, uklad As UkladWspolrzednych,
                                         warstwy As List(Of WarstwaEksportu), trasa As IReadOnlyList(Of List(Of PunktXY)),
                                         zrodla As String, korekta As OpcjeKorekcjiMip, dpi As Double, czyPng As Boolean, jakosc As Integer,
                                         Optional heksy As NakladkaHeksagonalna = Nothing,
                                         Optional siatkaKm As ParametrySiatkiKilometrowej = Nothing,
                                         Optional wektory As ZestawNakladekWektorowych = Nothing)
        Dim tmp = sciezka & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            Using strona = RysujStrone(plan, arkusz, uklad, warstwy, trasa, zrodla, korekta, dpi, heksy:=heksy, siatkaKm:=siatkaKm, wektory:=wektory)
                File.WriteAllBytes(tmp, EksportMapy.Koduj(strona, czyPng, jakosc, Color.White, CSng(dpi)))
            End Using
            File.Move(tmp, sciezka, overwrite:=True)
        Finally
            File.Delete(tmp)
        End Try
    End Sub

    Private Shared Function WybraneNumery(plan As PlanAtlasu, wybraneArkusze As IReadOnlyList(Of Integer)) As List(Of Integer)
        If wybraneArkusze Is Nothing OrElse wybraneArkusze.Count = 0 Then
            Return Enumerable.Range(1, plan.Arkusze.Count).ToList()
        End If
        Return wybraneArkusze.ToList()
    End Function

    Public Shared Function Podglad(zadanie As ZadanieEksportu, plan As PlanAtlasu, uklad As UkladWspolrzednych,
                                   trasa As IReadOnlyList(Of List(Of PunktXY)), numer As Integer,
                                   Optional dpiPodgladu As Integer = 90,
                                   Optional podkladPodgladu As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)? = Nothing) As Bitmap
        Dim arkusz = If(numer = 0, Nothing, plan.Arkusze(numer - 1))
        Dim maksPx = If(dpiPodgladu > 100, 2200.0, 1400.0)
        Dim maksDpi = maksPx * 25.4 / Math.Max(plan.SzerokoscMm, plan.WysokoscMm)
        Dim efektywneDpi = Math.Min(Math.Clamp(dpiPodgladu, 60, 200), Math.Max(25.0, maksDpi))
        Return RysujStrone(plan, arkusz, uklad, zadanie.WarstwyRenderowania(), trasa,
                           String.Join(", ", zadanie.Metadane.Zrodla), zadanie.KorekcjaMip, efektywneDpi, podkladPodgladu, zadanie.SiatkaHeksagonalna,
                           zadanie.SiatkaKilometrowa, zadanie.NakladkiWektorowe)
    End Function

    Public Shared Function CzyArkuszPokryty(arkusz As ArkuszAtlasu, ukladAtlasu As UkladWspolrzednych,
                                            warstwy As IEnumerable(Of (Zrodlo As ZrodloSegmentow, Uklad As UkladWspolrzednych))) As Boolean
        Dim narozniki = arkusz.Narozniki().Select(Function(p) ukladAtlasu.DoWgs84(p)).ToArray()
        For Each w In warstwy
            Dim pts = narozniki.Select(Function(g) w.Uklad.ZWgs84(g)).ToArray()
            Dim obwiednia As New Zasieg(pts.Min(Function(p) p.X), pts.Min(Function(p) p.Y),
                                        pts.Max(Function(p) p.X), pts.Max(Function(p) p.Y))
            If w.Zrodlo.PokrywaZasieg(obwiednia) Then Return True
        Next
        Return False
    End Function

    Public Shared Function PlanUzupelnienia(plan As PlanAtlasu, ukladAtlasu As UkladWspolrzednych,
                                            zrodlo As ZrodloSegmentow, ukladZrodla As UkladWspolrzednych,
                                            Optional wybraneArkusze As IReadOnlyList(Of Integer) = Nothing) As (Siatka As Siatka, DoPobrania As HashSet(Of Integer))
        Dim puste As New HashSet(Of Integer)
        If plan Is Nothing OrElse zrodlo Is Nothing OrElse Not zrodlo.Siatka.Poprawna Then Return (zrodlo?.Siatka, puste)
        Dim zrodloweArkusze As IEnumerable(Of ArkuszAtlasu) = plan.Arkusze
        If wybraneArkusze IsNot Nothing AndAlso wybraneArkusze.Count > 0 Then
            Dim wybraneSet As New HashSet(Of Integer)(wybraneArkusze)
            zrodloweArkusze = plan.Arkusze.Where(Function(a) wybraneSet.Contains(a.Numer))
        End If
        Dim obwiednieArkuszy As New List(Of Zasieg)
        For Each a In zrodloweArkusze
            Dim pts = a.Narozniki().Select(Function(p) ukladZrodla.ZWgs84(ukladAtlasu.DoWgs84(p))).ToArray()
            If pts.Length = 0 Then Continue For
            obwiednieArkuszy.Add(New Zasieg(pts.Min(Function(p) p.X), pts.Min(Function(p) p.Y),
                                             pts.Max(Function(p) p.X), pts.Max(Function(p) p.Y)))
        Next
        If obwiednieArkuszy.Count = 0 Then Return (zrodlo.Siatka, puste)
        Dim wymagany As New Zasieg(obwiednieArkuszy.Min(Function(z) z.XDol), obwiednieArkuszy.Min(Function(z) z.YLewy),
                                   obwiednieArkuszy.Max(Function(z) z.XGora), obwiednieArkuszy.Max(Function(z) z.YPrawy))
        If zrodlo.Uzupelnienie IsNot Nothing AndAlso zrodlo.Uzupelnienie.Siatka.Poprawna Then
            Dim uz = zrodlo.Uzupelnienie.Siatka.ZasiegSiatki
            wymagany = New Zasieg(Math.Min(wymagany.XDol, uz.XDol), Math.Min(wymagany.YLewy, uz.YLewy),
                                  Math.Max(wymagany.XGora, uz.XGora), Math.Max(wymagany.YPrawy, uz.YPrawy))
        End If
        Dim roz = PlanAtlasu.SiatkaRozszerzona(zrodlo.Siatka, wymagany)
        For w = 1 To roz.Siatka.LiczbaWierszy
            For k = 1 To roz.Siatka.LiczbaKolumn
                Dim seg = roz.Siatka.Segment(w, k)
                Dim przecina = obwiednieArkuszy.Any(Function(z) seg.XDol < z.XGora AndAlso seg.XGora > z.XDol AndAlso
                                                                seg.YLewy < z.YPrawy AndAlso seg.YPrawy > z.YLewy)
                If Not przecina Then Continue For
                If zrodlo.MaSegmentWPunkcie(seg.Srodek) Then Continue For
                puste.Add(roz.Siatka.NumerKolejny(w, k) - 1)
            Next
        Next
        Return (roz.Siatka, puste)
    End Function

    Public Shared Sub ZapiszSiatkeUzupelnienia(folder As String, staraSiatka As Siatka, nowaSiatka As Siatka,
                                              konfiguracja As KonfiguracjaSesji, kodowanie As Encoding, token As CancellationToken)
        token.ThrowIfCancellationRequested()
        Dim obszar = nowaSiatka.Obszar
        konfiguracja.Folder = folder
        konfiguracja.XDol = obszar.XDol.ToString("R", CultureInfo.InvariantCulture)
        konfiguracja.YLewy = obszar.YLewy.ToString("R", CultureInfo.InvariantCulture)
        konfiguracja.XGora = obszar.XGora.ToString("R", CultureInfo.InvariantCulture)
        konfiguracja.YPrawy = obszar.YPrawy.ToString("R", CultureInfo.InvariantCulture)
        konfiguracja.Numeracja = "NrWiersza_NrKolumny"
        konfiguracja.TrekBuddy = False
        Directory.CreateDirectory(folder)
        Dim sciezkaConf = Path.Combine(folder, "conf.txt")
        If staraSiatka Is Nothing OrElse Not staraSiatka.Poprawna Then
            konfiguracja.Zapisz(sciezkaConf, kodowanie)
            Return
        End If

        Dim bok = staraSiatka.BokSegmentu
        Dim deltaGora = CInt(Math.Round((nowaSiatka.ZasiegSiatki.XGora - staraSiatka.ZasiegSiatki.XGora) / bok))
        Dim deltaLewo = CInt(Math.Round((staraSiatka.ZasiegSiatki.YLewy - nowaSiatka.ZasiegSiatki.YLewy) / bok))
        If deltaGora < 0 OrElse deltaLewo < 0 Then Throw New InvalidOperationException("Nowa siatka dopełnienia nie obejmuje dotychczasowego dopełnienia.")
        If deltaGora = 0 AndAlso deltaLewo = 0 Then
            konfiguracja.Zapisz(sciezkaConf, kodowanie)
            Return
        End If

        ' Przygotowanie kopii z nowymi nazwami pozostawia starą siatkę czytelną aż do podmiany plików i conf.txt.
        Dim roboczy = Path.Combine(folder, ".siatka-" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(roboczy)
        Dim kopie = Path.Combine(roboczy, "kopie")
        Dim zachowajKopie = False
        Try
            Dim ext = "." & Wms.RozszerzeniePliku(konfiguracja.Format)
            Dim stare As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim nowe As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For w = 1 To staraSiatka.LiczbaWierszy
                For k = 1 To staraSiatka.LiczbaKolumn
                    token.ThrowIfCancellationRequested()
                    Dim nazwaStara = staraSiatka.NazwaSegmentu(konfiguracja.Prefiks, StylNumeracji.WierszKolumna, w, k) & ext
                    Dim stary = Path.Combine(folder, nazwaStara)
                    If Not File.Exists(stary) Then Continue For
                    Dim nazwaNowa = nowaSiatka.NazwaSegmentu(konfiguracja.Prefiks, StylNumeracji.WierszKolumna, w + deltaGora, k + deltaLewo) & ext
                    File.Copy(stary, Path.Combine(roboczy, nazwaNowa))
                    stare.Add(nazwaStara)
                    nowe.Add(nazwaNowa)
                Next
            Next
            Dim noweConf = Path.Combine(roboczy, "conf.txt")
            konfiguracja.Zapisz(noweConf, kodowanie)
            token.ThrowIfCancellationRequested()
            Dim pliki = nowe.Select(Function(nazwa) Path.Combine(roboczy, nazwa)).Append(noweConf)
            Dim usuwane = stare.Except(nowe, StringComparer.OrdinalIgnoreCase).Select(Function(nazwa) Path.Combine(folder, nazwa))
            WymianaPlikowMapy.Zatwierdz(pliki, folder, kopie, usuwane)
        Catch ex As AggregateException When Directory.Exists(kopie)
            zachowajKopie = True
            Throw
        Finally
            If Not zachowajKopie Then
                Try
                    Directory.Delete(roboczy, recursive:=True)
                Catch ex As IOException
                Catch ex As UnauthorizedAccessException
                End Try
            End If
        End Try
    End Sub

    Public Shared Function ArkuszWPunkcieSkorowidza(plan As PlanAtlasu, rozmiarObrazu As Size, punktObrazu As PointF) As Integer
        If plan Is Nothing OrElse plan.Arkusze.Count = 0 OrElse rozmiarObrazu.Width <= 0 OrElse rozmiarObrazu.Height <= 0 Then Return 0
        Dim geom = GeometriaSkorowidza(plan, rozmiarObrazu.Width, rozmiarObrazu.Height)
        If Not geom.Mapa.Contains(CInt(Math.Round(punktObrazu.X)), CInt(Math.Round(punktObrazu.Y))) Then Return 0
        If geom.Pole.Width <= 0 OrElse geom.Pole.Height <= 0 Then Return 0
        Dim y = geom.Zasieg.YLewy + (punktObrazu.X - geom.Pole.Left) / geom.Pole.Width * geom.Zasieg.Szerokosc
        Dim x = geom.Zasieg.XGora - (punktObrazu.Y - geom.Pole.Top) / geom.Pole.Height * geom.Zasieg.Wysokosc
        Dim p As New PunktXY(x, y)
        If geom.Obrot IsNot Nothing Then p = geom.Obrot.DoMapy(p)
        For Each a In plan.Arkusze
            Dim lokalny = a.NaArkusz(p)
            If lokalny.X >= a.Zasieg.XDol AndAlso lokalny.X <= a.Zasieg.XGora AndAlso
               lokalny.Y >= a.Zasieg.YLewy AndAlso lokalny.Y <= a.Zasieg.YPrawy Then
                Return a.Numer
            End If
        Next
        Return 0
    End Function

    Public Shared Function PrzeliczPrzesuniecieSkorowidza(plan As PlanAtlasu, rozmiarObrazu As Size,
                                                         dxObrazPx As Single, dyObrazPx As Single) As (DeltaX As Double, DeltaY As Double)
        If plan Is Nothing OrElse plan.Arkusze.Count = 0 OrElse rozmiarObrazu.Width <= 0 OrElse rozmiarObrazu.Height <= 0 Then Return (0, 0)
        Dim geom = GeometriaSkorowidza(plan, rozmiarObrazu.Width, rozmiarObrazu.Height)
        If geom.Pole.Width <= 0 OrElse geom.Pole.Height <= 0 Then Return (0, 0)
        Dim dLocalX = -dyObrazPx / geom.Pole.Height * geom.Zasieg.Wysokosc
        Dim dLocalY = dxObrazPx / geom.Pole.Width * geom.Zasieg.Szerokosc
        If geom.Obrot Is Nothing Then Return (dLocalX, dLocalY)
        Dim cos = Math.Cos(geom.Obrot.Kat), sin = Math.Sin(geom.Obrot.Kat)
        Return (dLocalX * cos - dLocalY * sin, dLocalX * sin + dLocalY * cos)
    End Function

    Public Shared Function ObrysySkorowidzaNaObrazie(plan As PlanAtlasu, rozmiarObrazu As Size) As (Mapa As Rectangle, Obrysy As List(Of PointF()))
        If plan Is Nothing OrElse plan.Arkusze.Count = 0 OrElse rozmiarObrazu.Width <= 0 OrElse rozmiarObrazu.Height <= 0 Then
            Return (Rectangle.Empty, New List(Of PointF()))
        End If
        Dim geom = GeometriaSkorowidza(plan, rozmiarObrazu.Width, rozmiarObrazu.Height)
        Dim doObrazu As Func(Of PunktXY, PointF) =
            Function(p)
                Dim q = If(geom.Obrot Is Nothing, p, geom.Obrot.NaArkusz(p))
                Return New PointF(CSng(geom.Pole.Left + (q.Y - geom.Zasieg.YLewy) / geom.Zasieg.Szerokosc * geom.Pole.Width),
                                  CSng(geom.Pole.Top + (geom.Zasieg.XGora - q.X) / geom.Zasieg.Wysokosc * geom.Pole.Height))
            End Function
        Dim obrysy = plan.Arkusze.Select(Function(a) a.Narozniki().Select(doObrazu).ToArray()).ToList()
        Return (geom.Mapa, obrysy)
    End Function

    Private Shared Function GeoreferencjaStrony(plan As PlanAtlasu, arkusz As ArkuszAtlasu, uklad As UkladWspolrzednych,
                                               szerPx As Integer, wysPx As Integer, dpiStrony As Double) As ObszarGeoPdf
        Dim szerPt = GeoreferencjaPdf.MmNaPunkty(plan.SzerokoscMm)
        Dim wysPt = GeoreferencjaPdf.MmNaPunkty(plan.WysokoscMm)
        If arkusz Is Nothing Then
            Dim geom = GeometriaSkorowidza(plan, szerPx, wysPx)
            If geom.Obrot IsNot Nothing Then
                Return GeoreferencjaPdf.ZArkusza("Skorowidz", szerPt, wysPt, szerPx, wysPx,
                                                 geom.Pole.Left, geom.Pole.Top, geom.Pole.Right, geom.Pole.Bottom,
                                                 geom.Obrot, uklad)
            End If
            Return GeoreferencjaPdf.ZeZasiegu("Skorowidz", szerPt, wysPt, szerPx, wysPx,
                                              geom.Pole.Left, geom.Pole.Top, geom.Pole.Right, geom.Pole.Bottom,
                                              geom.Zasieg, uklad)
        End If

        Dim px As Func(Of Double, Integer) = Function(mm) CInt(Math.Round(mm * dpiStrony / 25.4))
        Dim lewyPx = px(plan.LewyMarginesMm)
        Dim goraPx = px(plan.MarginesStronyMm)
        Dim prawoPx = px(plan.SzerokoscMm - plan.MarginesStronyMm)
        Dim dolPx = px(plan.WysokoscMm - plan.StopkaMm)
        Return GeoreferencjaPdf.ZArkusza($"Arkusz {arkusz.Numer}", szerPt, wysPt, szerPx, wysPx,
                                         lewyPx, goraPx, prawoPx, dolPx,
                                         arkusz, uklad)
    End Function

    Private Shared Function GeometriaSkorowidza(plan As PlanAtlasu, szerPx As Integer, wysPx As Integer) As (Mapa As Rectangle, Zasieg As Zasieg, Pole As RectangleF, Obrot As ArkuszAtlasu)
        Dim margines = CInt(Math.Round(PlanAtlasu.MarginesMm * szerPx / plan.SzerokoscMm))
        Dim gora = CInt(Math.Round(23.0 * wysPx / plan.WysokoscMm))
        Dim dol = CInt(Math.Round(15.0 * wysPx / plan.WysokoscMm))
        Dim mapa = Rectangle.FromLTRB(margines, gora, szerPx - margines, wysPx - dol)
        Dim narozniki = plan.Arkusze.SelectMany(Function(a) a.Narozniki()).ToList()
        Dim surowyZ As New Zasieg(narozniki.Min(Function(p) p.X), narozniki.Min(Function(p) p.Y),
                                  narozniki.Max(Function(p) p.X), narozniki.Max(Function(p) p.Y))
        Dim skala0 = Math.Min(mapa.Width / surowyZ.Szerokosc, mapa.Height / surowyZ.Wysokosc)
        Dim skala90 = Math.Min(mapa.Width / surowyZ.Wysokosc, mapa.Height / surowyZ.Szerokosc)
        Dim obrocony = plan.AutoobrotSkorowidza AndAlso skala90 > skala0 * 1.05
        Dim z As Zasieg
        Dim obrot As ArkuszAtlasu = Nothing
        If obrocony Then
            Dim srodek = surowyZ.Srodek
            z = New Zasieg(srodek.X - surowyZ.Szerokosc / 2, srodek.Y - surowyZ.Wysokosc / 2,
                           srodek.X + surowyZ.Szerokosc / 2, srodek.Y + surowyZ.Wysokosc / 2)
            obrot = ArkuszAtlasu.DoSkorowidza(z, Math.PI / 2)
        Else
            z = surowyZ
        End If
        Dim proporcja = Math.Min(mapa.Width / z.Szerokosc, mapa.Height / z.Wysokosc) * 0.95
        Dim w = CSng(z.Szerokosc * proporcja), h = CSng(z.Wysokosc * proporcja)
        Dim pole As New RectangleF(mapa.Left + (mapa.Width - w) / 2, mapa.Top + (mapa.Height - h) / 2, w, h)
        Return (mapa, z, pole, obrot)
    End Function

    Private Shared Function RysujStrone(plan As PlanAtlasu, arkusz As ArkuszAtlasu, uklad As UkladWspolrzednych,
                                       warstwy As List(Of WarstwaEksportu), trasa As IReadOnlyList(Of List(Of PunktXY)),
                                       zrodla As String, korekta As OpcjeKorekcjiMip, dpiStrony As Double,
                                       Optional podkladPodgladu As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)? = Nothing,
                                       Optional heksy As NakladkaHeksagonalna = Nothing,
                                       Optional siatkaKm As ParametrySiatkiKilometrowej = Nothing,
                                        Optional wektory As ZestawNakladekWektorowych = Nothing) As Bitmap
        Dim trybKm = If(siatkaKm IsNot Nothing, siatkaKm.TrybMieszania, TrybMieszania.Zwykly)
        Dim px As Func(Of Double, Integer) = Function(mm) CInt(Math.Round(mm * dpiStrony / 25.4))
        Dim pxF As Func(Of Double, Single) = Function(mm) Math.Max(1.0F, CSng(mm * dpiStrony / 25.4))
        Dim strona As New Bitmap(Px(plan.SzerokoscMm), Px(plan.WysokoscMm))
        Try
            Using g = Graphics.FromImage(strona),
                  tytul As New Font("Segoe UI", Px(5), FontStyle.Bold, GraphicsUnit.Pixel),
                  tekst As New Font("Segoe UI", Px(3), FontStyle.Regular, GraphicsUnit.Pixel),
                  cienki As New Pen(Color.FromArgb(60, 81, 99), pxF(0.28)),
                  obrysPodklad As New Pen(Color.FromArgb(215, Color.White), pxF(0.95)) With {.LineJoin = LineJoin.Round},
                  obrys As New Pen(Color.FromArgb(230, 38, 102, 158), pxF(0.45)) With {.LineJoin = LineJoin.Round},
                  sladObwodka As New Pen(Color.FromArgb(225, Color.White), pxF(1.15)) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round},
                  slad As New Pen(Color.FromArgb(230, 215, 25, 40), pxF(0.55)) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round},
                  format As New StringFormat With {.Trimming = StringTrimming.EllipsisCharacter, .FormatFlags = StringFormatFlags.NoWrap}
                Dim lewyMargines = If(arkusz Is Nothing, PlanAtlasu.MarginesMm, plan.LewyMarginesMm)
                Dim prawyGoraMargines = If(arkusz Is Nothing, PlanAtlasu.MarginesMm, plan.MarginesStronyMm)
                Dim mapa = Rectangle.FromLTRB(Px(lewyMargines), Px(If(arkusz Is Nothing, 23, prawyGoraMargines)),
                                              Px(plan.SzerokoscMm - prawyGoraMargines), Px(plan.WysokoscMm - If(arkusz Is Nothing, 15, plan.StopkaMm)))
                g.Clear(Color.White)
                g.SmoothingMode = SmoothingMode.AntiAlias
                g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit
                Dim z As Zasieg
                Dim pole As RectangleF = mapa
                Dim obrotSkorowidza As ArkuszAtlasu = Nothing
                If arkusz Is Nothing Then
                    Dim geom = GeometriaSkorowidza(plan, strona.Width, strona.Height)
                    mapa = geom.Mapa
                    z = geom.Zasieg
                    pole = geom.Pole
                    obrotSkorowidza = geom.Obrot
                    Dim naglowek = If(plan.Tytul <> "", plan.Tytul, "Skorowidz atlasu")
                    g.DrawString(naglowek, tytul, Brushes.Black, mapa.Left, Px(6), format)
                    Dim parametry = If(plan.Tytul <> "", "Skorowidz  •  ", "") & $"1:{plan.Skala:N0}  •  Liczba arkuszy: {plan.Arkusze.Count}"
                    If plan.ZakladkaProcent > 0 Then parametry &= $"  •  Zakładka {plan.ZakladkaProcent}%"
                    If obrotSkorowidza IsNot Nothing Then parametry &= "  •  Skorowidz obrócony o 90°"
                    g.DrawString(parametry, tekst, Brushes.DimGray, mapa.Left, Px(14))
                    g.FillRectangle(Brushes.WhiteSmoke, mapa)
                    Dim skalaPodgladu = Math.Min(1.0, 800 / Math.Max(pole.Width, pole.Height))
                    Dim pw = Math.Max(1, CInt(pole.Width * skalaPodgladu))
                    Dim ph = Math.Max(1, CInt(pole.Height * skalaPodgladu))
                    Dim podglad = RysujMape(warstwy, z, uklad, pw, ph, korekta, obrotSkorowidza)
                    If podglad Is Nothing AndAlso podkladPodgladu.HasValue Then
                        podglad = RysujPodkladPodgladu(podkladPodgladu.Value, z, uklad, pw, ph, obrotSkorowidza)
                    End If
                    Using podglad
                        If podglad IsNot Nothing Then g.DrawImage(podglad, pole)
                    End Using
                Else
                    z = arkusz.Zasieg
                    Dim obraz = RysujMape(warstwy, z, uklad, mapa.Width, mapa.Height, korekta, arkusz)
                    If obraz Is Nothing AndAlso podkladPodgladu.HasValue Then
                        obraz = RysujPodkladPodgladu(podkladPodgladu.Value, z, uklad, mapa.Width, mapa.Height, arkusz)
                    End If
                    Using obraz
                        If obraz Is Nothing Then Throw New InvalidDataException($"Arkusz {arkusz.Numer} nie zawiera pobranej mapy. Sprawdź zasięg sesji.")
                        Dim naObraz As Func(Of PunktXY, PointF) =
                            Function(p) New PointF(CSng((p.Y - z.YLewy) / z.Szerokosc * mapa.Width),
                                                   CSng((z.XGora - p.X) / z.Wysokosc * mapa.Height))
                        If heksy IsNot Nothing Then
                            Dim aktywneHeksy = heksy.DlaUkladu(uklad)
                            aktywneHeksy.Naloz(obraz, uklad, Function(p) naObraz(arkusz.NaArkusz(p)),
                                Function(x, y) arkusz.DoMapy(New PunktXY(z.XGora - y * z.Wysokosc / mapa.Height,
                                                                       z.YLewy + x * z.Szerokosc / mapa.Width)), CSng(dpiStrony / 150))
                        End If
                        If plan.KrokSiatki > 0 AndAlso plan.PelnaSiatka Then
                            If trybKm <> TrybMieszania.Zwykly Then
                                RendererNakladekWydruku.NalozZTrybem(obraz, trybKm,
                                    Sub(gNakladki, pas) SiatkaAtlasu.Rysuj(gNakladki, arkusz, New Rectangle(Point.Empty, mapa.Size),
                                        plan.KrokSiatki, True, naObraz, dpiStrony, tylkoLinie:=True, styl:=siatkaKm, ukladArkusza:=uklad))
                            Else
                                Using gNakladki = Graphics.FromImage(obraz)
                                    gNakladki.SmoothingMode = SmoothingMode.AntiAlias
                                    SiatkaAtlasu.Rysuj(gNakladki, arkusz, New Rectangle(Point.Empty, mapa.Size),
                                        plan.KrokSiatki, True, naObraz, dpiStrony, tylkoLinie:=True, styl:=siatkaKm, ukladArkusza:=uklad)
                                End Using
                            End If
                        End If
                        g.DrawImageUnscaled(obraz, mapa.Left, mapa.Top)
                    End Using
                End If

                Dim doStrony As Func(Of PunktXY, PointF) =
                    Function(p) New PointF(CSng(pole.Left + (p.Y - z.YLewy) / z.Szerokosc * pole.Width),
                                           CSng(pole.Top + (z.XGora - p.X) / z.Wysokosc * pole.Height))
                Dim przeksztalcNaSkorowidz As Func(Of PunktXY, PunktXY) =
                    Function(p) If(obrotSkorowidza Is Nothing, p, obrotSkorowidza.NaArkusz(p))
                g.SetClip(mapa)
                If arkusz Is Nothing Then
                    Dim obrysy = plan.Arkusze.Select(Function(a) a.Narozniki().Select(Function(p) doStrony(przeksztalcNaSkorowidz(p))).ToArray()).ToList()
                    For Each wielokat In obrysy
                        g.DrawPolygon(obrysPodklad, wielokat)
                    Next
                    For Each wielokat In obrysy
                        g.DrawPolygon(obrys, wielokat)
                    Next
                End If
                If trasa IsNot Nothing Then
                    Dim linieStrony As New List(Of PointF())
                    For Each linia In trasa
                        If linia.Count < 2 Then Continue For
                        Dim punkty = If(arkusz Is Nothing,
                                        linia.Select(przeksztalcNaSkorowidz).ToList(),
                                        linia.Select(Function(p) arkusz.NaArkusz(p)).ToList())
                        ' ślad przycinany do strony - punkty daleko poza nią przepełniały współrzędne GDI+ (MT-060)
                        Dim graniceStrony = g.VisibleClipBounds
                        graniceStrony.Inflate(32.0F, 32.0F)
                        linieStrony.AddRange(RendererNakladekWydruku.PrzytnijLamanaDoObrazu(punkty.Select(doStrony).ToList(), graniceStrony))
                    Next
                    For Each pts In linieStrony
                        g.DrawLines(sladObwodka, pts)
                    Next
                    For Each pts In linieStrony
                        g.DrawLines(slad, pts)
                    Next
                End If
                If wektory IsNot Nothing AndAlso wektory.MaAktywne Then
                    ' własne nakładki wektorowe: arkusze (także obrócone wzdłuż trasy) i skorowidz, wewnątrz obcięcia do pola mapy
                    Dim doMapy As Func(Of PunktXY, PunktXY) =
                        Function(p) If(arkusz IsNot Nothing, arkusz.DoMapy(p), If(obrotSkorowidza IsNot Nothing, obrotSkorowidza.DoMapy(p), p))
                    Dim naroznikiGeo = {uklad.DoWgs84(doMapy(New PunktXY(z.XGora, z.YLewy))), uklad.DoWgs84(doMapy(New PunktXY(z.XGora, z.YPrawy))),
                                        uklad.DoWgs84(doMapy(New PunktXY(z.XDol, z.YLewy))), uklad.DoWgs84(doMapy(New PunktXY(z.XDol, z.YPrawy)))}
                    Dim zakresGeo As New ZakresAABB(naroznikiGeo.Min(Function(n) n.Dlugosc), naroznikiGeo.Min(Function(n) n.Szerokosc),
                                                    naroznikiGeo.Max(Function(n) n.Dlugosc), naroznikiGeo.Max(Function(n) n.Szerokosc))
                    RendererNakladekWektorowych.RysujNaGraphics(g, wektory, zakresGeo,
                        Function(geo)
                            Dim xy = uklad.ZWgs84(geo)
                            Return doStrony(If(arkusz Is Nothing, przeksztalcNaSkorowidz(xy), arkusz.NaArkusz(xy)))
                        End Function,
                        strona.Width, strona.Height, CSng(dpiStrony / 150.0), 0, 0, True)
                End If
                If arkusz Is Nothing Then
                    For Each a In plan.Arkusze
                        Dim p = doStrony(przeksztalcNaSkorowidz(a.Zasieg.Srodek))
                        Dim wPx = CSng(a.Zasieg.Szerokosc / z.Szerokosc * pole.Width)
                        Dim hPx = CSng(a.Zasieg.Wysokosc / z.Wysokosc * pole.Height)
                        Dim rozmiarCzcionki = Math.Clamp(Math.Min(wPx, hPx) * 0.30F, pxF(4.2), pxF(14.0))
                        Dim nr = a.Numer.ToString(CultureInfo.CurrentCulture)
                        Using czcionkaNr As New Font("Segoe UI", rozmiarCzcionki, FontStyle.Bold, GraphicsUnit.Pixel),
                              tloNr As New SolidBrush(Color.FromArgb(235, Color.White)),
                              fmtNr As New StringFormat(StringFormat.GenericTypographic) With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                            Dim rozmiar = g.MeasureString(nr, czcionkaNr, PointF.Empty, fmtNr)
                            Dim marg = Math.Max(pxF(1.2), rozmiarCzcionki * 0.28F)
                            Dim ramkaW = Math.Max(rozmiar.Width + 2 * marg, rozmiar.Height + marg)
                            Dim ramkaH = rozmiar.Height + marg
                            Dim rect As New RectangleF(p.X - ramkaW / 2.0F, p.Y - ramkaH / 2.0F, ramkaW, ramkaH)
                            g.FillEllipse(tloNr, rect)
                            g.DrawEllipse(obrys, rect)
                            g.DrawString(nr, czcionkaNr, Brushes.Black, p.X, p.Y, fmtNr)
                        End Using
                    Next
                    If obrotSkorowidza IsNot Nothing Then
                        RysujStrzalkePolnocy(g, mapa, obrotSkorowidza.Kat, cienki, dpiStrony)
                    End If
                ElseIf Math.Abs(arkusz.Kat) > 0.00001 Then
                    RysujStrzalkePolnocy(g, mapa, arkusz.Kat, cienki, dpiStrony)
                End If
                g.ResetClip()
                If arkusz IsNot Nothing AndAlso plan.MarginesOprawyMm > 0 Then
                    Using oprawa As New Pen(Color.FromArgb(110, 120, 130, 140), Math.Max(1.0F, CSng(dpiStrony / 150))) With {.DashStyle = DashStyle.Dot}
                        Dim xOprawy = Px(plan.MarginesOprawyMm)
                        g.DrawLine(oprawa, xOprawy, Px(3), xOprawy, strona.Height - Px(3))
                    End Using
                End If
                If arkusz IsNot Nothing AndAlso plan.ZakladkaProcent > 0 AndAlso Not plan.WzdluzTrasy AndAlso plan.Arkusze.Count > 1 Then
                    RysujZnacznikiZakladki(g, plan, arkusz, mapa, dpiStrony)
                End If
                If arkusz IsNot Nothing Then
                    If plan.KrokSiatki > 0 Then
                        SiatkaAtlasu.Rysuj(g, arkusz, mapa, plan.KrokSiatki, False, doStrony, dpiStrony, styl:=siatkaKm, ukladArkusza:=uklad)
                    ElseIf plan.Ramka Then
                        Using ramkaPioro As New Pen(Color.FromArgb(45, 65, 85), pxF(0.28))
                            g.DrawRectangle(ramkaPioro, mapa)
                        End Using
                    End If
                End If
                If arkusz Is Nothing Then
                    g.DrawRectangle(cienki, mapa)
                    g.DrawString("Drukuj arkusze w rozmiarze rzeczywistym (100%).", tekst, Brushes.DimGray, mapa.Left, mapa.Bottom + Px(3))
                Else
                    Dim odstepStopki = If(plan.KrokSiatki > 0,
                                          If(siatkaKm IsNot Nothing AndAlso siatkaKm.StylRamki = StylRamkiSiatki.NaprzemiennaZebra, 6.4, 5.2),
                                          1.2)
                    Dim y = mapa.Bottom + Px(odstepStopki)
                    If plan.Opisy Then
                        Dim podpis = If(plan.Tytul <> "", plan.Tytul & "  •  ", "") & $"{arkusz.Numer}/{plan.Arkusze.Count}  •  1:{plan.Skala:N0}"
                        Dim opisSasiadow = plan.OpisSasiadow(arkusz)
                        If opisSasiadow <> "" Then
                            podpis &= If(plan.WzdluzTrasy, "  •  " & opisSasiadow, "  •  Sąsiednie: " & opisSasiadow)
                        End If
                        g.DrawString(podpis, tekst, Brushes.Black, New RectangleF(mapa.Left, y, mapa.Width, Px(4)), format)
                        If zrodla <> "" Then
                            g.DrawString(zrodla, tekst, Brushes.DimGray, New RectangleF(mapa.Left, y + Px(4), mapa.Width, Px(4)), format)
                        End If
                        y += Px(9)
                    ElseIf plan.Arkusze.Count > 1 Then
                        ' Dyskretny numer w marginesie pozwala skojarzyć arkusz ze skorowidzem.
                        Using numer As New Font("Segoe UI", Px(2.4), FontStyle.Regular, GraphicsUnit.Pixel)
                            Dim nr = arkusz.Numer.ToString(CultureInfo.CurrentCulture)
                            g.DrawString(nr, numer, Brushes.DimGray, mapa.Right - g.MeasureString(nr, numer).Width, y)
                        End Using
                    End If
                    If plan.Podzialka Then
                        Dim kreskaY = y + Px(2)
                        g.DrawLine(cienki, mapa.Left, kreskaY, mapa.Left + Px(20), kreskaY)
                        g.DrawLine(cienki, mapa.Left, kreskaY - Px(1), mapa.Left, kreskaY + Px(1))
                        g.DrawLine(cienki, mapa.Left + Px(20), kreskaY - Px(1), mapa.Left + Px(20), kreskaY + Px(1))
                        g.DrawString($"{plan.Skala * 0.02:0.##} m", tekst, Brushes.Black, mapa.Left + Px(22), kreskaY - Px(2))
                        y += Px(6)
                    End If
                    If plan.KrokSiatki > 0 Then
                        Dim azymut = (arkusz.Kat * 180 / Math.PI + 360) Mod 360
                        Dim orientacja = If(Math.Abs(arkusz.Kat) < 0.00001, "↑ N siatki", $"Góra arkusza {azymut:0.#}° od N siatki")
                        If siatkaKm IsNot Nothing AndAlso siatkaKm.UkladSiatki = UkladSiatkiWydruku.Wgs84Geograficzna Then
                            Dim nar = arkusz.Narozniki().Select(Function(p) uklad.DoWgs84(p)).ToArray()
                            Dim rozpGeo = Math.Max(nar.Max(Function(p) p.Dlugosc) - nar.Min(Function(p) p.Dlugosc),
                                                   nar.Max(Function(p) p.Szerokosc) - nar.Min(Function(p) p.Szerokosc))
                            Dim krokSek = If(siatkaKm.KrokSekundy > 0, siatkaKm.KrokSekundy, SiatkaKilometrowa.DobierzKrokKatowySekundy(rozpGeo))
                            krokSek = SiatkaKilometrowa.OgraniczGestoscKrokuKatowego(krokSek, rozpGeo)
                            g.DrawString($"WGS 84 (geograficzna)  •  {SiatkaKilometrowa.FormatujKrokKatowy(krokSek)}  •  {orientacja}",
                                         tekst, Brushes.DimGray, mapa.Left, y)
                        Else
                            Dim ukladSiatki = OpisUkladuSiatki(uklad)
                            g.DrawString($"{ukladSiatki}  •  {plan.KrokSiatki / 1000:0.##} km  •  {orientacja}",
                                         tekst, Brushes.DimGray, mapa.Left, y)
                        End If
                    End If
                End If
            End Using
            Return strona
        Catch
            strona.Dispose()
            Throw
        End Try
    End Function

    Private Shared Function OpisUkladuSiatki(uklad As UkladWspolrzednych) As String
        If uklad.Epsg = 2180 Then Return "PL-1992"
        If uklad.Epsg >= 2176 AndAlso uklad.Epsg <= 2179 Then Return $"PL-2000 strefa {uklad.Epsg - 2171}"
        If (uklad.Epsg >= 32601 AndAlso uklad.Epsg <= 32660) OrElse (uklad.Epsg >= 32701 AndAlso uklad.Epsg <= 32760) Then
            Return $"UTM {uklad.OznaczenieStrefyUtm()} / WGS 84"
        End If
        Return uklad.Nazwa
    End Function

    Private Shared Sub RysujZnacznikiZakladki(g As Graphics, plan As PlanAtlasu, arkusz As ArkuszAtlasu, mapa As Rectangle, dpiStrony As Double)
        Dim zx = CSng(mapa.Width * plan.ZakladkaProcent / 100.0)
        Dim zy = CSng(mapa.Height * plan.ZakladkaProcent / 100.0)
        Dim maLewego = plan.Arkusze.Any(Function(a) a.Wiersz = arkusz.Wiersz AndAlso a.Kolumna = arkusz.Kolumna - 1)
        Dim maPrawego = plan.Arkusze.Any(Function(a) a.Wiersz = arkusz.Wiersz AndAlso a.Kolumna = arkusz.Kolumna + 1)
        Dim maGornego = plan.Arkusze.Any(Function(a) a.Wiersz = arkusz.Wiersz - 1 AndAlso a.Kolumna = arkusz.Kolumna)
        Dim maDolnego = plan.Arkusze.Any(Function(a) a.Wiersz = arkusz.Wiersz + 1 AndAlso a.Kolumna = arkusz.Kolumna)
        Using pioro As New Pen(Color.FromArgb(115, 60, 95, 130), Math.Max(1.0F, CSng(dpiStrony / 150))) With {.DashStyle = DashStyle.Dash}
            If maLewego Then g.DrawLine(pioro, mapa.Left + zx, mapa.Top, mapa.Left + zx, mapa.Bottom)
            If maPrawego Then g.DrawLine(pioro, mapa.Right - zx, mapa.Top, mapa.Right - zx, mapa.Bottom)
            If maGornego Then g.DrawLine(pioro, mapa.Left, mapa.Top + zy, mapa.Right, mapa.Top + zy)
            If maDolnego Then g.DrawLine(pioro, mapa.Left, mapa.Bottom - zy, mapa.Right, mapa.Bottom - zy)
        End Using
    End Sub

    Private Shared Sub RysujStrzalkePolnocy(g As Graphics, mapa As Rectangle, katRad As Double, obrys As Pen, dpiStrony As Double)
        Dim r = CSng(5.0 * dpiStrony / 25.4)
        Dim odstep = CSng(2.5 * dpiStrony / 25.4)
        Dim cx = mapa.Right - r - odstep
        Dim cy = mapa.Top + r + odstep
        Dim stan = g.Save()
        Try
            Using tlo As New SolidBrush(Color.FromArgb(215, Color.White)),
                  ciemny As New SolidBrush(Color.FromArgb(39, 62, 81)),
                  czcionka As New Font("Segoe UI", CSng(2.3 * dpiStrony / 25.4), FontStyle.Bold, GraphicsUnit.Pixel),
                  fmt As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                g.FillEllipse(tlo, cx - r, cy - r, 2 * r, 2 * r)
                g.DrawEllipse(obrys, cx - r, cy - r, 2 * r, 2 * r)
                g.TranslateTransform(cx, cy)
                g.RotateTransform(CSng(-katRad * 180.0 / Math.PI))
                Dim lewa = {New PointF(0, -r * 0.25F), New PointF(-r * 0.28F, r * 0.52F), New PointF(0, r * 0.30F)}
                Dim prawa = {New PointF(0, -r * 0.25F), New PointF(r * 0.28F, r * 0.52F), New PointF(0, r * 0.30F)}
                g.FillPolygon(ciemny, lewa)
                g.FillPolygon(Brushes.White, prawa)
                g.DrawPolygon(obrys, {New PointF(0, -r * 0.25F), New PointF(r * 0.28F, r * 0.52F), New PointF(0, r * 0.30F), New PointF(-r * 0.28F, r * 0.52F)})
                g.DrawString("N", czcionka, ciemny, 0, -r * 0.56F, fmt)
            End Using
        Finally
            g.Restore(stan)
        End Try
    End Sub

    Private Shared Function RysujPodkladPodgladu(podklad As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych),
                                                z As Zasieg, uklad As UkladWspolrzednych,
                                                szer As Integer, wys As Integer,
                                                Optional arkusz As ArkuszAtlasu = Nothing) As Bitmap
        If podklad.Obraz Is Nothing OrElse szer <= 0 OrElse wys <= 0 OrElse Not podklad.Zasieg.Poprawny Then Return Nothing
        Dim srcPiksele = NakladanieObrazow.PikseleBitmapy(podklad.Obraz)
        Dim srcW = podklad.Obraz.Width
        Dim srcH = podklad.Obraz.Height
        Dim pz = podklad.Zasieg
        Dim tenSamUklad = (uklad.Epsg = podklad.Uklad.Epsg)
        Dim dst(szer * wys - 1) As Integer
        For y = 0 To wys - 1
            Dim xGeo = z.XGora - y * z.Wysokosc / wys
            Dim wierszOffset = y * szer
            For x = 0 To szer - 1
                Dim p As New PunktXY(xGeo, z.YLewy + x * z.Szerokosc / szer)
                If arkusz IsNot Nothing Then p = arkusz.DoMapy(p)
                If Not tenSamUklad Then p = podklad.Uklad.ZWgs84(uklad.DoWgs84(p))
                Dim sx = CInt((p.Y - pz.YLewy) / pz.Szerokosc * srcW)
                Dim sy = CInt((pz.XGora - p.X) / pz.Wysokosc * srcH)
                If sx >= 0 AndAlso sx < srcW AndAlso sy >= 0 AndAlso sy < srcH Then
                    dst(wierszOffset + x) = srcPiksele(sy * srcW + sx)
                Else
                    dst(wierszOffset + x) = &HFFF2F2F2
                End If
            Next
        Next
        Return NakladanieObrazow.DoBitmapy(dst, szer, wys)
    End Function

    Public Shared Function ProbkaPodkladu(zadanie As ZadanieEksportu, zasieg As Zasieg, uklad As UkladWspolrzednych,
                                         szerokosc As Integer, wysokosc As Integer,
                                         Optional podklad As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)? = Nothing) As Bitmap
        If podklad.HasValue Then Return RysujPodkladPodgladu(podklad.Value, zasieg, uklad, szerokosc, wysokosc)
        Return RysujMape(zadanie.WarstwyRenderowania(), zasieg, uklad, szerokosc, wysokosc, zadanie.KorekcjaMip)
    End Function

    Public Shared Function SrodekProbkiSiatki(zadanie As ZadanieEksportu, uklad As UkladWspolrzednych, obszar As Zasieg) As PunktXY
        For Each warstwa In zadanie.WarstwyRenderowania()
            Dim indeksy = warstwa.Zrodlo.ZnajdzIndeksySegmentuSrodkowego()
            If Not indeksy.HasValue Then Continue For
            Dim z = warstwa.Uklad.PrzeliczZasieg(uklad, warstwa.Zrodlo.Siatka.Segment(indeksy.Value.Wiersz, indeksy.Value.Kolumna))
            Dim przeciecie As New Zasieg(Math.Max(z.XDol, obszar.XDol), Math.Max(z.YLewy, obszar.YLewy),
                                          Math.Min(z.XGora, obszar.XGora), Math.Min(z.YPrawy, obszar.YPrawy))
            If przeciecie.Poprawny Then Return przeciecie.Srodek
        Next
        Return obszar.Srodek
    End Function

    Private Shared Function RysujMape(warstwy As List(Of WarstwaEksportu), z As Zasieg, uklad As UkladWspolrzednych,
                                      szer As Integer, wys As Integer, korekta As OpcjeKorekcjiMip,
                                      Optional arkusz As ArkuszAtlasu = Nothing) As Bitmap
        Dim przelicz As Func(Of Double, Double, PunktGeo) =
            Function(x, y)
                Dim p As New PunktXY(z.XGora - y * z.Wysokosc / wys, z.YLewy + x * z.Szerokosc / szer)
                If arkusz IsNot Nothing Then p = arkusz.DoMapy(p)
                Return uklad.DoWgs84(p)
            End Function
        Return RenderujWarstwy(warstwy, szer, wys, przelicz, korekta)
    End Function

    Private Shared Function RenderujWarstwy(warstwy As List(Of WarstwaEksportu), szer As Integer, wys As Integer,
                                           przelicz As Func(Of Double, Double, PunktGeo), korektaPodstawy As OpcjeKorekcjiMip) As Bitmap
        If (korektaPodstawy Is Nothing OrElse Not korektaPodstawy.Wlaczona) AndAlso
           Not warstwy.Any(Function(w) w.Korekta IsNot Nothing AndAlso w.Korekta.Wlaczona) Then
            Return EksportMapy.RenderujKafel(warstwy, szer, wys, 1, przelicz)
        End If

        Dim kompozycja As Integer() = Nothing
        For i = 0 To warstwy.Count - 1
            Dim w = warstwy(i)
            Dim pojedyncza As New WarstwaEksportu With {.Zrodlo = w.Zrodlo, .Uklad = w.Uklad}
            Dim korekta = If(i = 0, korektaPodstawy, w.Korekta)
            Using obraz = EksportMapy.RenderujKafelZKorekta(New List(Of WarstwaEksportu) From {pojedyncza}, szer, wys, 1, przelicz, korekta)
                If obraz Is Nothing Then Continue For
                Dim piksele = NakladanieObrazow.PikseleBitmapy(obraz)
                If kompozycja Is Nothing Then ReDim kompozycja(piksele.Length - 1)
                For j = 0 To piksele.Length - 1
                    Dim argb = piksele(j)
                    Dim alfa = ((argb >> 24) And 255) * w.Krycie / 255
                    kompozycja(j) = EksportMapy.NalozPikselZTrybem(kompozycja(j), (argb >> 16) And 255,
                                                               (argb >> 8) And 255, argb And 255, alfa, w.TrybMieszania)
                Next
            End Using
        Next
        Return If(kompozycja Is Nothing, Nothing, NakladanieObrazow.DoBitmapy(kompozycja, szer, wys))
    End Function

    ' Jedna strona to jeden obraz JPEG. Zapisujemy ją od razu, więc pamięć nie rośnie wraz z liczbą arkuszy.
    Private NotInheritable Class DokumentAtlasuPdf
        Private ReadOnly _plik As Stream
        Private ReadOnly _offsety As New List(Of Long) From {0, 0, 0}
        Private ReadOnly _strony As New List(Of Integer)
        Private ReadOnly _rozmiar As String

        Public Sub New(plik As Stream, plan As PlanAtlasu)
            _plik = plik
            _rozmiar = FormattableString.Invariant($"{plan.SzerokoscMm * 72 / 25.4:0.#####} {plan.WysokoscMm * 72 / 25.4:0.#####}")
            Pisz("%PDF-1.7" & vbLf)
            Obiekt(1, "<< /Type /Catalog /Pages 2 0 R /Extensions << /ADBE << /BaseVersion /1.7 /ExtensionLevel 3 >> >> >>")
        End Sub

        Public Sub DodajStrone(jpeg As Byte(), szer As Integer, wys As Integer, Optional geo As ObszarGeoPdf = Nothing)
            Dim nr = _offsety.Count
            _strony.Add(nr)
            Dim vpWpis = If(geo IsNot Nothing, $" /VP [{nr + 3} 0 R]", "")
            Obiekt(nr, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {_rozmiar}]{vpWpis} /Resources << /XObject << /Mapa {nr + 1} 0 R >> >> /Contents {nr + 2} 0 R >>")
            ZapiszStrumien(nr + 1, $"/Type /XObject /Subtype /Image /Width {szer} /Height {wys} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode", jpeg)
            Dim wymiar = _rozmiar.Split(" "c)
            ZapiszStrumien(nr + 2, "", Encoding.ASCII.GetBytes($"q {wymiar(0)} 0 0 {wymiar(1)} 0 0 cm /Mapa Do Q"))
            If geo IsNot Nothing Then
                Obiekt(nr + 3, GeoreferencjaPdf.SlownikViewport(geo, nr + 4))
                Obiekt(nr + 4, GeoreferencjaPdf.SlownikMeasure(geo, nr + 5))
                Obiekt(nr + 5, GeoreferencjaPdf.SlownikGcs(geo.Uklad))
            End If
        End Sub

        Public Sub Zakoncz()
            Dim dzieci = String.Join(" ", _strony.Select(Function(n) $"{n} 0 R"))
            Obiekt(2, $"<< /Type /Pages /Count {_strony.Count} /Kids [{dzieci}] >>")
            Dim xref = _plik.Position
            Pisz($"xref{vbLf}0 {_offsety.Count}{vbLf}0000000000 65535 f {vbLf}")
            For i = 1 To _offsety.Count - 1
                Pisz(FormattableString.Invariant($"{_offsety(i):0000000000} 00000 n {vbLf}"))
            Next
            Pisz($"trailer{vbLf}<< /Size {_offsety.Count} /Root 1 0 R >>{vbLf}startxref{vbLf}{xref}{vbLf}%%EOF{vbLf}")
        End Sub

        Private Sub Obiekt(nr As Integer, tresc As String)
            PoczatekObiektu(nr)
            Pisz(tresc & vbLf & "endobj" & vbLf)
        End Sub

        Private Sub ZapiszStrumien(nr As Integer, opis As String, bajty As Byte())
            PoczatekObiektu(nr)
            Pisz($"<< {opis} /Length {bajty.Length} >>{vbLf}stream{vbLf}")
            _plik.Write(bajty)
            Pisz(vbLf & "endstream" & vbLf & "endobj" & vbLf)
        End Sub

        Private Sub PoczatekObiektu(nr As Integer)
            While _offsety.Count <= nr
                _offsety.Add(0)
            End While
            _offsety(nr) = _plik.Position
            Pisz($"{nr} 0 obj{vbLf}")
        End Sub

        Private Sub Pisz(tresc As String)
            _plik.Write(Encoding.ASCII.GetBytes(tresc))
        End Sub
    End Class
End Class
