'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Drawing
Imports System.Drawing.Drawing2D

Partial Public Class FormKreatorMapy
    Private Shared ReadOnly TekstKreatora As Color = Color.FromArgb(28, 43, 36)
    Private Shared ReadOnly TekstPomocniczyKreatora As Color = Color.FromArgb(73, 89, 79)
    Private Shared ReadOnly RamkaKreatora As Color = Color.FromArgb(199, 211, 203)
    Private _czcionkaKarty As Font
    Private _czcionkaNawigacji As Font
    Private _czcionkaPomocnicza As Font

    Private Sub PrzygotujWygladKreatora()
        _czcionkaKarty = New Font(Font.FontFamily, 12.0F, FontStyle.Bold)
        _czcionkaNawigacji = New Font(Font.FontFamily, 10.0F, FontStyle.Bold)
        _czcionkaPomocnicza = New Font(Font.FontFamily, 9.5F)
        AddHandler Disposed, Sub()
                                 _czcionkaKarty.Dispose()
                                 _czcionkaNawigacji.Dispose()
                                 _czcionkaPomocnicza.Dispose()
                             End Sub
        If SystemInformation.HighContrast Then
            btnGeneruj.UseVisualStyleBackColor = True
            Return
        End If
        lblTytulKroku.ForeColor = TekstKreatora
        lblPodtytulKroku.Font = _czcionkaPomocnicza
        lblPodtytulKroku.ForeColor = TekstPomocniczyKreatora
        For Each b In {btnDalej, btnGeneruj, _btnPotwierdzObszar}
            WystylujPrzyciskKreatora(b, True)
        Next
        For Each b In {btnWstecz, btnAnuluj, btnPomoc, _btnDopasujGranice, _btnWyczyscSzukaj, btnSzukajMiejsca, btnZaznaczNaMapie, btnWybierzTrase,
                       btnProfilTrasy, _btnObszarPrzykladowy, btnZapiszStyl, btnUsunStyl, btnUdostepnijStyl, _btnWyglad,
                       btnDostosujWarstwy, btnSkaleStylu, btnPrzegladajDocelowy, _btnWidokCalegoObszaru, _btnWidokSzczegolow,
                       btnZoomMinusStyl, btnZoomPlusStyl, btnZoomResetStyl, btnOdswiezStyl, btnDuzyPodglad,
                       btnZoomMinusObszar, btnZoomPlusObszar, btnZoomResetObszar}
            WystylujPrzyciskKreatora(b, False)
        Next
        For i = 0 To _przyciskiKrokow.Count - 1
            Dim indeks = i
            AddHandler _przyciskiKrokow(i).Paint, Sub(sender, e) RysujKrokKreatora(DirectCast(sender, Button), e.Graphics, indeks)
        Next
        For i = 0 To KontrolkiCelu().Length - 1
            Dim indeks = i
            Dim opcja = KontrolkiCelu()(i)
            AddHandler opcja.Item1.Paint, Sub(sender, e) RysujKarteCelu(DirectCast(sender, RadioButton), e.Graphics, indeks, opcja.Item2.Text)
            AddHandler opcja.Item1.CheckedChanged, Sub() opcja.Item1.Invalidate()
            opcja.Item2.Visible = False
        Next
        For Each rb In {rbObszarMiejscowosc, rbObszarMapa, rbObszarTrasa}
            Dim radio = rb
            radio.Font = _czcionkaNawigacji
            radio.BackColor = Color.White
            AddHandler radio.CheckedChanged, Sub() radio.ForeColor = If(radio.Checked, ZielenKreatora, TekstKreatora)
        Next
        For Each karta In {_kartaObszaru, _kartaZasieguZapisu}
            AddHandler karta.Paint, Sub(sender, e) RysujKarteZasiegu(DirectCast(sender, Label), e.Graphics)
        Next
        For Each grp In {grpZapis, grpWariant, grpSzczegolowosc, grpSzacunki}
            grp.BackColor = Color.White
            grp.ForeColor = TekstKreatora
        Next
        lnkZaawansowane.Font = _czcionkaNawigacji
        _txtNazwaPliku.Font = _czcionkaPomocnicza
        lblSzacunekRozmiar.Font = _czcionkaKarty
        lblSzacunekCzas.Font = _czcionkaNawigacji
        lblStanPodgladuObszar.Font = _czcionkaPomocnicza
        lblStanPodgladuObszar.ForeColor = TekstPomocniczyKreatora
    End Sub

    Private Sub WystylujPrzyciskKreatora(b As Button, glowny As Boolean)
        b.FlatStyle = FlatStyle.Flat
        b.UseVisualStyleBackColor = False
        b.FlatAppearance.BorderColor = RamkaKreatora
        b.FlatAppearance.BorderSize = If(glowny, 0, 1)
        b.FlatAppearance.MouseOverBackColor = If(glowny, Color.FromArgb(22, 79, 60), TloWyboruKreatora)
        b.FlatAppearance.MouseDownBackColor = If(glowny, Color.FromArgb(16, 64, 47), Color.FromArgb(212, 235, 223))
        b.Font = _czcionkaNawigacji
        Dim ustaw As Action =
            Sub()
                b.BackColor = If(b.Enabled, If(glowny, ZielenKreatora, Color.White), Color.FromArgb(230, 236, 232))
                b.ForeColor = If(b.Enabled, If(glowny, Color.White, TekstKreatora), TekstPomocniczyKreatora)
            End Sub
        AddHandler b.EnabledChanged, Sub() ustaw()
        ustaw()
    End Sub

    Private Sub RysujKrokKreatora(b As Button, g As Graphics, indeks As Integer)
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim numer = indeks + 1
        Dim aktywny = numer = _biezacyKrok
        Dim zakonczony = numer < _biezacyKrok
        g.Clear(Color.White)
        Dim nazwa = _nazwyKrokow(indeks)
        Dim szerokosc = TextRenderer.MeasureText(nazwa, _czcionkaNawigacji).Width
        Dim bok = Px(23)
        Dim x = (b.Width - szerokosc - bok - Px(8)) \ 2
        Dim srodek = (b.Height - bok) \ 2
        Dim kolo As New Rectangle(x, srodek, bok, bok)
        Dim kolor = If(aktywny OrElse zakonczony, ZielenKreatora, Color.FromArgb(227, 233, 229))
        Using pedzel As New SolidBrush(kolor)
            g.FillEllipse(pedzel, kolo)
        End Using
        TextRenderer.DrawText(g, If(zakonczony, "✓", numer.ToString()), _czcionkaNawigacji, kolo,
                              If(aktywny OrElse zakonczony, Color.White, TekstPomocniczyKreatora),
                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        TextRenderer.DrawText(g, nazwa, _czcionkaNawigacji, New Rectangle(kolo.Right + Px(8), 0, szerokosc, b.Height),
                              If(aktywny OrElse zakonczony, TekstKreatora, TekstPomocniczyKreatora),
                              TextFormatFlags.VerticalCenter Or TextFormatFlags.Left)
        If aktywny Then
            Using pedzel As New SolidBrush(ZielenKreatora)
                g.FillRectangle(pedzel, 0, b.Height - Px(3), b.Width, Px(3))
            End Using
        End If
        If b.Focused AndAlso b.Enabled Then ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(b.ClientRectangle, -Px(4), -Px(4)))
    End Sub

    Private Sub RysujKarteCelu(rb As RadioButton, g As Graphics, indeks As Integer, opis As String)
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.Clear(TloKreatora)
        Dim r As New Rectangle(0, 0, rb.Width - 1, rb.Height - 1)
        Using tlo As New SolidBrush(If(rb.Checked, TloWyboruKreatora, Color.White)),
              ramka As New Pen(If(rb.Checked, ZielenKreatora, RamkaKreatora))
            g.FillRectangle(tlo, r)
            g.DrawRectangle(ramka, r)
        End Using
        RysujIkoneCelu(g, indeks, Px(15), (rb.Height - Px(26)) \ 2)
        Dim margines = Px(56)
        Dim szer = Math.Max(1, rb.Width - margines - Px(43))
        TextRenderer.DrawText(g, rb.Text, _czcionkaKarty, New Rectangle(margines, Px(8), szer, Px(23)),
                              TekstKreatora, TextFormatFlags.EndEllipsis Or TextFormatFlags.VerticalCenter)
        TextRenderer.DrawText(g, opis, _czcionkaPomocnicza, New Rectangle(margines, Px(32), szer, Px(22)),
                              TekstPomocniczyKreatora, TextFormatFlags.EndEllipsis Or TextFormatFlags.VerticalCenter)
        Dim wybor As New Rectangle(rb.Width - Px(32), (rb.Height - Px(16)) \ 2, Px(16), Px(16))
        Using pioro As New Pen(If(rb.Checked, ZielenKreatora, TekstPomocniczyKreatora), Px(1)),
              pedzel As New SolidBrush(ZielenKreatora)
            g.DrawEllipse(pioro, wybor)
            If rb.Checked Then g.FillEllipse(pedzel, Rectangle.Inflate(wybor, -Px(4), -Px(4)))
        End Using
        If rb.Focused Then ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(r, -Px(4), -Px(4)))
    End Sub

    Private Sub RysujIkoneCelu(g As Graphics, indeks As Integer, x As Integer, y As Integer)
        Dim stan = g.Save()
        g.TranslateTransform(x, y)
        g.ScaleTransform(Px(26) / 26.0F, Px(26) / 26.0F)
        Using p As New Pen(ZielenKreatora, 1.65F) With {.LineJoin = LineJoin.Round}
            Select Case indeks
                Case 0
                    g.DrawRectangle(p, 5, 1, 16, 24)
                    g.DrawLine(p, 11, 4, 15, 4)
                    g.DrawLine(p, 11, 22, 15, 22)
                Case 1
                    g.DrawRectangle(p, 5, 5, 16, 20)
                    g.DrawRectangle(p, 8, 8, 10, 11)
                    g.DrawLine(p, 9, 5, 9, 1)
                    g.DrawLine(p, 11, 22, 15, 22)
                Case 2
                    g.DrawRectangle(p, 3, 8, 20, 11)
                    g.DrawRectangle(p, 7, 2, 12, 6)
                    g.FillRectangle(Brushes.White, 7, 15, 12, 10)
                    g.DrawRectangle(p, 7, 15, 12, 10)
                Case 3
                    Dim romb = {New Point(2, 8), New Point(13, 2), New Point(24, 8), New Point(13, 14)}
                    g.DrawPolygon(p, romb)
                    For Each yy In {14, 19}
                        g.DrawLines(p, {New Point(2, yy), New Point(13, yy + 6), New Point(24, yy)})
                    Next
                Case 4
                    g.DrawEllipse(p, 10, 2, 6, 6)
                    g.DrawLine(p, 11, 8, 4, 25)
                    g.DrawLine(p, 15, 8, 22, 25)
                    g.DrawLine(p, 7, 17, 19, 17)
            End Select
        End Using
        g.Restore(stan)
    End Sub

    Private Sub RysujKarteZasiegu(lbl As Label, g As Graphics)
        g.Clear(lbl.BackColor)
        Dim tresc = lbl.Text.Split({vbCrLf}, StringSplitOptions.None)
        Dim w = Math.Max(1, lbl.Width - Px(26))
        Dim y = If(tresc.Length > 1, Px(6), (lbl.Height - Px(25)) \ 2)
        TextRenderer.DrawText(g, tresc(0), _czcionkaKarty, New Rectangle(Px(13), y, w, Px(24)),
                              TekstKreatora, TextFormatFlags.EndEllipsis Or TextFormatFlags.VerticalCenter)
        If tresc.Length > 1 Then
            TextRenderer.DrawText(g, tresc(1), _czcionkaPomocnicza, New Rectangle(Px(13), y + Px(24), w, Px(19)),
                                  TekstPomocniczyKreatora, TextFormatFlags.EndEllipsis Or TextFormatFlags.VerticalCenter)
        End If
    End Sub
End Class
