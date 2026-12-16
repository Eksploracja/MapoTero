'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.IO
Imports MapoTero.Core
Imports Xunit

Public Class LokalizacjeBibliotekiTesty

    Private NotInheritable Class AtrapaDostawcyWoluminow
        Implements IDostawcaWoluminow

        Public Property Woluminy As New List(Of InformacjaOWoluminie)()

        Public Function PobierzInformacjeDlaSciezki(sciezka As String) As InformacjaOWoluminie Implements IDostawcaWoluminow.PobierzInformacjeDlaSciezki
            Dim korzen = ZarzadcaLokalizacji.NormalizujSciezke(Path.GetPathRoot(sciezka))
            Return Woluminy.Find(Function(w) String.Equals(ZarzadcaLokalizacji.NormalizujSciezke(w.SciezkaKorzenia), korzen, StringComparison.OrdinalIgnoreCase))
        End Function

        Public Function PobierzDostepneWoluminy() As IReadOnlyList(Of InformacjaOWoluminie) Implements IDostawcaWoluminow.PobierzDostepneWoluminy
            Return Woluminy
        End Function
    End Class

    <Fact>
    Public Sub UsunNakladajaceSieSciezki_RedukujeZagniezdzeniaZGranicaKatalogu()
        Dim wejscie = {
            "D:\Mapy\Gory_Sowie\",
            "D:\Mapy",
            "D:\Mapy2\Sudety",
            "d:\mapy\gory_sowie"
        }

        Dim wynik = ZarzadcaLokalizacji.UsunNakladajaceSieSciezki(wejscie)

        Assert.Equal(2, wynik.Count)
        Assert.Contains("D:\Mapy", wynik, StringComparer.OrdinalIgnoreCase)
        Assert.Contains("D:\Mapy2\Sudety", wynik, StringComparer.OrdinalIgnoreCase)
    End Sub

    <Fact>
    Public Sub CzyZagniezdzona_NieMyliPodobnychPrefiksowKatalogow()
        Assert.True(ZarzadcaLokalizacji.CzyZagniezdzona("D:\Mapy\Sesja1", "D:\Mapy"))
        Assert.False(ZarzadcaLokalizacji.CzyZagniezdzona("D:\Mapy2\Sesja1", "D:\Mapy"))
    End Sub

    <Fact>
    Public Sub OdswiezStanLokalizacji_RozpoznajeZmianeLiteryTegoSamegoWoluminu()
        Dim dostawca As New AtrapaDostawcyWoluminow()
        dostawca.Woluminy.Add(New InformacjaOWoluminie With {
            .SciezkaKorzenia = "F:\",
            .IdWoluminu = "\\?\Volume{11111111-1111-1111-1111-111111111111}\",
            .NumerSeryjny = &H12345678L,
            .NazwaWoluminu = "DyskMapy"
        })

        Dim zarzadca As New ZarzadcaLokalizacji(dostawca)
        Dim lok = zarzadca.UtworzLokalizacje("F:\Archiwum\Sudety")
        Assert.Equal("Archiwum\Sudety", lok.SciezkaWzgledna)

        ' Ten sam dysk zostaje podłączony pod literą G:\.
        dostawca.Woluminy.Clear()
        dostawca.Woluminy.Add(New InformacjaOWoluminie With {
            .SciezkaKorzenia = "G:\",
            .IdWoluminu = "\\?\Volume{11111111-1111-1111-1111-111111111111}\",
            .NumerSeryjny = &H12345678L,
            .NazwaWoluminu = "DyskMapy"
        })

        Dim stan = zarzadca.OdswiezStanLokalizacji(lok, Function(p) String.Equals(p, "G:\Archiwum\Sudety", StringComparison.OrdinalIgnoreCase))

        Assert.Equal(StanLokalizacji.Dostepna, stan)
        Assert.Equal("G:\Archiwum\Sudety", lok.OstatniaSciezka)
    End Sub

    <Fact>
    Public Sub OdswiezStanLokalizacji_NieUtozsamiaInnegoDyskuPodTaSamaLitera()
        Dim dostawca As New AtrapaDostawcyWoluminow()
        dostawca.Woluminy.Add(New InformacjaOWoluminie With {
            .SciezkaKorzenia = "F:\",
            .IdWoluminu = "\\?\Volume{11111111-1111-1111-1111-111111111111}\",
            .NumerSeryjny = &H11111111L
        })

        Dim zarzadca As New ZarzadcaLokalizacji(dostawca)
        Dim lok = zarzadca.UtworzLokalizacje("F:\Mapy")

        ' Pod literą F:\ zostaje podpięty zupełnie inny dysk.
        dostawca.Woluminy.Clear()
        dostawca.Woluminy.Add(New InformacjaOWoluminie With {
            .SciezkaKorzenia = "F:\",
            .IdWoluminu = "\\?\Volume{22222222-2222-2222-2222-222222222222}\",
            .NumerSeryjny = &H22222222L
        })

        Dim stan = zarzadca.OdswiezStanLokalizacji(lok, Function(p) True)

        Assert.Equal(StanLokalizacji.Odlaczona, stan)
        Assert.Equal("F:\Mapy", lok.OstatniaSciezka)
    End Sub

    <Fact>
    Public Sub SciezkaWzglednaIPelnaDlaPliku_DzialaPoZmianieLitery()
        Dim dostawca As New AtrapaDostawcyWoluminow()
        dostawca.Woluminy.Add(New InformacjaOWoluminie With {
            .SciezkaKorzenia = "E:\",
            .IdWoluminu = "\\?\Volume{AAAA}\",
            .NumerSeryjny = 1L
        })
        Dim zarzadca As New ZarzadcaLokalizacji(dostawca)
        Dim lok = zarzadca.UtworzLokalizacje("E:\Mapy")

        Dim wzgledna = ZarzadcaLokalizacji.SciezkaWzglednaDlaPliku(lok, "E:\Mapy\Sleza\mapa.mbtiles")
        Assert.Equal("Sleza\mapa.mbtiles", wzgledna)

        lok.OstatniaSciezka = "H:\Mapy"
        Assert.Equal("H:\Mapy\Sleza\mapa.mbtiles", ZarzadcaLokalizacji.PelnaSciezkaDlaPliku(lok, wzgledna))
    End Sub

End Class
