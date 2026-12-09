Option Strict On
Option Explicit On

Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Windows.Forms
Imports Xunit
Imports Xunit.Abstractions

''' <summary>
''' Sprawdza wspólny wątek okien testowych: ukryty pulpit (SetThreadDesktop) i apartament OLE STA,
''' którego WinForms wymaga do schowka, przeciągania i okien wyboru plików. Nie otwiera żadnego formularza.
''' </summary>
<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class UkrytyPulpitTesty

    Private ReadOnly _wyjscie As ITestOutputHelper

    Public Sub New(wyjscie As ITestOutputHelper)
        _wyjscie = wyjscie
    End Sub

    <Fact>
    Public Sub WatekOkien_DzialaNaUkrytymPulpicieWApartamencieOleSta()
        Dim oleRequired As ApartmentState = ApartmentState.Unknown
        Dim schowekCzytany As Boolean
        Dim przeciaganie As Boolean
        Dim oknoPlikow As Boolean
        OknoTestowe.WykonywajNaSta(
            Sub()
                oleRequired = Application.OleRequired()

                ' AllowDrop na kontrolce z uchwytem wywołuje RegisterDragDrop (wyjątek ThreadStateException poza STA).
                Using c As New Control()
                    Dim __ = c.Handle
                    c.AllowDrop = True
                    przeciaganie = c.AllowDrop
                End Using

                ' Tylko odczyt: schowek jest wspólny dla stacji okien, więc zapis nadpisałby schowek autora.
                Dim ___ = Clipboard.ContainsText()
                schowekCzytany = True

                ' Obiekt COM okna „Otwórz” (IFileOpenDialog), którego używa OpenFileDialog; bez ShowDialog.
                Dim typ = Type.GetTypeFromCLSID(New Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7"), True)
                Dim obj = Activator.CreateInstance(typ)
                oknoPlikow = obj IsNot Nothing
                Marshal.ReleaseComObject(obj)
                Using d As New OpenFileDialog()
                End Using
            End Sub)

        _wyjscie.WriteLine(OknoTestowe.StanWatku)
        Assert.Equal(ApartmentState.STA, oleRequired)
        Assert.True(przeciaganie)
        Assert.True(schowekCzytany)
        Assert.True(oknoPlikow)
        If Environment.GetEnvironmentVariable("GITHUB_ACTIONS") <> "true" AndAlso
           Environment.GetEnvironmentVariable("MAPOTERO_AUDYT") <> "1" Then
            Assert.True(OknoTestowe.UkrytyPulpitAktywny, OknoTestowe.StanWatku)
        End If
    End Sub

End Class
