'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports MapoTero.Core

Partial Public Class FormKreatorMapy
    Private _czcionkaKarty As Font
    Private _czcionkaNawigacji As Font
    Private _czcionkaPomocnicza As Font
    Private _czcionkaMala As Font
    Private _krokPodKursorem As Integer = -1
    Private ReadOnly _przyciskiKreatora As New HashSet(Of ButtonBase)()

    Private Sub PrzygotujWygladKreatora()
        _czcionkaKarty = New Font(Font.FontFamily, 10.5F, FontStyle.Bold)
        _czcionkaNawigacji = New Font(Font, FontStyle.Bold)
        _czcionkaPomocnicza = Font
        _czcionkaMala = New Font(Font.FontFamily, Math.Max(7.0F, Font.Size - 1.0F), FontStyle.Regular)
        AddHandler Disposed, Sub()
                                 _czcionkaKarty.Dispose()
                                 _czcionkaNawigacji.Dispose()
                                 _czcionkaMala.Dispose()
                             End Sub

        lblTytulKroku.TextAlign = ContentAlignment.MiddleLeft
        lblPodtytulKroku.TextAlign = ContentAlignment.MiddleLeft
        lblStanPodgladuStyl.AutoEllipsis = True
        lblStanPodgladuStyl.TextAlign = ContentAlignment.MiddleLeft
        lblStanPodgladuObszar.TextAlign = ContentAlignment.MiddleLeft
        lblSzacunekRozmiar.Font = _czcionkaKarty
        lblSzacunekCzas.Font = _czcionkaKarty
        lblNazwaSzablonu.Font = _czcionkaKarty
        lblNazwaSzablonu.AutoEllipsis = True
        lblStanPostepu.Font = _czcionkaKarty
        lblSukcesTytul.Font = _czcionkaKarty
        lblSukcesTytul.AutoEllipsis = True
        lblSukcesTytul.TextAlign = ContentAlignment.MiddleLeft
        lblSukcesPlik.AutoEllipsis = True
        lblZoomStyl.Font = _czcionkaPomocnicza
        lblZoomStyl.TextAlign = ContentAlignment.MiddleCenter

        For Each opcja In KontrolkiCelu()
            Dim radio = opcja.Radio
            Dim opis = opcja.Opis.Text
            Dim cel = opcja.Cel
            AddHandler radio.Paint, Sub(sender, e) RysujKarteCelu(radio, e.Graphics, opis, cel)
            AddHandler radio.CheckedChanged, Sub()
                                                 radio.Invalidate()
                                                 If radio.Checked Then OdswiezWybranyCelWKroku1()
                                             End Sub
        Next
        If _kartaCelu IsNot Nothing Then
            AddHandler _kartaCelu.Paint, Sub(sender, e) RysujKarteOpisuCelu(_kartaCelu, e.Graphics)
        End If
        For Each karta In {_kartaObszaru, _kartaZasieguZapisu}
            AddHandler karta.Paint, Sub(sender, e) RysujKarteZasiegu(DirectCast(sender, Label), e.Graphics)
            AddHandler karta.TextChanged, Sub(sender, e) _podpowiedzi.SetToolTip(DirectCast(sender, Label), DirectCast(sender, Label).Text)
        Next
        AddHandler _panelKartyObszaru.Paint,
            Sub(sender, e) ControlPaint.DrawBorder(e.Graphics, _panelKartyObszaru.ClientRectangle,
                                                 If(SystemInformation.HighContrast, SystemColors.ControlText, StylOkien.RamkaKarty),
                                                 ButtonBorderStyle.Solid)
        If _kartaInstrukcjiMapy IsNot Nothing Then
            AddHandler _kartaInstrukcjiMapy.Paint, Sub(sender, e) RysujKarteInstrukcjiMapy(_kartaInstrukcjiMapy, e.Graphics)
        End If
        AddHandler pnlSukces.Paint, Sub(sender, e) RysujKarteSukcesu(pnlSukces, e.Graphics)
        For Each uw In _uwagiPokrycia
            uw.Padding = New Padding(Px(10), Px(6), Px(8), Px(6))
            AddHandler uw.Paint, Sub(sender, e)
                                     If SystemInformation.HighContrast Then Return
                                     Dim l = DirectCast(sender, Label)
                                     Using pAkcent As New SolidBrush(StylOkien.OstrzezenieTekst), pRamka As New Pen(StylOkien.RamkaKarty)
                                         e.Graphics.DrawRectangle(pRamka, 0, 0, l.Width - 1, l.Height - 1)
                                         e.Graphics.FillRectangle(pAkcent, 0, 0, Px(3), l.Height)
                                     End Using
                                 End Sub
        Next

        If SystemInformation.HighContrast Then Return
        pnlNaglowek.BackColor = SystemColors.Window
        pnlStopka.BackColor = StylOkien.TloStopki
        AddHandler pnlNaglowek.Paint, Sub(sender, e) RysujLiniePanelu(pnlNaglowek, e.Graphics, pnlNaglowek.Height - 1)
        AddHandler pnlStopka.Paint, Sub(sender, e) RysujLiniePanelu(pnlStopka, e.Graphics, 0)
        _prawaKolumna.BackColor = TloKreatora
        _pasekStylu.BackColor = StylOkien.TloNaglowka
        _pasekObszaru.BackColor = StylOkien.TloNaglowka
        lblTytulKroku.ForeColor = StylOkien.TekstNaglowka
        lblPodtytulKroku.ForeColor = StylOkien.TekstPomocniczy
        lblStanPodgladuObszar.ForeColor = StylOkien.TekstPomocniczy
        lblStanPodgladuStyl.ForeColor = StylOkien.TekstPomocniczy
        lblPrzyczynaBledu.ForeColor = StylOkien.BladTekst
        lblSukcesWskazowka.ForeColor = StylOkien.TekstPomocniczy
        lblSukcesUwaga.ForeColor = StylOkien.OstrzezenieTekst
        lblSzacunekRozmiar.ForeColor = StylOkien.TekstNaglowka
        lblSzacunekCzas.ForeColor = StylOkien.TekstNaglowka
        If _lblPodpowiedzSzukania IsNot Nothing Then
            _lblPodpowiedzSzukania.BackColor = SystemColors.Window
            _lblPodpowiedzSzukania.ForeColor = StylOkien.TekstPomocniczy
        End If
        For Each uw In _uwagiPokrycia
            uw.BackColor = StylOkien.OstrzezenieTlo
            uw.ForeColor = StylOkien.OstrzezenieTekst
        Next
        For Each grp In {grpSzczegolySzablonu, grpZapis, grpWariant, grpSzczegolowosc, grpSzacunki, grpZaawansowane}
            grp.BackColor = SystemColors.Window
            grp.ForeColor = StylOkien.TekstNaglowka
        Next
        lnkZaawansowane.LinkColor = StylOkien.Akcent
        lnkZaawansowane.Font = _czcionkaNawigacji

        For Each b In {btnDalej, btnGeneruj}
            b.Font = _czcionkaNawigacji
            StylOkien.StylGlownegoPrzycisku(b)
        Next
        For Each b In {btnWstecz, btnAnuluj, btnPomoc, btnDodajDoKolejki, _btnZaznaczObszar, _btnWyczyscSzukaj,
                       btnSzukajMiejsca, btnZaznaczNaMapie, btnWybierzTrase, btnProfilTrasy, _btnPotwierdzObszar,
                       btnZapiszStyl, btnUsunStyl, btnUdostepnijStyl, btnDostosujWarstwy, btnSkaleStylu, btnWybierzWOknoGlownym,
                       btnPrzegladajDocelowy, btnUstawieniaSkal, btnDostosujKorekte, btnOtworzWieloskalowy,
                       _btnWidokCalegoObszaru, _btnWidokSzczegolow, btnZoomMinusStyl, btnZoomPlusStyl, btnZoomResetStyl,
                       btnOdswiezStyl, btnDuzyPodglad, btnZoomMinusObszar, btnZoomPlusObszar, btnZoomResetObszar,
                       btnPrzerwij, btnPonow, btnPokazWFolderze, btnWyslijNaTelefon, btnOtworzMape, btnZaladujDoProgramu, btnNowaMapa}
            If b IsNot Nothing Then WystylujPrzyciskKreatora(b)
        Next
        StylizujPrzyciskPotwierdzeniaObszaru()
        For i = 0 To _przyciskiKrokow.Count - 1
            Dim numer = i + 1
            Dim b = _przyciskiKrokow(i)
            WystylujPrzyciskKreatora(b)
            b.FlatAppearance.BorderSize = 0
            AddHandler b.MouseEnter, Sub()
                                         _krokPodKursorem = numer
                                         b.Invalidate()
                                     End Sub
            AddHandler b.MouseLeave, Sub()
                                         If _krokPodKursorem = numer Then _krokPodKursorem = -1
                                         b.Invalidate()
                                     End Sub
            AddHandler b.Paint, Sub(sender, e) RysujKrokKreatora(b, e.Graphics, numer)
        Next
        For Each rb In {rbObszarMiejscowosc, rbObszarMapa, rbObszarTrasa}
            WystylujPrzyciskKreatora(rb)
            rb.FlatAppearance.CheckedBackColor = TloWyboruKreatora
        Next
    End Sub

    Private Sub StylizujPrzyciskPotwierdzeniaObszaru()
        If _btnPotwierdzObszar Is Nothing OrElse SystemInformation.HighContrast Then Return
        _btnPotwierdzObszar.BackColor = StylOkien.InfoTlo
        _btnPotwierdzObszar.ForeColor = StylOkien.TekstNaglowka
        _btnPotwierdzObszar.Font = _czcionkaNawigacji
        _btnPotwierdzObszar.FlatAppearance.BorderColor = StylOkien.Akcent
        _btnPotwierdzObszar.FlatAppearance.MouseOverBackColor = Color.FromArgb(219, 233, 249)
    End Sub

    Private Sub WystylujPrzyciskKreatora(b As ButtonBase)
        b.FlatStyle = FlatStyle.Flat
        b.UseVisualStyleBackColor = False
        b.FlatAppearance.BorderSize = 1
        b.FlatAppearance.MouseOverBackColor = StylOkien.TloNaglowka
        b.FlatAppearance.MouseDownBackColor = TloWyboruKreatora
        b.Font = Font
        Dim obslugujStan = Not (TypeOf b Is RadioButton) AndAlso Not _przyciskiKreatora.Contains(b) AndAlso
                           Not _przyciskiKrokow.Contains(TryCast(b, Button))
        If obslugujStan Then
            _przyciskiKreatora.Add(b)
            AddHandler b.EnabledChanged, Sub()
                                             If _przyciskiKreatora.Contains(b) Then AktualizujWygladPrzyciskuKreatora(b)
                                         End Sub
        End If
        AktualizujWygladPrzyciskuKreatora(b)
    End Sub

    Private Shared Sub AktualizujWygladPrzyciskuKreatora(b As ButtonBase)
        If b Is Nothing OrElse b.IsDisposed OrElse SystemInformation.HighContrast Then Return
        If b.Enabled Then
            b.FlatAppearance.BorderColor = StylOkien.RamkaKarty
            b.BackColor = SystemColors.Window
            b.ForeColor = StylOkien.TekstGlowny
        Else
            b.FlatAppearance.BorderColor = Color.FromArgb(204, 211, 220)
            b.BackColor = Color.FromArgb(226, 230, 236)
            b.ForeColor = SystemColors.GrayText
        End If
    End Sub

    Private Sub StylizujWynikKreatora(cel As CelMapy)
        If SystemInformation.HighContrast Then Return
        For Each b In {btnPokazWFolderze, btnOtworzMape, btnWyslijNaTelefon, btnZaladujDoProgramu, btnNowaMapa}
            WystylujPrzyciskKreatora(b)
        Next
        Dim glowny = If(cel = CelMapy.TelefonTablet AndAlso btnWyslijNaTelefon.Visible, btnWyslijNaTelefon,
                        If(btnOtworzMape.Visible, btnOtworzMape, btnPokazWFolderze))
        _przyciskiKreatora.Remove(glowny)
        glowny.Font = _czcionkaNawigacji
        StylOkien.StylGlownegoPrzycisku(glowny)
        pnlSukces.Invalidate()
    End Sub

    Private Shared Sub RysujLiniePanelu(panel As Panel, g As Graphics, y As Integer)
        Using linia As New Pen(StylOkien.LiniaSeparatora)
            g.DrawLine(linia, 0, y, panel.Width, y)
        End Using
    End Sub

    Private Sub RysujKrokKreatora(b As Button, g As Graphics, numer As Integer)
        Dim wysokiKontrast = SystemInformation.HighContrast
        Dim aktywny = numer = _biezacyKrok
        Dim ukonczony = numer < _biezacyKrok AndAlso b.Enabled
        Dim najechany = ukonczony AndAlso _krokPodKursorem = numer
        b.Cursor = If(ukonczony, Cursors.Hand, Cursors.Default)

        Dim tlo As Color
        Dim kolorTekstu As Color
        If wysokiKontrast Then
            tlo = If(aktywny, SystemColors.Highlight, SystemColors.Window)
            kolorTekstu = If(aktywny, SystemColors.HighlightText, If(ukonczony, SystemColors.ControlText, SystemColors.GrayText))
        Else
            tlo = If(aktywny, TloWyboruKreatora, If(najechany, StylOkien.TloNaglowka, SystemColors.Window))
            kolorTekstu = If(aktywny, StylOkien.TekstNaglowka, If(ukonczony, StylOkien.Akcent, StylOkien.TekstPomocniczy))
        End If
        g.Clear(tlo)

        Dim etykieta = If(ukonczony, "✓ " & b.Text, b.Text)
        Dim czcionka = If(aktywny OrElse ukonczony, _czcionkaNawigacji, Font)
        TextRenderer.DrawText(g, etykieta, czcionka, b.ClientRectangle, kolorTekstu,
                              TextFormatFlags.VerticalCenter Or TextFormatFlags.HorizontalCenter Or TextFormatFlags.EndEllipsis)

        If aktywny Then
            Using pedzel As New SolidBrush(If(wysokiKontrast, SystemColors.HighlightText, StylOkien.Akcent))
                g.FillRectangle(pedzel, 0, b.Height - Px(3), b.Width, Px(3))
            End Using
        ElseIf Not wysokiKontrast Then
            Using linia As New Pen(StylOkien.LiniaSeparatora)
                g.DrawLine(linia, 0, b.Height - 1, b.Width, b.Height - 1)
            End Using
        End If
    End Sub

    Private Sub RysujKarteCelu(rb As RadioButton, g As Graphics, opis As String, cel As CelMapy)
        Dim wysokiKontrast = SystemInformation.HighContrast
        Dim tlo = If(wysokiKontrast, If(rb.Checked, SystemColors.Highlight, SystemColors.Window),
                     If(rb.Checked, TloWyboruKreatora, SystemColors.Window))
        Dim tekst = If(wysokiKontrast, If(rb.Checked, SystemColors.HighlightText, SystemColors.WindowText), StylOkien.TekstGlowny)
        Dim akcent = If(wysokiKontrast, tekst, StylOkien.Akcent)
        Dim ramka = If(wysokiKontrast, tekst, If(rb.Checked, akcent, StylOkien.RamkaKarty))
        g.Clear(tlo)
        ControlPaint.DrawBorder(g, rb.ClientRectangle, ramka, ButtonBorderStyle.Solid)
        If rb.Checked AndAlso Not wysokiKontrast Then
            Using pasek As New SolidBrush(akcent)
                g.FillRectangle(pasek, 0, 0, Px(3), rb.Height)
            End Using
        End If

        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim rozmiarPudla = Px(32)
        Dim pudlo As New Rectangle(Px(11), (rb.Height - rozmiarPudla) \ 2, rozmiarPudla, rozmiarPudla)
        If Not wysokiKontrast Then
            Using tloIkony As New SolidBrush(If(rb.Checked, SystemColors.Window, StylOkien.TloNaglowka)),
                  ramkaIkony As New Pen(If(rb.Checked, StylOkien.AkcentNieaktywny, StylOkien.LiniaSeparatora))
                g.FillRectangle(tloIkony, pudlo)
                g.DrawRectangle(ramkaIkony, pudlo)
            End Using
        End If
        Dim wnetrze = RectangleF.Inflate(New RectangleF(pudlo.X, pudlo.Y, pudlo.Width, pudlo.Height), -Px(6), -Px(6))
        RysujIkoneCelu(g, cel, wnetrze, If(rb.Checked, akcent, If(wysokiKontrast, tekst, StylOkien.TekstNaglowka)))

        Dim x = pudlo.Right + Px(11)
        Dim szer = Math.Max(1, rb.Width - x - Px(10))
        Const flagi As TextFormatFlags = TextFormatFlags.EndEllipsis Or TextFormatFlags.SingleLine Or TextFormatFlags.VerticalCenter
        TextRenderer.DrawText(g, rb.Text, _czcionkaNawigacji, New Rectangle(x, Px(6), szer, Px(19)), tekst, flagi)
        TextRenderer.DrawText(g, opis, _czcionkaPomocnicza, New Rectangle(x, Px(26), szer, Px(18)),
                              If(wysokiKontrast, tekst, StylOkien.TekstPomocniczy), flagi)
        If rb.Focused AndAlso ShowFocusCues Then ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(rb.ClientRectangle, -Px(3), -Px(3)))
    End Sub

    Private Sub RysujKarteOpisuCelu(panel As Panel, g As Graphics)
        Dim cel = CelZPrzyciskow()
        Dim opis = PodsumowanieKreatora.OpisCeluKreatora(cel)
        Dim wysokiKontrast = SystemInformation.HighContrast
        Dim tloNaglowka = If(wysokiKontrast, SystemColors.Control, StylOkien.TloNaglowka)
        Dim ramka = If(wysokiKontrast, SystemColors.WindowText, StylOkien.RamkaKarty)
        Dim naglowekKolor = If(wysokiKontrast, SystemColors.WindowText, StylOkien.TekstNaglowka)
        Dim glownyKolor = If(wysokiKontrast, SystemColors.WindowText, StylOkien.TekstGlowny)
        Dim pomocniczyKolor = If(wysokiKontrast, SystemColors.WindowText, StylOkien.TekstPomocniczy)

        g.Clear(SystemColors.Window)
        Dim hNaglowka = Px(34)
        Using bNagl As New SolidBrush(tloNaglowka), pSep As New Pen(If(wysokiKontrast, ramka, StylOkien.LiniaSeparatora))
            g.FillRectangle(bNagl, 0, 0, panel.Width, hNaglowka)
            g.DrawLine(pSep, 0, hNaglowka, panel.Width, hNaglowka)
        End Using
        ControlPaint.DrawBorder(g, panel.ClientRectangle, ramka, ButtonBorderStyle.Solid)

        Dim ikonaRect As New RectangleF(Px(12), Px(8), Px(18), Px(18))
        RysujIkoneCelu(g, cel, ikonaRect, If(wysokiKontrast, glownyKolor, StylOkien.Akcent))
        TextRenderer.DrawText(g, "Co powstanie w tym trybie", _czcionkaNawigacji,
                              New Rectangle(Px(36), 0, Math.Max(1, panel.Width - Px(46)), hNaglowka),
                              naglowekKolor, TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.EndEllipsis)

        Dim padX = Px(14)
        Dim w = Math.Max(40, panel.Width - 2 * padX)
        Dim odstepSekcji = If(panel.Height < Px(350), Px(6), Px(10))
        Dim y = hNaglowka + If(panel.Height < Px(350), Px(10), Px(14))

        Dim tytulSize = TextRenderer.MeasureText(g, opis.Tytul, _czcionkaKarty, New Size(w, 200), TextFormatFlags.WordBreak)
        TextRenderer.DrawText(g, opis.Tytul, _czcionkaKarty, New Rectangle(padX, y, w, tytulSize.Height + Px(2)),
                              naglowekKolor, TextFormatFlags.Left Or TextFormatFlags.WordBreak)
        y += tytulSize.Height + Px(5)

        Dim podSize = TextRenderer.MeasureText(g, opis.Podsumowanie, Font, New Size(w, 200), TextFormatFlags.WordBreak)
        TextRenderer.DrawText(g, opis.Podsumowanie, Font, New Rectangle(padX, y, w, podSize.Height + Px(2)),
                              pomocniczyKolor, TextFormatFlags.Left Or TextFormatFlags.WordBreak)
        y += podSize.Height + odstepSekcji + Px(2)

        For Each wierszOpisu In {("Formaty wyniku", opis.Formaty), ("Gdzie użyjesz", opis.Aplikacje), ("Możliwości", opis.Mozliwosci)}
            TextRenderer.DrawText(g, wierszOpisu.Item1, _czcionkaNawigacji, New Rectangle(padX, y, w, Px(18)),
                                  naglowekKolor, TextFormatFlags.Left Or TextFormatFlags.EndEllipsis)
            y += Px(18)
            Dim tSize = TextRenderer.MeasureText(g, wierszOpisu.Item2, Font, New Size(w, 200), TextFormatFlags.WordBreak)
            TextRenderer.DrawText(g, wierszOpisu.Item2, Font, New Rectangle(padX, y, w, tSize.Height + Px(2)),
                                  glownyKolor, TextFormatFlags.Left Or TextFormatFlags.WordBreak)
            y += tSize.Height + odstepSekcji
        Next

        Dim wPad = Px(10)
        Dim wTip = Math.Max(20, w - 2 * wPad)
        Dim tipSize = TextRenderer.MeasureText(g, opis.Wskazowka, Font, New Size(wTip, 200), TextFormatFlags.WordBreak)
        Dim tipH = tipSize.Height + Px(14)
        Dim tipY = Math.Max(y + Px(2), panel.Height - tipH - Px(12))
        If tipY + tipH <= panel.Height - Px(4) Then
            Dim box As New Rectangle(padX, tipY, w, tipH)
            If Not wysokiKontrast Then
                Using bTip As New SolidBrush(StylOkien.InfoTlo), bAcc As New SolidBrush(StylOkien.Akcent)
                    g.FillRectangle(bTip, box)
                    g.FillRectangle(bAcc, box.Left, box.Top, Px(3), box.Height)
                End Using
            Else
                ControlPaint.DrawBorder(g, box, ramka, ButtonBorderStyle.Solid)
            End If
            TextRenderer.DrawText(g, opis.Wskazowka, Font,
                                  New Rectangle(box.Left + wPad, box.Top + Px(7), wTip, tipSize.Height + Px(2)),
                                  If(wysokiKontrast, glownyKolor, StylOkien.TekstNaglowka),
                                  TextFormatFlags.Left Or TextFormatFlags.WordBreak)
        End If
    End Sub

    Private Sub RysujKarteInstrukcjiMapy(panel As Panel, g As Graphics)
        Dim wysokiKontrast = SystemInformation.HighContrast
        g.Clear(SystemColors.Window)
        ControlPaint.DrawBorder(g, panel.ClientRectangle, If(wysokiKontrast, SystemColors.WindowText, StylOkien.RamkaKarty), ButtonBorderStyle.Solid)

        Dim padX = Px(10)
        Dim w = Math.Max(20, panel.Width - 2 * padX)
        Dim naglowek = If(_wybranyZasiegZMapy.Poprawny AndAlso _obszarDoPotwierdzenia,
                          "Możesz też wyznaczyć inny obszar:",
                          "Zaznaczanie na mapie obok:")
        TextRenderer.DrawText(g, naglowek, _czcionkaNawigacji, New Rectangle(padX, Px(8), w, Px(18)),
                              If(wysokiKontrast, SystemColors.WindowText, StylOkien.TekstNaglowka),
                              TextFormatFlags.Left Or TextFormatFlags.EndEllipsis)

        Dim y = Px(28)
        For Each linia In {"• Prawy przycisk: przeciągnij prostokąt", "• Przycisk Zaznacz obszar: kliknij dwa rogi", "• Uchwyty na mapie: zmień rogi albo przesuń", "• Kółko / lewy przycisk: przybliżaj i przesuwaj"}
            TextRenderer.DrawText(g, linia, _czcionkaMala, New Rectangle(padX, y, w, Px(16)),
                                  If(wysokiKontrast, SystemColors.WindowText, StylOkien.TekstPomocniczy),
                                  TextFormatFlags.Left Or TextFormatFlags.EndEllipsis)
            y += Px(16)
        Next
    End Sub

    Private Sub RysujKarteSukcesu(panel As Panel, g As Graphics)
        Dim wysokiKontrast = SystemInformation.HighContrast
        g.Clear(SystemColors.Window)
        Dim ramka = If(wysokiKontrast, SystemColors.WindowText, StylOkien.RamkaKarty)
        ControlPaint.DrawBorder(g, panel.ClientRectangle, ramka, ButtonBorderStyle.Solid)
        If wysokiKontrast Then Return

        Dim zBrakami = btnPonow.Visible OrElse (_poprzednieBrakujaceSegmenty.HasValue AndAlso _poprzednieBrakujaceSegmenty.Value > 0 AndAlso lblPrzyczynaBledu.Visible)
        Dim tloNagl = If(zBrakami, StylOkien.OstrzezenieTlo, StylOkien.SukcesTlo)
        Dim akcent = If(zBrakami, StylOkien.OstrzezenieTekst, StylOkien.SukcesTekst)
        Dim hNagl = Px(36)
        Using bNagl As New SolidBrush(tloNagl), bAcc As New SolidBrush(akcent), pSep As New Pen(StylOkien.LiniaSeparatora)
            g.FillRectangle(bNagl, 1, 1, Math.Max(1, panel.Width - 2), hNagl - 1)
            g.FillRectangle(bAcc, 0, 0, Px(3), hNagl)
            g.DrawLine(pSep, 0, hNagl, panel.Width, hNagl)
        End Using
    End Sub

    Private Shared Sub RysujIkoneCelu(g As Graphics, cel As CelMapy, r As RectangleF, kolor As Color)
        Dim tryb = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim grubosc = Math.Max(1.3F, r.Width / 13.0F)
        Using pioro As New Pen(kolor, grubosc) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round},
              pedzel As New SolidBrush(kolor)
            Dim x = r.X, y = r.Y, s = r.Width
            Select Case cel
                Case CelMapy.TelefonTablet
                    g.DrawRectangle(pioro, x + s * 0.24F, y + s * 0.08F, s * 0.52F, s * 0.84F)
                    g.DrawLine(pioro, x + s * 0.34F, y + s * 0.76F, x + s * 0.66F, y + s * 0.76F)
                    g.DrawLine(pioro, x + s * 0.42F, y + s * 0.16F, x + s * 0.58F, y + s * 0.16F)
                Case CelMapy.OdbiornikGarmin
                    g.DrawRectangle(pioro, x + s * 0.22F, y + s * 0.24F, s * 0.56F, s * 0.68F)
                    g.DrawRectangle(pioro, x + s * 0.26F, y + s * 0.06F, s * 0.16F, s * 0.18F)
                    g.DrawRectangle(pioro, x + s * 0.31F, y + s * 0.34F, s * 0.38F, s * 0.42F)
                    g.FillEllipse(pedzel, x + s * 0.45F, y + s * 0.50F, s * 0.10F, s * 0.10F)
                Case CelMapy.WydrukKomputer
                    g.DrawPolygon(pioro, {New PointF(x + s * 0.18F, y + s * 0.08F), New PointF(x + s * 0.64F, y + s * 0.08F),
                                          New PointF(x + s * 0.84F, y + s * 0.28F), New PointF(x + s * 0.84F, y + s * 0.92F),
                                          New PointF(x + s * 0.18F, y + s * 0.92F)})
                    g.DrawLines(pioro, {New PointF(x + s * 0.64F, y + s * 0.08F), New PointF(x + s * 0.64F, y + s * 0.28F),
                                        New PointF(x + s * 0.84F, y + s * 0.28F)})
                    g.DrawLine(pioro, x + s * 0.30F, y + s * 0.46F, x + s * 0.72F, y + s * 0.46F)
                    g.DrawLine(pioro, x + s * 0.30F, y + s * 0.64F, x + s * 0.72F, y + s * 0.64F)
                Case CelMapy.ProjektCadGis
                    Form1.RysujIkone(g, Form1.IkonaOkna.Warstwy, r, kolor)
                Case Else
                    g.DrawPolygon(pioro, {New PointF(x + s * 0.14F, y + s * 0.84F), New PointF(x + s * 0.14F, y + s * 0.16F),
                                          New PointF(x + s * 0.86F, y + s * 0.84F)})
                    g.DrawPolygon(pioro, {New PointF(x + s * 0.28F, y + s * 0.70F), New PointF(x + s * 0.28F, y + s * 0.42F),
                                          New PointF(x + s * 0.56F, y + s * 0.70F)})
            End Select
        End Using
        g.SmoothingMode = tryb
    End Sub

    Private Shared Sub RysujIkoneStylu(g As Graphics, s As SzablonMapy, ramka As Rectangle, wybrany As Boolean, glowny As Color)
        Dim wysokiKontrast = SystemInformation.HighContrast
        Dim tlo As Color
        Dim kolor As Color
        Dim akcentDrugi As Color
        Dim id = If(s.Id, "").ToLowerInvariant()
        If wysokiKontrast Then
            tlo = SystemColors.Window
            kolor = glowny
            akcentDrugi = glowny
        Else
            Select Case id
                Case "topo_gugik"
                    tlo = Color.FromArgb(238, 245, 238) : kolor = Color.FromArgb(34, 102, 58) : akcentDrugi = Color.FromArgb(168, 114, 52)
                Case "piesza_gory"
                    tlo = Color.FromArgb(236, 246, 236) : kolor = Color.FromArgb(30, 108, 56) : akcentDrugi = Color.FromArgb(186, 62, 42)
                Case "gory_poziomice"
                    tlo = Color.FromArgb(238, 244, 234) : kolor = Color.FromArgb(52, 96, 62) : akcentDrugi = Color.FromArgb(148, 106, 56)
                Case "rower_mtb"
                    tlo = Color.FromArgb(234, 244, 252) : kolor = Color.FromArgb(24, 92, 152) : akcentDrugi = Color.FromArgb(196, 98, 24)
                Case "dziedzictwo"
                    tlo = Color.FromArgb(250, 242, 230) : kolor = Color.FromArgb(132, 74, 34) : akcentDrugi = Color.FromArgb(178, 118, 48)
                Case "historia_wig", "historia_niemieckie"
                    tlo = Color.FromArgb(247, 239, 219) : kolor = Color.FromArgb(116, 82, 42) : akcentDrugi = Color.FromArgb(166, 60, 42)
                Case "dzialka_kataster"
                    tlo = Color.FromArgb(236, 242, 250) : kolor = StylOkien.Akcent : akcentDrugi = Color.FromArgb(192, 68, 48)
                Case "cad_dzialka"
                    tlo = Color.FromArgb(232, 239, 248) : kolor = Color.FromArgb(22, 68, 118) : akcentDrugi = Color.FromArgb(46, 125, 168)
                Case "wlasny_zestaw"
                    tlo = If(wybrany, SystemColors.Window, StylOkien.TloNaglowka) : kolor = StylOkien.Akcent : akcentDrugi = StylOkien.TekstNaglowka
                Case Else
                    tlo = Color.FromArgb(242, 240, 250) : kolor = Color.FromArgb(88, 66, 146) : akcentDrugi = Color.FromArgb(196, 142, 32)
            End Select
            If wybrany Then
                Using bGlow As New SolidBrush(Color.FromArgb(248, 252, 255))
                    g.FillRectangle(bGlow, ramka)
                End Using
            End If
        End If

        If Not wysokiKontrast Then
            Using bTlo As New SolidBrush(tlo)
                g.FillRectangle(bTlo, ramka)
            End Using
            ControlPaint.DrawBorder(g, ramka, If(wybrany, StylOkien.Akcent, StylOkien.RamkaKarty), ButtonBorderStyle.Solid)
        Else
            ControlPaint.DrawBorder(g, ramka, glowny, ButtonBorderStyle.Solid)
        End If

        Dim tryb = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim bok = Math.Min(ramka.Width, ramka.Height) * 0.72F
        Dim x = ramka.X + (ramka.Width - bok) / 2.0F
        Dim y = ramka.Y + (ramka.Height - bok) / 2.0F
        Dim grubosc = Math.Max(1.3F, bok / 13.0F)

        Using pioro As New Pen(kolor, grubosc) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round},
              pioro2 As New Pen(akcentDrugi, grubosc) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round},
              pedzel As New SolidBrush(kolor),
              pedzel2 As New SolidBrush(akcentDrugi)
            Select Case id
                Case "topo_gugik"
                    ' Składana mapa topograficzna z warstwicami
                    g.DrawPolygon(pioro, {New PointF(x + bok * 0.08F, y + bok * 0.22F), New PointF(x + bok * 0.36F, y + bok * 0.12F),
                                          New PointF(x + bok * 0.64F, y + bok * 0.24F), New PointF(x + bok * 0.92F, y + bok * 0.14F),
                                          New PointF(x + bok * 0.92F, y + bok * 0.78F), New PointF(x + bok * 0.64F, y + bok * 0.88F),
                                          New PointF(x + bok * 0.36F, y + bok * 0.76F), New PointF(x + bok * 0.08F, y + bok * 0.86F)})
                    g.DrawLine(pioro, x + bok * 0.36F, y + bok * 0.12F, x + bok * 0.36F, y + bok * 0.76F)
                    g.DrawLine(pioro, x + bok * 0.64F, y + bok * 0.24F, x + bok * 0.64F, y + bok * 0.88F)
                    g.DrawArc(pioro2, x + bok * 0.18F, y + bok * 0.34F, bok * 0.64F, bok * 0.34F, 195, 150)
                Case "piesza_gory"
                    ' Szczyt górski i przerywany szlak turystyczny z drogowskazem
                    g.DrawLines(pioro, {New PointF(x + bok * 0.06F, y + bok * 0.72F), New PointF(x + bok * 0.40F, y + bok * 0.20F),
                                        New PointF(x + bok * 0.66F, y + bok * 0.56F), New PointF(x + bok * 0.80F, y + bok * 0.38F),
                                        New PointF(x + bok * 0.96F, y + bok * 0.72F)})
                    Using szlak As New Pen(akcentDrugi, grubosc * 1.1F) With {.DashStyle = DashStyle.Dash, .StartCap = LineCap.Round, .EndCap = LineCap.Round}
                        g.DrawLines(szlak, {New PointF(x + bok * 0.12F, y + bok * 0.90F), New PointF(x + bok * 0.44F, y + bok * 0.74F),
                                            New PointF(x + bok * 0.78F, y + bok * 0.86F)})
                    End Using
                Case "gory_poziomice"
                    ' Dwa szczyty i warstwice wysokościowe
                    g.DrawLines(pioro, {New PointF(x + bok * 0.06F, y + bok * 0.64F), New PointF(x + bok * 0.34F, y + bok * 0.18F),
                                        New PointF(x + bok * 0.58F, y + bok * 0.50F), New PointF(x + bok * 0.76F, y + bok * 0.24F),
                                        New PointF(x + bok * 0.96F, y + bok * 0.64F)})
                    g.DrawArc(pioro2, x + bok * 0.08F, y + bok * 0.58F, bok * 0.84F, bok * 0.38F, 185, 170)
                    g.DrawArc(pioro2, x + bok * 0.22F, y + bok * 0.72F, bok * 0.56F, bok * 0.28F, 185, 170)
                Case "rower_mtb"
                    ' Rower górski (dwa koła, trójkąt ramy i kierownica)
                    Dim rKola = bok * 0.32F
                    g.DrawEllipse(pioro, x + bok * 0.04F, y + bok * 0.50F, rKola, rKola)
                    g.DrawEllipse(pioro, x + bok * 0.64F, y + bok * 0.50F, rKola, rKola)
                    g.DrawLines(pioro2, {New PointF(x + bok * 0.20F, y + bok * 0.66F), New PointF(x + bok * 0.46F, y + bok * 0.66F),
                                         New PointF(x + bok * 0.68F, y + bok * 0.36F), New PointF(x + bok * 0.36F, y + bok * 0.36F),
                                         New PointF(x + bok * 0.20F, y + bok * 0.66F)})
                    g.DrawLine(pioro, x + bok * 0.68F, y + bok * 0.36F, x + bok * 0.80F, y + bok * 0.66F)
                    g.DrawLine(pioro, x + bok * 0.62F, y + bok * 0.26F, x + bok * 0.74F, y + bok * 0.26F)
                Case "dziedzictwo"
                    ' Fasada zabytku (tymponon i trzy kolumny)
                    g.DrawPolygon(pioro, {New PointF(x + bok * 0.08F, y + bok * 0.34F), New PointF(x + bok * 0.50F, y + bok * 0.10F),
                                          New PointF(x + bok * 0.92F, y + bok * 0.34F)})
                    g.DrawLine(pioro, x + bok * 0.08F, y + bok * 0.86F, x + bok * 0.92F, y + bok * 0.86F)
                    For Each cx In {0.24F, 0.50F, 0.76F}
                        g.DrawLine(pioro2, x + bok * cx, y + bok * 0.38F, x + bok * cx, y + bok * 0.82F)
                    Next
                Case "historia_wig"
                    ' Historyczny arkusz WIG z siatką i igłą kompasu
                    g.DrawRectangle(pioro, x + bok * 0.12F, y + bok * 0.14F, bok * 0.76F, bok * 0.72F)
                    g.DrawLine(pioro, x + bok * 0.36F, y + bok * 0.14F, x + bok * 0.36F, y + bok * 0.86F)
                    g.DrawLine(pioro, x + bok * 0.12F, y + bok * 0.50F, x + bok * 0.88F, y + bok * 0.50F)
                    g.FillPolygon(pedzel2, {New PointF(x + bok * 0.64F, y + bok * 0.22F), New PointF(x + bok * 0.72F, y + bok * 0.44F),
                                            New PointF(x + bok * 0.56F, y + bok * 0.44F)})
                Case "historia_niemieckie"
                    ' Zarys baszty i ramka arkusza historycznego do 1945
                    g.DrawRectangle(pioro, x + bok * 0.10F, y + bok * 0.14F, bok * 0.80F, bok * 0.74F)
                    g.DrawLines(pioro2, {New PointF(x + bok * 0.24F, y + bok * 0.78F), New PointF(x + bok * 0.24F, y + bok * 0.34F),
                                         New PointF(x + bok * 0.36F, y + bok * 0.34F), New PointF(x + bok * 0.36F, y + bok * 0.46F),
                                         New PointF(x + bok * 0.46F, y + bok * 0.46F), New PointF(x + bok * 0.46F, y + bok * 0.28F),
                                         New PointF(x + bok * 0.58F, y + bok * 0.28F), New PointF(x + bok * 0.58F, y + bok * 0.46F),
                                         New PointF(x + bok * 0.68F, y + bok * 0.46F), New PointF(x + bok * 0.68F, y + bok * 0.34F),
                                         New PointF(x + bok * 0.78F, y + bok * 0.34F), New PointF(x + bok * 0.78F, y + bok * 0.78F)})
                Case "dzialka_kataster"
                    ' Wielokąt działki z punktami granicznymi
                    Dim rogi = {New PointF(x + bok * 0.18F, y + bok * 0.24F), New PointF(x + bok * 0.84F, y + bok * 0.14F),
                                New PointF(x + bok * 0.88F, y + bok * 0.74F), New PointF(x + bok * 0.22F, y + bok * 0.86F)}
                    g.DrawPolygon(pioro, rogi)
                    g.DrawLine(pioro2, x + bok * 0.44F, y + bok * 0.48F, x + bok * 0.64F, y + bok * 0.48F)
                    Dim rp = Math.Max(1.6F, bok * 0.08F)
                    For Each pt In rogi
                        g.FillEllipse(pedzel2, pt.X - rp, pt.Y - rp, 2 * rp, 2 * rp)
                    Next
                Case "cad_dzialka"
                    ' Ekierka kreślarska z osią podkładu CAD
                    g.DrawPolygon(pioro, {New PointF(x + bok * 0.14F, y + bok * 0.86F), New PointF(x + bok * 0.14F, y + bok * 0.14F),
                                          New PointF(x + bok * 0.86F, y + bok * 0.86F)})
                    g.DrawPolygon(pioro2, {New PointF(x + bok * 0.28F, y + bok * 0.72F), New PointF(x + bok * 0.28F, y + bok * 0.42F),
                                           New PointF(x + bok * 0.58F, y + bok * 0.72F)})
                Case "wlasny_zestaw"
                    Form1.RysujIkone(g, Form1.IkonaOkna.Warstwy, New RectangleF(x, y, bok, bok), kolor)
                Case Else
                    ' Własny styl zapisany przez użytkownika: ramka z gwiazdką
                    Dim cx = x + bok * 0.5F
                    Dim cy = y + bok * 0.5F
                    Dim rZew = bok * 0.42F
                    Dim rWew = bok * 0.18F
                    Dim gwiazda(9) As PointF
                    For i = 0 To 9
                        Dim kat = -Math.PI / 2.0 + i * Math.PI / 5.0
                        Dim rad = If(i Mod 2 = 0, rZew, rWew)
                        gwiazda(i) = New PointF(CSng(cx + Math.Cos(kat) * rad), CSng(cy + Math.Sin(kat) * rad))
                    Next
                    g.FillPolygon(pedzel2, gwiazda)
                    g.DrawPolygon(pioro, gwiazda)
            End Select
        End Using
        g.SmoothingMode = tryb
    End Sub

    Private Sub RysujKarteZasiegu(lbl As Label, g As Graphics)
        g.Clear(lbl.BackColor)
        Dim wysokiKontrast = SystemInformation.HighContrast
        Dim tekst = If(wysokiKontrast, SystemColors.ControlText, StylOkien.TekstNaglowka)
        Dim pomocniczy = If(wysokiKontrast, SystemColors.ControlText, StylOkien.TekstPomocniczy)
        If lbl IsNot _kartaObszaru Then
            ControlPaint.DrawBorder(g, lbl.ClientRectangle, If(wysokiKontrast, tekst, StylOkien.RamkaKarty), ButtonBorderStyle.Solid)
        End If

        Dim ikonaBok = Px(16)
        Dim ikonaRect As New RectangleF(Px(9), (lbl.Height - ikonaBok) / 2.0F, ikonaBok, ikonaBok)
        Form1.RysujIkone(g, Form1.IkonaOkna.Obszar, ikonaRect, If(wysokiKontrast, tekst, StylOkien.Akcent))

        Dim tresc = lbl.Text.Split({vbCrLf}, 4, StringSplitOptions.None)
        Dim x = Px(32)
        Dim w = Math.Max(1, lbl.Width - x - Px(8))
        Dim y = If(tresc.Length >= 3, Px(5), If(tresc.Length = 2, Px(6), (lbl.Height - Px(18)) \ 2))
        Const flagi As TextFormatFlags = TextFormatFlags.EndEllipsis Or TextFormatFlags.SingleLine Or TextFormatFlags.VerticalCenter
        TextRenderer.DrawText(g, tresc(0), _czcionkaNawigacji, New Rectangle(x, y, w, Px(18)), tekst, flagi)
        If tresc.Length > 1 Then
            TextRenderer.DrawText(g, tresc(1), _czcionkaPomocnicza, New Rectangle(x, y + Px(18), w, Px(16)), pomocniczy, flagi)
        End If
        For i = 2 To tresc.Length - 1
            TextRenderer.DrawText(g, tresc(i), _czcionkaMala, New Rectangle(x, y + Px(34 + (i - 2) * 14), w, Px(14)), pomocniczy, flagi)
        Next
    End Sub
End Class
