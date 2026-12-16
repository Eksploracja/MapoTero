'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports MapoTero.Core
Imports Xunit

Public Class PowiazaniaEksportowTesty

    Private Shared Function UtworzFolderTymczasowy() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_PowiazaniaTest_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    <Fact>
    Public Sub ObslugujeRelacjeWieleDoWieluIWykrywaZmianePliku()
        Dim root = UtworzFolderTymczasowy()
        Try
            Dim konf = Path.Combine(root, "Konf")
            Dim sesja1 = Path.Combine(root, "Sesja_50k")
            Dim sesja2 = Path.Combine(root, "Sesja_25k")
            Directory.CreateDirectory(sesja1)
            Directory.CreateDirectory(sesja2)

            Dim wynikMbtiles = Path.Combine(root, "mapa.mbtiles")
            Dim wynikTif = Path.Combine(root, "arkusz.tif")
            File.WriteAllBytes(wynikMbtiles, {1, 2, 3, 4})
            File.WriteAllBytes(wynikTif, {5, 6, 7, 8})

            Dim rejestr As New RejestrPowiazanEksportow(konf)
            Assert.True(rejestr.SprobujZarejestrowacUdanyEksport(wynikMbtiles, "MBTiles", {sesja1, sesja2}))
            rejestr.ZapiszRecznePowiazanie(wynikTif, "GeoTIFF", {sesja1})

            Assert.Equal(2, rejestr.PobierzDlaSesji(sesja1).Count)
            Assert.Single(rejestr.PobierzDlaSesji(sesja2))

            Dim p1 = rejestr.PobierzDlaWyniku(wynikMbtiles)
            Assert.Equal(StatusPowiazaniaEksportu.Automatyczne, p1.Status)

            ' Podmiana / modyfikacja pliku wynikowego z zewnątrz unieważnia potwierdzenie.
            File.WriteAllBytes(wynikMbtiles, {1, 2, 3, 4, 5, 6})
            Dim pPoZmianie = rejestr.PobierzDlaWyniku(wynikMbtiles)
            Assert.Equal(StatusPowiazaniaEksportu.Niepotwierdzone, pPoZmianie.Status)
        Finally
            If Directory.Exists(root) Then Directory.Delete(root, recursive:=True)
        End Try
    End Sub

    <Fact>
    Public Sub NieudanyZapisDoRejestruNieRzucaWyjatku()
        Dim rejestr As New RejestrPowiazanEksportow("C:\NieistniejacyFolder")
        Assert.False(rejestr.SprobujZarejestrowacUdanyEksport("C:\brak.mbtiles", "MBTiles", {"C:\sesja"}))
    End Sub

End Class
