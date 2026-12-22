'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class SortowanieBibliotekiTesty

    Private Shared Function PrzykladoweElementy() As List(Of KluczSortowaniaBiblioteki)
        Return New List(Of KluczSortowaniaBiblioteki) From {
            New KluczSortowaniaBiblioteki With {
                .Nazwa = "Ślęża 25k",
                .Format = "MBTiles",
                .ModyfikacjaUtc = New DateTime(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc),
                .RozmiarBajty = 5000L,
                .Stan = StanLokalizacji.Dostepna
            },
            New KluczSortowaniaBiblioteki With {
                .Nazwa = "Beskid Mały",
                .Format = "Sesja",
                .ModyfikacjaUtc = New DateTime(2026, 5, 12, 8, 0, 0, DateTimeKind.Utc),
                .RozmiarBajty = 20000L,
                .Stan = StanLokalizacji.Odlaczona
            },
            New KluczSortowaniaBiblioteki With {
                .Nazwa = "Alpy 10k",
                .Format = "GeoTIFF",
                .ModyfikacjaUtc = New DateTime(2026, 5, 11, 9, 0, 0, DateTimeKind.Utc),
                .RozmiarBajty = 12000L,
                .Stan = StanLokalizacji.Niedostepna
            }
        }
    End Function

    <Fact>
    Public Sub Sortuj_PoNazwie_RosnacoIMalejaco()
        Dim dane = PrzykladoweElementy()

        Dim rosnaco = SortowanieBiblioteki.Sortuj(dane, Function(x) x, KolumnaSortowaniaBiblioteki.Nazwa, True)
        Assert.Equal({"Alpy 10k", "Beskid Mały", "Ślęża 25k"}, rosnaco.Select(Function(x) x.Nazwa))

        Dim malejaco = SortowanieBiblioteki.Sortuj(dane, Function(x) x, KolumnaSortowaniaBiblioteki.Nazwa, False)
        Assert.Equal({"Ślęża 25k", "Beskid Mały", "Alpy 10k"}, malejaco.Select(Function(x) x.Nazwa))
    End Sub

    <Fact>
    Public Sub Sortuj_PoDacieIRozmiarze_Malejaco()
        Dim dane = PrzykladoweElementy()

        Dim poDacie = SortowanieBiblioteki.Sortuj(dane, Function(x) x, KolumnaSortowaniaBiblioteki.Zmodyfikowano, False)
        Assert.Equal({"Beskid Mały", "Alpy 10k", "Ślęża 25k"}, poDacie.Select(Function(x) x.Nazwa))

        Dim poRozmiarze = SortowanieBiblioteki.Sortuj(dane, Function(x) x, KolumnaSortowaniaBiblioteki.Rozmiar, False)
        Assert.Equal({"Beskid Mały", "Alpy 10k", "Ślęża 25k"}, poRozmiarze.Select(Function(x) x.Nazwa))
    End Sub

    <Fact>
    Public Sub Sortuj_PoFormacieIStanie_RozstrzygaRemisPoNazwie()
        Dim dane = New List(Of KluczSortowaniaBiblioteki) From {
            New KluczSortowaniaBiblioteki With {.Nazwa = "Zebra", .Format = "MBTiles", .Stan = StanLokalizacji.Dostepna},
            New KluczSortowaniaBiblioteki With {.Nazwa = "Alfa", .Format = "MBTiles", .Stan = StanLokalizacji.Dostepna},
            New KluczSortowaniaBiblioteki With {.Nazwa = "Beta", .Format = "GeoTIFF", .Stan = StanLokalizacji.Niedostepna}
        }

        Dim poFormacie = SortowanieBiblioteki.Sortuj(dane, Function(x) x, KolumnaSortowaniaBiblioteki.Format, True)
        Assert.Equal({"Beta", "Alfa", "Zebra"}, poFormacie.Select(Function(x) x.Nazwa))

        Dim poStanie = SortowanieBiblioteki.Sortuj(dane, Function(x) x, KolumnaSortowaniaBiblioteki.Stan, True)
        Assert.Equal({"Alfa", "Zebra", "Beta"}, poStanie.Select(Function(x) x.Nazwa))
    End Sub

End Class
