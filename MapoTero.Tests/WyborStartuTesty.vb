'Copyright (C) <2026>  MapoTero
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO
Imports System.Text
Imports MapoTero.Core
Imports Xunit

Public Class WyborStartuTesty

    <Fact>
    Public Sub CzyPokazac_PierwszyStartZawsze_PozniejWedlugUstawienia()
        Assert.True(WyborStartu.CzyPokazac(istniejePlikUstawien:=False, pokazWyborStartu:=False, trybTestowy:=False))
        Assert.True(WyborStartu.CzyPokazac(istniejePlikUstawien:=True, pokazWyborStartu:=True, trybTestowy:=False))
        Assert.False(WyborStartu.CzyPokazac(istniejePlikUstawien:=True, pokazWyborStartu:=False, trybTestowy:=False))
    End Sub

    <Fact>
    Public Sub CzyPokazac_NigdyWTrybieTestowym()
        Assert.False(WyborStartu.CzyPokazac(istniejePlikUstawien:=False, pokazWyborStartu:=True, trybTestowy:=True))
    End Sub

    <Fact>
    Public Sub PokazywacPonownie_OdwrotnoscPolaNiePokazuj()
        Assert.False(WyborStartu.PokazywacPonownie(niePokazujPonownie:=True))
        Assert.True(WyborStartu.PokazywacPonownie(niePokazujPonownie:=False))
    End Sub

    <Fact>
    Public Sub PlikStarszejWersjiBezWpisu_NiePokazujeOkna()
        ' lastsettings.txt sprzed tej funkcji nie ma wpisu - dotychczasowy użytkownik nie powinien zobaczyć okna
        Dim plik = Path.Combine(Path.GetTempPath(), "mapotero_wybor_startu_" & Guid.NewGuid().ToString("N") & ".txt")
        Try
            File.WriteAllText(plik, "folder segmentow" & vbCrLf & "C:\mapy" & vbCrLf, Encoding.UTF8)
            Dim u = PlikUstawien.Wczytaj(plik, Encoding.UTF8)
            Assert.False(u.Logiczna(WyborStartu.NazwaUstawienia, False))
            Assert.False(WyborStartu.CzyPokazac(True, u.Logiczna(WyborStartu.NazwaUstawienia, False), False))
        Finally
            File.Delete(plik)
        End Try
    End Sub

End Class
