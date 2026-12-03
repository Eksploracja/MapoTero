Imports System.IO
Imports System.Text
Imports System.Threading
Imports MapoTero.Core

''' <summary>Przechowuje w pamięci opisy kafli, a obrazy JPEG zapisuje w kolejności poziomów do pliku roboczego.</summary>
Friend NotInheritable Class BuforKafliJnx
    Implements IDisposable

    Private ReadOnly _strumien As FileStream
    Private ReadOnly _zapis As BinaryWriter
    Private ReadOnly _poziomy As New List(Of PoziomJnx)
    Private ReadOnly _szerokoscGeo As Double
    Private _biezacyPoziom As PoziomJnx
    Private _zoom As Integer
    Private _liczbaKafli As Integer

    Public Sub New(plik As String, szerokoscGeo As Double)
        _szerokoscGeo = szerokoscGeo
        Dim katalog = Path.GetDirectoryName(Path.GetFullPath(plik))
        Dim roboczy = Path.Combine(katalog, ".mapotero-jnx-" & Guid.NewGuid().ToString("N") & ".tmp")
        _strumien = New FileStream(roboczy, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
                                   65536, FileOptions.SequentialScan Or FileOptions.DeleteOnClose)
        _zapis = New BinaryWriter(_strumien)
    End Sub

    Public ReadOnly Property Pusty As Boolean
        Get
            Return _liczbaKafli = 0
        End Get
    End Property

    Public Sub Dodaj(zoom As Integer, zasieg As ProstokatGeo, dane As Byte(),
                     Optional szerokosc As Short = 256, Optional wysokosc As Short = 256)
        If _liczbaKafli >= ZapisJnx.MaksKafli Then
            Throw New InvalidOperationException($"Plik JNX może mieć najwyżej {ZapisJnx.MaksKafli:N0} kafli. Zmniejsz obszar lub liczbę poziomów powiększenia.")
        End If
        If _biezacyPoziom Is Nothing OrElse zoom <> _zoom Then
            If _biezacyPoziom IsNot Nothing AndAlso zoom < _zoom Then
                Throw New ArgumentException("Kafle JNX należy dodawać od poziomu przeglądowego do szczegółowego.", NameOf(zoom))
            End If
            _zoom = zoom
            _biezacyPoziom = New PoziomJnx(ZapisJnx.SkalaDlaPoziomu(zoom, _szerokoscGeo))
            _poziomy.Add(_biezacyPoziom)
        End If
        _zapis.Write(dane.Length)
        _zapis.Write(dane)
        _biezacyPoziom.Kafle.Add(New KafelJnx With {.Zasieg = zasieg, .Szerokosc = szerokosc, .Wysokosc = wysokosc,
                                                  .DlugoscZapisu = ZapisJnx.DlugoscDanychKafla(dane)})
        _liczbaKafli += 1
    End Sub

    Public Sub Zapisz(plik As String, nazwa As String, kolejnosc As Integer, token As CancellationToken)
        token.ThrowIfCancellationRequested()
        _zapis.Flush()
        _strumien.Position = 0
        ZapisJnx.Zapisz(plik, nazwa, kolejnosc, _poziomy, OdczytajKafle(token))
        token.ThrowIfCancellationRequested()
    End Sub

    Private Iterator Function OdczytajKafle(token As CancellationToken) As IEnumerable(Of Byte())
        Using czytnik As New BinaryReader(_strumien, Encoding.UTF8, leaveOpen:=True)
            For i = 1 To _liczbaKafli
                token.ThrowIfCancellationRequested()
                Yield czytnik.ReadBytes(czytnik.ReadInt32())
            Next
        End Using
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        _zapis.Dispose()
    End Sub
End Class
