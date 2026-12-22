'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class WyborZasiegowMapyTesty

    <Fact>
    Public Sub WybierzDoNarysowania_Ponad300Obiektow_GwarantujeWybranyIPriorytetyzujeDostepneINowsze()
        Dim widok As New ProstokatGeo(53.0, 51.0, 20.0, 18.0)
        Dim bazaCzasu = New DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
        Dim rekordy As New List(Of PozycjaZasieguMapy)()

        ' 310 nowszych, dostępnych obiektów w widoku
        For i = 1 To 310
            rekordy.Add(New PozycjaZasieguMapy With {
                .IdOpracowania = $"dost_{i:D3}",
                .CzyDostepna = True,
                .ModyfikacjaUtc = bazaCzasu.AddMinutes(i),
                .ZasiegWgs84 = New ProstokatGeo(52.5, 51.5, 19.5, 18.5)
            })
        Next

        ' 5 niedostępnych starszych obiektów, w tym wybrany
        rekordy.Add(New PozycjaZasieguMapy With {
            .IdOpracowania = "wybrany_stary_niedostepny",
            .CzyDostepna = False,
            .ModyfikacjaUtc = bazaCzasu.AddDays(-10),
            .ZasiegWgs84 = New ProstokatGeo(52.2, 51.8, 19.2, 18.8)
        })

        ' Obiekt poza widokiem (nie powinien być liczony)
        rekordy.Add(New PozycjaZasieguMapy With {
            .IdOpracowania = "poza_widokiem",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu.AddDays(10),
            .ZasiegWgs84 = New ProstokatGeo(50.5, 50.0, 19.5, 18.5)
        })

        Dim wynik = WyborZasiegowMapy.WybierzDoNarysowania(rekordy, widok, "wybrany_stary_niedostepny", limit:=300)

        Assert.Equal(311, wynik.LiczbaWWidoku)
        Assert.Equal(300, wynik.DoNarysowania.Count)
        Assert.Contains(wynik.DoNarysowania, Function(r) r.IdOpracowania = "wybrany_stary_niedostepny")
        Assert.DoesNotContain(wynik.DoNarysowania, Function(r) r.IdOpracowania = "poza_widokiem")
        ' Najnowsze dostępne pozycje weszły do limitu, najstarsze zostały pominięte
        Assert.Contains(wynik.DoNarysowania, Function(r) r.IdOpracowania = "dost_310")
        Assert.DoesNotContain(wynik.DoNarysowania, Function(r) r.IdOpracowania = "dost_001")
    End Sub

    <Fact>
    Public Sub ZnajdzWPunkcie_NakladajaceSieZasiegi_SortujeDostepneMniejszeNowsze()
        Dim bazaCzasu = New DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc)
        Dim punkt As New PunktGeo(52.0, 19.0)

        Dim duzaDostepnaStarsza As New PozycjaZasieguMapy With {
            .IdOpracowania = "duza_starsza",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu,
            .ZasiegWgs84 = New ProstokatGeo(53.0, 51.0, 20.0, 18.0)
        }
        Dim malaDostepnaStarsza As New PozycjaZasieguMapy With {
            .IdOpracowania = "mala_starsza",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu,
            .ZasiegWgs84 = New ProstokatGeo(52.2, 51.8, 19.2, 18.8)
        }
        Dim malaDostepnaNowsza As New PozycjaZasieguMapy With {
            .IdOpracowania = "mala_nowsza",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu.AddHours(2),
            .ZasiegWgs84 = New ProstokatGeo(52.2, 51.8, 19.2, 18.8)
        }
        Dim malaNiedostepna As New PozycjaZasieguMapy With {
            .IdOpracowania = "mala_niedostepna",
            .CzyDostepna = False,
            .ModyfikacjaUtc = bazaCzasu.AddDays(5),
            .ZasiegWgs84 = New ProstokatGeo(52.1, 51.9, 19.1, 18.9)
        }
        Dim obokPunktu As New PozycjaZasieguMapy With {
            .IdOpracowania = "obok",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu,
            .ZasiegWgs84 = New ProstokatGeo(52.5, 52.1, 19.5, 19.1)
        }

        Dim wyniki = WyborZasiegowMapy.ZnajdzWPunkcie(
            {duzaDostepnaStarsza, malaNiedostepna, obokPunktu, malaDostepnaStarsza, malaDostepnaNowsza},
            punkt)

        Assert.Equal({"mala_nowsza", "mala_starsza", "duza_starsza", "mala_niedostepna"},
                     wyniki.Select(Function(r) r.IdOpracowania).ToArray())
    End Sub

    <Fact>
    Public Sub ZnajdzWPunkcie_PrzekraczaLimit300_ZwracaWszystkiePasujaceZCalyZbioru()
        Dim punkt As New PunktGeo(52.0, 19.0)
        Dim rekordy As New List(Of PozycjaZasieguMapy)()
        For i = 1 To 350
            rekordy.Add(New PozycjaZasieguMapy With {
                .IdOpracowania = $"r_{i:D3}",
                .CzyDostepna = True,
                .ModyfikacjaUtc = DateTime.UtcNow.AddMinutes(-i),
                .ZasiegWgs84 = New ProstokatGeo(52.5, 51.5, 19.5, 18.5)
            })
        Next

        Dim wyniki = WyborZasiegowMapy.ZnajdzWPunkcie(rekordy, punkt)
        Assert.Equal(350, wyniki.Count)
    End Sub

    <Fact>
    Public Sub ZnajdzWTolerancji_TrafiaMalaMapeWOkolicyIPreferujeTrafienieDokladne()
        Dim bazaCzasu = New DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc)
        Dim duzaZawierajaca As New PozycjaZasieguMapy With {
            .IdOpracowania = "duza_dokladna",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu,
            .ZasiegWgs84 = New ProstokatGeo(52.5, 51.5, 19.5, 18.5)
        }
        Dim malaObokWTolerancji As New PozycjaZasieguMapy With {
            .IdOpracowania = "mala_obok",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu.AddHours(1),
            .ZasiegWgs84 = New ProstokatGeo(52.05, 52.04, 19.05, 19.04)
        }
        Dim daleko As New PozycjaZasieguMapy With {
            .IdOpracowania = "daleko",
            .CzyDostepna = True,
            .ModyfikacjaUtc = bazaCzasu,
            .ZasiegWgs84 = New ProstokatGeo(50.5, 50.4, 21.5, 21.4)
        }

        ' Punkt leży wewnątrz duza_dokladna i 0.04° od mala_obok (w tolerancji 0.05°)
        Dim wyniki = WyborZasiegowMapy.ZnajdzWTolerancji(
            {malaObokWTolerancji, daleko, duzaZawierajaca},
            New PunktGeo(52.0, 19.0),
            tolerancjaSzerokosc:=0.05,
            tolerancjaDlugosc:=0.05)

        Assert.Equal({"duza_dokladna", "mala_obok"}, wyniki.Select(Function(r) r.IdOpracowania).ToArray())
    End Sub

    <Fact>
    Public Sub CzyMalyNaEkranie_RozpoznajeMaleObrysyPonizejProgu()
        Assert.True(WyborZasiegowMapy.CzyMalyNaEkranie(4.0F, 6.0F))
        Assert.True(WyborZasiegowMapy.CzyMalyNaEkranie(17.5F, 12.0F))
        Assert.False(WyborZasiegowMapy.CzyMalyNaEkranie(25.0F, 6.0F))
        Assert.False(WyborZasiegowMapy.CzyMalyNaEkranie(20.0F, 20.0F))
    End Sub

End Class
