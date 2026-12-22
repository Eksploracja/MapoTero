'Copyright (C) <2026>  pajakt
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>Rozpoznawanie pustej warstwy (bez sieci i bez plików).</summary>
Public Class PustaWarstwaTesty

    <Fact>
    Public Sub UdzialDanych_BielIPrzezroczystoscToBrakDanych()
        Dim biale = Enumerable.Repeat(Color.White.ToArgb(), 1000).ToArray()
        Assert.True(PustaWarstwa.CzyPusta(biale))
        Dim przezroczyste = Enumerable.Repeat(Color.FromArgb(10, 80, 80, 80).ToArgb(), 1000).ToArray()
        Assert.True(PustaWarstwa.CzyPusta(przezroczyste))
        'biały kadr odesłany mimo TRANSPARENT=TRUE też jest pusty
        Dim bialeNieprzezroczyste = Enumerable.Repeat(Color.FromArgb(255, 255, 255, 255).ToArgb(), 1000).ToArray()
        Assert.True(PustaWarstwa.CzyPusta(bialeNieprzezroczyste))
        Dim mapa = biale.ToArray()
        For i = 0 To 19
            mapa(i) = Color.Green.ToArgb()
        Next
        Assert.Equal(0.02, PustaWarstwa.UdzialDanych(mapa), 6)
        Assert.False(PustaWarstwa.CzyPusta(mapa))
    End Sub

    Private Shared Function Grupa(nazwa As String, Optional krycie As Integer = ZestawWarstw.PelneKrycie,
                                  Optional rola As RolaWarstwy = RolaWarstwy.Podklad,
                                  Optional tryb As TrybMieszania = TrybMieszania.Zwykly) As GrupaZapytania
        Dim g As New GrupaZapytania With {.Adres = "http://serwer/wms", .Krycie = krycie, .Rola = rola, .TrybMieszania = tryb}
        g.Warstwy.Add(nazwa)
        Return g
    End Function

    <Fact>
    Public Sub CzySprawdzac_PodkladICieniowanieTakNakladkaNie()
        Dim grupy As New List(Of GrupaZapytania) From {
            Grupa("mapa"), Grupa("isok_cien", 70, RolaWarstwy.Cieniowanie), Grupa("szlaki", rola:=RolaWarstwy.Nakladka), Grupa("inna")}
        Assert.True(PustaWarstwa.CzySprawdzac(grupy, 0))
        Assert.True(PustaWarstwa.CzySprawdzac(grupy, 1))
        Assert.False(PustaWarstwa.CzySprawdzac(grupy, 2))
        'pełny podkład nad innymi warstwami działa jak nakładka
        Assert.False(PustaWarstwa.CzySprawdzac(grupy, 3))
        'para „Tylko w lukach”: luki są w niej celowe
        Dim luki As New List(Of GrupaZapytania) From {Grupa("dol", tryb:=TrybMieszania.UzupelnijLuki), Grupa("gora")}
        Assert.False(PustaWarstwa.CzySprawdzac(luki, 0))
        Assert.False(PustaWarstwa.CzySprawdzac(luki, 1))
    End Sub

    <Fact>
    Public Sub GrupyZapytan_RolaZNazwyZbioruIWarstwy()
        Dim z As New ZestawWarstw()
        z.Dodaj("Raster", ZestawWarstw.PelneKrycie, "http://a/wms", "skany_map_topograficznych")
        z.Dodaj("isok_cien", 70, "http://b/wms", "numer_mod_terenu_cieniowanie")
        z.Dodaj("trasy", ZestawWarstw.PelneKrycie, "http://c/wms", "Waymarked_Trails")
        Dim grupy = z.GrupyZapytan()
        Assert.Equal(RolaWarstwy.Podklad, grupy(0).Rola)
        Assert.Equal(RolaWarstwy.Cieniowanie, grupy(1).Rola)
        Assert.Equal(RolaWarstwy.Nakladka, grupy(2).Rola)
    End Sub

    <Fact>
    Public Sub PrzerwyZTekstu_OdczytZapisIPustePole()
        Assert.Equal({30, 120, 300}, PustaWarstwa.PrzerwyZTekstu("30; 120;300"))
        Assert.Equal({5, 3600}, PustaWarstwa.PrzerwyZTekstu("5, abc, 99999"))
        Assert.Empty(PustaWarstwa.PrzerwyZTekstu(""))
        Assert.Equal("30; 120; 300", PustaWarstwa.TekstPrzerw(PustaWarstwa.DomyslnePrzerwySekundy))
    End Sub

    <Fact>
    Public Sub BladTekstuPrzerw_Walidacja()
        Assert.Equal("", PustaWarstwa.BladTekstuPrzerw(""))
        Assert.Equal("", PustaWarstwa.BladTekstuPrzerw("   "))
        Assert.Equal("", PustaWarstwa.BladTekstuPrzerw("30; 120; 300"))
        Assert.Equal("", PustaWarstwa.BladTekstuPrzerw("0, 60 3600"))
        Assert.NotEqual("", PustaWarstwa.BladTekstuPrzerw("30; abc"))
        Assert.NotEqual("", PustaWarstwa.BladTekstuPrzerw("-5"))
        Assert.NotEqual("", PustaWarstwa.BladTekstuPrzerw("3601"))
        Assert.NotEqual("", PustaWarstwa.BladTekstuPrzerw("1;2;3;4;5;6;7;8;9;10;11"))
    End Sub

    <Fact>
    Public Sub Opis_WarstwaILiczbaSegmentow()
        Dim lista As New List(Of PustaWarstwaSegmentu) From {
            New PustaWarstwaSegmentu With {.Wiersz = 1, .Kolumna = 1, .Warstwa = "Raster_10_1965"},
            New PustaWarstwaSegmentu With {.Wiersz = 1, .Kolumna = 2, .Warstwa = "Raster_10_1965"},
            New PustaWarstwaSegmentu With {.Wiersz = 2, .Kolumna = 1, .Warstwa = "isok_cien"}}
        Dim opis = PustaWarstwa.Opis(lista)
        Assert.Contains("Raster_10_1965" & ChrW(&H201D) & ": 2 segmenty", opis)
        Assert.Contains("isok_cien" & ChrW(&H201D) & ": 1 segment", opis)
    End Sub
