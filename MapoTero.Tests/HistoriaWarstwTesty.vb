'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class HistoriaWarstwTesty

    Private Shared Function TymczasowyPlik() As String
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTeroTesty_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Return Path.Combine(folder, HistoriaWarstw.NazwaPliku)
    End Function

    Private Shared Sub UsunFolder(sciezka As String)
        Try
            Dim folder = Path.GetDirectoryName(sciezka)
            If Not String.IsNullOrEmpty(folder) AndAlso Directory.Exists(folder) Then
                Directory.Delete(folder, recursive:=True)
            End If
        Catch
        End Try
    End Sub

    <Fact>
    Public Sub KolejnoscABA_DajeListeAB_ZNowymCzasem()
        Dim h As New HistoriaWarstw()
        Dim a = New OdnosnikWarstwy("z", "A", TypUslugiMapowej.Wms, "A")
        Dim b = New OdnosnikWarstwy("z", "B", TypUslugiMapowej.Wms, "B")
        Dim t0 = New DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc)

        h.Zarejestruj(a, t0)
        h.Zarejestruj(b, t0.AddMinutes(1))
        h.Zarejestruj(a, t0.AddMinutes(2))

        Assert.Equal(2, h.Liczba)
        Assert.Equal("A", h.Wpisy(0).Odnosnik.Warstwa)
        Assert.Equal("B", h.Wpisy(1).Odnosnik.Warstwa)
        Assert.Equal(t0.AddMinutes(2), h.Wpisy(0).OstatnieUzycieUtc)
    End Sub

    <Fact>
    Public Sub Limit30UnikalnychWarstw()
        Dim h As New HistoriaWarstw()
        Dim t0 = New DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc)
        For i As Integer = 1 To 31
            h.Zarejestruj(New OdnosnikWarstwy("z", "W" & i, TypUslugiMapowej.Wms, "W" & i), t0.AddSeconds(i))
        Next

        Assert.Equal(30, h.Liczba)
        Assert.Equal("W31", h.Wpisy(0).Odnosnik.Warstwa)
        Assert.Equal("W2", h.Wpisy(29).Odnosnik.Warstwa)
    End Sub

    <Fact>
    Public Sub GrupaZachowujeKolejnoscOdGoryIWspolnyCzas()
        Dim h As New HistoriaWarstw()
        Dim t0 = New DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)
        Dim l1 = New OdnosnikWarstwy("z1", "Gorna", TypUslugiMapowej.Wms, "Górna")
        Dim l2 = New OdnosnikWarstwy("z2", "Srodkowa", TypUslugiMapowej.Wms, "Środkowa")
        Dim l3 = New OdnosnikWarstwy("z3", "Dolna", TypUslugiMapowej.Wmts, "Dolna")

        h.ZarejestrujGrupe({l1, l2, l3}, t0)

        Assert.Equal(3, h.Liczba)
        Assert.Equal("Gorna", h.Wpisy(0).Odnosnik.Warstwa)
        Assert.Equal("Srodkowa", h.Wpisy(1).Odnosnik.Warstwa)
        Assert.Equal("Dolna", h.Wpisy(2).Odnosnik.Warstwa)
        Assert.All(h.Wpisy, Sub(w) Assert.Equal(t0, w.OstatnieUzycieUtc))
    End Sub

    <Fact>
    Public Sub WylaczenieHistoriiPrzetrwaCzyszczenieIRestart()
        Dim plik = TymczasowyPlik()
        Try
            Dim h As New HistoriaWarstw()
            h.Zarejestruj(New OdnosnikWarstwy("z", "A", TypUslugiMapowej.Wms, "A"))
            h.Wlaczona = False
            Assert.False(h.Zarejestruj(New OdnosnikWarstwy("z", "B", TypUslugiMapowej.Wms, "B")))
            Assert.Equal(1, h.Liczba)

            h.Wyczysc()
            Assert.Equal(0, h.Liczba)
            Assert.False(h.Wlaczona)

            h.Zapisz(plik)
            Dim odczyt = HistoriaWarstw.Wczytaj(plik)
            Assert.Equal(StanOdczytuListyWarstw.Ok, odczyt.Stan)
            Assert.False(odczyt.Historia.Wlaczona)
            Assert.Equal(0, odczyt.Historia.Liczba)
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub ZestawJestPokazywanyOdWarstwyNaWierzchu()
        Dim zestaw As New ZestawWarstw()
        zestaw.Dodaj("podklad", adres:="https://a.test/wms?", zbior:="z")
        zestaw.Dodaj("srodek", adres:="https://a.test/wms?", zbior:="z")
        zestaw.Dodaj("wierzch", adres:="https://a.test/wms?", zbior:="z")
        Dim h As New HistoriaWarstw()
        h.ZarejestrujZestaw(zestaw.Warstwy, Function(w) New OdnosnikWarstwy(w.Zbior, w.Nazwa, TypUslugiMapowej.Wms, w.Nazwa))

        Assert.Equal({"wierzch", "srodek", "podklad"}, h.Wpisy.Select(Function(w) w.Odnosnik.Warstwa).ToArray())
    End Sub

    ''' <summary>Dwie kopie programu: druga miała w pamięci starą listę i jej zapis kasował wpisy oraz wyłączenie historii z pierwszej.</summary>
    <Fact>
    Public Sub DrugaKopiaProgramuNieKasujeWpisowAniUstawienia()
        Dim plik = TymczasowyPlik()
        Try
            Dim a = New OdnosnikWarstwy("z", "A", TypUslugiMapowej.Wms, "A")
            Dim b = New OdnosnikWarstwy("z", "B", TypUslugiMapowej.Wms, "B")
            HistoriaWarstw.ZastosujZmianeNaPliku(plik, Function(h) h.Zarejestruj(a))
            Dim druga = HistoriaWarstw.ZastosujZmianeNaPliku(plik, Function(h) h.Zarejestruj(b))
            Assert.Equal("", druga.Blad)
            Assert.Equal(2, druga.Historia.Liczba)

            HistoriaWarstw.ZastosujZmianeNaPliku(plik, Function(h)
                                                           h.Wlaczona = False
                                                           Return True
                                                       End Function)
            Dim poWylaczeniu = HistoriaWarstw.ZastosujZmianeNaPliku(plik, Function(h) h.Zarejestruj(New OdnosnikWarstwy("z", "C", TypUslugiMapowej.Wms, "C")))
            Assert.False(poWylaczeniu.Zmieniono)
            Assert.False(poWylaczeniu.Historia.Wlaczona)
            Assert.Equal(2, HistoriaWarstw.Wczytaj(plik).Historia.Liczba)
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub UszkodzonyPlikHistoriiNieJestNadpisywanyIZwracaBlad()
        Dim plik = TymczasowyPlik()
        Try
            File.WriteAllText(plik, "{ uszkodzony")
            Dim wynik = HistoriaWarstw.ZastosujZmianeNaPliku(plik, Function(h) h.Zarejestruj(New OdnosnikWarstwy("z", "A", TypUslugiMapowej.Wms, "A")))
            Assert.Contains("uszkodzony", wynik.Blad)
            Assert.False(wynik.Zapisano)
            Assert.Equal("{ uszkodzony", File.ReadAllText(plik))
        Finally
            UsunFolder(plik)
        End Try
    End Sub

End Class
