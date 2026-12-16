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
''' Testy przerwania i wznowienia pobierania w granicach obrysu (Etap II, 2B.1/2B.2)
''' na lokalnym serwerze HTTP 127.0.0.1 bez dostępu do internetu.
''' </summary>
Public Class WznowienieObszaruTesty

    Private Shared Function UtworzPngBajty(kolor As Color) As Byte()
        Using bmp As New Bitmap(64, 64, PixelFormat.Format24bppRgb), ms As New MemoryStream()
            Using g = Graphics.FromImage(bmp)
                g.Clear(kolor)
            End Using
            bmp.Save(ms, ImageFormat.Png)
            Return ms.ToArray()
        End Using
    End Function

    <Fact>
    Public Async Function PobieranieZPlanemObszaru_PrzerwanieIWznowienie_PobieraTylkoSegmentyWPlanie() As Task
        Dim root = Path.Combine(Path.GetTempPath(), "mapotero_wzn_obsz_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Dim png = UtworzPngBajty(Color.ForestGreen)

        Dim port As Integer
        Using tmp As New System.Net.Sockets.TcpListener(IPAddress.Loopback, 0)
            tmp.Start()
            port = DirectCast(tmp.LocalEndpoint, IPEndPoint).Port
        End Using
        Dim url = $"http://127.0.0.1:{port}/wms/"
        Dim zwracajBlad = True

        Using listener As New HttpListener()
            listener.Prefixes.Add(url)
            listener.Start()
            Using ctsSrv As New CancellationTokenSource()
                Dim petla = Task.Run(
                    Async Function()
                        While Not ctsSrv.IsCancellationRequested
                            Try
                                Dim ctx = Await listener.GetContextAsync().ConfigureAwait(False)
                                If Volatile.Read(zwracajBlad) Then
                                    ctx.Response.StatusCode = 503
                                    ctx.Response.OutputStream.Close()
                                Else
                                    ctx.Response.StatusCode = 200
                                    ctx.Response.ContentType = "image/png"
                                    ctx.Response.ContentLength64 = png.Length
                                    Await ctx.Response.OutputStream.WriteAsync(png, 0, png.Length).ConfigureAwait(False)
                                    ctx.Response.OutputStream.Close()
                                End If
                            Catch
                                Exit While
                            End Try
                        End While
                    End Function)

                Try
                    Dim siatka As New Siatka(New Zasieg(500000, 500000, 500200, 500200), 1.0, 100)
                    ' Koło w lewym dolnym narożniku obejmuje 1 segment z 4 (w=1, k=1).
                    Dim srodek = UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(500040, 500040))
                    Dim obszar = ObszarPobierania.ZKola(srodek, 30.0, "Narożnik")
                    Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, UkladWspolrzednych.PL1992)
                    Assert.Equal(1, plan.WymienSegmentyDoPobrania().Count())

                    Dim zad1 As New ZadaniePobierania With {
                        .Folder = root & Path.DirectorySeparatorChar,
                        .Uklad = UkladWspolrzednych.PL1992,
                        .Siatka = siatka,
                        .AdresSerwera = url,
                        .Warstwy = New System.Collections.Generic.List(Of String) From {"test"},
                        .Format = "png",
                        .Prefiks = "s_",
                        .Numeracja = StylNumeracji.WierszKolumna,
                        .PlanObszaru = plan,
                        .LiczbaWatkow = 1,
                        .IloscProb = 1,
                        .PrzerwaSekundy = 1,
                        .LimitCzasuSekundy = 10
                    }

                    ' Przebieg 1: 503 -> 1 nieudany, brak plików spoza planu
                    Dim w1 = Await PobieranieSegmentow.PobierzAsync(zad1, Nothing, CancellationToken.None)
                    Assert.Equal(1, w1.Nieudane)
                    Dim kompl1 = KontrolaKompletnosciSesji.Sprawdz(root, siatka, UkladWspolrzednych.PL1992, "png", "s_", StylNumeracji.WierszKolumna, False, plan)
                    Assert.Equal(1L, kompl1.Brakujace)
                    Assert.Equal(3L, kompl1.PozaObrysem)

                    ' Przebieg 2 (wznowienie): 200 -> 1 pobrany, kompletna sesja, 0 plików spoza planu
                    Volatile.Write(zwracajBlad, False)
                    Dim w2 = Await PobieranieSegmentow.PobierzAsync(zad1, Nothing, CancellationToken.None)
                    Assert.Equal(0, w2.Nieudane)
                    Dim kompl2 = KontrolaKompletnosciSesji.Sprawdz(root, siatka, UkladWspolrzednych.PL1992, "png", "s_", StylNumeracji.WierszKolumna, False, plan)
                    Assert.True(kompl2.CzyKompletna)
                    Assert.Single(Directory.GetFiles(root, "s_*.png"))
                Finally
                    ctsSrv.Cancel()
                    listener.Stop()
                    If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
                End Try
            End Using
        End Using
    End Function

End Class
