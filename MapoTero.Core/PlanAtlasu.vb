Imports System.IO

Public NotInheritable Class ArkuszAtlasu
    Public ReadOnly Property Numer As Integer
    Public ReadOnly Property Wiersz As Integer
    Public ReadOnly Property Kolumna As Integer
    Public ReadOnly Property Zasieg As Zasieg

    Private ReadOnly _srodek As PunktXY
    Private ReadOnly _cos As Double
    Private ReadOnly _sin As Double
    Public ReadOnly Property Kat As Double
    Public ReadOnly Property Odcinek As Integer

    Friend Sub New(numer As Integer, wiersz As Integer, kolumna As Integer, zasieg As Zasieg,
                   Optional kat As Double = 0, Optional odcinek As Integer = 0)
        Me.Numer = numer
        Me.Wiersz = wiersz
        Me.Kolumna = kolumna
        Me.Zasieg = zasieg
        Me.Kat = kat
        Me.Odcinek = odcinek
        _srodek = zasieg.Srodek
        _cos = Math.Cos(kat)
        _sin = Math.Sin(kat)
    End Sub

    Public Shared Function DoSkorowidza(zasieg As Zasieg, Optional kat As Double = Math.PI / 2) As ArkuszAtlasu
        Return New ArkuszAtlasu(0, 0, 0, zasieg, kat)
    End Function

    Public Function DoMapy(p As PunktXY) As PunktXY
        Dim n = p.X - _srodek.X, e = p.Y - _srodek.Y
        Return New PunktXY(_srodek.X + n * _cos - e * _sin, _srodek.Y + n * _sin + e * _cos)
    End Function

    Public Function NaArkusz(p As PunktXY) As PunktXY
        Dim n = p.X - _srodek.X, e = p.Y - _srodek.Y
        Return New PunktXY(_srodek.X + n * _cos + e * _sin, _srodek.Y - n * _sin + e * _cos)
    End Function

    Public Function Narozniki() As PunktXY()
        Return {DoMapy(Zasieg.LewyGorny), DoMapy(Zasieg.PrawyGorny), DoMapy(Zasieg.PrawyDolny), DoMapy(Zasieg.LewyDolny)}
    End Function
End Class

