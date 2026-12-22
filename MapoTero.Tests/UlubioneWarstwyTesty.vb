'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class UlubioneWarstwyTesty

    Private Shared Function TymczasowyPlik() As String
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTeroTesty_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Return Path.Combine(folder, UlubioneWarstwy.NazwaPliku)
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
    Public Sub DodawanieUnikalnoscZmianaKolejnosciIZapis()
        Dim plik = TymczasowyPlik()
        Try
            Dim u As New UlubioneWarstwy()
            Dim w1 = New OdnosnikWarstwy("z1", "L1", TypUslugiMapowej.Wms, "Warstwa 1")
            Dim w2 = New OdnosnikWarstwy("z2", "L2", TypUslugiMapowej.Xyz, "Warstwa 2")

            Assert.True(u.Dodaj(w1))
            Assert.False(u.Dodaj(New OdnosnikWarstwy("Z1", "L1", TypUslugiMapowej.Wms, "Warstwa 1 alias")))
            Assert.True(u.Dodaj(w2))
            Assert.Equal(2, u.Liczba)

            Assert.True(u.Przesun(w2, -1))
            Assert.False(u.Przesun(w2, -1))
            Assert.Equal("L2", u.Pozycje(0).Warstwa)
            Assert.Equal("L1", u.Pozycje(1).Warstwa)

            u.Zapisz(plik)
            Dim odczyt = UlubioneWarstwy.Wczytaj(plik)
            Assert.Equal(StanOdczytuListyWarstw.Ok, odczyt.Stan)
            Assert.Equal(2, odczyt.Lista.Liczba)
            Assert.Equal("L2", odczyt.Lista.Pozycje(0).Warstwa)
            Assert.Equal("L1", odczyt.Lista.Pozycje(1).Warstwa)
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub BrakPlikuDajePustaListe()
        Dim plik = TymczasowyPlik()
        Try
            Dim odczyt = UlubioneWarstwy.Wczytaj(plik)
            Assert.Equal(StanOdczytuListyWarstw.BrakPliku, odczyt.Stan)
            Assert.Equal(0, odczyt.Lista.Liczba)
            Assert.False(odczyt.Lista.CzyZablokowanyZapis)
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub UszkodzonyJsonLubNowszaWersjaNiePozwalaNadpisacPliku()
        Dim plik = TymczasowyPlik()
        Try
            File.WriteAllText(plik, "{ uszkodzony json")
            Dim odczyt = UlubioneWarstwy.Wczytaj(plik)
            Assert.Equal(StanOdczytuListyWarstw.Uszkodzony, odczyt.Stan)
            Assert.True(odczyt.Lista.CzyZablokowanyZapis)
            Assert.Throws(Of InvalidOperationException)(Sub() odczyt.Lista.Zapisz(plik))
            Assert.Equal("{ uszkodzony json", File.ReadAllText(plik))

            File.WriteAllText(plik, "{ ""Wersja"": 99, ""Pozycje"": [] }")
            Dim nowszy = UlubioneWarstwy.Wczytaj(plik)
            Assert.Equal(StanOdczytuListyWarstw.NowszaWersja, nowszy.Stan)
            Assert.True(nowszy.Lista.CzyZablokowanyZapis)
            Assert.Throws(Of InvalidOperationException)(Sub() nowszy.Lista.Zapisz(plik))
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub ZastosujZmianeNaPlikuZachowujeZmianyDrugiegoZapisu()
        Dim plik = TymczasowyPlik()
        Try
            Dim r1 = UlubioneWarstwy.ZastosujZmianeNaPliku(plik, Function(l) l.Dodaj(New OdnosnikWarstwy("z1", "A", TypUslugiMapowej.Wms, "A")))
            Dim r2 = UlubioneWarstwy.ZastosujZmianeNaPliku(plik, Function(l) l.Dodaj(New OdnosnikWarstwy("z2", "B", TypUslugiMapowej.Wms, "B")))

            Assert.True(r1.Zapisano AndAlso r1.Zmieniono)
            Assert.True(r2.Zapisano AndAlso r2.Zmieniono)
            Assert.Equal(2, r2.Lista.Liczba)

            Dim odczyt = UlubioneWarstwy.Wczytaj(plik)
            Assert.Equal(2, odczyt.Lista.Liczba)
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub ZapisDoPlikuTylkoDoOdczytuZglaszaBladIBezUtartyPoprzedniejListy()
        Dim plik = TymczasowyPlik()
        Try
            Dim u As New UlubioneWarstwy()
            u.Dodaj(New OdnosnikWarstwy("z1", "A", TypUslugiMapowej.Wms, "A"))
            u.Zapisz(plik)

            File.SetAttributes(plik, FileAttributes.ReadOnly)
            u.Dodaj(New OdnosnikWarstwy("z2", "B", TypUslugiMapowej.Wms, "B"))
            Assert.ThrowsAny(Of Exception)(Sub() u.Zapisz(plik))

            File.SetAttributes(plik, FileAttributes.Normal)
            Dim odczyt = UlubioneWarstwy.Wczytaj(plik)
            Assert.Equal(1, odczyt.Lista.Liczba)
            Assert.Equal("A", odczyt.Lista.Pozycje(0).Warstwa)
        Finally
            If File.Exists(plik) Then File.SetAttributes(plik, FileAttributes.Normal)
            UsunFolder(plik)
        End Try
    End Sub

    ''' <summary>Antywirus, kopia zapasowa albo druga kopia programu trzymają plik otwarty przez ułamek sekundy.</summary>
    <Fact>
    Public Sub ChwilowaBlokadaPlikuNieOdrzucaZmiany()
        Dim plik = TymczasowyPlik()
        Try
            UlubioneWarstwy.ZastosujZmianeNaPliku(plik, Function(l) l.Dodaj(New OdnosnikWarstwy("z1", "A", TypUslugiMapowej.Wms, "A")))
            Dim blokada = New FileStream(plik, FileMode.Open, FileAccess.Read, FileShare.None)
            Dim zwolnienie = Task.Run(Sub()
                                          Thread.Sleep(120)
                                          blokada.Dispose()
                                      End Sub)
            Dim wynik = UlubioneWarstwy.ZastosujZmianeNaPliku(plik, Function(l) l.Dodaj(New OdnosnikWarstwy("z2", "B", TypUslugiMapowej.Wms, "B")))
            zwolnienie.Wait()

            Assert.Equal("", wynik.Blad)
            Assert.Equal(2, UlubioneWarstwy.Wczytaj(plik).Lista.Liczba)
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub PlikZablokowanyNieJestZglaszanyJakoUszkodzony()
        Dim plik = TymczasowyPlik()
        Try
            File.WriteAllText(plik, "{ ""Wersja"": 1, ""Pozycje"": [] }")
            Using New FileStream(plik, FileMode.Open, FileAccess.Read, FileShare.None)
                Dim odczyt = UlubioneWarstwy.Wczytaj(plik)
                Assert.NotEqual(StanOdczytuListyWarstw.Uszkodzony, odczyt.Stan)
                Assert.NotEqual(StanOdczytuListyWarstw.Ok, odczyt.Stan)
                Assert.True(odczyt.Lista.CzyZablokowanyZapis)
            End Using
        Finally
            UsunFolder(plik)
        End Try
    End Sub

    <Fact>
    Public Sub NazwaWarstwyZeSpacjaNaKoncuJestDostepna()
        Dim p As New PlikWarstw With {.Adres = "https://example.test/wms?", .Typ = TypUslugiMapowej.Wms}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "orto "})
        Dim indeks As New IndeksWarstwZbiorow()
        indeks.DodajZbior("z", p)

        Dim dop = indeks.Dopasuj(New OdnosnikWarstwy("z", "orto ", TypUslugiMapowej.Wms, "Orto"))
        Assert.True(dop.Dostepna)
        Assert.Equal("orto ", dop.Warstwa.Nazwa)
    End Sub

End Class
