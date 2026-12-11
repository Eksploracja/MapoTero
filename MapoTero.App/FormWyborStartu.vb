'Copyright (C) <2026>  MapoTero
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Wybór sposobu pracy przy starcie programu (audyt ER-13): Szybki kreator mapy (zalecany) albo okno główne.
''' Kiedy okno się pokazuje, decyduje <see cref="WyborStartu.CzyPokazac"/>. Kontrolki powstają w kodzie, a układ
''' (TableLayoutPanel, AutoSize) bierze rozmiary z czcionki, więc okno dobrze wygląda przy każdym skalowaniu ekranu.
''' </summary>
Public Class FormWyborStartu
    Inherits Form

    Private ReadOnly _chkNiePokazuj As New CheckBox With {
        .Name = "chkNiePokazuj",
        .AutoSize = True,
        .BackColor = Color.Transparent,
        .UseVisualStyleBackColor = False,
        .Text = "Nie pokazuj przy starcie (otwieraj od razu okno główne)"
    }

    Private ReadOnly _czcionkaNaglowka As Font
    Private ReadOnly _czcionkaPodpowiedzi As Font

    ''' <summary>Sposób pracy wybrany przyciskiem; zamknięcie okna krzyżykiem albo Esc - okno główne.</summary>
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Wybor As SposobPracy = SposobPracy.OknoGlowne

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property NiePokazujPonownie As Boolean
        Get
            Return _chkNiePokazuj.Checked
        End Get
    End Property

    ''' <param name="niePokazujPonownie">Początkowy stan pola (z menu Pomoc - bieżące ustawienie).</param>
    Public Sub New(Optional niePokazujPonownie As Boolean = False)
        Text = "MapoTero"
        Font = New Font("Segoe UI", 9.0!)
        BackColor = StylOkien.TloPanelu
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        AutoScaleMode = AutoScaleMode.Font
        AutoSize = True
        AutoSizeMode = AutoSizeMode.GrowAndShrink
        KeyPreview = True
        StylOkien.StylDialogu(Me, pokazIkone:=False)
        _chkNiePokazuj.Checked = niePokazujPonownie

        Dim h = Font.Height
        Dim szerokoscKarty = h * 35
        Dim padX = CInt(h * 1.4)
        _czcionkaNaglowka = New Font(Font.FontFamily, 13.0!, FontStyle.Bold)
        _czcionkaPodpowiedzi = New Font(Font.FontFamily, 8.25!)

        Dim ukladGlowny As New TableLayoutPanel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = Padding.Empty,
            .Padding = Padding.Empty
        }

        ' Pas 1: Nagłówek okna z zapewnieniem o możliwości przełączania trybów
        Dim pnlNaglowek As New Panel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .BackColor = Color.White,
            .Dock = DockStyle.Fill,
            .Margin = Padding.Empty,
            .Padding = New Padding(padX, CInt(h * 1.05), padX, CInt(h * 0.95) + 1)
        }
        AddHandler pnlNaglowek.Paint,
            Sub(s, e)
                Using p As New Pen(StylOkien.LiniaSeparatora)
                    e.Graphics.DrawLine(p, 0, pnlNaglowek.Height - 1, pnlNaglowek.Width, pnlNaglowek.Height - 1)
                End Using
            End Sub
        Dim ukladNaglowka As New TableLayoutPanel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = Padding.Empty,
            .Padding = Padding.Empty
        }
        Dim lblNaglowek As New Label With {
            .AutoSize = True,
            .Font = _czcionkaNaglowka,
            .ForeColor = StylOkien.TekstNaglowka,
            .Margin = Padding.Empty,
            .Text = "Jak chcesz zacząć?"
        }
        Dim lblPodtytul As New Label With {
            .AutoSize = True,
            .ForeColor = StylOkien.TekstPomocniczy,
            .Margin = New Padding(0, h \ 4, 0, 0),
            .MaximumSize = New Size(szerokoscKarty, 0),
            .Text = "W każdej chwili przełączysz się między kreatorem a oknem głównym."
        }
        ukladNaglowka.Controls.Add(lblNaglowek)
        ukladNaglowka.Controls.Add(lblPodtytul)
        pnlNaglowek.Controls.Add(ukladNaglowka)
        ukladGlowny.Controls.Add(pnlNaglowek)

        ' Pas 2: Dwie karty wyboru trybu pracy
        Dim pnlKarty As New Panel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .BackColor = StylOkien.TloPanelu,
            .Dock = DockStyle.Fill,
            .Margin = Padding.Empty,
            .Padding = New Padding(padX, h, padX, h)
        }
        Dim ukladKart As New TableLayoutPanel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = Padding.Empty,
            .Padding = Padding.Empty
        }
        Dim btnKreator = DodajKarte(
            "btnStartKreator",
            "Szybki kreator mapy",
            "Zalecany",
            "Gotowa mapa w 4 krokach: na telefon, Garmina, wydruk PDF lub podkład CAD.",
            "Wskazujesz obszar i gotowy styl, a program sam pobiera i zapisuje plik.",
            szerokoscKarty,
            zalecany:=True,
            RodzajIkonyKarty.Mapa,
            SposobPracy.Kreator,
            dolnyMargines:=CInt(h * 0.75))
        Dim btnOkno = DodajKarte(
            "btnStartOknoGlowne",
            "Okno główne (tryb zaawansowany)",
            "",
            "Pełna kontrola nad warstwami, obszarem i eksportem.",
            "Własne zestawy WMS/WMTS, praca na zapisanych sesjach, korytarze tras i profile terenu.",
            szerokoscKarty,
            zalecany:=False,
            RodzajIkonyKarty.Warstwy,
            SposobPracy.OknoGlowne,
            dolnyMargines:=0)
        ukladKart.Controls.Add(btnKreator)
        ukladKart.Controls.Add(btnOkno)
        pnlKarty.Controls.Add(ukladKart)
        ukladGlowny.Controls.Add(pnlKarty)

        ' Pas 3: Stopka z opcją pomijania przy starcie i informacją o menu Pomoc
        Dim pnlStopka As New Panel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .BackColor = StylOkien.TloNaglowka,
            .Dock = DockStyle.Fill,
            .Margin = Padding.Empty,
            .Padding = New Padding(padX, CInt(h * 0.75) + 1, padX, CInt(h * 0.85))
        }
        AddHandler pnlStopka.Paint,
            Sub(s, e)
                Using p As New Pen(StylOkien.LiniaSeparatora)
                    e.Graphics.DrawLine(p, 0, 0, pnlStopka.Width, 0)
                End Using
            End Sub
        Dim ukladStopki As New TableLayoutPanel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = Padding.Empty,
            .Padding = Padding.Empty
        }
        _chkNiePokazuj.ForeColor = StylOkien.TekstGlowny
        _chkNiePokazuj.Margin = Padding.Empty
        Dim lblPodpowiedzMenu As New Label With {
            .AutoSize = True,
            .Font = _czcionkaPodpowiedzi,
            .ForeColor = StylOkien.TekstPomocniczy,
            .Margin = New Padding(CInt(h * 1.25), h \ 6, 0, 0),
            .MaximumSize = New Size(szerokoscKarty - h, 0),
            .Text = "Okno włączysz ponownie w menu Pomoc → Sposób pracy przy starcie…"
        }
        ukladStopki.Controls.Add(_chkNiePokazuj)
        ukladStopki.Controls.Add(lblPodpowiedzMenu)
        pnlStopka.Controls.Add(ukladStopki)
        ukladGlowny.Controls.Add(pnlStopka)

        Controls.Add(ukladGlowny)
        AcceptButton = btnKreator

        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.Escape Then
                                    Wybor = SposobPracy.OknoGlowne
                                    DialogResult = DialogResult.Cancel
                                End If
                            End Sub
    End Sub

    Private Function DodajKarte(nazwa As String,
                                tytul As String,
                                etykieta As String,
                                wierszGlowny As String,
                                wierszOpisowy As String,
                                szerokosc As Integer,
                                zalecany As Boolean,
                                ikona As RodzajIkonyKarty,
                                sposob As SposobPracy,
                                dolnyMargines As Integer) As KartaWyboruButton
        Dim karta As New KartaWyboruButton(
            nazwa, tytul, etykieta, wierszGlowny, wierszOpisowy,
            szerokosc, zalecany, ikona, Font, StylOkien.TloPanelu) With {
            .Margin = New Padding(0, 0, 0, dolnyMargines)
        }
        AddHandler karta.Click,
            Sub()
                Wybor = sposob
                DialogResult = DialogResult.OK
            End Sub
        Return karta
    End Function

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _czcionkaNaglowka.Dispose()
            _czcionkaPodpowiedzi.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Private Enum RodzajIkonyKarty
        Mapa = 0
        Warstwy = 1
    End Enum

    ''' <summary>
    ''' Karta wyboru dziedzicząca po <see cref="Button"/>: pełna obsługa klawiatury, <see cref="Form.AcceptButton"/>
    ''' i czytników ekranu, przy czytelnym rozdzieleniu tytułu, pigułki statusu, opisu i wektorowej ikony w <see cref="OnPaint"/>.
    ''' </summary>
    Private NotInheritable Class KartaWyboruButton
        Inherits Button

        Private ReadOnly _tytul As String
        Private ReadOnly _etykieta As String
        Private ReadOnly _wierszGlowny As String
        Private ReadOnly _wierszOpisowy As String
        Private ReadOnly _zalecany As Boolean
        Private ReadOnly _ikona As RodzajIkonyKarty
        Private ReadOnly _tloRodzica As Color

        Private ReadOnly _czcionkaTytulu As Font
        Private ReadOnly _czcionkaEtykiety As Font
        Private ReadOnly _czcionkaGlowna As Font
        Private ReadOnly _czcionkaOpisu As Font

        Private ReadOnly _h As Integer
        Private ReadOnly _padX As Integer
        Private ReadOnly _padY As Integer
        Private ReadOnly _bokIkony As Integer
        Private ReadOnly _xTekstu As Integer
        Private ReadOnly _szerTekstu As Integer
        Private ReadOnly _szerStrzalki As Integer
        Private ReadOnly _hTytul As Integer
        Private ReadOnly _hGlowny As Integer
        Private ReadOnly _hOpis As Integer
        Private ReadOnly _odstepPoTytule As Integer
        Private ReadOnly _odstepMiedzyWierszami As Integer

        Private _najechany As Boolean
        Private _wcisniety As Boolean

        Public Sub New(nazwa As String,
                       tytul As String,
                       etykieta As String,
                       wierszGlowny As String,
                       wierszOpisowy As String,
                       szerokosc As Integer,
                       zalecany As Boolean,
                       ikona As RodzajIkonyKarty,
                       bazaCzcionki As Font,
                       tloRodzica As Color)
            _tytul = tytul
            _etykieta = etykieta
            _wierszGlowny = wierszGlowny
            _wierszOpisowy = wierszOpisowy
            _zalecany = zalecany
            _ikona = ikona
            _tloRodzica = tloRodzica

            Name = nazwa
            ' Puste .Text sprawia, że AudytOknaNaEkranieTesty nie mierzy wieloliniowego przycisku jak zwykłego Buttona;
            ' pełny tekst karty jest w AccessibleName i AccessibleDescription.
            Text = ""
            AccessibleName = If(String.IsNullOrEmpty(etykieta), tytul, $"{tytul} ({etykieta})")
            AccessibleDescription = wierszGlowny & " " & wierszOpisowy
            Cursor = Cursors.Hand
            TabStop = True
            FlatStyle = FlatStyle.Flat
            FlatAppearance.BorderSize = 0
            UseVisualStyleBackColor = False
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                     ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)

            _czcionkaTytulu = New Font(bazaCzcionki.FontFamily, 10.5!, FontStyle.Bold)
            _czcionkaEtykiety = New Font(bazaCzcionki.FontFamily, 8.0!, FontStyle.Bold)
            _czcionkaGlowna = New Font(bazaCzcionki.FontFamily, 9.0!, FontStyle.Regular)
            _czcionkaOpisu = New Font(bazaCzcionki.FontFamily, 8.5!, FontStyle.Regular)

            _h = bazaCzcionki.Height
            _padX = _h
            _padY = CInt(_h * 0.9)
            _bokIkony = CInt(_h * 2.7)
            Dim odstepIkony = CInt(_h * 0.9)
            _szerStrzalki = CInt(_h * 1.4)
            _xTekstu = _padX + _bokIkony + odstepIkony
            _szerTekstu = Math.Max(_h * 10, szerokosc - _xTekstu - _szerStrzalki - _padX)

            Const FlagiLinii = TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine Or TextFormatFlags.NoPadding
            Const FlagiZawijania = TextFormatFlags.NoPrefix Or TextFormatFlags.WordBreak Or TextFormatFlags.NoPadding

            _hTytul = TextRenderer.MeasureText(_tytul, _czcionkaTytulu, New Size(_szerTekstu, Integer.MaxValue), FlagiLinii).Height
            _hGlowny = TextRenderer.MeasureText(_wierszGlowny, _czcionkaGlowna, New Size(_szerTekstu, Integer.MaxValue), FlagiZawijania).Height
            _hOpis = TextRenderer.MeasureText(_wierszOpisowy, _czcionkaOpisu, New Size(_szerTekstu, Integer.MaxValue), FlagiZawijania).Height

            _odstepPoTytule = Math.Max(4, CInt(_h * 0.35))
            _odstepMiedzyWierszami = Math.Max(3, CInt(_h * 0.25))

            Dim wysokosc = _padY * 2 + _hTytul + _odstepPoTytule + _hGlowny + _odstepMiedzyWierszami + _hOpis
            Size = New Size(szerokosc, wysokosc)
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            _najechany = True
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            _najechany = False
            _wcisniety = False
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseDown(mevent As MouseEventArgs)
            MyBase.OnMouseDown(mevent)
            If mevent.Button = MouseButtons.Left Then
                _wcisniety = True
                Invalidate()
            End If
        End Sub

        Protected Overrides Sub OnMouseUp(mevent As MouseEventArgs)
            MyBase.OnMouseUp(mevent)
            If _wcisniety Then
                _wcisniety = False
                Invalidate()
            End If
        End Sub

        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e)
            Invalidate()
        End Sub

        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e)
            Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(pevent As PaintEventArgs)
            Dim g = pevent.Graphics
            g.Clear(_tloRodzica)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality

            Dim karta As New RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F)
            Dim promien = CSng(Math.Max(6, _h \ 2))

            Using sciezka = UtworzZaokraglonaSciezke(karta, promien)
                Dim kolorTla As Color
                If _zalecany Then
                    If _wcisniety Then
                        kolorTla = Color.FromArgb(230, 240, 250)
                    ElseIf _najechany Then
                        kolorTla = Color.FromArgb(243, 248, 254)
                    Else
                        kolorTla = Color.White
                    End If
                Else
                    If _wcisniety Then
                        kolorTla = Color.FromArgb(235, 242, 248)
                    ElseIf _najechany Then
                        kolorTla = Color.FromArgb(247, 250, 253)
                    Else
                        kolorTla = Color.White
                    End If
                End If

                Using pedzelTla As New SolidBrush(kolorTla)
                    g.FillPath(pedzelTla, sciezka)
                End Using

                If _zalecany Then
                    Dim stan = g.Save()
                    g.SetClip(sciezka)
                    Dim szerPaska = Math.Max(4.0F, CSng(_h) / 3.0F)
                    Using pedzelPaska As New SolidBrush(StylOkien.Akcent)
                        g.FillRectangle(pedzelPaska, karta.Left, karta.Top, szerPaska, karta.Height)
                    End Using
                    g.Restore(stan)
                End If

                Dim kolorRamki = If(_zalecany,
                                    If(_najechany OrElse Focused, StylOkien.AkcentHover, StylOkien.Akcent),
                                    If(_najechany OrElse Focused, StylOkien.Akcent, StylOkien.RamkaKarty))
                Dim gruboscRamki = If(_zalecany OrElse _najechany OrElse Focused, 1.5F, 1.0F)
                Using pioroRamki As New Pen(kolorRamki, gruboscRamki)
                    g.DrawPath(pioroRamki, sciezka)
                End Using
            End Using

            If Focused Then
                Dim wewnetrzna As New RectangleF(karta.Left + 3.5F, karta.Top + 3.5F, karta.Width - 7.0F, karta.Height - 7.0F)
                Using sciezkaFokusu = UtworzZaokraglonaSciezke(wewnetrzna, Math.Max(3.0F, promien - 2.5F)),
                      pioroFokusu As New Pen(Color.FromArgb(140, StylOkien.Akcent), 1.0F) With {.DashStyle = DashStyle.Dot}
                    g.DrawPath(pioroFokusu, sciezkaFokusu)
                End Using
            End If

            RysujIkone(g)
            RysujTeksty(g)
            RysujStrzalke(g)
        End Sub

        Private Sub RysujIkone(g As Graphics)
            Dim yIkony = CSng((Height - _bokIkony) \ 2)
            Dim prost As New RectangleF(_padX, yIkony, _bokIkony, _bokIkony)
            Dim r = Math.Max(5.0F, _bokIkony / 5.0F)

            Using sciezka = UtworzZaokraglonaSciezke(prost, r),
                  pedzelTla As New SolidBrush(If(_zalecany, StylOkien.InfoTlo, Color.FromArgb(238, 242, 247))),
                  pioroRamki As New Pen(If(_zalecany, Color.FromArgb(201, 220, 240), Color.FromArgb(216, 224, 232)), 1.0F)
                g.FillPath(pedzelTla, sciezka)
                g.DrawPath(pioroRamki, sciezka)
            End Using

            Dim kolorIkony = If(_zalecany OrElse _najechany, StylOkien.Akcent, StylOkien.TekstPomocniczy)
            Dim m = _bokIkony * 0.24F
            Dim x0 = prost.Left + m
            Dim y0 = prost.Top + m
            Dim w = prost.Width - m * 2.0F
            Dim h = prost.Height - m * 2.0F

            Using pioro As New Pen(kolorIkony, 1.6F) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round}
                If _ikona = RodzajIkonyKarty.Mapa Then
                    ' Złożona trzyczęściowa mapa z linią trasy
                    Dim x1 = x0 + w * 0.33F
                    Dim x2 = x0 + w * 0.67F
                    Dim x3 = x0 + w
                    Dim u = h * 0.14F
                    Dim mapa As PointF() = {
                        New PointF(x0, y0 + u),
                        New PointF(x1, y0),
                        New PointF(x2, y0 + u),
                        New PointF(x3, y0),
                        New PointF(x3, y0 + h - u),
                        New PointF(x2, y0 + h),
                        New PointF(x1, y0 + h - u),
                        New PointF(x0, y0 + h)
                    }
                    g.DrawPolygon(pioro, mapa)
                    g.DrawLine(pioro, x1, y0, x1, y0 + h - u)
                    g.DrawLine(pioro, x2, y0 + u, x2, y0 + h)
                Else
                    ' Trzy nałożone warstwy kartograficzne
                    Dim cx = prost.Left + prost.Width * 0.5F
                    Dim rx = w * 0.48F
                    Dim ry = h * 0.2F
                    Dim yGorny = y0 + h * 0.25F
                    Dim gorny As PointF() = {
                        New PointF(cx, yGorny - ry),
                        New PointF(cx + rx, yGorny),
                        New PointF(cx, yGorny + ry),
                        New PointF(cx - rx, yGorny)
                    }
                    g.DrawPolygon(pioro, gorny)

                    Dim dy1 = h * 0.26F
                    g.DrawLines(pioro, {New PointF(cx - rx, yGorny + dy1), New PointF(cx, yGorny + ry + dy1), New PointF(cx + rx, yGorny + dy1)})
                    Dim dy2 = h * 0.52F
                    g.DrawLines(pioro, {New PointF(cx - rx, yGorny + dy2), New PointF(cx, yGorny + ry + dy2), New PointF(cx + rx, yGorny + dy2)})
                End If
            End Using
        End Sub

        Private Sub RysujTeksty(g As Graphics)
            Const FlagiLinii = TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine Or TextFormatFlags.NoPadding
            Const FlagiZawijania = TextFormatFlags.NoPrefix Or TextFormatFlags.WordBreak Or TextFormatFlags.NoPadding

            Dim y = _padY
            Dim kolorTytulu = If(_zalecany, StylOkien.TekstNaglowka, StylOkien.TekstGlowny)
            TextRenderer.DrawText(g, _tytul, _czcionkaTytulu, New Rectangle(_xTekstu, y, _szerTekstu, _hTytul), kolorTytulu, FlagiLinii)

            If Not String.IsNullOrEmpty(_etykieta) Then
                Dim rozmTytulu = TextRenderer.MeasureText(g, _tytul, _czcionkaTytulu, Size.Empty, FlagiLinii)
                Dim rozmEtykiety = TextRenderer.MeasureText(g, _etykieta, _czcionkaEtykiety, Size.Empty, FlagiLinii)
                Dim padEtykietyX = Math.Max(7, _h \ 2)
                Dim padEtykietyY = Math.Max(2, _h \ 6)
                Dim szerEtykiety = rozmEtykiety.Width + padEtykietyX * 2
                Dim wysEtykiety = rozmEtykiety.Height + padEtykietyY * 2
                Dim xEtykiety = _xTekstu + rozmTytulu.Width + Math.Max(8, _h \ 2)
                If xEtykiety + szerEtykiety <= _xTekstu + _szerTekstu Then
                    Dim yEtykiety = y + (_hTytul - wysEtykiety) \ 2
                    Dim prostEtykiety As New RectangleF(xEtykiety, yEtykiety, szerEtykiety, wysEtykiety)
                    Using sciezka = UtworzZaokraglonaSciezke(prostEtykiety, wysEtykiety / 2.0F),
                          pedzel As New SolidBrush(StylOkien.InfoTlo),
                          pioro As New Pen(Color.FromArgb(189, 212, 235), 1.0F)
                        g.FillPath(pedzel, sciezka)
                        g.DrawPath(pioro, sciezka)
                    End Using
                    TextRenderer.DrawText(g, _etykieta, _czcionkaEtykiety,
                                          New Rectangle(xEtykiety + padEtykietyX, yEtykiety + padEtykietyY, rozmEtykiety.Width, rozmEtykiety.Height),
                                          StylOkien.Akcent, FlagiLinii)
                End If
            End If

            y += _hTytul + _odstepPoTytule
            TextRenderer.DrawText(g, _wierszGlowny, _czcionkaGlowna, New Rectangle(_xTekstu, y, _szerTekstu, _hGlowny), StylOkien.TekstGlowny, FlagiZawijania)

            y += _hGlowny + _odstepMiedzyWierszami
            TextRenderer.DrawText(g, _wierszOpisowy, _czcionkaOpisu, New Rectangle(_xTekstu, y, _szerTekstu, _hOpis), StylOkien.TekstPomocniczy, FlagiZawijania)
        End Sub

        Private Sub RysujStrzalke(g As Graphics)
            Dim kolor = If(_zalecany OrElse _najechany, StylOkien.Akcent, StylOkien.TekstPomocniczy)
            Dim xSrodek = Width - _padX - _szerStrzalki \ 3
            Dim ySrodek = Height / 2.0F
            Dim rozm = Math.Max(5.0F, _h * 0.35F)

            Using pioro As New Pen(kolor, 1.8F) With {
                .StartCap = LineCap.Round,
                .EndCap = LineCap.Round,
                .LineJoin = LineJoin.Round
            }
                g.DrawLines(pioro, {
                    New PointF(xSrodek - rozm * 0.4F, ySrodek - rozm),
                    New PointF(xSrodek + rozm * 0.5F, ySrodek),
                    New PointF(xSrodek - rozm * 0.4F, ySrodek + rozm)
                })
            End Using
        End Sub

        Private Shared Function UtworzZaokraglonaSciezke(prost As RectangleF, promien As Single) As GraphicsPath
            Dim d = promien * 2.0F
            Dim sciezka As New GraphicsPath()
            sciezka.AddArc(prost.Left, prost.Top, d, d, 180, 90)
            sciezka.AddArc(prost.Right - d, prost.Top, d, d, 270, 90)
            sciezka.AddArc(prost.Right - d, prost.Bottom - d, d, d, 0, 90)
            sciezka.AddArc(prost.Left, prost.Bottom - d, d, d, 90, 90)
            sciezka.CloseFigure()
            Return sciezka
        End Function

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then
                _czcionkaTytulu.Dispose()
                _czcionkaEtykiety.Dispose()
                _czcionkaGlowna.Dispose()
                _czcionkaOpisu.Dispose()
            End If
            MyBase.Dispose(disposing)
        End Sub

    End Class

End Class