''' <summary>Plan arkuszy o stałej skali dla obszaru lub trasy.</summary>
Public NotInheritable Class PlanAtlasu
    Public Const MarginesMm As Double = 5
    Public Const MarginesSiatkiMm As Double = 9.5
    Public Const DomyslnyMarginesOprawyMm As Double = 10
    Public Const MaksMarginesOprawyMm As Double = 50
    Private Const MaksArkuszy As Integer = 200
    Public Const DomyslnaZakladkaProcent As Integer = 10
    Public Const MaksZakladkaProcent As Integer = 50
    Public Shared ReadOnly Skale As IReadOnlyList(Of Integer) =
        Array.AsReadOnly({1000, 2000, 2500, 5000, 10000, 15000, 25000, 50000, 100000})
    Public Shared ReadOnly KrokiSiatki As IReadOnlyList(Of Integer) =
        Array.AsReadOnly({50, 100, 250, 500, 1000, 2000, 5000, 10000})

    Public ReadOnly Property SzerokoscMm As Double
    Public ReadOnly Property WysokoscMm As Double
    Public ReadOnly Property Skala As Integer
    Public ReadOnly Property Opisy As Boolean
    Public ReadOnly Property Podzialka As Boolean
    Public ReadOnly Property Ramka As Boolean
    Public ReadOnly Property PelnaSiatka As Boolean
    Public ReadOnly Property ZakladkaProcent As Integer
    Public ReadOnly Property WzdluzTrasy As Boolean
    Public ReadOnly Property KrokSiatki As Integer
    Public ReadOnly Property MarginesStronyMm As Double
    Public ReadOnly Property MarginesOprawyMm As Double
    Public ReadOnly Property LewyMarginesMm As Double
    Public ReadOnly Property StopkaMm As Double
    Public ReadOnly Property Tytul As String
    Public ReadOnly Property PominietePuste As Integer
    Public ReadOnly Property PrzesuniecieMapyX As Double
    Public ReadOnly Property PrzesuniecieMapyY As Double
    Public ReadOnly Property AutoobrotSkorowidza As Boolean
    Public ReadOnly Property Arkusze As IReadOnlyList(Of ArkuszAtlasu)

    Public Sub New(szerokoscMm As Double, wysokoscMm As Double, skala As Integer, obszar As Zasieg,
                   Optional trasa As IReadOnlyList(Of List(Of PunktXY)) = Nothing,
                   Optional opisy As Boolean = False, Optional podzialka As Boolean = False, Optional siatka As Boolean = False, Optional zakladkaProcent As Integer = 0,
                   Optional pelnaSiatka As Boolean = True, Optional tytul As String = "",
                   Optional krokSiatkiMetry As Integer = 0, Optional marginesOprawyMm As Double = 0,
                   Optional czyPokryty As Func(Of ArkuszAtlasu, Boolean) = Nothing,
                   Optional przesuniecieMapyX As Double = 0, Optional przesuniecieMapyY As Double = 0,
                   Optional autoobrotSkorowidza As Boolean = True, Optional ramka As Boolean = False)
        Me.Opisy = opisy
        Me.Ramka = ramka
        If zakladkaProcent < 0 OrElse zakladkaProcent > MaksZakladkaProcent Then Throw New ArgumentOutOfRangeException(NameOf(zakladkaProcent))
        If marginesOprawyMm < 0 OrElse marginesOprawyMm > MaksMarginesOprawyMm Then Throw New ArgumentOutOfRangeException(NameOf(marginesOprawyMm))
        Me.ZakladkaProcent = zakladkaProcent
        Dim udzial = zakladkaProcent / 100.0
        Me.PelnaSiatka = pelnaSiatka
        Me.Tytul = If(tytul, "").Trim()
        WzdluzTrasy = trasa IsNot Nothing
        Me.Podzialka = podzialka
        If siatka Then KrokSiatki = If(krokSiatkiMetry > 0, krokSiatkiMetry, DobierzKrokSiatki(skala))
        MarginesStronyMm = If(siatka, MarginesSiatkiMm, MarginesMm)
        Me.MarginesOprawyMm = marginesOprawyMm
        LewyMarginesMm = MarginesStronyMm + marginesOprawyMm
        StopkaMm = WysokoscStopki(opisy, podzialka, siatka)
        If skala < 100 OrElse szerokoscMm <= LewyMarginesMm + MarginesStronyMm OrElse wysokoscMm <= MarginesStronyMm + StopkaMm OrElse
           Not obszar.Poprawny Then Throw New ArgumentException("Niepoprawny obszar, skala lub rozmiar papieru.")
        Me.SzerokoscMm = szerokoscMm
        Me.WysokoscMm = wysokoscMm
        Me.Skala = skala
        Me.PrzesuniecieMapyX = przesuniecieMapyX
        Me.PrzesuniecieMapyY = przesuniecieMapyY
        Me.AutoobrotSkorowidza = autoobrotSkorowidza
        Dim szer = (szerokoscMm - LewyMarginesMm - MarginesStronyMm) * skala / 1000
        Dim wys = (wysokoscMm - MarginesStronyMm - StopkaMm) * skala / 1000
        Dim lista As New List(Of ArkuszAtlasu)
        If trasa IsNot Nothing Then
            For i = 0 To trasa.Count - 1
                DodajOdcinek(lista, trasa(i), i + 1, szer, wys, udzial)
            Next
        Else
            Dim podzial = PoliczSiatkeObszaru(szer, wys, obszar, udzial)
            If CLng(podzial.Wiersze) * podzial.Kolumny > MaksArkuszy Then BladLimitu()
            Dim lewo = obszar.YLewy - (szer + (podzial.Kolumny - 1) * podzial.KrokY - obszar.Szerokosc) / 2 - przesuniecieMapyY
            Dim gora = obszar.XGora + (wys + (podzial.Wiersze - 1) * podzial.KrokX - obszar.Wysokosc) / 2 - przesuniecieMapyX
            For w = 0 To podzial.Wiersze - 1
                For k = 0 To podzial.Kolumny - 1
                    Dim x = gora - w * podzial.KrokX, y = lewo + k * podzial.KrokY
                    lista.Add(New ArkuszAtlasu(lista.Count + 1, w, k, New Zasieg(x - wys, y, x, y + szer)))
                Next
            Next
        End If
        If lista.Count = 0 Then Throw New ArgumentException("Brak arkuszy dla wskazanej trasy.")
        If czyPokryty IsNot Nothing Then
            Dim przed = lista.Count
            lista = lista.Where(czyPokryty).ToList()
            PominietePuste = przed - lista.Count
            If lista.Count = 0 Then Throw New ArgumentException("Żaden arkusz nie pokrywa pobranych segmentów mapy.")
            For i = 0 To lista.Count - 1
                Dim a = lista(i)
                If a.Numer <> i + 1 Then
                    lista(i) = New ArkuszAtlasu(i + 1, a.Wiersz, a.Kolumna, a.Zasieg, a.Kat, a.Odcinek)
                End If
            Next
        End If
        Arkusze = lista.AsReadOnly()
    End Sub

    Public Shared Function SugerowanaSkala(szerokoscMm As Double, wysokoscMm As Double, obszar As Zasieg,
                                         trasa As IReadOnlyList(Of List(Of PunktXY)), opisy As Boolean, podzialka As Boolean,
                                         siatka As Boolean, zakladkaProcent As Integer,
                                         Optional marginesOprawyMm As Double = 0) As Integer
        Dim margines = If(siatka, MarginesSiatkiMm, MarginesMm)
        Dim szer = szerokoscMm - 2 * margines - marginesOprawyMm
        Dim wys = wysokoscMm - margines - WysokoscStopki(opisy, podzialka, siatka)
        If szer <= 0 OrElse wys <= 0 Then Return Skale(Skale.Count - 1)
        Dim wymagany As Double
        If trasa Is Nothing Then
            ' Domyślnie dzielimy obszar na sekcje (ok. 2×2 arkusze z uwzględnieniem zakładki).
            Dim mnoznik = Math.Max(1.0, 2.0 - zakladkaProcent / 100.0)
            wymagany = 1000 * Math.Max(obszar.Szerokosc / (szer * mnoznik), obszar.Wysokosc / (wys * mnoznik))
        Else
            Dim dlugosc = trasa.Sum(Function(l) Enumerable.Range(1, Math.Max(0, l.Count - 1)).
                Sum(Function(i) Odleglosc(l(i - 1), l(i))))
            ' Cel dla trasy to około czterech arkuszy, z zapasem na zmianę kierunku.
            Dim uzytecznaDlugosc = Math.Max(szer, wys) * Math.Min(0.8, 1 - zakladkaProcent / 100.0)
            wymagany = 1000 * dlugosc / (4 * uzytecznaDlugosc)
        End If
        For Each mianownik As Integer In Skale
            If mianownik >= wymagany Then Return mianownik
        Next
        Return CInt(Math.Min(1000000, Math.Ceiling(wymagany / 10000) * 10000))
    End Function

    Public Shared Function SugerujOrientacjePozioma(krotszyMm As Double, dluzszyMm As Double, skala As Integer, obszar As Zasieg,
                                                   trasa As IReadOnlyList(Of List(Of PunktXY)), opisy As Boolean, podzialka As Boolean,
                                                   siatka As Boolean, zakladkaProcent As Integer,
                                                   Optional marginesOprawyMm As Double = 0) As Boolean
        If skala <= 0 Then
            Dim skalaPion = SugerowanaSkala(krotszyMm, dluzszyMm, obszar, trasa, opisy, podzialka, siatka, zakladkaProcent, marginesOprawyMm)
            Dim skalaPoziom = SugerowanaSkala(dluzszyMm, krotszyMm, obszar, trasa, opisy, podzialka, siatka, zakladkaProcent, marginesOprawyMm)
            If skalaPoziom <> skalaPion Then Return skalaPoziom < skalaPion
            Return trasa Is Nothing AndAlso obszar.Szerokosc > obszar.Wysokosc
        End If
        Dim pionLiczba = LiczbaArkuszyDlaOrientacji(krotszyMm, dluzszyMm, skala, obszar, trasa, opisy, podzialka, siatka, zakladkaProcent, marginesOprawyMm)
        Dim poziomLiczba = LiczbaArkuszyDlaOrientacji(dluzszyMm, krotszyMm, skala, obszar, trasa, opisy, podzialka, siatka, zakladkaProcent, marginesOprawyMm)
        If poziomLiczba <> pionLiczba Then Return poziomLiczba < pionLiczba
        Return trasa Is Nothing AndAlso obszar.Szerokosc > obszar.Wysokosc
    End Function

    Public Shared Function DomyslnyKrokSiatki(skala As Integer) As Integer
        Return DobierzKrokSiatki(skala)
    End Function

    Public Shared Function ParsujZakresArkuszy(tekst As String, liczbaArkuszy As Integer) As IReadOnlyList(Of Integer)
        If liczbaArkuszy <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(liczbaArkuszy))
        If String.IsNullOrWhiteSpace(tekst) Then Return Enumerable.Range(1, liczbaArkuszy).ToList().AsReadOnly()
        Dim wybrane As New SortedSet(Of Integer)
        Dim czesci = tekst.Split(New Char() {","c, ";"c, " "c, ChrW(9)}, StringSplitOptions.RemoveEmptyEntries)
        For Each czesc In czesci
            Dim fragment = czesc.Replace("–"c, "-"c).Trim()
            Dim myslnik = fragment.IndexOf("-"c)
            If myslnik < 0 Then
                Dim nr As Integer
                If Not Integer.TryParse(fragment, nr) OrElse nr < 1 OrElse nr > liczbaArkuszy Then BladZakresu(liczbaArkuszy)
                wybrane.Add(nr)
            Else
                Dim odNr As Integer, doNr As Integer
                Dim lewa = fragment.Substring(0, myslnik), prawa = fragment.Substring(myslnik + 1)
                If myslnik = 0 OrElse prawa.Contains("-"c) OrElse
                   Not Integer.TryParse(lewa, odNr) OrElse Not Integer.TryParse(prawa, doNr) OrElse
                   odNr < 1 OrElse doNr > liczbaArkuszy OrElse odNr > doNr Then
                    BladZakresu(liczbaArkuszy)
                End If
                For nr = odNr To doNr
                    wybrane.Add(nr)
                Next
            End If
        Next
        If wybrane.Count = 0 Then BladZakresu(liczbaArkuszy)
        Return wybrane.ToList().AsReadOnly()
    End Function

    Private Shared Sub BladZakresu(liczbaArkuszy As Integer)
        Throw New ArgumentException($"Niepoprawny zakres arkuszy. Wpisz numery od 1 do {liczbaArkuszy}, np. 1, 3-5.")
    End Sub

    Public Function OpisSasiadow(arkusz As ArkuszAtlasu) As String
        If arkusz Is Nothing Then Return ""
        If WzdluzTrasy Then
            Dim czesci As New List(Of String)
            Dim poprz = Arkusze.FirstOrDefault(Function(a) a.Odcinek = arkusz.Odcinek AndAlso a.Numer = arkusz.Numer - 1)
            Dim nast = Arkusze.FirstOrDefault(Function(a) a.Odcinek = arkusz.Odcinek AndAlso a.Numer = arkusz.Numer + 1)
            If poprz IsNot Nothing Then czesci.Add($"← Poprz.: {poprz.Numer}")
            If nast IsNot Nothing Then czesci.Add($"Nast.: {nast.Numer} →")
            Return String.Join("  •  ", czesci)
        End If
        Dim kierunki = {(arkusz.Wiersz - 1, arkusz.Kolumna, "↑"),
                        (arkusz.Wiersz + 1, arkusz.Kolumna, "↓"),
                        (arkusz.Wiersz, arkusz.Kolumna - 1, "←"),
                        (arkusz.Wiersz, arkusz.Kolumna + 1, "→")}
        Dim opis As New List(Of String)
        For Each k In kierunki
            Dim sasiad = Arkusze.FirstOrDefault(Function(a) a.Numer <> arkusz.Numer AndAlso a.Wiersz = k.Item1 AndAlso a.Kolumna = k.Item2)
            If sasiad IsNot Nothing Then opis.Add($"{k.Item3}{sasiad.Numer}")
        Next
        Return String.Join("  ", opis)
    End Function

    Public Shared Function OstrzezenieGestosciSiatki(plan As PlanAtlasu) As String
        If plan Is Nothing OrElse plan.KrokSiatki <= 0 OrElse plan.Arkusze.Count = 0 Then Return ""
        Dim bokMax = Math.Max(plan.Arkusze(0).Zasieg.Szerokosc, plan.Arkusze(0).Zasieg.Wysokosc)
        If bokMax / plan.KrokSiatki > 40 Then
            Return "Wybrana siatka jest bardzo gęsta dla tej skali — zwiększ krok siatki dla lepszej czytelności."
        End If
        Return ""
    End Function

    Public Function OpisWymiaruArkusza() As String
        If Arkusze.Count = 0 Then Return ""
        Dim z = Arkusze(0).Zasieg
        If z.Szerokosc < 1000 AndAlso z.Wysokosc < 1000 Then
            Return $"{Math.Round(z.Szerokosc):0} × {Math.Round(z.Wysokosc):0} m"
        End If
        Return $"{z.Szerokosc / 1000:0.##} × {z.Wysokosc / 1000:0.##} km"
    End Function

    Public Shared Function OstrzezenieRozdzielczosci(rozmiarPikselaM As Double, skala As Integer, dpi As Integer) As String
        If rozmiarPikselaM <= 0 OrElse skala <= 0 Then Return ""
        Dim celM = skala * 0.0254 / Math.Max(72, dpi)
        If rozmiarPikselaM > celM * 2.2 Then
            Return $"Niska rozdzielczość mapy ({rozmiarPikselaM:0.##} m/px) dla skali 1:{skala:N0} ({dpi} DPI) — wydruk może być rozmyty."
        End If
        Return ""
    End Function

    Public Shared Function DomyslnyFolderZapisu(folderSesji As String, folderDownload As String) As String
        Dim oczyszczony = Path.TrimEndingDirectorySeparator(If(folderSesji, "").Trim())
        Dim rodzic = If(oczyszczony <> "", Path.GetDirectoryName(oczyszczony), "")
        If Not String.IsNullOrEmpty(rodzic) Then Return rodzic
        Return If(folderDownload, "")
    End Function

    Public Shared Function DomyslnaNazwaPliku(nazwaSesji As String, nazwaTrasy As String) As String
        Dim baza = If(String.IsNullOrWhiteSpace(nazwaTrasy), If(nazwaSesji, ""), Path.GetFileNameWithoutExtension(nazwaTrasy))
        For Each z In Path.GetInvalidFileNameChars()
            baza = baza.Replace(z, "_"c)
        Next
        baza = baza.Trim(" "c, "_"c)
        Return If(baza = "", "Atlas.pdf", $"Atlas_{baza}.pdf")
    End Function

    Public Function ObwiedniaArkuszy(Optional wybraneNumery As IReadOnlyList(Of Integer) = Nothing) As Zasieg
        Dim zrodlo As IEnumerable(Of ArkuszAtlasu) = Arkusze
        If wybraneNumery IsNot Nothing AndAlso wybraneNumery.Count > 0 Then
            Dim zbior As New HashSet(Of Integer)(wybraneNumery)
            zrodlo = Arkusze.Where(Function(a) zbior.Contains(a.Numer))
        End If
        Dim narozniki = zrodlo.SelectMany(Function(a) a.Narozniki()).ToList()
        If narozniki.Count = 0 Then Return New Zasieg()
        Return New Zasieg(narozniki.Min(Function(p) p.X), narozniki.Min(Function(p) p.Y),
                          narozniki.Max(Function(p) p.X), narozniki.Max(Function(p) p.Y))
    End Function

    Public Shared Function SiatkaRozszerzona(istniejaca As Siatka, wymagany As Zasieg) As (Siatka As Siatka, DodaneGora As Integer, DodaneLewo As Integer)
        If istniejaca Is Nothing OrElse Not istniejaca.Poprawna OrElse Not wymagany.Poprawny Then
            Return (istniejaca, 0, 0)
        End If
        Dim bok = istniejaca.BokSegmentu
        Dim z = istniejaca.ZasiegSiatki
        Dim eps = Math.Max(0.000001, bok * 0.0000001)
        Dim dodaneLewo = Math.Max(0, CInt(Math.Ceiling((z.YLewy - wymagany.YLewy) / bok - eps / bok)))
        Dim dodaneDol = Math.Max(0, CInt(Math.Ceiling((z.XDol - wymagany.XDol) / bok - eps / bok)))
        Dim dodanePrawo = Math.Max(0, CInt(Math.Ceiling((wymagany.YPrawy - z.YPrawy) / bok - eps / bok)))
        Dim dodaneGora = Math.Max(0, CInt(Math.Ceiling((wymagany.XGora - z.XGora) / bok - eps / bok)))
        If dodaneLewo = 0 AndAlso dodaneDol = 0 AndAlso dodanePrawo = 0 AndAlso dodaneGora = 0 Then
            Return (istniejaca, 0, 0)
        End If
        Dim liczbaKolumn = istniejaca.LiczbaKolumn + dodaneLewo + dodanePrawo
        Dim liczbaWierszy = istniejaca.LiczbaWierszy + dodaneGora + dodaneDol
        Dim noweXDol = z.XDol - dodaneDol * bok
        Dim noweYLewy = z.YLewy - dodaneLewo * bok
        Dim nowa As New Siatka(New Zasieg(noweXDol, noweYLewy, noweXDol + liczbaWierszy * bok, noweYLewy + liczbaKolumn * bok),
                               istniejaca.RozmiarPiksela, istniejaca.BokSegmentuPx)
        Return (nowa, dodaneGora, dodaneLewo)
    End Function

    Private Shared Function LiczbaArkuszyDlaOrientacji(szerokoscMm As Double, wysokoscMm As Double, skala As Integer, obszar As Zasieg,
                                                       trasa As IReadOnlyList(Of List(Of PunktXY)), opisy As Boolean, podzialka As Boolean,
                                                       siatka As Boolean, zakladkaProcent As Integer,
                                                       Optional marginesOprawyMm As Double = 0) As Integer
        If trasa Is Nothing Then
            Dim margines = If(siatka, MarginesSiatkiMm, MarginesMm)
            Dim stopka = WysokoscStopki(opisy, podzialka, siatka)
            Dim szer = (szerokoscMm - 2 * margines - marginesOprawyMm) * skala / 1000
            Dim wys = (wysokoscMm - margines - stopka) * skala / 1000
            If szer <= 0 OrElse wys <= 0 Then Return Integer.MaxValue
            Dim s = PoliczSiatkeObszaru(szer, wys, obszar, zakladkaProcent / 100.0)
            Return CInt(Math.Min(Integer.MaxValue, CLng(s.Wiersze) * s.Kolumny))
        End If
        Try
            Return New PlanAtlasu(szerokoscMm, wysokoscMm, skala, obszar, trasa, opisy, podzialka, siatka, zakladkaProcent,
                                  marginesOprawyMm:=marginesOprawyMm).Arkusze.Count
        Catch ex As ArgumentException
            Return Integer.MaxValue
        End Try
    End Function

    Private Shared Function PoliczSiatkeObszaru(szer As Double, wys As Double, obszar As Zasieg,
                                                 udzial As Double) As (Wiersze As Integer, Kolumny As Integer, KrokX As Double, KrokY As Double)
        Dim krokY = szer * (1 - udzial)
        Dim krokX = wys * (1 - udzial)
        ' Tak jak w siatce segmentów: błąd odejmowania współrzędnych nie powinien dodawać pustego arkusza na styku.
        Dim kolumny = Math.Max(1, CInt(Math.Ceiling(Math.Round((obszar.Szerokosc - szer) / krokY, 9))) + 1)
        Dim wiersze = Math.Max(1, CInt(Math.Ceiling(Math.Round((obszar.Wysokosc - wys) / krokX, 9))) + 1)
        Return (wiersze, kolumny, krokX, krokY)
    End Function

    Private Shared Function WysokoscStopki(opisy As Boolean, podzialka As Boolean, siatka As Boolean) As Double
        Return If(siatka, MarginesSiatkiMm, MarginesMm) + If(opisy, 9, 0) + If(podzialka, 6, 0) + If(siatka, 5, 0)
    End Function

    Private Shared Function DobierzKrokSiatki(skala As Integer) As Integer
        Dim progi = {(2500, 50), (5000, 100), (10000, 250), (15000, 500), (60000, 1000),
                     (120000, 2000), (300000, 5000), (600000, 10000)}
        For Each prog In progi
            If skala <= prog.Item1 Then Return prog.Item2
        Next
        Return 20000
    End Function

    Private Shared Sub DodajOdcinek(lista As List(Of ArkuszAtlasu), linia As List(Of PunktXY), nrOdcinka As Integer,
                                    szer As Double, wys As Double, udzial As Double)
        Dim punkty As New List(Of PunktXY)
        Dim dystans As New List(Of Double)
        For Each p In linia
            Dim krok = If(punkty.Count = 0, 0, Odleglosc(punkty.Last(), p))
            If punkty.Count > 0 AndAlso krok < 0.000001 Then Continue For
            dystans.Add(If(punkty.Count = 0, 0, dystans.Last() + krok))
            punkty.Add(p)
        Next
        If punkty.Count = 0 Then Return
        Dim wzdluzX = wys >= szer
        Dim dluzszy = Math.Max(szer, wys), krotszy = Math.Min(szer, wys)
        Dim poczatek = 0.0
        Do
            If lista.Count = MaksArkuszy Then BladLimitu()
            Dim koniec = Math.Min(dystans.Last(), poczatek + dluzszy * (1 - udzial))
            Dim a = NaTrasie(punkty, dystans, poczatek)
            Dim srodek As PunktXY
            Dim kat As Double
            Do
                Dim b = NaTrasie(punkty, dystans, koniec)
                Dim wektor = If(Odleglosc(a, b) > 0.000001 OrElse punkty.Count = 1, b,
                                NaTrasie(punkty, dystans, (poczatek + koniec) / 2))
                Dim kierunek = Math.Atan2(wektor.Y - a.Y, wektor.X - a.X)
                Dim cos = Math.Cos(kierunek), sin = Math.Sin(kierunek)
                Dim minF = 0.0, maxF = 0.0, minB = 0.0, maxB = 0.0
                Dim ocena As Action(Of PunktXY) =
                    Sub(p)
                        Dim dx = p.X - a.X, dy = p.Y - a.Y
                        Dim f = dx * cos + dy * sin, bok = -dx * sin + dy * cos
                        minF = Math.Min(minF, f) : maxF = Math.Max(maxF, f)
                        minB = Math.Min(minB, bok) : maxB = Math.Max(maxB, bok)
                    End Sub
                ocena(b)
                Dim i = dystans.BinarySearch(poczatek)
                i = If(i < 0, Not i, i + 1)
                While i < punkty.Count AndAlso dystans(i) < koniec
                    ocena(punkty(i))
                    i += 1
                End While

                ' Zapas dookoła węzła daje rzeczywistą część wspólną obu obróconych arkuszy.
                Dim zakret = maxB - minB > 0.001 OrElse
                    Odchylenie(a, NaTrasie(punkty, dystans, Math.Max(0, poczatek - krotszy / 20)), sin, cos) > 0.001 OrElse
                    Odchylenie(b, NaTrasie(punkty, dystans, Math.Min(dystans.Last(), koniec + krotszy / 20)), sin, cos) > 0.001
                Dim zapas = Math.Max(udzial, If(zakret, 0.1, 0.0)) * dluzszy / 2
                If maxF - minF <= dluzszy - 2 * zapas + 0.000001 AndAlso
                   maxB - minB <= krotszy * If(zakret, 0.9, 1.0) + 0.000001 Then
                    Dim f = If(zakret OrElse (poczatek = 0 AndAlso koniec = dystans.Last()),
                               (minF + maxF) / 2, minF + dluzszy / 2 - zapas)
                    Dim bok = (minB + maxB) / 2
                    srodek = New PunktXY(a.X + f * cos - bok * sin, a.Y + f * sin + bok * cos)
                    kat = If(wzdluzX, kierunek, kierunek - Math.PI / 2)
                    Exit Do
                End If
                koniec = poczatek + (koniec - poczatek) * 0.75
            Loop
            Dim z As New Zasieg(srodek.X - wys / 2, srodek.Y - szer / 2, srodek.X + wys / 2, srodek.Y + szer / 2)
            lista.Add(New ArkuszAtlasu(lista.Count + 1, 0, 0, z, kat, nrOdcinka))
            poczatek = koniec
        Loop While poczatek < dystans.Last() - 0.000001
    End Sub

    Private Shared Function NaTrasie(punkty As List(Of PunktXY), dystans As List(Of Double), d As Double) As PunktXY
        Dim indeks = dystans.BinarySearch(d)
        If indeks >= 0 Then Return punkty(indeks)
        indeks = Not indeks
        Dim a = punkty(indeks - 1), b = punkty(indeks)
        Dim t = (d - dystans(indeks - 1)) / (dystans(indeks) - dystans(indeks - 1))
        Return New PunktXY(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t)
    End Function

    Private Shared Function Odchylenie(a As PunktXY, b As PunktXY, sin As Double, cos As Double) As Double
        Return Math.Abs(-(b.X - a.X) * sin + (b.Y - a.Y) * cos)
    End Function

    Private Shared Function Odleglosc(a As PunktXY, b As PunktXY) As Double
        Dim dx = b.X - a.X, dy = b.Y - a.Y
        Return Math.Sqrt(dx * dx + dy * dy)
    End Function

    Private Shared Sub BladLimitu()
        Throw New ArgumentException("Atlas przekracza 200 arkuszy. Wybierz większy papier, mniejszy obszar lub większy mianownik skali.")
    End Sub
End Class
