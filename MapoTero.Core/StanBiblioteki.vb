'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

''' <summary>Stan pustej listy opracowań w zakładce Biblioteka.</summary>
Public Enum PustyStanBiblioteki
    NiePusty = 0
    TrwaPierwszeSkanowanie = 1
    BrakDostepnychLokalizacji = 2
    PierwszeUruchomienieBrakSkanu = 3
    BrakMapWWybranymObszarze = 4
    BrakWynikowFiltrowania = 5
End Enum

''' <summary>Status aktualności pełnego raportu zajętości dysku.</summary>
Public Enum StatusRaportuDysku
    BrakRaportu = 0
    Aktualny = 1
    Nieaktualny = 2
End Enum

''' <summary>Status kompletności sesji lub mapy niezależny od aktualnej dostępności nośnika.</summary>
Public Enum StanKompletnosciOpracowania
    NieSprawdzono = 0
    Poprawna = 1
    Niepelna = 2
    ZProblemami = 3
End Enum

''' <summary>Pochodzenie zasięgu przestrzennego ustalonego przez bibliotekę.</summary>
Public Enum ZrodloZasieguBiblioteki
    Nieznany = 0
    MetadanePliku = 1
    OszacowanyZKafli = 2
    ObszarPlanowanySesji = 3
End Enum

''' <summary>Status powiązania gotowej mapy z sesjami źródłowymi.</summary>
Public Enum StatusPowiazaniaEksportu
    Automatyczne = 0
    Reczne = 1
    Niepotwierdzone = 2
    BrakPowiazania = 3
    SesjaNiedostepna = 4
End Enum

''' <summary>Parametry wejściowe do wyznaczenia pustego stanu biblioteki.</summary>
Public NotInheritable Class KontekstStanuBiblioteki
    Public Property LiczbaWidocznych As Integer
    Public Property LiczbaWszystkich As Integer
    Public Property TrwaSkan As Boolean
    Public Property MaDostepnaLokalizacje As Boolean
    Public Property CzyWykonanoSkan As Boolean
    Public Property CzyFiltrObszaruAktywny As Boolean
    Public Property CzyInneFiltryAktywne As Boolean
End Class

