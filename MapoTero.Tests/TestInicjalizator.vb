Option Strict On
Option Explicit On

Imports System.Runtime.ExceptionServices
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Windows.Forms
Imports Xunit

''' <summary>
''' Jednorazowa konfiguracja środowiska testów okien: wyłącza ruch sieciowy w formularzach WinForms
''' oraz utrzymuje wspólny, żywy wątek STA na osobnym, ukrytym pulpicie Win32 (CreateDesktop + SetThreadDesktop),
''' żeby okna testowe i SystemEvents nie zakłócały pulpitu użytkownika ani klikania w Windows.
''' </summary>
Public NotInheritable Class OknaKreatoraFixture
    Implements IDisposable

    Public Sub New()
        Global.MapoTero.Form1.TrybTestowyBezSieci = True
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        OknoTestowe.Zakoncz()
    End Sub

End Class

<CollectionDefinition("OknaKreatora")>
Public Class OknaKreatoraKolekcja
    Implements ICollectionFixture(Of OknaKreatoraFixture)
End Class

Friend Module OknoTestowe

    Friend Sub RozwinOpcjeZapisuKreatora(k As Global.MapoTero.FormKreatorMapy)
        Dim grp = k.Controls.Find("grpZaawansowane", True).FirstOrDefault()
        If grp IsNot Nothing AndAlso grp.Visible Then Return
        Dim link = DirectCast(k.Controls.Find("lnkZaawansowane", True)(0), LinkLabel)
        Dim klik = GetType(LinkLabel).GetMethod("OnLinkClicked", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
        klik.Invoke(link, {New LinkLabelLinkClickedEventArgs(link.Links(0))})
    End Sub

    Friend Sub PotwierdzObszarKreatora(k As Global.MapoTero.FormKreatorMapy)
        Assert.Equal(2, k.BiezacyKrok)
        Dim potwierdz = DirectCast(k.Controls.Find("btnPotwierdzObszar", True)(0), Button)
        If potwierdz.Visible Then
            potwierdz.PerformClick()
        ElseIf Not DirectCast(k.Controls.Find("btnDalej", True)(0), Button).Enabled Then
            k.UstawProstokatKreatora(New Global.MapoTero.Core.Zasieg(490000, 550000, 496000, 556000))
        End If
    End Sub


    Private Const GWL_EXSTYLE As Integer = -20
    Private Const WS_EX_TRANSPARENT As Long = &H20L
    Private Const WS_EX_TOOLWINDOW As Long = &H80L
    Private Const WS_EX_NOACTIVATE As Long = &H8000000L
    Private Const GENERIC_ALL As UInteger = &H10000000UI

    <DllImport("user32.dll", EntryPoint:="GetWindowLongPtrW")>
    Private Function GetWindowLongPtr(hWnd As IntPtr, nIndex As Integer) As IntPtr
    End Function

    <DllImport("user32.dll", EntryPoint:="SetWindowLongPtrW")>
    Private Function SetWindowLongPtr(hWnd As IntPtr, nIndex As Integer, dwNewLong As IntPtr) As IntPtr
    End Function

    <DllImport("user32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Function CreateDesktop(lpszDesktop As String, lpszDevice As IntPtr, pDevmode As IntPtr,
                                   dwFlags As UInteger, dwDesiredAccess As UInteger, lpsa As IntPtr) As IntPtr
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Private Function SetThreadDesktop(hDesktop As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Private Function CloseDesktop(hDesktop As IntPtr) As Boolean
    End Function

    <DllImport("ole32.dll")>
    Private Sub CoUninitialize()
    End Sub

    <DllImport("ole32.dll")>
    Private Function OleInitialize(pvReserved As IntPtr) As Integer
    End Function

    ''' <summary>Opis startu wspólnego wątku okien: wynik SetThreadDesktop i apartament COM wątku.</summary>
    Friend Property StanWatku As String = ""

    ''' <summary>True, gdy wątek okien działa na ukrytym pulpicie (SetThreadDesktop się powiódł).</summary>
    Friend Property UkrytyPulpitAktywny As Boolean

    Private ReadOnly _blokada As New Object()
    Private _watekSta As Thread
    Private _kotwica As Control
    Private _hPulpit As IntPtr = IntPtr.Zero

    Private Sub UpewnijSieZeWatekDziala()
        If _kotwica IsNot Nothing AndAlso _watekSta IsNot Nothing AndAlso _watekSta.IsAlive Then Exit Sub
        SyncLock _blokada
            If _kotwica IsNot Nothing AndAlso _watekSta IsNot Nothing AndAlso _watekSta.IsAlive Then Exit Sub
            If Environment.GetEnvironmentVariable("MAPOTERO_AUDYT") <> "1" Then
                Try
                    _hPulpit = CreateDesktop("MapoTero_Testy_" & Guid.NewGuid().ToString("N"),
                                             IntPtr.Zero, IntPtr.Zero, 0UI, GENERIC_ALL, IntPtr.Zero)
                Catch
                    _hPulpit = IntPtr.Zero
                End Try
            End If

            Using gotowy As New ManualResetEventSlim(False)
                Dim startBlad As Exception = Nothing
                ' Wątek startuje jako MTA, bez SetApartmentState(STA): w procesie testów wątek STA ma od razu
                ' ukryte okno OLE, a SetThreadDesktop odmawia wątkom z oknami (błąd 170, ERROR_BUSY), więc okna
                ' testów trafiały na pulpit autora. Apartament STA włącza OleInitialize dopiero po zmianie pulpitu.
                ' WinForms (schowek, AllowDrop, okna plików) sprawdza apartament przez Application.OleRequired(),
                ' które po tym OleInitialize zwraca STA, choć Thread.GetApartmentState() nadal podaje MTA.
                _watekSta = New Thread(
                    Sub()
                        Try
                            Dim opis As New Text.StringBuilder()
                            UkrytyPulpitAktywny = False
                            If _hPulpit <> IntPtr.Zero Then
                                If SetThreadDesktop(_hPulpit) Then
                                    UkrytyPulpitAktywny = True
                                    opis.Append("SetThreadDesktop=True")
                                Else
                                    opis.Append($"SetThreadDesktop=False błąd={Marshal.GetLastWin32Error()}")
                                    CloseDesktop(_hPulpit)
                                    _hPulpit = IntPtr.Zero
                                End If
                            ElseIf Environment.GetEnvironmentVariable("MAPOTERO_AUDYT") = "1" Then
                                opis.Append("ukryty pulpit wyłączony (MAPOTERO_AUDYT=1)")
                            Else
                                opis.Append("CreateDesktop nie utworzył pulpitu")
                            End If
                            CoUninitialize()
                            Dim hr = OleInitialize(IntPtr.Zero)
                            Dim oleWinForms = Application.OleRequired()
                            opis.Append($"; OleInitialize hr=0x{hr:X8}; Application.OleRequired={oleWinForms}; GetApartmentState={Thread.CurrentThread.GetApartmentState()}")
                            StanWatku = opis.ToString()
                            ZapiszStanWatku()
                            If oleWinForms <> ApartmentState.STA Then
                                Throw New InvalidOperationException("Wątek okien testowych nie działa w apartamencie STA: " & StanWatku)
                            End If
                            ' Lokalnie (poza GitHub Actions i trybem audytu) okna bez ukrytego pulpitu pojawiłyby się
                            ' na ekranie autora i blokowały klikanie, więc testy UI kończą się wtedy czytelnym błędem.
                            If Not UkrytyPulpitAktywny AndAlso Environment.GetEnvironmentVariable("GITHUB_ACTIONS") <> "true" AndAlso
                               Environment.GetEnvironmentVariable("MAPOTERO_AUDYT") <> "1" Then
                                Throw New InvalidOperationException("Ukryty pulpit dla testów UI nie działa; testy przerwano, żeby okna nie pojawiły się na pulpicie: " & StanWatku)
                            End If
                            Dim k As New Control()
                            Dim __ = k.Handle
                            _kotwica = k
                            gotowy.Set()
                            Application.Run()
                        Catch ex As Exception
                            startBlad = ex
                            gotowy.Set()
                        End Try
                    End Sub)
                _watekSta.IsBackground = True
                _watekSta.Start()
                gotowy.Wait()
                If startBlad IsNot Nothing Then ExceptionDispatchInfo.Capture(startBlad).Throw()
            End Using
        End SyncLock
    End Sub

    Private Sub ZapiszStanWatku()
        Try
            IO.File.AppendAllText(IO.Path.Combine(AppContext.BaseDirectory, "ukryty_pulpit.log"),
                                  $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {StanWatku}{Environment.NewLine}")
        Catch
        End Try
    End Sub

    ''' <summary>
    ''' Wykonuje kod testu UI na wspólnym, żywym wątku STA z pętlą komunikatów i (gdy dostępne) na osobnym ukrytym pulpicie.
    ''' Zapobiega osierocaniu okna SystemEvents na martwych wątkach oraz blokowaniu pulpitu roboczego.
    ''' </summary>
    Friend Sub WykonywajNaSta(akcja As Action)
        Global.MapoTero.Form1.TrybTestowyBezSieci = True
        UpewnijSieZeWatekDziala()
        Dim blad As Exception = Nothing
        _kotwica.Invoke(
            Sub()
                Try
                    akcja()
                Catch ex As Exception
                    blad = ex
                End Try
            End Sub)
        If blad IsNot Nothing Then ExceptionDispatchInfo.Capture(blad).Throw()
    End Sub

    Friend Sub Zakoncz()
        SyncLock _blokada
            If _kotwica IsNot Nothing AndAlso _watekSta IsNot Nothing AndAlso _watekSta.IsAlive Then
                Try
                    _kotwica.Invoke(Sub() Application.ExitThread())
                    _watekSta.Join(5000)
                Catch
                End Try
            End If
            Try : _kotwica?.Dispose() : Catch : End Try
            _kotwica = Nothing
            _watekSta = Nothing
            If _hPulpit <> IntPtr.Zero Then
                Try : CloseDesktop(_hPulpit) : Catch : End Try
                _hPulpit = IntPtr.Zero
            End If
        End SyncLock
    End Sub

    ''' <summary>
    ''' Pokazuje formularz testowy w sposób niewidoczny i nieprzechwytujący fokusu ani kliknięć myszy
    ''' (nie blokuje pracy na pulpicie Windows w trakcie testów UI).
    ''' </summary>
    Friend Sub Pokaz(f As Form)
        f.ShowInTaskbar = False
        f.Opacity = 0
        AddHandler f.HandleCreated,
            Sub()
                Dim styl = GetWindowLongPtr(f.Handle, GWL_EXSTYLE).ToInt64()
                SetWindowLongPtr(f.Handle, GWL_EXSTYLE, New IntPtr(styl Or WS_EX_NOACTIVATE Or WS_EX_TOOLWINDOW Or WS_EX_TRANSPARENT))
            End Sub
        f.Show()
    End Sub

End Module
