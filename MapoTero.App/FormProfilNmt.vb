'Copyright (C) <2026>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Threading
Imports MapoTero.Core

''' <summary>
''' Profil wysokościowy trasy GPX / KML / KMZ / GPKG: wysokości terenu z NMT GUGiK (LIDAR) dla punktów trasy, wykres profilu
''' z sumą podejść i zejść oraz zapis GPX z wysokościami. Dawniej część okna „Obszar pobierania wzdłuż trasy”, choć nie
''' ma związku z wyznaczaniem obszaru pobierania - teraz osobne narzędzie w menu Narzędzia.
''' </summary>
Public Class FormProfilNmt

    Private _trasa As Korytarz
    Private _statystyki As StatystykiProfilu
    Private ReadOnly _linieWysokosci As New List(Of IList(Of Double))()
    Private _pobieranieCts As CancellationTokenSource

    ''' <param name="plikTrasy">Plik trasy wczytywany od razu (np. trasa korytarza bieżącej sesji) albo pusty.</param>
    Public Sub New(Optional plikTrasy As String = "")
        Me.New(Nothing, plikTrasy)
    End Sub

    ''' <param name="trasa">Trasa już wczytana przez okno wywołujące (np. linie z GeoPackage wybranej warstwy) - wtedy
    ''' plik nie jest czytany ponownie. Dawniej okno czytało .gpkg jak XML i pokazywało błąd parsera (IN-N01).</param>
    Public Sub New(trasa As Korytarz, plikTrasy As String)
        InitializeComponent()
        StylOkien.StylDialogu(Me, btnNmt)
        Me.AcceptButton = btnNmt
        PomocProgramu.DodajPrzyciskPomocy(Me, TematPomocy.ProfilNmt)
        PomocProgramu.ZamykanieKlawiszemEsc(Me)
        If trasa IsNot Nothing AndAlso trasa.Poprawny Then
            WyczyscProfil()
            txtPlik.Text = If(plikTrasy, "")
            UstawTrase(trasa)
        ElseIf Not String.IsNullOrEmpty(plikTrasy) AndAlso IO.File.Exists(plikTrasy) Then
            WczytajPlikTrasy(plikTrasy)
        End If
    End Sub

    Private Sub btnPlik_Click(sender As Object, e As EventArgs) Handles btnPlik.Click
        If dlgPlik.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
        WczytajPlikTrasy(dlgPlik.FileName)
    End Sub

    ''' <summary>
    ''' Wczytuje trasę z pliku. Profil poprzedniej trasy jest usuwany (a jego pobieranie przerywane) - inaczej zostawałby
    ''' na wykresie, a „Zapisz GPX” zapisywałby nową trasę z wysokościami poprzedniej.
    ''' </summary>
    Friend Sub WczytajPlikTrasy(plik As String)
        WyczyscProfil()
        txtPlik.Text = plik
        Try
            Dim k As Korytarz
            If IO.Path.GetExtension(plik).Equals(".gpkg", StringComparison.OrdinalIgnoreCase) Then
                ' GeoPackage: linie wybranej warstwy; komunikaty pokazuje okno wyboru warstwy
                Dim geometria = WyborWarstwyGeoPackage.Wczytaj(Me, plik, linie:=True)
                If geometria Is Nothing Then Exit Sub
                k = geometria.TrasaWgs84(IO.Path.GetFileNameWithoutExtension(plik))
            Else
                k = Korytarz.WczytajTrase(plik)
            End If
            If Not k.Poprawny Then
                Opis("Plik nie zawiera śladu, trasy ani linii (GPX: trk, rte, wpt; KML: LineString, gx:Track; GPKG: warstwa linii).", StylOkien.BladTekst)
                Exit Sub
            End If
            UstawTrase(k)
        Catch ex As Exception
            Opis("Nie udało się odczytać trasy: " & OpisBledu.Z(ex), StylOkien.BladTekst)
        End Try
    End Sub

    Private Sub WyczyscProfil()
        _pobieranieCts?.Cancel()
        _linieWysokosci.Clear()
        _statystyki = Nothing
        btnZapiszGpx.Enabled = False
        picProfil.Invalidate()
        _trasa = Nothing
        btnNmt.Enabled = False
    End Sub

    Private Sub UstawTrase(k As Korytarz)
        _trasa = k
        Opis("Trasa: " & If(_trasa.Nazwa <> "", _trasa.Nazwa & ", ", "") & _trasa.DlugoscKm.ToString("0.0") & " km, " &
             _trasa.LiczbaPunktow & " punktów.", Color.Black)
        btnNmt.Enabled = True
    End Sub

    Private Sub Opis(tekst As String, kolor As Color)
        lblOpis.ForeColor = kolor
        lblOpis.Text = tekst
    End Sub

    Private Async Sub btnNmt_Click(sender As Object, e As EventArgs) Handles btnNmt.Click
        If _trasa Is Nothing OrElse Not _trasa.Poprawny Then Exit Sub
        Dim punkty = _trasa.Linie.SelectMany(Function(l) l).ToList()
        If punkty.Count = 0 Then Exit Sub

        btnNmt.Enabled = False
        btnZapiszGpx.Enabled = False
        prgNmt.Value = 0
        prgNmt.Visible = True

        'trasa, dla której pobierane są wysokości - użytkownik może w tym czasie wskazać inny plik
        Dim trasa As Korytarz = _trasa
        Dim cts As New CancellationTokenSource()
        Dim token = cts.Token
        _pobieranieCts = cts
        Dim postep = New Progress(Of Integer)(Sub(p)
                                                  If Not token.IsCancellationRequested AndAlso Not Me.IsDisposed AndAlso prgNmt.Visible Then
                                                      prgNmt.Value = Math.Max(0, Math.Min(100, p))
                                                  End If
                                              End Sub)
        Try
            Dim h = Await ProfilNmt.PobierzWysokosciAsync(punkty, token, postep)
            If token.IsCancellationRequested OrElse IsDisposed OrElse trasa IsNot _trasa Then Exit Sub
            _linieWysokosci.Clear()
            Dim poczatki As New HashSet(Of Integer)
            Dim offset = 0
            For Each l In trasa.Linie
                If l.Count > 0 Then poczatki.Add(offset)
                Dim subH As New List(Of Double)()
                For i = 0 To l.Count - 1
                    subH.Add(h(offset + i))
                Next
                offset += l.Count
                _linieWysokosci.Add(subH)
            Next

            _statystyki = ProfilNmt.ObliczStatystyki(punkty, h, poczatki)
            btnZapiszGpx.Enabled = _statystyki.MaDane
            Dim pokrycie = _statystyki.OpisPokrycia()
            If pokrycie IsNot Nothing Then Opis(pokrycie, If(_statystyki.MaDane, StylOkien.OstrzezenieTekst, StylOkien.BladTekst))
            picProfil.Invalidate()
        Catch ex As OperationCanceledException
            ' Anulowano
        Catch ex As Exception
            If Not token.IsCancellationRequested AndAlso Not IsDisposed AndAlso trasa Is _trasa Then
                MessageBox.Show("Nie udało się pobrać danych wysokościowych z Geoportalu: " & OpisBledu.Z(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Finally
            If _pobieranieCts Is cts Then _pobieranieCts = Nothing
            cts.Dispose()
            If Not IsDisposed AndAlso _pobieranieCts Is Nothing Then
                btnNmt.Enabled = _trasa IsNot Nothing
                prgNmt.Visible = False
            End If
        End Try
    End Sub

    Private Sub btnZapiszGpx_Click(sender As Object, e As EventArgs) Handles btnZapiszGpx.Click
        If _trasa Is Nothing OrElse _linieWysokosci.Count = 0 Then Exit Sub
        Dim bezpiecznaNazwa = If(_trasa.Nazwa, "").Trim()
        For Each znak In System.IO.Path.GetInvalidFileNameChars()
            bezpiecznaNazwa = bezpiecznaNazwa.Replace(znak, "_"c)
        Next
        Dim nazwaPliku = If(bezpiecznaNazwa <> "", bezpiecznaNazwa, "trasa") & "_nmt.gpx"
        dlgZapiszGpx.FileName = nazwaPliku
        If dlgZapiszGpx.ShowDialog(Me) = DialogResult.OK Then
            Try
                If _trasa.DokumentGpx IsNot Nothing Then
                    'trasa z pliku GPX - wysokości dopisane do oryginału (zostają czasy punktów, punkty wpt i nazwy)
                    Dim wysokosci = _linieWysokosci.SelectMany(Function(l) l).ToList()
                    Korytarz.ZapiszGpx(Korytarz.WzbogacGpx(_trasa.DokumentGpx, wysokosci), dlgZapiszGpx.FileName)
                Else
                    Korytarz.ZapiszGpxZWysokosciami(dlgZapiszGpx.FileName, _trasa.Nazwa, _trasa.Linie, _linieWysokosci)
                End If
                Dim zakres = If(_statystyki IsNot Nothing AndAlso _statystyki.PunktyBezDanych > 0,
                                $" (wysokości dla {_statystyki.PunktyZDanymi} z {_statystyki.Punkty.Count} punktów)", "")
                MessageBox.Show(Me, "Zapisano ślad GPX z wysokościami NMT" & zakres & " do:" & vbCrLf & dlgZapiszGpx.FileName, "Profil wysokościowy trasy", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "Błąd zapisu pliku GPX: " & OpisBledu.Z(ex), "Profil wysokościowy trasy", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If
    End Sub

    Private Sub picProfil_Paint(sender As Object, e As PaintEventArgs) Handles picProfil.Paint
        Dim g = e.Graphics
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        Dim r = picProfil.ClientRectangle

        If _statystyki Is Nothing OrElse _statystyki.Punkty.Count < 2 OrElse Not _statystyki.MaDane Then
            Dim info = If(_statystyki IsNot Nothing AndAlso _statystyki.Punkty.Count > 0 AndAlso Not _statystyki.MaDane,
                          "Brak danych NMT dla tej trasy.",
                          "Wskaż plik trasy i kliknij ""Pobierz wysokości z NMT"", aby pobrać profil terenu z Geoportalu.")
            Using sf As New StringFormat() With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                Using f As New Font(Me.Font.FontFamily, 8.25!, FontStyle.Regular)
                    Using b As New SolidBrush(Color.DimGray)
                        g.DrawString(info, f, b, r, sf)
                    End Using
                End Using
            End Using
            Return
        End If

        Dim padLeft = 35, padRight = 10, padTop = 18, padBottom = 16
        Dim w = r.Width - padLeft - padRight
        Dim h = r.Height - padTop - padBottom
        If w <= 0 OrElse h <= 0 Then Return

        Dim minH = _statystyki.MinWysokosc
        Dim maxH = _statystyki.MaxWysokosc
        Dim diffH = Math.Max(5.0, maxH - minH)
        Dim totalDist = Math.Max(1.0, _statystyki.DlugoscKm * 1000.0)

        ' Rysowanie siatki
        Using pSiatka As New Pen(Color.FromArgb(235, 235, 235))
            g.DrawLine(pSiatka, padLeft, padTop, padLeft + w, padTop)
            g.DrawLine(pSiatka, padLeft, padTop + h \ 2, padLeft + w, padTop + h \ 2)
            g.DrawLine(pSiatka, padLeft, padTop + h, padLeft + w, padTop + h)
        End Using

        Dim odcinek As New List(Of PointF)
        Using wypelnienie As New SolidBrush(Color.FromArgb(40, 0, 102, 204)),
              linia As New Pen(Color.FromArgb(0, 102, 204), 1.5!),
              przerwa As New Pen(Color.DimGray) With {.DashStyle = Drawing2D.DashStyle.Dash}
            For Each punkt In _statystyki.Punkty
                Dim x = CSng(padLeft + punkt.DystansMetry / totalDist * w)
                If punkt.PoczatekOdcinka OrElse Double.IsNaN(punkt.Wysokosc) Then
                    RysujOdcinekProfilu(g, odcinek, padTop + h, wypelnienie, linia)
                    odcinek.Clear()
                End If
                If punkt.PoczatekOdcinka Then g.DrawLine(przerwa, x, padTop, x, padTop + h)
                If Double.IsNaN(punkt.Wysokosc) Then Continue For
                Dim y = CSng(padTop + h - (punkt.Wysokosc - minH) / diffH * h)
                odcinek.Add(New PointF(x, y))
            Next
            RysujOdcinekProfilu(g, odcinek, padTop + h, wypelnienie, linia)
        End Using

        ' Etykiety wysokości
        Using fSmall As New Font(Me.Font.FontFamily, 7.5!, FontStyle.Regular)
            Using bText As New SolidBrush(Color.Gray)
                g.DrawString(Math.Round(maxH).ToString() & "m", fSmall, bText, 2, padTop - 5)
                g.DrawString(Math.Round(minH).ToString() & "m", fSmall, bText, 2, padTop + h - 8)
            End Using
            ' Podsumowanie na górze
            Dim tytul = String.Format("Min: {0:0} m  Max: {1:0} m  Podejścia: +{2:0} m  Zejścia: -{3:0} m", minH, maxH, _statystyki.Podejscia, _statystyki.Zejscia)
            If _statystyki.PunktyBezDanych > 0 Then
                tytul &= String.Format("  (bez danych NMT: {0} pkt)", _statystyki.PunktyBezDanych)
            End If
            Using bTytul As New SolidBrush(Color.Navy)
                g.DrawString(tytul, fSmall, bTytul, padLeft, 2)
            End Using
        End Using
    End Sub

    Private Shared Sub RysujOdcinekProfilu(g As Graphics, odcinek As List(Of PointF), dol As Integer, wypelnienie As Brush, linia As Pen)
        If odcinek.Count = 0 Then Return
        If odcinek.Count = 1 Then
            g.FillEllipse(linia.Brush, odcinek(0).X - 2, odcinek(0).Y - 2, 4, 4)
            Return
        End If
        Dim pole As New List(Of PointF)(odcinek)
        pole.Insert(0, New PointF(odcinek(0).X, dol))
        pole.Add(New PointF(odcinek(odcinek.Count - 1).X, dol))
        g.FillPolygon(wypelnienie, pole.ToArray())
        g.DrawLines(linia, odcinek.ToArray())
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        _pobieranieCts?.Cancel()
        MyBase.OnFormClosing(e)
    End Sub

End Class
