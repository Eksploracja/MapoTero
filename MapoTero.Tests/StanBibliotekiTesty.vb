'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core
Imports Xunit

Public Class StanBibliotekiTesty

    <Fact>
    Public Sub OkreslPustyStan_ZwracaNiePustyGdySaWidoczneRekordy()
        Dim ctx As New KontekstStanuBiblioteki With {
            .LiczbaWidocznych = 3,
            .LiczbaWszystkich = 5,
            .MaDostepnaLokalizacje = True,
            .CzyWykonanoSkan = True
        }
        Assert.Equal(PustyStanBiblioteki.NiePusty, LogikaStanuBiblioteki.OkreslPustyStan(ctx))
    End Sub

    <Fact>
    Public Sub OkreslPustyStan_RozrozniaWszystkieStanyPustejBiblioteki()
        Assert.Equal(
            PustyStanBiblioteki.TrwaPierwszeSkanowanie,
            LogikaStanuBiblioteki.OkreslPustyStan(New KontekstStanuBiblioteki With {
                .TrwaSkan = True,
                .MaDostepnaLokalizacje = True
            }))

        Assert.Equal(
            PustyStanBiblioteki.BrakDostepnychLokalizacji,
            LogikaStanuBiblioteki.OkreslPustyStan(New KontekstStanuBiblioteki With {
                .MaDostepnaLokalizacje = False
            }))

        Assert.Equal(
            PustyStanBiblioteki.PierwszeUruchomienieBrakSkanu,
            LogikaStanuBiblioteki.OkreslPustyStan(New KontekstStanuBiblioteki With {
                .MaDostepnaLokalizacje = True,
                .CzyWykonanoSkan = False
            }))

        Assert.Equal(
            PustyStanBiblioteki.BrakMapWWybranymObszarze,
            LogikaStanuBiblioteki.OkreslPustyStan(New KontekstStanuBiblioteki With {
                .LiczbaWszystkich = 4,
                .MaDostepnaLokalizacje = True,
                .CzyWykonanoSkan = True,
                .CzyFiltrObszaruAktywny = True,
                .CzyInneFiltryAktywne = False
            }))

        Assert.Equal(
            PustyStanBiblioteki.BrakWynikowFiltrowania,
            LogikaStanuBiblioteki.OkreslPustyStan(New KontekstStanuBiblioteki With {
                .LiczbaWszystkich = 4,
                .MaDostepnaLokalizacje = True,
                .CzyWykonanoSkan = True,
                .CzyInneFiltryAktywne = True
            }))
    End Sub

    <Fact>
    Public Sub StatusRaportuDyskuICzyszczenie_BlokujeNieaktualnyRaport()
        Assert.Equal(StatusRaportuDysku.BrakRaportu, LogikaStanuBiblioteki.OkreslStatusRaportuDysku(False, False))
        Assert.Equal(StatusRaportuDysku.Aktualny, LogikaStanuBiblioteki.OkreslStatusRaportuDysku(True, False))
        Assert.Equal(StatusRaportuDysku.Nieaktualny, LogikaStanuBiblioteki.OkreslStatusRaportuDysku(True, True))

        Assert.False(LogikaStanuBiblioteki.CzyMoznaCzyscicBufor(False, False, False))
        Assert.False(LogikaStanuBiblioteki.CzyMoznaCzyscicBufor(True, True, False))
        Assert.False(LogikaStanuBiblioteki.CzyMoznaCzyscicBufor(True, False, True))
        Assert.True(LogikaStanuBiblioteki.CzyMoznaCzyscicBufor(True, False, False))
    End Sub

    <Theory>
    <InlineData(StanLokalizacji.Dostepna, "Dostępny")>
    <InlineData(StanLokalizacji.Odlaczona, "Odłączony")>
    <InlineData(StanLokalizacji.Niedostepna, "Niedostępny")>
    <InlineData(StanLokalizacji.WymagaPotwierdzenia, "Wymaga potwierdzenia")>
    Public Sub OpisStanuLokalizacji_ZwracaCzytelnyOpisPoPolsku(stan As StanLokalizacji, oczekiwany As String)
        Assert.Equal(oczekiwany, LogikaStanuBiblioteki.OpisStanuLokalizacji(stan))
    End Sub

    <Theory>
    <InlineData(StanLokalizacji.Dostepna, "✓ Dostępny")>
    <InlineData(StanLokalizacji.Odlaczona, "○ Odłączony")>
    <InlineData(StanLokalizacji.Niedostepna, "✕ Niedostępny")>
    <InlineData(StanLokalizacji.WymagaPotwierdzenia, "? Wymaga potwierdzenia")>
    Public Sub OpisStanuLokalizacjiZSymbolem_ZawieraSymbolIOpisPoPolsku(stan As StanLokalizacji, oczekiwany As String)
        Assert.Equal(oczekiwany, LogikaStanuBiblioteki.OpisStanuLokalizacjiZSymbolem(stan))
    End Sub

    <Theory>
    <InlineData(StanKompletnosciOpracowania.NieSprawdzono, "Nie sprawdzono")>
    <InlineData(StanKompletnosciOpracowania.Poprawna, "Poprawna")>
    <InlineData(StanKompletnosciOpracowania.Niepelna, "Niepełna")>
    <InlineData(StanKompletnosciOpracowania.ZProblemami, "Z problemami")>
    Public Sub OpisStanuKompletnosci_ZwracaPolskiOpis(stan As StanKompletnosciOpracowania, oczekiwany As String)
        Assert.Equal(oczekiwany, LogikaStanuBiblioteki.OpisStanuKompletnosci(stan))
    End Sub

    <Theory>
    <InlineData(ZrodloZasieguBiblioteki.Nieznany, "Nieznane")>
    <InlineData(ZrodloZasieguBiblioteki.MetadanePliku, "Metadane pliku")>
    <InlineData(ZrodloZasieguBiblioteki.OszacowanyZKafli, "Oszacowane z kafli")>
    <InlineData(ZrodloZasieguBiblioteki.ObszarPlanowanySesji, "Obszar planowany sesji")>
    Public Sub OpisZrodlaZasiegu_ZwracaPolskiOpis(zrodlo As ZrodloZasieguBiblioteki, oczekiwany As String)
        Assert.Equal(oczekiwany, LogikaStanuBiblioteki.OpisZrodlaZasiegu(zrodlo))
    End Sub

    <Theory>
    <InlineData(StatusPowiazaniaEksportu.Automatyczne, "Automatyczne")>
    <InlineData(StatusPowiazaniaEksportu.Reczne, "Ręczne")>
    <InlineData(StatusPowiazaniaEksportu.Niepotwierdzone, "Niepotwierdzone (plik zmieniony lub brak)")>
    <InlineData(StatusPowiazaniaEksportu.BrakPowiazania, "Brak powiązania")>
    <InlineData(StatusPowiazaniaEksportu.SesjaNiedostepna, "Sesja niedostępna")>
    Public Sub OpisStatusuPowiazania_ZwracaPolskiOpis(status As StatusPowiazaniaEksportu, oczekiwany As String)
        Assert.Equal(oczekiwany, LogikaStanuBiblioteki.OpisStatusuPowiazania(status))
    End Sub

    <Theory>
    <InlineData(KategoriaCzyszczeniaBufora.MiniaturyBiblioteki, "Miniatury biblioteki")>
    <InlineData(KategoriaCzyszczeniaBufora.GaleriaCache, "Podglądy galerii")>
    <InlineData(KategoriaCzyszczeniaBufora.KafleWmtsZakonczonychSesji, "Kafle WMTS")>
    <InlineData(KategoriaCzyszczeniaBufora.PlikiTymczasowe, "Pliki tymczasowe")>
    Public Sub OpisKategoriiCzyszczeniaBufora_ZwracaPolskiOpis(kategoria As KategoriaCzyszczeniaBufora, oczekiwany As String)
        Assert.Equal(oczekiwany, LogikaStanuBiblioteki.OpisKategoriiCzyszczeniaBufora(kategoria))
    End Sub

    <Fact>
    Public Sub FormatujPodsumowanie_RozrozniaPelnaIPrzefiltrowanaListe()
        Assert.Equal("124 opracowań · 86 map · 38 sesji", LogikaStanuBiblioteki.FormatujPodsumowanie(124, 124, 86, 38))
        Assert.Equal("12 z 124 opracowań · 86 map · 38 sesji", LogikaStanuBiblioteki.FormatujPodsumowanie(12, 124, 86, 38))
    End Sub

End Class
