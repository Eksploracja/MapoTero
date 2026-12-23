'Tymczasowy test audytu (2026-12-04): zrzuty i pomiary prawdziwych okien programu na ukrytym pulpicie.
'Uruchamianie: MAPOTERO_ZRZUTY=1, --filter "FullyQualifiedName~AudytZrzutyOkien". Wynik: %TEMP%\audyt\zrzuty\.

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

Public NotInheritable Class FaktZrzutowAttribute
    Inherits FactAttribute
    Public Sub New()
        If Environment.GetEnvironmentVariable("MAPOTERO_ZRZUTY") <> "1" Then Skip = "MAPOTERO_ZRZUTY=1"
    End Sub
End Class

<Trait("Kategoria", "Audyt")>
Public Class AudytZrzutyOkienTesty

    <DllImport("user32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function CreateDesktop(n As String, d As IntPtr, m As IntPtr, f As UInteger, a As UInteger, s As IntPtr) As IntPtr
    End Function
    <DllImport("user32.dll", SetLastError:=True)> Private Shared Function SetThreadDesktop(h As IntPtr) As Boolean
    End Function
    <DllImport("ole32.dll")> Private Shared Sub CoUninitialize()
    End Sub
    <DllImport("ole32.dll")> Private Shared Function OleInitialize(r As IntPtr) As Integer
    End Function
    Private Delegate Function EnumProc(hWnd As IntPtr, lParam As IntPtr) As Boolean
    <DllImport("user32.dll")> Private Shared Function EnumThreadWindows(id As Integer, cb As EnumProc, l As IntPtr) As Boolean
    End Function
    <DllImport("kernel32.dll")> Private Shared Function GetCurrentThreadId() As Integer
    End Function
    <DllImport("user32.dll", CharSet:=CharSet.Unicode)> Private Shared Function GetClassName(h As IntPtr, s As StringBuilder, n As Integer) As Integer
    End Function
    <DllImport("user32.dll", CharSet:=CharSet.Unicode)> Private Shared Function GetWindowText(h As IntPtr, s As StringBuilder, n As Integer) As Integer
    End Function
    <DllImport("user32.dll")> Private Shared Function IsWindowVisible(h As IntPtr) As Boolean
    End Function
    <DllImport("user32.dll")> Private Shared Function GetDlgItem(h As IntPtr, id As Integer) As IntPtr
    End Function
    <DllImport("user32.dll", CharSet:=CharSet.Unicode)> Private Shared Function GetDlgItemText(h As IntPtr, id As Integer, s As StringBuilder, n As Integer) As Integer
    End Function
    <DllImport("user32.dll")> Private Shared Function PostMessage(h As IntPtr, msg As Integer, w As IntPtr, l As IntPtr) As Boolean
    End Function
    <DllImport("user32.dll")> Private Shared Function SendMessage(h As IntPtr, msg As Integer, w As IntPtr, l As IntPtr) As IntPtr
    End Function

    Private Const EKRAN_W As Integer = 1366
    Private Const EKRAN_H As Integer = 738 'obszar roboczy laptopa autora (100 % DPI, pasek zadań 30 px)

    Private ReadOnly _r As New StringBuilder()
    Private ReadOnly _folder As String = Path.Combine(Path.GetTempPath(), "audyt", "zrzuty")
    Private _nr As Integer
    Private _akcja As String = ""
    Private ReadOnly _znane As New HashSet(Of Form)()
    Private ReadOnly _czekaj As New Dictionary(Of Form, Integer)()
    Private ReadOnly _zamkniete As New HashSet(Of IntPtr)()
    Private _okno As String = ""

    'dziennik na bieżąco: gdy okno zatrzyma test, ostatni wpis wskazuje, które
    Private Sub Postep(t As String)
        Directory.CreateDirectory(_folder)
        File.AppendAllText(Path.Combine(_folder, "postep.txt"), $"{Date.Now:HH:mm:ss} {t}{Environment.NewLine}")
    End Sub

    Private Sub Zglos(t As String)
        _r.AppendLine("   - " & t)
    End Sub

    Private Shared Function Nazwa(c As Control) As String
        Dim t = If(c.Text, "").Replace(vbCr, " ").Replace(vbLf, " ")
        If t.Length > 45 Then t = t.Substring(0, 45) & "…"
        Return $"{c.GetType().Name} {c.Name} '{t}'"
    End Function

    Private Sub SprawdzTekst(c As Control)
        Dim tekst = c.Text
        If String.IsNullOrWhiteSpace(tekst) Then Return
        Dim szer As Integer, wys As Integer, zawija As Boolean
        If TypeOf c Is LinkLabel OrElse TypeOf c Is Label Then
            Dim l = DirectCast(c, Label)
            If l.AutoSize Then Return
            szer = l.ClientSize.Width - l.Padding.Horizontal : wys = l.ClientSize.Height - l.Padding.Vertical : zawija = True
        ElseIf TypeOf c Is Button Then
            If DirectCast(c, Button).AutoSize Then Return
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
        Dim najdl = tekst.Split({" "c, vbLf(0), vbCr(0)}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(s) TextRenderer.MeasureText(s, c.Font, Size.Empty, TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine).Width).DefaultIfEmpty(0).Max()
        If potrzebny.Height > wys + 2 OrElse najdl > szer + 2 OrElse (Not zawija AndAlso potrzebny.Width > szer + 2) Then
            Zglos($"UCIĘTY TEKST: {Nazwa(c)} potrzeba {Math.Max(potrzebny.Width, najdl)}x{potrzebny.Height}, jest {szer}x{wys}")
        End If
    End Sub

    Private Sub SprawdzKontrolki(rodzic As Control)
        Dim widoczne = rodzic.Controls.Cast(Of Control)().Where(Function(c) c.Visible).ToList()
        Dim obszar = rodzic.ClientRectangle
        Dim przewijany = TypeOf rodzic Is ScrollableControl AndAlso DirectCast(rodzic, ScrollableControl).AutoScroll
        For Each c In widoczne
            If Not przewijany AndAlso Not TypeOf rodzic Is ToolStrip AndAlso Not TypeOf rodzic Is FlowLayoutPanel AndAlso c.Dock = DockStyle.None AndAlso
               (c.Right > obszar.Right + 2 OrElse c.Bottom > obszar.Bottom + 2 OrElse c.Left < -2 OrElse c.Top < -2) Then
                Zglos($"POZA RODZICEM {Nazwa(rodzic)}: {Nazwa(c)} {c.Bounds} w {obszar.Size}")
            End If
            SprawdzTekst(c)
        Next
        Dim lista = widoczne.Where(Function(c) c.Dock = DockStyle.None AndAlso Not TypeOf c Is Panel AndAlso Not TypeOf c Is PictureBox AndAlso
                                                Not TypeOf c Is TabControl AndAlso c.Width > 0 AndAlso c.Height > 0).ToList()
        For i = 0 To lista.Count - 1
            For j = i + 1 To lista.Count - 1
                Dim r = Rectangle.Intersect(lista(i).Bounds, lista(j).Bounds)
                If r.Width > 3 AndAlso r.Height > 3 Then Zglos($"NAKŁADAJĄ SIĘ: {Nazwa(lista(i))} i {Nazwa(lista(j))} ({r.Width}x{r.Height})")
            Next
        Next
        For Each c In widoczne
            If c.HasChildren AndAlso Not TypeOf c Is NumericUpDown AndAlso Not TypeOf c Is ComboBox Then SprawdzKontrolki(c)
        Next
    End Sub

    Private Shared Iterator Function Wszystkie(rodzic As Control) As IEnumerable(Of Control)
        For Each c As Control In rodzic.Controls
            Yield c
            For Each d In Wszystkie(c)
                Yield d
            Next
        Next
    End Function

    ''' <summary>Opis okna, sprawdzenie układu i zrzut PNG.</summary>
    Private Sub Opisz(f As Form, etykieta As String)
        _nr += 1
        Dim plik = $"{_nr:00}_{Regex.Replace(etykieta, "[^\w]+", "_")}.png"
        _r.AppendLine()
        _r.AppendLine($"### {_nr:00} {etykieta}  [{f.GetType().Name}] '{f.Text}'  plik {plik}")
        _r.AppendLine($"   rozmiar {f.Width}x{f.Height}, obszar {f.ClientSize.Width}x{f.ClientSize.Height}, min {f.MinimumSize.Width}x{f.MinimumSize.Height}, " &
                      $"ramka {f.FormBorderStyle}, AutoScale {f.AutoScaleMode} {f.AutoScaleDimensions}, czcionka {f.Font.Name} {f.Font.SizeInPoints}pt, " &
                      $"Accept={If(TryCast(f.AcceptButton, Control)?.Name, "-")}, Cancel={If(TryCast(f.CancelButton, Control)?.Name, "-")}, położenie {f.Location}")
        If f.Width > EKRAN_W OrElse f.Height > EKRAN_H Then Zglos($"!! OKNO WIĘKSZE OD OBSZARU ROBOCZEGO {EKRAN_W}x{EKRAN_H}")
        If f.Top + f.Height > EKRAN_H OrElse f.Top < 0 Then Zglos($"!! dolna krawędź okna na y={f.Top + f.Height} (obszar roboczy do {EKRAN_H})")
        'przyciski, których dolna krawędź wypada poza obszar roboczy przy bieżącym położeniu okna
        For Each b In Wszystkie(f).OfType(Of Button)().Where(Function(x) x.Visible)
            Dim dol = f.PointToScreen(New Point(0, 0)).Y + b.Parent.PointToScreen(b.Location).Y - f.PointToScreen(New Point(0, 0)).Y + b.Height
            Dim dolEkran = b.Parent.PointToScreen(New Point(b.Left, b.Bottom)).Y
            If dolEkran > EKRAN_H Then Zglos($"!! PRZYCISK POZA OBSZAREM ROBOCZYM: {Nazwa(b)} dół na y={dolEkran}")
        Next
        Dim zAmp = Wszystkie(f).Where(Function(c) (TypeOf c Is ButtonBase OrElse TypeOf c Is Label) AndAlso If(c.Text, "").Contains("&")).Count()
        Dim przyciskow = Wszystkie(f).OfType(Of ButtonBase)().Count()
        _r.AppendLine($"   skróty Alt (&): {zAmp} kontrolek z & na {przyciskow} przycisków/pól wyboru")
        Try
            SprawdzKontrolki(f)
        Catch ex As Exception
            Zglos("wyjątek przy sprawdzaniu: " & ex.Message)
        End Try
        Try
            Directory.CreateDirectory(_folder)
            Using bmp As New Bitmap(Math.Max(1, f.Width), Math.Max(1, f.Height))
                f.DrawToBitmap(bmp, New Rectangle(Point.Empty, f.Size))
                bmp.Save(Path.Combine(_folder, plik), Imaging.ImageFormat.Png)
            End Using
        Catch ex As Exception
            Zglos("zrzut nieudany: " & ex.Message)
        End Try
    End Sub

    ''' <summary>Strażnik: zapisuje i zamyka komunikaty Windows; okna programu otwarte przez akcję opisuje i zamyka.</summary>
    Private Sub Straz()
        EnumThreadWindows(GetCurrentThreadId(),
            Function(h, l)
                If Not IsWindowVisible(h) OrElse _zamkniete.Contains(h) Then Return True
                Dim kl As New StringBuilder(64) : GetClassName(h, kl, 64)
                If kl.ToString() <> "#32770" Then Return True
                _zamkniete.Add(h)
                Dim tytul As New StringBuilder(256), tresc As New StringBuilder(2048)
                GetWindowText(h, tytul, 256) : GetDlgItemText(h, &HFFFF, tresc, 2048)
                _r.AppendLine($"   [komunikat po '{_akcja}'] '{tytul}': {tresc.ToString().Replace(vbCr, " ").Replace(vbLf, " ")}")
                For Each id In {2, 7, 1}
                    If GetDlgItem(h, id) <> IntPtr.Zero Then PostMessage(h, &H111, New IntPtr(id), IntPtr.Zero) : Return True
                Next
                PostMessage(h, &H10, IntPtr.Zero, IntPtr.Zero)
                Return True
            End Function, IntPtr.Zero)
        For Each f As Form In New List(Of Form)(Application.OpenForms.Cast(Of Form)())
            If _znane.Contains(f) OrElse Not f.Visible Then Continue For
            Dim n = 0 : _czekaj.TryGetValue(f, n) : _czekaj(f) = n + 1
            If n < 6 Then Continue For
            _znane.Add(f)
            Opisz(f, "z " & _akcja)
            Try
                f.DialogResult = DialogResult.Cancel
                f.Close()
            Catch ex As Exception
                Zglos("zamykanie: " & ex.Message)
            End Try
        Next
    End Sub

    Private Sub Pompuj(ms As Integer)
        Dim sw = Diagnostics.Stopwatch.StartNew()
        Do
            Try
                Application.DoEvents()
            Catch ex As Exception
                Zglos($"wyjątek po '{_akcja}': {ex.GetType().Name}: {ex.Message}")
            End Try
            Thread.Sleep(15)
        Loop While sw.ElapsedMilliseconds < ms
    End Sub

    ''' <summary>Naciśnięcie Esc w kontrolce tak, jak robi to pętla komunikatów: najpierw obróbka wstępna (ProcessCmdKey,
    ''' CancelButton), a gdy jej nie przejmie - WM_KEYDOWN do kontrolki.</summary>
    Private Sub Esc(c As Control)
        If c Is Nothing OrElse c.IsDisposed Then Return
        c.Focus()
        Dim m = Message.Create(c.Handle, &H100, New IntPtr(Keys.Escape), IntPtr.Zero)
        Dim wynik = c.PreProcessControlMessage(m)
        If wynik <> PreProcessControlState.MessageProcessed AndAlso Not c.IsDisposed Then
            SendMessage(c.Handle, &H100, New IntPtr(Keys.Escape), IntPtr.Zero)
            If Not c.IsDisposed Then SendMessage(c.Handle, &H101, New IntPtr(Keys.Escape), IntPtr.Zero)
        End If
        Pompuj(400)
    End Sub

    Private Shared Function Kt(Of T As Control)(f As Control, nazwa As String) As T
        Return DirectCast(f.Controls.Find(nazwa, True).FirstOrDefault(), T)
    End Function

    Private Shared Iterator Function PozycjeMenu(el As ToolStripItemCollection, poziom As Integer) As IEnumerable(Of Tuple(Of ToolStripItem, Integer))
        For Each it As ToolStripItem In el
            Yield Tuple.Create(it, poziom)
            If TypeOf it Is ToolStripDropDownItem Then
                For Each d In PozycjeMenu(DirectCast(it, ToolStripDropDownItem).DropDownItems, poziom + 1)
                    Yield d
                Next
            End If
        Next
    End Function

    Private Shared ReadOnly Pomijane As New Regex("pomoc online|podręcznik|forum|przegląd|github|strona|otwórz folder|eksplorator|^pobierz|pobierz ponownie|zakończ|wyjście|usuń pobrane|sprawdź aktualiz|zgłoś|galeri|przeglądark|wyślij|garmin|telefon|wesprzyj|moje mapy|miejsce na dysku",
                                                  RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)

    <FaktZrzutow>
    Public Sub ZrzutyIPomiaryOkien()
        WykonajNaUkrytymPulpicie(AddressOf Przebieg, "audyt_zrzuty", "raport.txt", wyczyscFolder:=True)
    End Sub

    Private Sub WykonajNaUkrytymPulpicie(przebieg As Action(Of String), nazwaSesji As String, plikRaportu As String, wyczyscFolder As Boolean)
        Dim baza = AppContext.BaseDirectory.TrimEnd("\"c)
        Dim sesja = Path.Combine(baza, "download", nazwaSesji)
        If Directory.Exists(sesja) Then Directory.Delete(sesja, True)
        Directory.CreateDirectory(sesja)
        If wyczyscFolder AndAlso Directory.Exists(_folder) Then Directory.Delete(_folder, True)
        Directory.CreateDirectory(_folder)
        Dim lastsettings = Path.Combine(baza, "lastsettings.txt")
        If File.Exists(lastsettings) Then File.Delete(lastsettings)
        Dim konf As New KonfiguracjaSesji With {
            .Folder = sesja & "\", .RodzajMapy = "Testowa", .XDol = "487000", .YLewy = "637000", .XGora = "487512", .YPrawy = "637512",
            .RozmiarPiksela = "1", .BokSegmentuPx = "256", .UkladEpsg = 2180, .Format = "png", .Prefiks = "_", .Numeracja = "1", .Przezroczystosc = True}
        konf.Warstwy(0) = "W1"
        konf.LiczbaWarstw = 1
        konf.Zapisz(Path.Combine(sesja, "conf.txt"), Encoding.UTF8)
        For w = 1 To 2
            For k = 1 To 2
                Using bmp As New Bitmap(256, 256)
                    Using g = Graphics.FromImage(bmp)
                        g.Clear(If((w + k) Mod 2 = 0, Color.ForestGreen, Color.SteelBlue))
                    End Using
                    bmp.Save(Path.Combine(sesja, "_" & w.ToString("D2") & "_" & k.ToString("D2") & ".png"), Imaging.ImageFormat.Png)
                End Using
            Next
        Next

        Dim blad As Exception = Nothing
        Dim t As New Thread(
            Sub()
                Try
                    Dim pulpit = CreateDesktop("MapoTero_Zrzuty_" & Guid.NewGuid().ToString("N"), IntPtr.Zero, IntPtr.Zero, 0UI, &H10000000UI, IntPtr.Zero)
                    Dim e1 = Marshal.GetLastWin32Error()
                    Dim ok = pulpit <> IntPtr.Zero AndAlso SetThreadDesktop(pulpit)
                    _r.AppendLine($"ukryty pulpit: h={pulpit} e1={e1} ustawiony={ok} e2={Marshal.GetLastWin32Error()}")
                    If Not ok Then Throw New InvalidOperationException("bez ukrytego pulpitu okna byłyby widoczne na pulpicie autora - przerwano")
                    'wątek startuje jako MTA (STA w procesie testów ma już okno OLE i SetThreadDesktop zwraca ERROR_BUSY) - przełączenie na STA po zmianie pulpitu
                    CoUninitialize()
                    Dim hr = OleInitialize(IntPtr.Zero)
                    _r.AppendLine($"OleInitialize hr={hr:X} apartament={Thread.CurrentThread.GetApartmentState()}")
                    Application.SetDefaultFont(New Font("Microsoft Sans Serif", 8.25!, FontStyle.Regular, GraphicsUnit.Point))
                    Application.EnableVisualStyles()
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
                    AddHandler Application.ThreadException, Sub(s, e) Zglos($"wyjątek wątku po '{_akcja}': {e.Exception.GetType().Name}: {e.Exception.Message} {e.Exception.StackTrace}")
                    Global.MapoTero.Form1.TrybTestowyBezSieci = True
                    Dim zegar As New System.Windows.Forms.Timer() With {.Interval = 100}
                    AddHandler zegar.Tick, Sub() Straz()
                    zegar.Start()
                    przebieg(sesja)
                    zegar.Stop()
                Catch ex As Exception
                    blad = ex
                End Try
            End Sub)
        t.Start()
        t.Join()
        If blad IsNot Nothing Then _r.AppendLine("PRZERWANE: " & blad.ToString())
        File.WriteAllText(Path.Combine(_folder, plikRaportu), _r.ToString(), Encoding.UTF8)
        Try : Directory.Delete(sesja, True) : Catch : End Try
        If File.Exists(lastsettings) Then File.Delete(lastsettings)
    End Sub

    Private Sub Przebieg(sesja As String)
        Dim glowne As New Global.MapoTero.Form1()
        _znane.Add(glowne)
        _akcja = "start"
        glowne.Show()
        Pompuj(2500)
        glowne.WindowState = FormWindowState.Normal
        glowne.Bounds = New Rectangle(0, 0, EKRAN_W, EKRAN_H)
        Pompuj(1000)
        Opisz(glowne, "Okno główne 1366x738")
        glowne.Bounds = New Rectangle(0, 0, glowne.MinimumSize.Width, glowne.MinimumSize.Height)
        Pompuj(600)
        Opisz(glowne, "Okno główne najmniejsze")
        glowne.Bounds = New Rectangle(0, 0, EKRAN_W, EKRAN_H)
        Pompuj(600)

        'menu: teksty, skróty, wielokropki
        Dim menu = glowne.MainMenuStrip
        If menu Is Nothing Then menu = Wszystkie(glowne).OfType(Of MenuStrip)().FirstOrDefault()
        _r.AppendLine() : _r.AppendLine("### MENU okna głównego")
        Dim liscie As New List(Of ToolStripMenuItem)()
        If menu IsNot Nothing Then
            For Each p In PozycjeMenu(menu.Items, 0)
                Dim it = p.Item1
                If TypeOf it Is ToolStripSeparator Then Continue For
                Dim mi = TryCast(it, ToolStripMenuItem)
                Dim skrot = If(mi IsNot Nothing AndAlso mi.ShortcutKeys <> Keys.None, " [" & If(mi.ShortcutKeyDisplayString, mi.ShortcutKeys.ToString()) & "]", "")
                _r.AppendLine($"   {New String(" "c, p.Item2 * 3)}{it.Text}{skrot}{If(it.Available, "", " (ukryte)")}{If(it.Enabled, "", " (wyłączone)")}  <{it.Name}>")
                If mi IsNot Nothing AndAlso mi.DropDownItems.Count = 0 AndAlso it.Available AndAlso it.Enabled Then liscie.Add(mi)
            Next
        End If

        'każde polecenie menu, które otwiera okno
        For Each mi In liscie
            If Pomijane.IsMatch(mi.Text) Then Continue For
            _akcja = "menu: " & mi.Text.Replace("&", "")
            Postep(_akcja)
            Try
                mi.PerformClick()
            Catch ex As Exception
                Zglos($"wyjątek '{_akcja}': {ex.Message}")
            End Try
            Pompuj(1200)
            If Not glowne.Visible Then glowne.Show()
        Next

        'Eksport mapy - Arkusz i rozwinięte nakładki (IN-E02 / UI-08)
        _akcja = "Eksport arkusz"
        Using f As New Global.MapoTero.FormEksport() With {.ArkuszDomyslnie = True, .FolderPoczatkowy = sesja & "\"}
            _znane.Add(f)
            f.Show(glowne) : Pompuj(1500)
            Opisz(f, "Eksport arkusz")
            Dim rozwin = TryCast(GetType(Global.MapoTero.FormEksport).GetField("_btnRozwinNakladki", BindingFlags.NonPublic Or BindingFlags.Instance)?.GetValue(f), Button)
            If rozwin IsNot Nothing Then
                rozwin.PerformClick() : Pompuj(800)
                Opisz(f, "Eksport arkusz z rozwiniętymi nakładkami")
            Else
                Zglos("brak _btnRozwinNakladki")
            End If
            f.Close()
        End Using

        'kreator serwerów - Esc w polu Szukaj katalogu (IN-K01)
        _akcja = "Dodaj serwer Esc"
        Dim ds As New Global.MapoTero.FormDodajSerwer()
        _znane.Add(ds)
        ds.Show(glowne) : Pompuj(1500)
        Dim szukaj = Kt(Of TextBox)(ds, "txtSzukaj")
        If szukaj IsNot Nothing AndAlso szukaj.Visible Then
            szukaj.Text = "geoportal" : Pompuj(500)
            Opisz(ds, "Dodaj serwer katalog z filtrem")
            Esc(szukaj)
            _r.AppendLine($"   ESC w polu Szukaj katalogu: okno {(If(ds.IsDisposed OrElse Not ds.Visible, "ZAMKNIĘTE", "otwarte"))}, DialogResult={ds.DialogResult}, tekst pola='{If(szukaj.IsDisposed, "?", szukaj.Text)}'")
        Else
            Zglos("pole txtSzukaj niewidoczne")
        End If
        If Not ds.IsDisposed Then ds.Close() : ds.Dispose()

        'szybki kreator - kroki 1-4, Esc w kroku 2 (IN-K02)
        _akcja = "kreator"
        Dim k As New Global.MapoTero.FormKreatorMapy(glowne)
        _znane.Add(k)
        k.Show(glowne) : Pompuj(1500)
        Opisz(k, "Kreator krok 1")
        Dim dalej = Kt(Of Button)(k, "btnDalej")
        dalej.PerformClick() : Pompuj(1200)
        Opisz(k, "Kreator krok 2")
        Dim rbM = Kt(Of RadioButton)(k, "rbObszarMiejscowosc")
        If rbM IsNot Nothing Then rbM.Checked = True : Pompuj(300)
        Dim pole = Kt(Of TextBox)(k, "txtSzukajMiejsca")
        If pole IsNot Nothing AndAlso pole.Visible Then
            pole.Text = "Kraków"
            Esc(pole)
            _r.AppendLine($"   ESC w polu wyszukiwania kreatora (krok 2): okno {(If(k.IsDisposed OrElse Not k.Visible, "ZAMKNIĘTE", "otwarte"))}, tekst='{If(pole.IsDisposed, "?", pole.Text)}'")
        End If
        If k.IsDisposed OrElse Not k.Visible Then
            k = New Global.MapoTero.FormKreatorMapy(glowne)
            _znane.Add(k)
            k.Show(glowne) : Pompuj(1500)
            dalej = Kt(Of Button)(k, "btnDalej")
            dalej.PerformClick() : Pompuj(1200)
        End If
        OknoTestowe.PotwierdzObszarKreatora(k) : Pompuj(800)
        dalej.PerformClick() : Pompuj(1500)
        Opisz(k, "Kreator krok 3")
        'przyciski kroku 3 otwierające okna (Mikser, Ustawienia skal, podgląd) - strażnik je opisze
        For Each b In Wszystkie(k).OfType(Of Button)().Where(Function(x) x.Visible AndAlso x.Enabled AndAlso x.Text.Contains("…") OrElse x.Text.Contains("...")).ToList()
            If b.IsDisposed OrElse Not b.Visible OrElse Not b.Enabled Then Continue For
            If Regex.IsMatch(b.Text, "Zmień|Wybierz plik|folder", RegexOptions.IgnoreCase) Then Continue For
            _akcja = "kreator krok 3: " & b.Text
            b.PerformClick() : Pompuj(1500)
        Next
        _akcja = "kreator"
        dalej.PerformClick() : Pompuj(1500)
        Opisz(k, "Kreator krok 4")
        OknoTestowe.RozwinOpcjeZapisuKreatora(k) : Pompuj(800)
        Opisz(k, "Kreator krok 4 rozwinięte opcje")
        Esc(dalej)
        Pompuj(500)
        _r.AppendLine($"   ESC w kroku 4 kreatora (fokus na Dalej): okno {(If(k.IsDisposed OrElse Not k.Visible, "ZAMKNIĘTE bez pytania", "otwarte"))}")
        If Not k.IsDisposed Then k.Close() : k.Dispose()
        Pompuj(500)
        If Not glowne.Visible Then glowne.Show()

        'okna, których menu nie otwiera bez dodatkowych danych
        Dim zasieg As New Zasieg(487000, 637000, 487512, 637512)
        Dim proby As New List(Of Tuple(Of String, Func(Of Form)))()
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Eksport CAD", Function() New Global.MapoTero.FormEksportCad()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("MBTiles wieloskalowy", Function() New Global.MapoTero.FormZaawansowanyMbtiles()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Atlas PDF", Function() New Global.MapoTero.FormAtlasPdf(sesja & "\")))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Historyczne orto", Function() New Global.MapoTero.FormOrtoArchiwalne(zasieg, "obszar testowy", 5)))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Korytarz", Function() New Global.MapoTero.FormKorytarz(New Korytarz())))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Profil NMT", Function() New Global.MapoTero.FormProfilNmt()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Konwerter", Function() New Global.MapoTero.FormKonwerterMapy()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Korekta folderu", Function() New Global.MapoTero.FormKorektaFolderu()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Korekta obrazu", Function() New Global.MapoTero.FormPodgladMip(New OpcjeKorekcjiMip())))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Wyszukiwarka", Function() New Global.MapoTero.FormSzukajDzialki()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Ustawienia", Function() New Global.MapoTero.Form2()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("O programie", Function() New Global.MapoTero.AboutBox1()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Instrukcja", Function() New Global.MapoTero.Instrukcja_Obslugi()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Pomoc MBTiles", Function() New Global.MapoTero.FormPomocMbtiles()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Zasięg XY", Function() New Global.MapoTero.FormZasiegXY()))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Warstwy atlasu", Function() New Global.MapoTero.FormWarstwyAtlasu(New List(Of Global.MapoTero.WarstwaAtlasu)())))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Kopiuj na Garmina", Function() New Global.MapoTero.FormKopiujNaGarmina(Path.Combine(sesja, "_01_01.png"))))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Siatka km", Function() New Global.MapoTero.FormSiatkaKilometrowa(UkladWspolrzednych.ZKodu(2180), zasieg, New ParametrySiatkiKilometrowej(), True, Nothing)))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Pasek zaznaczania", Function() New Global.MapoTero.FormPasekZaznaczania(glowne, Nothing, Nothing, True)))
        proby.Add(Tuple.Create(Of String, Func(Of Form))("Podgląd warstwy", Function() New Global.MapoTero.FormPodgladWarstwy()))
        For Each p In proby
            _akcja = p.Item1
            Postep(_akcja)
            Dim f As Form = Nothing
            Try
                f = p.Item2.Invoke()
                _znane.Add(f)
                f.Show(glowne) : Pompuj(1500)
                Opisz(f, p.Item1)
            Catch ex As Exception
                _r.AppendLine($"### {p.Item1}: NIE UTWORZONO - {ex.GetType().Name}: {ex.Message}")
            Finally
                If f IsNot Nothing AndAlso Not f.IsDisposed Then
                    Try : f.Close() : f.Dispose() : Catch : End Try
                End If
            End Try
            Pompuj(300)
        Next
        _akcja = "koniec"
        glowne.Close()
        glowne.Dispose()
    End Sub

End Class
