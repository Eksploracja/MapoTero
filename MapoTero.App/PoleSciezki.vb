Option Strict On
Option Explicit On

Imports System.IO
Imports System.Runtime.InteropServices

''' <summary>Pole tylko do odczytu pokazujące nazwę i kopiujące pełną ścieżkę.</summary>
Friend NotInheritable Class PoleSciezki
    Inherits TextBox

    Private _sciezka As String = ""
    Private ReadOnly _menuKopiowania As New ContextMenuStrip()

    Public Sub New()
        Me.ReadOnly = True
        AccessibleDescription = "Naciśnij Ctrl+C, aby skopiować pełną ścieżkę."
        _menuKopiowania.Items.Add("Kopiuj pełną ścieżkę", Nothing, Sub() KopiujSciezke())
        AddHandler _menuKopiowania.Opening, Sub(s, e) e.Cancel = (_sciezka = "")
        ContextMenuStrip = _menuKopiowania
    End Sub

    Friend ReadOnly Property Sciezka As String
        Get
            Return _sciezka
        End Get
    End Property

    Friend Sub PokazSciezke(sciezka As String, podpowiedzi As ToolTip)
        sciezka = If(sciezka, "")
        If String.Equals(_sciezka, sciezka, StringComparison.Ordinal) Then Return
        _sciezka = sciezka
        Text = Nazwa(sciezka)
        podpowiedzi.SetToolTip(Me, If(sciezka = "", "", sciezka & vbCrLf & "Ctrl+C kopiuje pełną ścieżkę."))
    End Sub

    Friend Shared Function Nazwa(sciezka As String) As String
        If String.IsNullOrEmpty(sciezka) Then Return ""
        Dim koniec = Path.GetFileName(sciezka.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        Return If(koniec = "", sciezka, koniec)
    End Function

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = (Keys.Control Or Keys.C) Then
            KopiujSciezke()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Sub KopiujSciezke()
        If _sciezka = "" Then Return
        Try
            Clipboard.SetText(_sciezka)
        Catch ex As ExternalException
            MessageBox.Show(Me, "Nie udało się skopiować ścieżki. Spróbuj ponownie.", "Schowek",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Try
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _menuKopiowania.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