End Class

''' <summary>
''' Ponawianie segmentów z pustym podkładem: lokalny serwer na 127.0.0.1 zwraca pusty (biały) obraz podkładu,
''' jak serwer TOPO_SERIA Geoportalu, który losowo odsyłał pusty kadr dla obszaru z danymi.
''' </summary>
<Trait("Kategoria", "Wolne")>
Public Class PustaWarstwaPobieranieTesty

    Private NotInheritable Class Serwer
        Implements IDisposable

        Private ReadOnly _nasluch As New TcpListener(IPAddress.Loopback, 0)
        Private ReadOnly _odpowiedz As Func(Of String, Byte())

        Public Sub New(odpowiedz As Func(Of String, Byte()))
            _odpowiedz = odpowiedz
            _nasluch.Start()
            Task.Run(AddressOf Obsluguj)
        End Sub

        Public Function Adres(sciezka As String) As String
            Return "http://127.0.0.1:" & DirectCast(_nasluch.LocalEndpoint, IPEndPoint).Port & "/" & sciezka &
                   "?request=GetMap&version=1.3.0&CRS=EPSG:2180&layers="
        End Function

        Private Async Function Obsluguj() As Task
            Do
                Dim klient As TcpClient
                Try
                    klient = Await _nasluch.AcceptTcpClientAsync()
                Catch
                    Exit Do
                End Try
                Dim k = klient
                Dim __ = Task.Run(Sub() Odpowiedz(k))
            Loop
        End Function

        Private Sub Odpowiedz(klient As TcpClient)
            Using klient
                Dim s = klient.GetStream()
                Dim bufor(8191) As Byte
                Dim naglowek As New StringBuilder()
                Do
                    Dim n = s.Read(bufor, 0, bufor.Length)
                    If n <= 0 Then Exit Do
                    naglowek.Append(Encoding.ASCII.GetString(bufor, 0, n))
                Loop Until naglowek.ToString().Contains(vbCrLf & vbCrLf)
                Dim tresc = _odpowiedz(naglowek.ToString().Split({vbCrLf}, StringSplitOptions.None)(0))
                Dim odp = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK" & vbCrLf & "Content-Type: image/png" & vbCrLf &
                                                  "Content-Length: " & tresc.Length & vbCrLf & "Connection: close" & vbCrLf & vbCrLf)
                s.Write(odp, 0, odp.Length)
                s.Write(tresc, 0, tresc.Length)
            End Using
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            _nasluch.Stop()
        End Sub
    End Class

    Private Shared Function Png(kolor As Color) As Byte()
        Using bmp As New Bitmap(64, 64, PixelFormat.Format32bppArgb)
            Using g = Graphics.FromImage(bmp)
                g.Clear(kolor)
            End Using
            Using ms As New MemoryStream()
                bmp.Save(ms, ImageFormat.Png)
                Return ms.ToArray()
            End Using
        End Using
    End Function

    Private Shared ReadOnly Bialy As Byte() = Png(Color.White)
    Private Shared ReadOnly Zielony As Byte() = Png(Color.Green)
    Private Shared ReadOnly Cien As Byte() = Png(Color.FromArgb(160, 90, 90, 90))
    Private Shared ReadOnly Przezroczysty As Byte() = Png(Color.Transparent)

    ''' <summary>Jeden segment 64 px: podkład „mapa” i cieniowanie „isok_cien” (krycie 70%, osobna grupa).</summary>
    Private Shared Function Zadanie(serwer As Serwer, folder As String) As ZadaniePobierania
        Return New ZadaniePobierania With {
            .AdresSerwera = serwer.Adres("wms"), .Warstwy = New List(Of String) From {"mapa", "isok_cien"},
            .Krycia = New List(Of Integer) From {100, 70}, .Uklad = UkladWspolrzednych.PL1992,
            .Siatka = New Siatka(New Zasieg(500000, 600000, 500064, 600064), 1.0, 64), .Format = "png", .Folder = folder,
            .IloscProb = 1, .PrzerwaSekundy = 0, .LiczbaWatkow = 1, .LimitCzasuSekundy = 20,
            .PrzerwyPonowienPustych = {0, 0, 0}}
    End Function

    Private Shared Function NowyFolder() As String
        Dim f = Path.Combine(Path.GetTempPath(), "MapoTero_PustaWarstwa_" & Guid.NewGuid().ToString("N")) & Path.DirectorySeparatorChar
        Directory.CreateDirectory(f)
        Return f
    End Function

    Private Shared Async Function Wykonaj(test As Func(Of String, Task)) As Task
        Dim folder = NowyFolder()
        Dim przerwa = PobieranieSegmentow.PrzerwaSzybkiegoPonowieniaMs
        PobieranieSegmentow.PrzerwaSzybkiegoPonowieniaMs = 0
        Try
            Await test(folder)
        Finally
            PobieranieSegmentow.PrzerwaSzybkiegoPonowieniaMs = przerwa
            Try
                Directory.Delete(folder, True)
            Catch
            End Try
        End Try
    End Function

    <Fact>
    Public Async Function PodkladDwaRazyPusty_TrzeciaProbaPelnaUsuwaWpis() As Task
        Dim zapytaniaMapy As Integer = 0
        Using serwer As New Serwer(Function(w)
                                       If w.Contains("isok_cien") Then Return Cien
                                       Return If(Interlocked.Increment(zapytaniaMapy) <= 2, Bialy, Zielony)
                                   End Function)
            Await Wykonaj(
                Async Function(folder)
                    Dim z = Zadanie(serwer, folder)
                    Dim wynik = Await PobieranieSegmentow.PobierzAsync(z, Nothing, CancellationToken.None)

                    Assert.Equal(0, wynik.Nieudane)
                    Assert.Empty(wynik.PusteWarstwy)
                    'złożenie w głównej rundzie z natychmiastowym ponowieniem (2 puste), potem pierwsza runda ponawiania (pełny)
                    Assert.Equal(3, Volatile.Read(zapytaniaMapy))
                    Assert.Empty(StanSegmentowSesji.WczytajPusteWarstwy(folder, z.Siatka))
                    Using bmp As New Bitmap(Directory.GetFiles(folder, "_*.png").Single())
                        Dim k = bmp.GetPixel(10, 10)
                        Assert.True(k.G > k.R, "segment powinien zawierać podkład (zielony) pod cieniowaniem")
                    End Using
                End Function)
        End Using
    End Function

    <Fact>
    Public Async Function PodkladZawszePusty_ZgloszonyPoTrzechRundachIPonawianyPrzyWznowieniu() As Task
        Dim zapytaniaMapy As Integer = 0
        Using serwer As New Serwer(Function(w)
                                       If w.Contains("isok_cien") Then Return Cien
                                       Interlocked.Increment(zapytaniaMapy)
                                       Return Bialy
                                   End Function)
            Await Wykonaj(
                Async Function(folder)
                    Dim z = Zadanie(serwer, folder)
                    Dim wynik = Await PobieranieSegmentow.PobierzAsync(z, Nothing, CancellationToken.None)

                    'segment jest zapisany (nie brakuje go), ale zgłoszony z pustą warstwą
                    Assert.Equal(0, wynik.Nieudane)
                    Assert.Single(Directory.GetFiles(folder, "_*.png"))
                    Dim wpis = Assert.Single(wynik.PusteWarstwy)
                    Assert.Equal("mapa", wpis.Warstwa)
                    Assert.Equal(4, wpis.Proby)
                    '4 złożenia (główne + 3 rundy), każde z natychmiastowym ponowieniem
                    Assert.Equal(8, Volatile.Read(zapytaniaMapy))
                    Assert.Single(StanSegmentowSesji.WczytajPusteWarstwy(folder, z.Siatka))

                    'wznowienie („Ponów pobieranie”) składa segment od nowa, choć plik istnieje
                    z.PrzerwyPonowienPustych = Array.Empty(Of Integer)()
                    Dim ponowne = Await PobieranieSegmentow.PobierzAsync(z, Nothing, CancellationToken.None)
                    Assert.Equal(10, Volatile.Read(zapytaniaMapy))
                    Assert.Equal(5, Assert.Single(ponowne.PusteWarstwy).Proby)
                End Function)
        End Using
    End Function

    <Fact>
    Public Async Function PustaNakladka_NieJestZglaszana() As Task
        Dim zapytaniaNakladki As Integer = 0
        Using serwer As New Serwer(Function(w)
                                       If w.Contains("/nakladka") Then
                                           Interlocked.Increment(zapytaniaNakladki)
                                           Return Przezroczysty
                                       End If
                                       Return Zielony
                                   End Function)
            Await Wykonaj(
                Async Function(folder)
                    Dim z = Zadanie(serwer, folder)
                    z.Warstwy = New List(Of String) From {"mapa", "trasy"}
                    z.Krycia = New List(Of Integer) From {100, 100}
                    z.Adresy = New List(Of String) From {serwer.Adres("wms"), serwer.Adres("nakladka")}
                    z.Zbiory = New List(Of String) From {"", "Waymarked_Trails"}
                    Dim wynik = Await PobieranieSegmentow.PobierzAsync(z, Nothing, CancellationToken.None)

                    Assert.Equal(0, wynik.Nieudane)
                    Assert.Empty(wynik.PusteWarstwy)
                    Assert.Equal(1, Volatile.Read(zapytaniaNakladki))
                    Assert.False(File.Exists(Path.Combine(folder, StanSegmentowSesji.NazwaPliku)))
                End Function)
        End Using
    End Function
End Class
