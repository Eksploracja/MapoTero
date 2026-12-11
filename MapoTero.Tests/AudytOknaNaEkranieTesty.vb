'Copyright (C) <2015-2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Audyt: czy okna programu mieszczą się na ekranie laptopa, czy po zmniejszeniu do ekranu (tak jak robi to
''' OknaNaEkranie w programie) da się przewinąć do wszystkich elementów i czy elementy nie są ucięte ani zasłonięte.
''' Sprawdzany jest rzeczywisty ekran komputera (obszar roboczy bez paska zadań) przy bieżącym skalowaniu.
''' Okna powstają wyłącznie na ukrytym pulpicie (bez niego test kończy się błędem, żeby nie otwierać okien u autora).
''' Raport: %TEMP%\audyt\okna_na_ekranie.txt, zrzuty: %TEMP%\audyt\okna_na_ekranie\.
''' Uruchamianie: MAPOTERO_AUDYT_EKRAN=1 (nie MAPOTERO_AUDYT, które wyłącza ukryty pulpit) i filtr "FullyQualifiedName~AudytOknaNaEkranie" (osobno, przed innymi oknami w procesie).
''' </summary>
<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class AudytOknaNaEkranieTesty

    Private ReadOnly _raport As New StringBuilder()
    Private _okno As String = ""
    Private _liczba As Integer

    Private Structure Wariant
        Public Skala As Double
        Public Ekran As Size
        Public Opis As String
    End Structure

    'Windows nie pozwala oknu być większym od rzeczywistego ekranu (na ukrytym pulpicie też), więc udawanie ekranu
    '1920x1080 przy 125/150 % na laptopie 1366x768 dawało przekłamane wyniki - sprawdzany jest rzeczywisty obszar roboczy.
    Private Shared ReadOnly Warianty As Wariant() = {
        New Wariant With {.Skala = 1.0, .Ekran = Screen.PrimaryScreen.WorkingArea.Size,
                          .Opis = $"{Screen.PrimaryScreen.Bounds.Width}x{Screen.PrimaryScreen.Bounds.Height}"}}

    Private Sub Zglos(tekst As String)
        _raport.AppendLine($"[{_okno}] {tekst}")
        _liczba += 1
    End Sub

    Private Shared Function Nazwa(c As Control) As String
        Dim t = If(c.Text, "").Replace(vbCr, " ").Replace(vbLf, " ")
        If t.Length > 35 Then t = t.Substring(0, 35) & "…"
        Return $"{c.GetType().Name} {c.Name} '{t}'"
    End Function

    Private Shared Sub Pompuj(ms As Integer)
        Dim koniec = Environment.TickCount64 + ms
        Do
            Application.DoEvents()
            Threading.Thread.Sleep(10)
        Loop While Environment.TickCount64 < koniec
    End Sub

    Private Shared Function Przewija(c As Control) As Boolean
        Return TypeOf c Is ScrollableControl AndAlso DirectCast(c, ScrollableControl).AutoScroll
    End Function

    ''' <summary>Kontrolki, które same rysują zawartość z własnym przewijaniem - ich dzieci nie sprawdzamy.</summary>
    Private Shared Function BezDzieci(c As Control) As Boolean
        Return TypeOf c Is NumericUpDown OrElse TypeOf c Is DataGridView OrElse TypeOf c Is ToolStrip OrElse
               TypeOf c Is WebBrowser OrElse TypeOf c Is PropertyGrid OrElse
               c.GetType().FullName.StartsWith("GMap", StringComparison.Ordinal)
    End Function

    Private Sub SprawdzKontener(rodzic As Control)
        Dim widoczne = rodzic.Controls.Cast(Of Control)().Where(Function(c) c.Visible AndAlso c.Width > 0 AndAlso c.Height > 0).ToList()
        Dim obszar = rodzic.ClientRectangle
        Dim maPasek = Przewija(rodzic)
        Dim sr = TryCast(rodzic, ScrollableControl)
        For Each c In widoczne
            If TypeOf rodzic Is ToolStrip OrElse TypeOf rodzic Is TabControl Then Exit For
            Dim wystaje = c.Right > obszar.Right + 2 OrElse c.Bottom > obszar.Bottom + 2 OrElse c.Left < -2 OrElse c.Top < -2
            If Not wystaje Then Continue For
            If Not maPasek Then
                Zglos($"UCIĘTE (brak przewijania): {Nazwa(c)} {c.Bounds} w {Nazwa(rodzic)} o rozmiarze {obszar.Size}")
            ElseIf c.Left < -2 - Math.Abs(sr.AutoScrollPosition.X) OrElse c.Top < -2 - Math.Abs(sr.AutoScrollPosition.Y) Then
                'element przesunięty kotwicą nad górną/lewą krawędź - przewijanie do niego nie sięga
                Zglos($"NIEDOSTĘPNE (nad krawędzią obszaru przewijania): {Nazwa(c)} {c.Bounds} w {Nazwa(rodzic)}")
            ElseIf (c.Bottom > obszar.Bottom + 2 AndAlso Not sr.VerticalScroll.Visible) OrElse
                   (c.Right > obszar.Right + 2 AndAlso Not sr.HorizontalScroll.Visible) Then
                Zglos($"BRAK PASKA PRZEWIJANIA mimo wystającej zawartości: {Nazwa(c)} {c.Bounds} w {Nazwa(rodzic)} {obszar.Size}")
            End If
        Next
        SprawdzNakladanie(widoczne)
        For Each c In widoczne
            SprawdzTekst(c)
            If BezDzieci(c) Then Continue For
            If TypeOf c Is TabControl Then
                Dim tc = DirectCast(c, TabControl)
                Dim poprzednia = tc.SelectedTab
                For Each s As TabPage In tc.TabPages
                    tc.SelectedTab = s
                    Application.DoEvents()
                    Dim zapamietane = _okno
                    _okno &= " / zakładka " & s.Text
                    SprawdzKontener(s)
                    _okno = zapamietane
                Next
                tc.SelectedTab = poprzednia
            ElseIf c.HasChildren Then
                SprawdzKontener(c)
            End If
        Next
    End Sub

    ''' <summary>Sąsiednie kontrolki nachodzące na siebie; kontener z przodu zasłania kontrolkę za sobą.</summary>
    Private Sub SprawdzNakladanie(widoczne As List(Of Control))
        Dim lista = widoczne.Where(Function(c) c.Dock = DockStyle.None).ToList()
        For i = 0 To lista.Count - 1
            For j = i + 1 To lista.Count - 1
                Dim a = lista(i), b = lista(j) 'a jest wyżej w kolejności Z (z przodu)
                Dim r = Rectangle.Intersect(a.Bounds, b.Bounds)
                If r.Width <= 3 OrElse r.Height <= 3 Then Continue For
                Dim aTlo = TypeOf a Is Panel OrElse TypeOf a Is PictureBox OrElse TypeOf a Is GroupBox OrElse TypeOf a Is TabControl
                Dim bTlo = TypeOf b Is Panel OrElse TypeOf b Is PictureBox OrElse TypeOf b Is GroupBox OrElse TypeOf b Is TabControl
                If r = b.Bounds AndAlso bTlo Then Continue For 'b w całości pod a - bywa celowym tłem
                If aTlo AndAlso bTlo Then
                    If r.Width > 8 AndAlso r.Height > 8 Then Zglos($"nakładają się kontenery: {Nazwa(a)} i {Nazwa(b)} ({r.Width}x{r.Height} px)")
                ElseIf aTlo Then
                    Zglos($"ZASŁONIĘTE: {Nazwa(b)} pod {Nazwa(a)} ({r.Width}x{r.Height} px)")
                ElseIf bTlo Then
                    If r <> a.Bounds Then Zglos($"wystaje poza tło: {Nazwa(a)} częściowo na {Nazwa(b)} ({r.Width}x{r.Height} px)")
                Else
                    Zglos($"nakładają się: {Nazwa(a)} i {Nazwa(b)} ({r.Width}x{r.Height} px)")
                End If
            Next
        Next
    End Sub

    Private Sub SprawdzTekst(c As Control)
        Dim tekst = c.Text
        If String.IsNullOrWhiteSpace(tekst) Then Return
        Dim szer As Integer, wys As Integer, zawija As Boolean
        If TypeOf c Is Label Then
            Dim l = DirectCast(c, Label)
            If l.AutoSize Then
                'etykieta AutoSize nie ucina tekstu sama, ale może wyjść poza rodzica - to łapie SprawdzKontener
                Return
            End If
            szer = l.ClientSize.Width - l.Padding.Horizontal : wys = l.ClientSize.Height - l.Padding.Vertical : zawija = True
        ElseIf TypeOf c Is Button Then
            If DirectCast(c, Button).Image IsNot Nothing AndAlso tekst.Length <= 2 Then Return
            szer = c.Width - 8 : wys = c.Height - 4 : zawija = True
        ElseIf TypeOf c Is CheckBox OrElse TypeOf c Is RadioButton Then
            If DirectCast(c, ButtonBase).AutoSize Then Return
            szer = c.Width - 18 : wys = c.Height : zawija = True
        ElseIf TypeOf c Is GroupBox Then
            szer = c.Width - 14 : wys = c.Font.Height + 4 : zawija = False
        Else
            Return
        End If
        If szer <= 0 OrElse wys <= 0 Then Return
        Dim flagi = TextFormatFlags.NoPrefix Or If(zawija, TextFormatFlags.WordBreak, TextFormatFlags.SingleLine)
        Dim potrzebny = TextRenderer.MeasureText(tekst, c.Font, New Size(szer, Integer.MaxValue), flagi)
        Dim najdluzsze = tekst.Split({" "c, vbLf(0), vbCr(0)}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(s) TextRenderer.MeasureText(s, c.Font, Size.Empty, TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine).Width).DefaultIfEmpty(0).Max()
        If potrzebny.Height > wys + 2 OrElse najdluzsze > szer + 2 OrElse (Not zawija AndAlso potrzebny.Width > szer + 2) Then
            Zglos($"ucięty tekst: {Nazwa(c)} potrzeba {Math.Max(potrzebny.Width, najdluzsze)}x{potrzebny.Height}, jest {szer}x{wys}")
        End If
    End Sub

    Private Shared Sub JawneCzcionki(rodzic As Control, wynik As List(Of Tuple(Of Control, Font)))
        For Each c As Control In rodzic.Controls
            If Not c.Font.Equals(rodzic.Font) Then wynik.Add(Tuple.Create(c, c.Font))
            JawneCzcionki(c, wynik)
        Next
    End Sub

    Private Shared Sub Skaluj(f As Form, skala As Double)
        If skala = 1.0 Then Return
        Dim jawne As New List(Of Tuple(Of Control, Font))()
        JawneCzcionki(f, jawne)
        Dim przed = f.ClientSize
        f.Font = New Font(f.Font.FontFamily, CSng(f.Font.Size * skala), f.Font.Style)
        For Each j In jawne
            j.Item1.Font = New Font(j.Item2.FontFamily, CSng(j.Item2.Size * skala), j.Item2.Style)
        Next
        If f.ClientSize = przed Then f.Scale(New SizeF(CSng(skala), CSng(skala)))
    End Sub

    ''' <summary>Dopasowanie do ekranu jak OknaNaEkranie.DopasujDoEkranu (zmniejszenie tylko okien o zmiennym rozmiarze).</summary>
    Private Sub DopasujISprawdz(f As Form, w As Wariant, plik As String)
        Dim ekr = w.Ekran
        Dim zmienny = f.FormBorderStyle = FormBorderStyle.Sizable OrElse f.FormBorderStyle = FormBorderStyle.SizableToolWindow
        If f.WindowState = FormWindowState.Maximized Then f.WindowState = FormWindowState.Normal
        Dim pierwotny = f.Size
        If f.Width > ekr.Width OrElse f.Height > ekr.Height Then
            If Not zmienny Then
                Zglos($"OKNO WIĘKSZE OD EKRANU i bez zmiany rozmiaru: {f.Width}x{f.Height} > {ekr.Width}x{ekr.Height}")
            Else
                Dim min = f.MinimumSize
                If min.Width > ekr.Width OrElse min.Height > ekr.Height Then
                    Zglos($"ROZMIAR MINIMALNY {min.Width}x{min.Height} większy od ekranu {ekr.Width}x{ekr.Height}")
                End If
                f.Size = New Size(Math.Min(f.Width, ekr.Width), Math.Min(f.Height, ekr.Height))
                Pompuj(150)
                _raport.AppendLine($"[{_okno}] (info) zmniejszone z {pierwotny.Width}x{pierwotny.Height} do {f.Width}x{f.Height}")
            End If
        End If
        SprawdzKontener(f)
        Dim folder = Path.Combine(Path.GetTempPath(), "audyt", "okna_na_ekranie")
        Directory.CreateDirectory(folder)
        Try
            Using bmp As New Bitmap(Math.Max(1, f.Width), Math.Max(1, f.Height))
                f.DrawToBitmap(bmp, New Rectangle(Point.Empty, f.Size))
                bmp.Save(Path.Combine(folder, plik & ".png"), Imaging.ImageFormat.Png)
            End Using
        Catch ex As Exception
            _raport.AppendLine($"[{_okno}] (info) brak zrzutu: {ex.Message}")
        End Try
    End Sub

    Private Sub Zbadaj(nazwa As String, utworz As Func(Of Form), wlasciciel As Form)
        For Each w In Warianty
            _okno = $"{nazwa} {w.Opis}"
            Dim f As Form = Nothing
            Try
                f = utworz()
                Skaluj(f, w.Skala)
                f.StartPosition = FormStartPosition.Manual
                f.Location = Point.Empty
                OknoTestowe.Pokaz(f)
                Pompuj(400)
                DopasujISprawdz(f, w, $"{nazwa}_{w.Skala * 100:0}")
            Catch ex As Exception
                Zglos($"WYJĄTEK: {ex.GetType().Name}: {ex.Message}")
            Finally
                If f IsNot Nothing AndAlso Not f.IsDisposed Then
                    Try : f.Close() : f.Dispose() : Catch : End Try
                End If
            End Try
        Next
    End Sub

    Private Sub ZbadajKreator(glowne As Global.MapoTero.Form1)
        For Each w In Warianty
            Dim k As Global.MapoTero.FormKreatorMapy = Nothing
            Try
                k = New Global.MapoTero.FormKreatorMapy(glowne)
                Skaluj(k, w.Skala)
                k.StartPosition = FormStartPosition.Manual
                k.Location = Point.Empty
                OknoTestowe.Pokaz(k)
                Pompuj(1200)
                Dim dalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                For krok = 1 To 4
                    _okno = $"FormKreatorMapy krok {krok} {w.Opis}"
                    If krok = 2 Then
                        DopasujISprawdz(k, w, $"FormKreatorMapy_k2_{w.Skala * 100:0}")
                        OknoTestowe.PotwierdzObszarKreatora(k) : Pompuj(600)
                    ElseIf krok = 4 Then
                        DopasujISprawdz(k, w, $"FormKreatorMapy_k4_{w.Skala * 100:0}")
                        OknoTestowe.RozwinOpcjeZapisuKreatora(k) : Pompuj(600)
                        _okno = $"FormKreatorMapy krok 4 rozwinięte opcje {w.Opis}"
                        DopasujISprawdz(k, w, $"FormKreatorMapy_k4r_{w.Skala * 100:0}")
                    Else
                        DopasujISprawdz(k, w, $"FormKreatorMapy_k{krok}_{w.Skala * 100:0}")
                    End If
                    If krok < 4 Then dalej.PerformClick() : Pompuj(1200)
                Next
            Catch ex As Exception
                Zglos($"WYJĄTEK: {ex.GetType().Name}: {ex.Message}")
            Finally
                If k IsNot Nothing AndAlso Not k.IsDisposed Then
                    Try : k.Close() : k.Dispose() : Catch : End Try
                End If
            End Try
        Next
    End Sub

    <FaktAudytuEkranu>
    Public Sub OknaMieszczaSieNaEkranieLaptopa()
        Try
            'czcionka domyślna programu (ApplicationEvents.vb) - przed pierwszym oknem w procesie
            Application.SetDefaultFont(New Font("Microsoft Sans Serif", 8.25!, FontStyle.Regular, GraphicsUnit.Point))
        Catch ex As InvalidOperationException
            _raport.AppendLine("UWAGA: czcionka domyślna nie ustawiona (okno utworzone wcześniej) - okna mogą być większe niż w programie")
        End Try
        Dim sesja = Path.Combine(Path.GetTempPath(), "audyt", "sesja_okna")
        Directory.CreateDirectory(sesja)
        OknoTestowe.WykonywajNaSta(
            Sub()
                Assert.True(OknoTestowe.UkrytyPulpitAktywny, "Brak ukrytego pulpitu - przerywam, żeby nie otwierać okien na pulpicie: " & OknoTestowe.StanWatku)
                Dim zasieg As New Zasieg(487000, 637000, 487512, 637512)
                Using glowne As New Global.MapoTero.Form1()
                    OknoTestowe.Pokaz(glowne)
                    Pompuj(1500)
                    Dim okna As New List(Of Tuple(Of String, Func(Of Form)))() From {
                        Tuple.Create(Of String, Func(Of Form))("Form2_Ustawienia", Function() New Global.MapoTero.Form2()),
                        Tuple.Create(Of String, Func(Of Form))("FormEksport", Function() New Global.MapoTero.FormEksport()),
                        Tuple.Create(Of String, Func(Of Form))("FormEksportCad", Function() New Global.MapoTero.FormEksportCad()),
                        Tuple.Create(Of String, Func(Of Form))("FormZaawansowanyMbtiles", Function() New Global.MapoTero.FormZaawansowanyMbtiles()),
                        Tuple.Create(Of String, Func(Of Form))("FormPomocMbtiles", Function() New Global.MapoTero.FormPomocMbtiles()),
                        Tuple.Create(Of String, Func(Of Form))("FormDodajSerwer", Function() New Global.MapoTero.FormDodajSerwer()),
                        Tuple.Create(Of String, Func(Of Form))("FormKonwerterMapy", Function() New Global.MapoTero.FormKonwerterMapy()),
                        Tuple.Create(Of String, Func(Of Form))("FormKorektaFolderu", Function() New Global.MapoTero.FormKorektaFolderu()),
                        Tuple.Create(Of String, Func(Of Form))("FormKorytarz", Function() New Global.MapoTero.FormKorytarz(New Korytarz())),
                        Tuple.Create(Of String, Func(Of Form))("FormProfilNmt", Function() New Global.MapoTero.FormProfilNmt()),
                        Tuple.Create(Of String, Func(Of Form))("FormPodgladMip", Function() New Global.MapoTero.FormPodgladMip(New OpcjeKorekcjiMip())),
                        Tuple.Create(Of String, Func(Of Form))("FormSzukajDzialki", Function() New Global.MapoTero.FormSzukajDzialki()),
                        Tuple.Create(Of String, Func(Of Form))("AboutBox1", Function() New Global.MapoTero.AboutBox1()),
                        Tuple.Create(Of String, Func(Of Form))("Instrukcja_Obslugi", Function() New Global.MapoTero.Instrukcja_Obslugi()),
                        Tuple.Create(Of String, Func(Of Form))("FormZasiegXY", Function() New Global.MapoTero.FormZasiegXY()),
                        Tuple.Create(Of String, Func(Of Form))("FormAtlasPdf", Function() New Global.MapoTero.FormAtlasPdf(sesja & "\")),
                        Tuple.Create(Of String, Func(Of Form))("FormOrtoArchiwalne", Function() New Global.MapoTero.FormOrtoArchiwalne(zasieg, "obszar testowy", 5)),
                        Tuple.Create(Of String, Func(Of Form))("FormWarstwyAtlasu", Function() New Global.MapoTero.FormWarstwyAtlasu(New List(Of Global.MapoTero.WarstwaAtlasu)())),
                        Tuple.Create(Of String, Func(Of Form))("FormKopiujNaGarmina", Function() New Global.MapoTero.FormKopiujNaGarmina(Path.Combine(sesja, "_01_01.png"))),
                        Tuple.Create(Of String, Func(Of Form))("FormSiatkaKilometrowa", Function() New Global.MapoTero.FormSiatkaKilometrowa(UkladWspolrzednych.ZKodu(2180), zasieg, New ParametrySiatkiKilometrowej(), True, Nothing)),
                        Tuple.Create(Of String, Func(Of Form))("FormPasekZaznaczania", Function() New Global.MapoTero.FormPasekZaznaczania(glowne, Nothing, Nothing, True)),
                        Tuple.Create(Of String, Func(Of Form))("FormPodgladWarstwy", Function() New Global.MapoTero.FormPodgladWarstwy()),
                        Tuple.Create(Of String, Func(Of Form))("FormWyborStartu", Function() New Global.MapoTero.FormWyborStartu()),
                        Tuple.Create(Of String, Func(Of Form))("FormWybierzDodatkowaWarstwe", Function() New Global.MapoTero.FormWybierzDodatkowaWarstwe(New Dictionary(Of String, PlikWarstw)()))}
                    For Each o In okna
                        Zbadaj(o.Item1, o.Item2, glowne)
                    Next
                    ZbadajKreator(glowne)
                    glowne.Hide()
                End Using
                Zbadaj("Form1", Function() New Global.MapoTero.Form1(), Nothing)
            End Sub)
        Dim plik = Path.Combine(Path.GetTempPath(), "audyt", "okna_na_ekranie.txt")
        File.WriteAllText(plik, $"Zgłoszeń: {_liczba}{vbCrLf}{_raport}", Encoding.UTF8)
    End Sub

End Class

''' <summary>Audyt okien na ekranie - tylko na żądanie (MAPOTERO_AUDYT_EKRAN=1); w odróżnieniu od FaktAudytu działa na ukrytym pulpicie.</summary>
Public NotInheritable Class FaktAudytuEkranuAttribute
    Inherits FactAttribute
    Public Sub New()
        If Environment.GetEnvironmentVariable("MAPOTERO_AUDYT_EKRAN") <> "1" Then
            Skip = "Audyt okien na ekranie - uruchom z MAPOTERO_AUDYT_EKRAN=1"
        End If
    End Sub
End Class
