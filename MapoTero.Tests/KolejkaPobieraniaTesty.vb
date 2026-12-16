Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Net
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Testy pobierania i wznowienia w WykonawcaKolejki na lokalnym serwerze HTTP 127.0.0.1 (Etap IV).
''' </summary>
Public Class KolejkaPobieraniaTesty

    <Fact>
    Public Async Function WykonawcaKolejki_PobieraZLokalnegoSerwera_IPoBledzieEksportuNiePobieraPonownie() As Task
        Dim root = Path.Combine(Path.GetTempPath(), "mapotero_kol_http_" & Guid.NewGuid().ToString("N"))
        Dim sesja = Path.Combine(root, "sesja")
        Dim wyniki = Path.Combine(root, "wyniki")
        Dim baza = Path.Combine(root, "kolejka.sqlite")
        Directory.CreateDirectory(sesja)
        Directory.CreateDirectory(wyniki)

        Dim png As Byte()
        Using bmp As New Bitmap(64, 64, PixelFormat.Format24bppRgb), ms As New MemoryStream()
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.SteelBlue)
            End Using
            bmp.Save(ms, ImageFormat.Png)
            png = ms.ToArray()
        End Using

        Dim port As Integer
        Using tmp As New System.Net.Sockets.TcpListener(IPAddress.Loopback, 0)
            tmp.Start()
            port = DirectCast(tmp.LocalEndpoint, IPEndPoint).Port
        End Using
        Dim url = $"http://127.0.0.1:{port}/wms/"
        Dim liczbaZapytanHttp = 0

        Using listener As New HttpListener()
            listener.Prefixes.Add(url)
            listener.Start()
            Using ctsSrv As New CancellationTokenSource()
                Dim petla = Task.Run(
                    Async Function()
                        While Not ctsSrv.IsCancellationRequested
                            Try
                                Dim ctx = Await listener.GetContextAsync().ConfigureAwait(False)
                                Interlocked.Increment(liczbaZapytanHttp)
                                ctx.Response.StatusCode = 200
                                ctx.Response.ContentType = "image/png"
                                ctx.Response.ContentLength64 = png.Length
                                Await ctx.Response.OutputStream.WriteAsync(png, 0, png.Length).ConfigureAwait(False)
                                ctx.Response.OutputStream.Close()
                            Catch
                                Exit While
                            End Try
                        End While
                    End Function)

                Try
                    Dim mag As New MagazynKolejki(baza)
                    Dim zadanie As New DefinicjaZadaniaKolejki With {
                        .Nazwa = "Pobranie HTTP + Eksport",
                        .RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj,
                        .FolderSesji = sesja
                    }
                    zadanie.Obszar = New ParametryObszaruKolejki With {
                        .KodEpsg = 2180,
                        .XDol = 500000, .YLewy = 500000, .XGora = 500100, .YPrawy = 500100,
                        .PikselMetry = 1.0, .BokSegmentuPiksele = 100, .NumeracjaTekst = "y_x"
                    }
                    zadanie.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Lokalny", .Nazwa = "test", .Adres = url})
                    zadanie.Pobieranie.FormatObrazu = "png"
                    zadanie.Pobieranie.Prefiks = "k_"
                    zadanie.Pobieranie.LiczbaWatkow = 1
                    zadanie.Pobieranie.IloscProb = 1
                    zadanie.Eksport.Rodzaj = RodzajEksportu.MBTiles
                    zadanie.Eksport.PoziomMin = 14
                    zadanie.Eksport.PoziomMax = 14
                    zadanie.Eksport.PlikDocelowy = Path.Combine(wyniki, "mapa.mbtiles")
                    mag.Dodaj(zadanie)

                    Dim rzucBladEksportu = True
                    Dim wyk As New WykonawcaKolejki(
                        mag,
                        wykonajEksport:=Function(def, postep, tok)
                                            If rzucBladEksportu Then Throw New IOException("Symulowany błąd eksportu")
                                            File.WriteAllText(def.Eksport.PlikDocelowy, "ok")
                                            Return {def.Eksport.PlikDocelowy}
                                        End Function)

                    Dim p1 = Await wyk.UruchomAsync()
                    Assert.Equal(1, p1.Bledy)
                    Assert.Equal(1, Volatile.Read(liczbaZapytanHttp))
                    Assert.Single(Directory.GetFiles(sesja, "k_*.png"))

                    ' Ponowienie po naprawie eksportu: segment już istnieje na dysku, więc HTTP nie jest wywoływane ponownie!
                    rzucBladEksportu = False
                    mag.ZmienStan(zadanie.Id, StanZadaniaKolejki.Oczekuje, "Ponów")
                    Dim p2 = Await wyk.UruchomAsync()
                    Assert.Equal(1, p2.Gotowe)
                    Assert.Equal(1, Volatile.Read(liczbaZapytanHttp))
                    Assert.True(File.Exists(Path.Combine(wyniki, "mapa.mbtiles")))
                Finally
                    ctsSrv.Cancel()
                    listener.Stop()
                    If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
                End Try
            End Using
        End Using
    End Function

End Class