''' <summary>Czysta logika stanów biblioteki, aktualności raportu dysku i opisów lokalizacji.</summary>
Public NotInheritable Class LogikaStanuBiblioteki

    Private Sub New()
    End Sub

    Public Shared Function OkreslPustyStan(kontekst As KontekstStanuBiblioteki) As PustyStanBiblioteki
        If kontekst Is Nothing Then Return PustyStanBiblioteki.PierwszeUruchomienieBrakSkanu
        If kontekst.LiczbaWidocznych > 0 Then Return PustyStanBiblioteki.NiePusty

        If kontekst.TrwaSkan AndAlso kontekst.LiczbaWszystkich = 0 Then
            Return PustyStanBiblioteki.TrwaPierwszeSkanowanie
        End If

        If Not kontekst.MaDostepnaLokalizacje AndAlso kontekst.LiczbaWszystkich = 0 Then
            Return PustyStanBiblioteki.BrakDostepnychLokalizacji
        End If

        If kontekst.LiczbaWszystkich = 0 AndAlso Not kontekst.CzyWykonanoSkan Then
            Return PustyStanBiblioteki.PierwszeUruchomienieBrakSkanu
        End If

        If kontekst.CzyFiltrObszaruAktywny AndAlso Not kontekst.CzyInneFiltryAktywne Then
            Return PustyStanBiblioteki.BrakMapWWybranymObszarze
        End If

        If kontekst.CzyInneFiltryAktywne OrElse kontekst.CzyFiltrObszaruAktywny Then
            Return PustyStanBiblioteki.BrakWynikowFiltrowania
        End If

        Return PustyStanBiblioteki.PierwszeUruchomienieBrakSkanu
    End Function

    Public Shared Function OkreslStatusRaportuDysku(maRaport As Boolean, raportNieaktualny As Boolean) As StatusRaportuDysku
        If Not maRaport Then Return StatusRaportuDysku.BrakRaportu
        If raportNieaktualny Then Return StatusRaportuDysku.Nieaktualny
        Return StatusRaportuDysku.Aktualny
    End Function

    Public Shared Function CzyMoznaCzyscicBufor(maRaport As Boolean, raportNieaktualny As Boolean, trwaSkan As Boolean) As Boolean
        Return maRaport AndAlso Not raportNieaktualny AndAlso Not trwaSkan
    End Function

    Public Shared Function OpisStanuLokalizacji(stan As StanLokalizacji) As String
        Select Case stan
            Case StanLokalizacji.Dostepna
                Return "Dostępny"
            Case StanLokalizacji.Odlaczona
                Return "Odłączony"
            Case StanLokalizacji.Niedostepna
                Return "Niedostępny"
            Case StanLokalizacji.WymagaPotwierdzenia
                Return "Wymaga potwierdzenia"
            Case Else
                Return stan.ToString()
        End Select
    End Function

    Public Shared Function OpisStanuLokalizacjiZSymbolem(stan As StanLokalizacji) As String
        Select Case stan
            Case StanLokalizacji.Dostepna
                Return "✓ Dostępny"
            Case StanLokalizacji.Odlaczona
                Return "○ Odłączony"
            Case StanLokalizacji.Niedostepna
                Return "✕ Niedostępny"
            Case StanLokalizacji.WymagaPotwierdzenia
                Return "? Wymaga potwierdzenia"
            Case Else
                Return stan.ToString()
        End Select
    End Function

    Public Shared Function OpisStanuKompletnosci(stan As StanKompletnosciOpracowania) As String
        Select Case stan
            Case StanKompletnosciOpracowania.NieSprawdzono
                Return "Nie sprawdzono"
            Case StanKompletnosciOpracowania.Poprawna
                Return "Poprawna"
            Case StanKompletnosciOpracowania.Niepelna
                Return "Niepełna"
            Case StanKompletnosciOpracowania.ZProblemami
                Return "Z problemami"
            Case Else
                Return stan.ToString()
        End Select
    End Function

    Public Shared Function OpisZrodlaZasiegu(zrodlo As ZrodloZasieguBiblioteki) As String
        Select Case zrodlo
            Case ZrodloZasieguBiblioteki.Nieznany
                Return "Nieznane"
            Case ZrodloZasieguBiblioteki.MetadanePliku
                Return "Metadane pliku"
            Case ZrodloZasieguBiblioteki.OszacowanyZKafli
                Return "Oszacowane z kafli"
            Case ZrodloZasieguBiblioteki.ObszarPlanowanySesji
                Return "Obszar planowany sesji"
            Case Else
                Return zrodlo.ToString()
        End Select
    End Function

    Public Shared Function OpisStatusuPowiazania(status As StatusPowiazaniaEksportu) As String
        Select Case status
            Case StatusPowiazaniaEksportu.Automatyczne
                Return "Automatyczne"
            Case StatusPowiazaniaEksportu.Reczne
                Return "Ręczne"
            Case StatusPowiazaniaEksportu.Niepotwierdzone
                Return "Niepotwierdzone (plik zmieniony lub brak)"
            Case StatusPowiazaniaEksportu.BrakPowiazania
                Return "Brak powiązania"
            Case StatusPowiazaniaEksportu.SesjaNiedostepna
                Return "Sesja niedostępna"
            Case Else
                Return status.ToString()
        End Select
    End Function

    Public Shared Function OpisKategoriiZajetosciDysku(kategoria As KategoriaZajetosciDysku) As String
        Select Case kategoria
            Case KategoriaZajetosciDysku.GotoweMapy
                Return "Gotowe mapy"
            Case KategoriaZajetosciDysku.SegmentySesji
                Return "Segmenty sesji"
            Case KategoriaZajetosciDysku.KaflePomocnicze
                Return "Kafle pomocnicze (WMTS)"
            Case KategoriaZajetosciDysku.PodkladMapy
                Return "Bufor podkładu (GMap.NET)"
            Case KategoriaZajetosciDysku.Galeria
                Return "Podglądy galerii"
            Case KategoriaZajetosciDysku.Tymczasowe
                Return "Pliki tymczasowe"
            Case KategoriaZajetosciDysku.KonfiguracjaIGeoreferencja
                Return "Konfiguracja i georeferencja"
            Case KategoriaZajetosciDysku.Pozostale
                Return "Pozostałe pliki w badanych folderach"
            Case Else
                Return kategoria.ToString()
        End Select
    End Function

    Public Shared Function OpisKategoriiCzyszczeniaBufora(kategoria As KategoriaCzyszczeniaBufora) As String
        Select Case kategoria
            Case KategoriaCzyszczeniaBufora.MiniaturyBiblioteki
                Return "Miniatury biblioteki"
            Case KategoriaCzyszczeniaBufora.GaleriaCache
                Return "Podglądy galerii"
            Case KategoriaCzyszczeniaBufora.KafleWmtsZakonczonychSesji
                Return "Kafle WMTS"
            Case KategoriaCzyszczeniaBufora.PlikiTymczasowe
                Return "Pliki tymczasowe"
            Case Else
                Return kategoria.ToString()
        End Select
    End Function

    Public Shared Function FormatujPodsumowanie(liczbaWidocznych As Integer,
                                              liczbaWszystkich As Integer,
                                              liczbaMap As Integer,
                                              liczbaSesji As Integer) As String
        Dim poczatek = If(liczbaWidocznych = liczbaWszystkich,
                          $"{liczbaWszystkich} opracowań",
                          $"{liczbaWidocznych} z {liczbaWszystkich} opracowań")
        Return $"{poczatek} · {liczbaMap} map · {liczbaSesji} sesji"
    End Function

End Class
