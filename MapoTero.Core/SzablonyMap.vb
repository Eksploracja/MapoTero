'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq

''' <summary>Rodzaj eksportu mapy (format pliku docelowego).</summary>
Public Enum RodzajEksportu
    ''' <summary>JNX dla odbiorników Garmin (BirdsEye): wielopoziomowy raster bez limitu 100 kafli.</summary>
    Jnx
    ''' <summary>KMZ dla odbiorników Garmin (Custom Maps): kafle JPEG do 1024 px, limit liczby kafli.</summary>
    KmzGarmin
    ''' <summary>KMZ bez limitu liczby kafli (Locus Map, OruxMaps, Google Earth).</summary>
    Kmz
    ''' <summary>MBTiles: kafle Web Mercator (Locus Map, OruxMaps i inne).</summary>
    MBTiles
    ''' <summary>SQLiteDB (format RMaps): kafle Web Mercator dla OsmAnd i Locus Map.</summary>
    SQLiteDB
    ''' <summary>Mapa offline OruxMaps: folder z bazą OruxMapsImages.db i kalibracją .otrk2.xml.</summary>
    OruxMaps
    ''' <summary>GeoTIFF z georeferencją (Avenza Maps, QField, GIS, CAD).</summary>
    GeoTiff
    ''' <summary>Mapa TrekBuddy / Locus Map: archiwum .tar z kaflami 512 px arkusza, plikiem .map i listą .set.</summary>
    TrekBuddy
    ''' <summary>GeoPackage (OGC GPKG): kafle Web Mercator dla QGIS, QField i Mergin Maps.
    ''' Na końcu wyliczenia, żeby nie zmienić wartości liczbowej TrekBuddy.</summary>
    GeoPackage
End Enum

''' <summary>Główne przeznaczenie (urządzenie docelowe) mapy w kreatorze.</summary>
Public Enum CelMapy
    ''' <summary>Aplikacje mobilne na smartfony i tablety (Locus Map, OsmAnd, OruxMaps).</summary>
    TelefonTablet
    ''' <summary>Turystyczne odbiorniki i zegarki Garmin (GPSMAP, eTrex, Fenix itp.).</summary>
    OdbiornikGarmin
    ''' <summary>Arkusz graficzny do druku, plakatu lub przeglądania na komputerze.</summary>
    WydrukKomputer
    ''' <summary>Systemy GIS (QGIS, ArcGIS, QField, Avenza Maps - plik GeoTIFF).</summary>
    ProjektCadGis
    ''' <summary>Projekt CAD: AutoCAD, ZWCAD, BricsCAD (rysunek DXF, skrypt SCR / LISP i podkład rastrowy w układzie PL-2000 lub PL-1992).</summary>
    ProjektCad
End Enum

''' <summary>Grupa warstw, których krycie reguluje jeden suwak w kreatorze (krok 2).</summary>
Public Enum RodzajRegulacji
    ''' <summary>Warstwa bez suwaka (np. podkład).</summary>
    Brak = 0
    ''' <summary>Cieniowanie rzeźby terenu nałożone na mapę.</summary>
    Cieniowanie = 1
    ''' <summary>Nakładki szlaków (piesze, rowerowe, MTB).</summary>
    Szlaki = 2
    ''' <summary>Mapa topograficzna nałożona na cieniowanie (np. w kompozycji dziedzictwa kulturowego).</summary>
    MapaTopograficzna = 3
    ''' <summary>Zabytki i stanowiska archeologiczne (NID).</summary>
    Zabytki = 4
End Enum

''' <summary>Definicja pojedynczej warstwy wchodzącej w skład gotowego zestawu (szablonu).</summary>
Public Class WarstwaSzablonu
    ''' <summary>Nazwa pliku zbioru map z folderu warstwy (np. TOPO_WMTS, ortofotomapa_WMTS).</summary>
    Public Property Zbior As String = ""
    ''' <summary>Nazwa warstwy na serwerze (np. MAPA TOPOGRAFICZNA, ISOK_Cien, hiking).</summary>
    Public Property Warstwa As String = ""
    ''' <summary>Krycie warstwy w procentach (0-100).</summary>
    <System.Text.Json.Serialization.JsonIgnore(Condition:=System.Text.Json.Serialization.JsonIgnoreCondition.Never)>
    Public Property Krycie As Integer = 100
    ''' <summary>Tryb mieszania pikseli z podkładem.</summary>
    Public Property TrybMieszania As TrybMieszania = TrybMieszania.Zwykly
    ''' <summary>Czy warstwa jest traktowana jako przezroczysta nakładka.</summary>
    Public Property Nakladka As Boolean = False
    ''' <summary>Opcjonalna czytelna etykieta warstwy wyświetlana w kreatorze.</summary>
    Public Property NazwaWyswietlana As String = ""
    ''' <summary>Suwak kreatora regulujący krycie warstwy (Brak - rozpoznawany automatycznie: szlaki, cieniowanie).</summary>
    Public Property Regulacja As RodzajRegulacji = RodzajRegulacji.Brak

    ''' <summary>Grupa warstw włączana i wyłączana jednym polem w kreatorze (np. „Zabytki archeologiczne”); pusty - zawsze włączona.</summary>
    Public Property Grupa As String = ""

    ''' <summary>Adres serwera, gdy plik zbioru nie istnieje (styl zapisany z warstwy dodanej w oknie głównym).</summary>
    Public Property Adres As String = ""
    ''' <summary>Rodzaj usługi do <see cref="Adres"/>.</summary>
    Public Property TypZrodla As TypUslugiMapowej = TypUslugiMapowej.Nieznana

    ''' <summary>Warstwa stylu z warstwy zestawu (krycie i tryb mieszania takie, jak w zestawie).</summary>
    Public Shared Function ZWarstwyWybranej(w As WarstwaWybrana, Optional wzor As WarstwaSzablonu = Nothing) As WarstwaSzablonu
        Return New WarstwaSzablonu(w.Zbior, w.Nazwa, w.Krycie, w.Nakladka, w.TrybMieszania, If(wzor?.NazwaWyswietlana, "")) With {
            .Regulacja = If(wzor IsNot Nothing, wzor.Regulacja, RodzajRegulacji.Brak),
            .Grupa = If(wzor?.Grupa, ""), .Adres = If(w.Adres, ""), .TypZrodla = w.TypZrodla}
    End Function

    ''' <summary>Ustawia grupę warstwy (pole wyboru w kreatorze) i zwraca ją (do budowania szablonów).</summary>
    Public Function ZGrupa(nazwa As String) As WarstwaSzablonu
        Grupa = nazwa
        Return Me
    End Function

    ''' <summary>Ustawia suwak kreatora regulujący warstwę i zwraca ją (do budowania szablonów).</summary>
    Public Function ZRegulacja(r As RodzajRegulacji) As WarstwaSzablonu
        Regulacja = r
        Return Me
    End Function

    ''' <summary>Etykieta warstwy dla użytkownika (nazwa wyświetlana albo nazwa na serwerze).</summary>
    Public ReadOnly Property Etykieta As String
        Get
            Return If(String.IsNullOrWhiteSpace(NazwaWyswietlana), Warstwa, NazwaWyswietlana)
        End Get
    End Property

    Public Sub New()
    End Sub

    Public Sub New(zbior As String, warstwa As String, krycie As Integer,
                   Optional nakladka As Boolean = False,
                   Optional trybMieszania As TrybMieszania = TrybMieszania.Zwykly,
                   Optional nazwaWyswietlana As String = "")
        Me.Zbior = zbior
        Me.Warstwa = warstwa
        Me.Krycie = Math.Max(0, Math.Min(100, krycie))
        Me.Nakladka = nakladka
        Me.TrybMieszania = trybMieszania
        Me.NazwaWyswietlana = nazwaWyswietlana
    End Sub
End Class

''' <summary>
''' Stopień skali mapy wieloskalowej: warstwy pobierane z jednym rozmiarem piksela (np. mapa 1:10 000 przy 2 m,
''' 1:50 000 przy 10 m). W pliku MBTiles każdy stopień wypełnia swoje poziomy powiększenia, więc przy oddalaniu
''' mapa przełącza się na mapę w mniejszej skali zamiast pokazywać pomniejszoną, nieczytelną mapę szczegółową.
''' </summary>
Public Class StopienSkali
    ''' <summary>Opis stopnia dla użytkownika (np. „1:50 000”).</summary>
    Public Property Opis As String = ""
    ''' <summary>Rozmiar piksela, przy którym serwer podaje mapę tego stopnia.</summary>
    Public Property Piksel As Double = 1.0
    ''' <summary>Warstwy stopnia (od podkładu w górę).</summary>
    Public ReadOnly Property Warstwy As New List(Of WarstwaSzablonu)()
    ''' <summary>
    ''' Stopień dodatkowy, domyślnie wyłączony (np. ortofotomapa przy zbliżeniach ponad najdokładniejszą mapę). Nie trafia
    ''' do planu automatycznego ani do wyboru skali po pikselu, bo zwiększa plik kilkakrotnie i zmienia charakter mapy.
    ''' </summary>
    Public Property Opcjonalny As Boolean

    Public Overrides Function ToString() As String
        Return Opis
    End Function
End Class

''' <summary>Stopień skali z pikselem i zakresem poziomów powiększenia wyliczonymi dla konkretnej mapy.</summary>
Public Class PlanStopnia
    Public Property Stopien As StopienSkali
    Public Property Piksel As Double
    Public Property PoziomMin As Integer
    Public Property PoziomMax As Integer
    ''' <summary>Warstwy stopnia wybrane przez użytkownika (Nothing - wszystkie warstwy stopnia).</summary>
    Public Property Warstwy As List(Of WarstwaSzablonu)

    ''' <summary>Warstwy do pobrania dla tego stopnia.</summary>
    Public ReadOnly Property WarstwyEfektywne As IList(Of WarstwaSzablonu)
        Get
            If Warstwy IsNot Nothing Then Return Warstwy
            Return If(Stopien IsNot Nothing, CType(Stopien.Warstwy, IList(Of WarstwaSzablonu)), New List(Of WarstwaSzablonu)())
        End Get
    End Property

    Public Function Kopia() As PlanStopnia
        Return New PlanStopnia With {.Stopien = Stopien, .Piksel = Piksel, .PoziomMin = PoziomMin, .PoziomMax = PoziomMax,
                                     .Warstwy = If(Warstwy Is Nothing, Nothing, New List(Of WarstwaSzablonu)(Warstwy))}
    End Function

    Public Overrides Function ToString() As String
        Return $"{Stopien?.Opis} ({Piksel:0.##} m, zoom {PoziomMin}-{PoziomMax})"
    End Function
End Class

''' <summary>Predefiniowany zestaw mapowy (preset) dla konkretnego zastosowania.</summary>
Public Class SzablonMapy
    Public Property Id As String = ""
    Public Property Nazwa As String = ""
    Public Property Kategoria As String = ""
    Public Property Opis As String = ""
    Public Property Piktogram As String = ""
    ''' <summary>Sugerowany rozmiar piksela w metrach - dobrany do rozdzielczości warstw zestawu (bez rozmywania i zbędnego powiększania pliku).</summary>
    Public Property DomyslnyPiksel As Double = 1.0
    ''' <summary>Profil korekty obrazu podpowiadany po otwarciu okna korekty (korekta jest domyślnie wyłączona - decyzja autora).</summary>
    Public Property ProfilKorekty As ProfilKorektyRastra = ProfilKorektyRastra.Brak
    ''' <summary>Szerokość geograficzna reprezentatywnego punktu próbki podglądu (miejsce, w którym zestaw dobrze wygląda).</summary>
    Public Property ProbkaLat As Double = 52.0
    ''' <summary>Długość geograficzna reprezentatywnego punktu próbki podglądu.</summary>
    Public Property ProbkaLon As Double = 19.0
    ''' <summary>Rozmiar piksela dla próbki podglądu.</summary>
    Public Property ProbkaPiksel As Double = 1.0
    ''' <summary>Ograniczenia zasięgu map zestawu (np. arkusze zachowane tylko dla części kraju); pusty - brak ograniczeń.</summary>
    Public Property UwagaPokrycia As String = ""
    ''' <summary>Warstwy składające się na tę mozaikę mapową (od podkładu w górę); w mapie wieloskalowej - najdokładniejszy stopień.</summary>
    Public ReadOnly Property Warstwy As New List(Of WarstwaSzablonu)()
    ''' <summary>Stopnie skali od najdokładniejszego (pusta lista - mapa jednoskalowa z warstw <see cref="Warstwy"/>).</summary>
    Public ReadOnly Property StopnieSkali As New List(Of StopienSkali)()
    ''' <summary>Obsługiwane przeznaczenia (cele) dla tego szablonu.</summary>
    Public ReadOnly Property DozwoloneCele As New List(Of CelMapy)()

    Public Sub New()
    End Sub

    Public Sub New(id As String, nazwa As String, kategoria As String, opis As String, piktogram As String,
                   domyslnyPiksel As Double, profilKorekty As ProfilKorektyRastra, ParamArray cele() As CelMapy)
        Me.Id = id
        Me.Nazwa = nazwa
        Me.Kategoria = kategoria
        Me.Opis = opis
        Me.Piktogram = piktogram
        Me.DomyslnyPiksel = domyslnyPiksel
        Me.ProbkaPiksel = domyslnyPiksel
        Me.ProfilKorekty = profilKorekty
        If cele IsNot Nothing Then Me.DozwoloneCele.AddRange(cele)
    End Sub

    ''' <summary>Czytelna reprezentacja szablonu (używana w kontrolkach i podglądzie).</summary>
    Public Overrides Function ToString() As String
        Return If(Not String.IsNullOrEmpty(Piktogram), Piktogram & " ", "") & Nazwa
    End Function

    ''' <summary>Czy dany szablon pasuje do wskazanego celu.</summary>
    Public Function PasujeDoCelu(cel As CelMapy) As Boolean
        Return DozwoloneCele.Count = 0 OrElse DozwoloneCele.Contains(cel)
    End Function

    ''' <summary>Czy szablon ma kilka stopni skali (mapa wieloskalowa).</summary>
    Public ReadOnly Property Wieloskalowy As Boolean
        Get
            Return StopnieGlowne.Count > 1
        End Get
    End Property

    ''' <summary>Stopnie skali bez stopni opcjonalnych, od najdokładniejszego.</summary>
    Public ReadOnly Property StopnieGlowne As List(Of StopienSkali)
        Get
            Return StopnieSkali.Where(Function(st) Not st.Opcjonalny).ToList()
        End Get
    End Property

    ''' <summary>Stopień opcjonalny szablonu (np. ortofotomapa przy zbliżeniu); Nothing, gdy szablon go nie ma.</summary>
    Public ReadOnly Property StopienOpcjonalny As StopienSkali
        Get
            Return StopnieSkali.FirstOrDefault(Function(st) st.Opcjonalny)
        End Get
    End Property

    ''' <summary>Dodaje stopień skali; pierwszy dodany (najdokładniejszy) wypełnia też <see cref="Warstwy"/>.</summary>
    Public Function DodajStopien(opis As String, piksel As Double, ParamArray warstwy() As WarstwaSzablonu) As StopienSkali
        Dim st As New StopienSkali With {.Opis = opis, .Piksel = piksel}
        st.Warstwy.AddRange(warstwy)
        If StopnieGlowne.Count = 0 Then
            Me.Warstwy.Clear()
            Me.Warstwy.AddRange(warstwy)
        End If
        StopnieSkali.Add(st)
        Return st
    End Function

    ''' <summary>
    ''' Dodaje stopień opcjonalny - dokładniejszy od głównych, pobierany tylko na życzenie użytkownika (np. ortofotomapa
    ''' na powiększeniach, na których najdokładniejsza mapa byłaby już tylko powiększonymi pikselami).
    ''' </summary>
    Public Function DodajStopienOpcjonalny(opis As String, piksel As Double, ParamArray warstwy() As WarstwaSzablonu) As StopienSkali
        Dim st As New StopienSkali With {.Opis = opis, .Piksel = piksel, .Opcjonalny = True}
        st.Warstwy.AddRange(warstwy)
        StopnieSkali.Add(st)
        Return st
    End Function

    ''' <summary>Stopień skali najbliższy (w skali logarytmicznej) podanemu pikselowi; Nothing dla mapy jednoskalowej.</summary>
    Public Function StopienDlaPiksela(piksel As Double) As StopienSkali
        'stopień opcjonalny pomijamy - inaczej piksel 1 m dałby ortofotomapę zamiast mapy topograficznej
        Dim glowne = StopnieGlowne
        If glowne.Count = 0 Then Return Nothing
        If piksel <= 0 Then Return glowne(0)
        Return glowne.OrderBy(Function(st) Math.Abs(Math.Log(piksel / st.Piksel))).First()
    End Function

    ''' <summary>Warstwy do pobrania przy danym pikselu: w mapie wieloskalowej - stopnia najbliższego pikselowi.</summary>
    Public Function WarstwyDlaPiksela(piksel As Double) As IList(Of WarstwaSzablonu)
        Dim st = StopienDlaPiksela(piksel)
        Return If(st Is Nothing, CType(Warstwy, IList(Of WarstwaSzablonu)), st.Warstwy)
    End Function

    ''' <summary>Tworzy i zwraca nowy zestaw warstw dla tego szablonu (piksel > 0 - warstwy stopnia skali najbliższego pikselowi).</summary>
    Public Function UtworzZestaw(zrodlaMap As IDictionary(Of String, PlikWarstw), Optional piksel As Double = 0) As ZestawWarstw
        Dim zestaw As New ZestawWarstw()
        ZarzadcaSzablonow.ZastosujWarstwy(Me, WarstwyDlaPiksela(piksel), zestaw, zrodlaMap)
        Return zestaw
    End Function

    ''' <summary>Zestaw z podanych warstw szablonu (np. warstw stopnia wybranych przez użytkownika).</summary>
    Public Function UtworzZestaw(zrodlaMap As IDictionary(Of String, PlikWarstw), warstwy As IList(Of WarstwaSzablonu)) As ZestawWarstw
        Dim zestaw As New ZestawWarstw()
        ZarzadcaSzablonow.ZastosujWarstwy(Me, warstwy, zestaw, zrodlaMap)
        Return zestaw
    End Function

    ''' <summary>Zestaw warstw wskazanego stopnia skali.</summary>
    Public Function UtworzZestaw(zrodlaMap As IDictionary(Of String, PlikWarstw), stopien As StopienSkali) As ZestawWarstw
        Dim zestaw As New ZestawWarstw()
        ZarzadcaSzablonow.ZastosujWarstwy(Me, If(stopien IsNot Nothing, stopien.Warstwy, CType(Warstwy, IList(Of WarstwaSzablonu))), zestaw, zrodlaMap)
        Return zestaw
    End Function

    ''' <summary>Grupy warstw włączane polami wyboru w kreatorze, w kolejności warstw.</summary>
    Public Function GrupyWarstw() As List(Of String)
        Return Warstwy.Concat(StopnieSkali.SelectMany(Function(st) st.Warstwy)).
            Select(Function(w) w.Grupa).Where(Function(g) Not String.IsNullOrEmpty(g)).Distinct().ToList()
    End Function

    ''' <summary>Warstwy bez wyłączonych grup (kolejność bez zmian).</summary>
    Public Shared Function BezGrup(warstwy As IEnumerable(Of WarstwaSzablonu), wylaczone As ICollection(Of String)) As List(Of WarstwaSzablonu)
        If warstwy Is Nothing Then Return New List(Of WarstwaSzablonu)()
        If wylaczone Is Nothing OrElse wylaczone.Count = 0 Then Return warstwy.ToList()
        Return warstwy.Where(Function(w) String.IsNullOrEmpty(w.Grupa) OrElse Not wylaczone.Contains(w.Grupa)).ToList()
    End Function

    ''' <summary>Opis stopni skali (np. „1:10 000 → 1:50 000 → 1:100 000”); pusty dla mapy jednoskalowej.</summary>
    Public Function OpisSkal() As String
        If Not Wieloskalowy Then Return ""
        Return String.Join(" → ", StopnieGlowne.Select(Function(st) st.Opis))
    End Function

    ''' <summary>Zwięzłe podsumowanie składników szablonu dla interfejsu użytkownika.</summary>
    Public Function OpisSkladnikow(Optional zKryciem As Boolean = True) As String
        Dim pozycje As New List(Of String)()
        For Each w In Warstwy
            Dim etykieta = If(Not String.IsNullOrWhiteSpace(w.NazwaWyswietlana), w.NazwaWyswietlana, w.Warstwa)
            If zKryciem AndAlso w.Krycie < 100 Then
                pozycje.Add(etykieta & " (" & w.Krycie & "%)")
            Else
                pozycje.Add(etykieta)
            End If
        Next
        Return String.Join(" + ", pozycje)
    End Function

    ''' <summary>
    ''' Krótki opis do wiersza listy stylów (mieści się w dwóch liniach). Gotowe style mają go wpisanego ręcznie;
    ''' style użytkownika (puste) dostają opis składany ze skróconych nazw warstw w <see cref="OpisWiersza"/>.
    ''' </summary>
    Public Property OpisKrotki As String = ""

    ' Skróty nazw warstw: pełne nazwy („Mapa topograficzna GUGiK + Cieniowanie rzeźby terenu + …”) nie mieściły się
    ' w wierszu listy stylów i były ucinane w połowie trzeciej warstwy.
    Private Shared ReadOnly SkrotyNazw As (Pelna As String, Krotka As String)() = {
        ("Mapa topograficzna GUGiK", "mapa GUGiK"),
        ("Cieniowanie rzeźby terenu", "cieniowanie"),
        ("Rzeźba terenu LiDAR", "LiDAR"),
        ("Ortofotomapa", "ortofoto"),
        ("Mapa taktyczna WIG", "WIG"),
        ("Mapa szczegółowa WIG", "WIG"),
        ("Mapa operacyjna WIG", "WIG"),
        ("Karte des Deutschen Reiches", "KdR"),
        ("Übersichtskarte von Mitteleuropa", "ÜvM"),
        ("Granice działek", "działki"),
        ("Numery działek", "numery działek")}

    ''' <summary>Skrócona nazwa warstwy do opisu wiersza, np. „Mapa topograficzna GUGiK” -> „mapa GUGiK”.</summary>
    Public Shared Function SkrotNazwyWarstwy(nazwa As String) As String
        If String.IsNullOrWhiteSpace(nazwa) Then Return ""
        Dim wynik = nazwa.Trim()
        For Each s In SkrotyNazw
            If wynik.StartsWith(s.Pelna, StringComparison.OrdinalIgnoreCase) Then
                wynik = s.Krotka & wynik.Substring(s.Pelna.Length)
                Exit For
            End If
        Next
        ' dopiski w nawiasach („(zasięgi)”, „(WMS)”) tylko wydłużają wiersz
        Dim nawias = wynik.IndexOf(" (", StringComparison.Ordinal)
        If nawias > 0 Then wynik = wynik.Substring(0, nawias)
        Return wynik
    End Function

    ''' <summary>Opis wiersza listy stylów: liczba skal i krótki opis (ręczny albo ze skróconych nazw warstw bez powtórzeń).</summary>
    Public Function OpisWiersza() As String
        Dim opis = OpisKrotki
        If String.IsNullOrWhiteSpace(opis) Then
            If Warstwy.Count = 0 Then
                opis = "Bieżący zestaw warstw"
            Else
                Dim nazwy = Warstwy.Select(Function(w) SkrotNazwyWarstwy(If(Not String.IsNullOrWhiteSpace(w.NazwaWyswietlana), w.NazwaWyswietlana, w.Warstwa))).
                    Where(Function(n) n <> "").Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                opis = String.Join(", ", nazwy)
                If opis <> "" Then opis = Char.ToUpper(opis(0), CultureInfo.CurrentCulture) & opis.Substring(1)
            End If
        End If
        If Wieloskalowy Then opis = $"{StopnieGlowne.Count} {Odmiana(StopnieGlowne.Count, "skala", "skale", "skal")} · {opis}"
        Return opis
    End Function

    ''' <summary>Pełny skład stylu do podpowiedzi na liście: opis, skale i wszystkie warstwy.</summary>
    Public Function OpisPodpowiedzi() As String
        Dim linie As New List(Of String) From {Nazwa}
        If Not String.IsNullOrWhiteSpace(Opis) Then linie.Add(Opis)
        If Wieloskalowy Then linie.Add("Skale: " & OpisSkal())
        If Warstwy.Count > 0 Then linie.Add("Warstwy: " & OpisSkladnikow(zKryciem:=False))
        Return String.Join(Environment.NewLine, linie)
    End Function
End Class

''' <summary>Wynik kalkulacji i szacunków dla wskazanego obszaru i parametrów w kreatorze.</summary>
Public Class SzacunekKreatora
    ''' <summary>Liczba segmentów bazowych do pobrania.</summary>
    Public Property LiczbaSegmentow As Long = 0
    ''' <summary>Liczba wszystkich segmentów pełnego prostokąta siatki (przed przycięciem do korytarza).</summary>
    Public Property LiczbaSegmentowPelnych As Long = 0
    ''' <summary>Liczba kolumn siatki segmentów.</summary>
    Public Property SiatkaKolumny As Integer = 0
    ''' <summary>Liczba wierszy siatki segmentów.</summary>
    Public Property SiatkaWiersze As Integer = 0
    ''' <summary>Szerokość mapy w pikselach.</summary>
    Public Property SzerokoscPx As Long = 0
    ''' <summary>Wysokość mapy w pikselach.</summary>
    Public Property WysokoscPx As Long = 0
    ''' <summary>Czy kalkulacja dotyczy korytarza wzdłuż trasy.</summary>
    Public Property CzyKorytarz As Boolean = False
    ''' <summary>Oszczędność liczby segmentów i danych dzięki korytarzowi (w procentach 0-100%).</summary>
    Public Property OszczednoscProcent As Integer = 0

    ''' <summary>Dolna granica szacowanego rozmiaru pliku wynikowego w MB.</summary>
    Public Property SzacowanyRozmiarMbMin As Double = 0
    ''' <summary>Górna granica szacowanego rozmiaru pliku wynikowego w MB.</summary>
    Public Property SzacowanyRozmiarMbMax As Double = 0
    ''' <summary>Średni przybliżony rozmiar pobranych danych i pliku na dysku w MB.</summary>
    Public Property SzacowanyRozmiarMb As Double = 0
    ''' <summary>Przewidywany czas operacji (pobieranie + kompilacja) w sekundach przy stabilnym łączu.</summary>
    Public Property SzacowanyCzasSekundy As Integer = 0
    ''' <summary>Ostrzeżenie tekstowe dla użytkownika, gdy obszar jest zbyt duży.</summary>
    Public Property Ostrzezenie As String = ""
    ''' <summary>0 = bezpieczny (zielony), 1 = umiarkowany (żółty), 2 = bardzo duży (czerwony).</summary>
    Public Property PoziomOstrzezenia As Integer = 0

    ''' <summary>Czy przed generowaniem trzeba zapytać użytkownika o zgodę (duży obszar albo przekroczony limit formatu).</summary>
    Public ReadOnly Property WymagaPotwierdzenia As Boolean
        Get
            Return PoziomOstrzezenia >= 1
        End Get
    End Property

    ''' <summary>Czytelny opis czasu pobierania (np. 15 s, 2 min 30 s, 1 godz. 5 min).</summary>
    Public Function SformatowanyCzas() As String
        If SzacowanyCzasSekundy < 60 Then
            Return SzacowanyCzasSekundy & " s"
        ElseIf SzacowanyCzasSekundy < 3600 Then
            Dim min = SzacowanyCzasSekundy \ 60
            Dim sek = SzacowanyCzasSekundy Mod 60
            Return If(sek > 0, min & " min " & sek & " s", min & " min")
        Else
            Dim godz = SzacowanyCzasSekundy \ 3600
            Dim min = (SzacowanyCzasSekundy Mod 3600) \ 60
            Return If(min > 0, godz & " godz. " & min & " min", godz & " godz.")
        End If
    End Function

    ''' <summary>Czytelny opis rozmiaru (np. 14,5 MB, 1,2 GB) - z separatorem dziesiętnym ustawień regionalnych, jak przedział.</summary>
    Public Function SformatowanyRozmiar() As String
        If SzacowanyRozmiarMb >= 1024 Then
            Return (SzacowanyRozmiarMb / 1024.0).ToString("0.0", CultureInfo.CurrentCulture) & " GB"
        Else
            Return SzacowanyRozmiarMb.ToString("0.0", CultureInfo.CurrentCulture) & " MB"
        End If
    End Function

    ''' <summary>Czytelny przedział rozmiaru pliku (np. ~15–25 MB, ~1,2–1,8 GB, ~350–600 KB).</summary>
    Public Function SformatowanyPrzedzialRozmiaru() As String
        If SzacowanyRozmiarMbMax <= 0 Then Return "~0 MB"
        If SzacowanyRozmiarMbMax < 1.0 Then
            Dim minKb = Math.Max(1, CInt(Math.Round(SzacowanyRozmiarMbMin * 1024)))
            Dim maxKb = Math.Max(minKb, CInt(Math.Round(SzacowanyRozmiarMbMax * 1024)))
            Return If(minKb = maxKb, $"~{minKb} KB", $"~{minKb}–{maxKb} KB")
        ElseIf SzacowanyRozmiarMbMax >= 1024.0 Then
            'dawniej kropka (InvariantCulture), a pojedyncza wartość z przecinkiem - niespójne napisy w jednym oknie
            Dim minGb = (SzacowanyRozmiarMbMin / 1024.0).ToString("0.0", CultureInfo.CurrentCulture)
            Dim maxGb = (SzacowanyRozmiarMbMax / 1024.0).ToString("0.0", CultureInfo.CurrentCulture)
            Return $"~{minGb}–{maxGb} GB"
        Else
            Dim minMb = Math.Max(1, CInt(Math.Round(SzacowanyRozmiarMbMin)))
            Dim maxMb = Math.Max(minMb, CInt(Math.Round(SzacowanyRozmiarMbMax)))
            Return If(minMb = maxMb, $"~{minMb} MB", $"~{minMb}–{maxMb} MB")
        End If
    End Function
End Class

''' <summary>Katalog szablonów mapowych i logika pomocnicza kreatora generowania map.</summary>
Public Module ZarzadcaSzablonow

    ''' <summary>Limit kafli KMZ, które odbiorniki Garmin wyświetlają łącznie (nowsze modele: 500).</summary>
    Public Const LimitKafliGarmin As Integer = 100
    Public Const ZbiorMapHistorycznych As String = "mapy_historyczne_IHPAN"

    Private ReadOnly _domyslneSzablony As List(Of SzablonMapy) = UtworzDomyslneSzablony()

    ''' <summary>Pobiera pełną listę predefiniowanych szablonów mapowych.</summary>
    Public Function PobierzDomyslne() As IReadOnlyList(Of SzablonMapy)
        Return _domyslneSzablony.AsReadOnly()
    End Function

    Private ReadOnly _wlasneSzablony As New List(Of SzablonMapy)()
    Private ReadOnly _blokadaWlasnych As New Object()

    ''' <summary>Style zapisane przez użytkownika (<see cref="SzablonyWlasne"/>).</summary>
    Public Function PobierzWlasne() As IReadOnlyList(Of SzablonMapy)
        SyncLock _blokadaWlasnych
            Return _wlasneSzablony.ToList().AsReadOnly()
        End SyncLock
    End Function

    Public Sub UstawWlasne(style As IEnumerable(Of SzablonMapy))
        SyncLock _blokadaWlasnych
            _wlasneSzablony.Clear()
            If style IsNot Nothing Then _wlasneSzablony.AddRange(style)
        End SyncLock
    End Sub

    ''' <summary>Gotowe style i style użytkownika.</summary>
    Public Function PobierzWszystkie() As List(Of SzablonMapy)
        SyncLock _blokadaWlasnych
            Return _domyslneSzablony.Concat(_wlasneSzablony).ToList()
        End SyncLock
    End Function

    ''' <summary>
    ''' Style dopasowane do celu: gotowe, potem zapisane przez użytkownika, na końcu „Warstwy z okna głównego”.
    ''' </summary>
    Public Function PobierzDlaCelu(cel As CelMapy) As List(Of SzablonMapy)
        Dim gotowe = _domyslneSzablony.Where(Function(s) s.PasujeDoCelu(cel)).ToList()
        Dim indeksWarstwOkna = gotowe.FindIndex(Function(s) s.Id = "wlasny_zestaw")
        Dim wlasne As List(Of SzablonMapy)
        SyncLock _blokadaWlasnych
            wlasne = _wlasneSzablony.Where(Function(s) s.PasujeDoCelu(cel)).ToList()
        End SyncLock
        If indeksWarstwOkna < 0 Then indeksWarstwOkna = gotowe.Count
        gotowe.InsertRange(indeksWarstwOkna, wlasne)
        Return gotowe
    End Function

    ''' <summary>Zwraca szablon o podanym identyfikatorze (gotowy albo zapisany przez użytkownika).</summary>
    Public Function ZnajdzSzablon(id As String) As SzablonMapy
        Return PobierzWszystkie().FirstOrDefault(Function(s) String.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
    End Function

    ''' <summary>
    ''' Aplikuje wybrany szablon do zestawu warstw, pobierając metadane z załadowanych zbiorów map.
    ''' Zalecany piksel warstwy pochodzi z pliku zbioru (rozdzielczość serwera), a nie z szablonu - na jego podstawie
    ''' kreator ostrzega przed pikselem dokładniejszym niż dane.
    ''' </summary>
    Public Sub ZastosujSzablon(szablon As SzablonMapy, zestaw As ZestawWarstw, zrodlaMap As IDictionary(Of String, PlikWarstw))
        If szablon Is Nothing Then Exit Sub
        ZastosujWarstwy(szablon, szablon.Warstwy, zestaw, zrodlaMap)
    End Sub

    ''' <summary>Wypełnia zestaw podanymi warstwami szablonu (np. jednego stopnia skali).</summary>
    Public Sub ZastosujWarstwy(szablon As SzablonMapy, warstwy As IEnumerable(Of WarstwaSzablonu), zestaw As ZestawWarstw, zrodlaMap As IDictionary(Of String, PlikWarstw))
        If szablon Is Nothing OrElse zestaw Is Nothing OrElse warstwy Is Nothing Then Exit Sub
        zestaw.Wyczysc()
        For Each w In warstwy
            Dim adres As String = ""
            Dim typZrodla As TypUslugiMapowej = TypUslugiMapowej.Nieznana
            Dim ignorujSsl As Boolean = False
            Dim plik As PlikWarstw = Nothing

            If zrodlaMap Is Nothing OrElse Not zrodlaMap.TryGetValue(w.Zbior, plik) Then
                plik = WczytajPlikZbioru(w.Zbior)
                If plik IsNot Nothing AndAlso zrodlaMap IsNot Nothing Then zrodlaMap(w.Zbior) = plik
            End If
            Dim zalecany As Double = szablon.DomyslnyPiksel
            If plik Is Nothing AndAlso Not String.IsNullOrEmpty(w.Adres) Then
                ' styl zapisany z warstwy spoza folderu warstwy - adres zapamiętany w stylu
                adres = w.Adres
                typZrodla = w.TypZrodla
            End If
            If plik IsNot Nothing Then
                adres = plik.Adres
                typZrodla = plik.EfektywnyTyp
                ignorujSsl = plik.IgnorujSsl
                Dim wm = plik.Znajdz(w.Warstwa)
                Dim p As Double
                If wm IsNot Nothing AndAlso Double.TryParse(wm.RozmiarPiksela, NumberStyles.Float, CultureInfo.InvariantCulture, p) AndAlso p > 0 Then
                    zalecany = p
                End If
            End If

            zestaw.Dodaj(w.Warstwa, krycie:=w.Krycie, adres:=adres, zbior:=w.Zbior,
                         zalecanyPiksel:=zalecany, typZrodla:=typZrodla,
                         nakladka:=w.Nakladka, ignorujSsl:=ignorujSsl, trybMieszania:=w.TrybMieszania)
        Next
    End Sub

    ''' <summary>Wczytuje plik zbioru map z folderu warstwy obok programu (albo w folderze bieżącym); Nothing, gdy brak.</summary>
    Public Function WczytajPlikZbioru(zbior As String) As PlikWarstw
        If String.IsNullOrWhiteSpace(zbior) Then Return Nothing
        For Each folder In {AppDomain.CurrentDomain.BaseDirectory, Environment.CurrentDirectory}
            Dim sciezka = Path.Combine(folder, "warstwy", zbior & ".txt")
            If File.Exists(sciezka) Then
                Try
                    Return PlikWarstw.Wczytaj(sciezka)
                Catch
                    'uszkodzony plik zbioru - warstwa zostanie dodana bez adresu, a pobieranie zgłosi błąd
                End Try
            End If
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Warstwa cieniowania rzeźby terenu, której krycie reguluje suwak kreatora: nakładka (nie najniższa warstwa)
    ''' o nazwie zawierającej „cien”, „shaded” lub „hillshade”. Najniższa warstwa jest pomijana, bo np. HipsoCien
    ''' (hipsometria z cieniowaniem) jest podkładem - zmniejszenie jej krycia odsłoniłoby puste tło.
    ''' </summary>
    Public Function ZnajdzWarstweCieniowania(zestaw As ZestawWarstw) As WarstwaWybrana
        If zestaw Is Nothing Then Return Nothing
        For i = 1 To zestaw.Liczba - 1
            If CzyNazwaCieniowania(zestaw(i).Nazwa) Then Return zestaw(i)
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Suwak regulujący warstwę szablonu: ustawiony w szablonie albo rozpoznany - nakładki szlaków (Waymarked Trails)
    ''' i cieniowanie nad podkładem. Najniższa warstwa nie ma suwaka (zmniejszenie krycia podkładu odsłania puste tło).
    ''' </summary>
    Public Function RegulacjaWarstwy(w As WarstwaSzablonu, indeks As Integer) As RodzajRegulacji
        If w Is Nothing Then Return RodzajRegulacji.Brak
        If w.Regulacja <> RodzajRegulacji.Brak Then Return w.Regulacja
        Return RegulacjaPoNazwie(w.Zbior, w.Warstwa, indeks)
    End Function

    ''' <summary>Suwak dla warstwy zestawu z okna głównego (rozpoznawany po zbiorze i nazwie).</summary>
    Public Function RegulacjaWarstwy(w As WarstwaWybrana, indeks As Integer) As RodzajRegulacji
        If w Is Nothing Then Return RodzajRegulacji.Brak
        Return RegulacjaPoNazwie(w.Zbior, w.Nazwa, indeks)
    End Function

    Private Function RegulacjaPoNazwie(zbior As String, nazwa As String, indeks As Integer) As RodzajRegulacji
        If indeks <= 0 Then Return RodzajRegulacji.Brak
        If String.Equals(zbior, "Waymarked_Trails", StringComparison.OrdinalIgnoreCase) Then Return RodzajRegulacji.Szlaki
        If CzyNazwaCieniowania(nazwa) Then Return RodzajRegulacji.Cieniowanie
        If Not String.IsNullOrEmpty(zbior) AndAlso zbior.StartsWith("zabytki", StringComparison.OrdinalIgnoreCase) Then Return RodzajRegulacji.Zabytki
        Return RodzajRegulacji.Brak
    End Function

    ''' <summary>Nazwa suwaka regulacji dla użytkownika.</summary>
    Public Function NazwaRegulacji(r As RodzajRegulacji) As String
        Select Case r
            Case RodzajRegulacji.Cieniowanie : Return "Cieniowanie terenu"
            Case RodzajRegulacji.Szlaki : Return "Szlaki"
            Case RodzajRegulacji.MapaTopograficzna : Return "Mapa topograficzna"
            Case RodzajRegulacji.Zabytki : Return "Zabytki (NID)"
            Case Else : Return ""
        End Select
    End Function

    ''' <summary>Suwaki szablonu z kryciem bazowym (pierwsza warstwa danego rodzaju w najdokładniejszym stopniu), w stałej kolejności.</summary>
    Public Function RegulacjeSzablonu(szablon As SzablonMapy) As List(Of KeyValuePair(Of RodzajRegulacji, Integer))
        Dim wynik As New List(Of KeyValuePair(Of RodzajRegulacji, Integer))()
        If szablon Is Nothing Then Return wynik
        Dim znalezione As New Dictionary(Of RodzajRegulacji, Integer)()
        For i = 0 To szablon.Warstwy.Count - 1
            Dim r = RegulacjaWarstwy(szablon.Warstwy(i), i)
            If r <> RodzajRegulacji.Brak AndAlso Not znalezione.ContainsKey(r) Then znalezione(r) = szablon.Warstwy(i).Krycie
        Next
        For Each r In [Enum].GetValues(GetType(RodzajRegulacji)).Cast(Of RodzajRegulacji)()
            If znalezione.ContainsKey(r) Then wynik.Add(New KeyValuePair(Of RodzajRegulacji, Integer)(r, znalezione(r)))
        Next
        Return wynik
    End Function

    ''' <summary>
    ''' Ustawia krycie warstw zestawu według suwaków. Zestaw musi być utworzony z <paramref name="warstwySzablonu"/>
    ''' (warstwa i zestawu odpowiada warstwie i szablonu). Krycie zmienia się proporcjonalnie do bazowego - np. słabsze
    ''' cieniowanie mniej dokładnego stopnia skali (45% przy 70%) zostaje słabsze także po przesunięciu suwaka.
    ''' </summary>
    Public Sub ZastosujRegulacje(warstwySzablonu As IList(Of WarstwaSzablonu), zestaw As ZestawWarstw,
                                 wartosci As IDictionary(Of RodzajRegulacji, Integer), bazowe As IDictionary(Of RodzajRegulacji, Integer))
        If warstwySzablonu Is Nothing OrElse zestaw Is Nothing OrElse wartosci Is Nothing Then Exit Sub
        For i = 0 To Math.Min(warstwySzablonu.Count, zestaw.Liczba) - 1
            Dim r = RegulacjaWarstwy(warstwySzablonu(i), i)
            Dim wartosc As Integer
            If r = RodzajRegulacji.Brak OrElse Not wartosci.TryGetValue(r, wartosc) Then Continue For
            Dim baza As Integer = 0
            If bazowe IsNot Nothing Then bazowe.TryGetValue(r, baza)
            zestaw(i).Krycie = If(baza > 0, Math.Max(0, Math.Min(100, CInt(Math.Round(wartosc * warstwySzablonu(i).Krycie / CDbl(baza), MidpointRounding.AwayFromZero)))), wartosc)
        Next
    End Sub

    ''' <summary>Indeks warstwy cieniowania w szablonie (jak <see cref="ZnajdzWarstweCieniowania"/>); -1, gdy brak.</summary>
    Public Function IndeksCieniowania(szablon As SzablonMapy) As Integer
        If szablon Is Nothing Then Return -1
        For i = 1 To szablon.Warstwy.Count - 1
            If CzyNazwaCieniowania(szablon.Warstwy(i).Warstwa) Then Return i
        Next
        Return -1
    End Function

    Private Function CzyNazwaCieniowania(nazwa As String) As Boolean
        If String.IsNullOrEmpty(nazwa) Then Return False
        Return nazwa.IndexOf("cien", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               nazwa.IndexOf("shaded", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               nazwa.IndexOf("hillshade", StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    ''' <summary>
    ''' Liczba osobnych źródeł (serwerów) w zestawie - każde to osobne zapytanie na segment, więc czas pobierania
    ''' rośnie proporcjonalnie (warstwy jednego serwera WMS idą w jednym zapytaniu).
    ''' </summary>
    Public Function LiczbaZrodel(zestaw As ZestawWarstw) As Integer
        If zestaw Is Nothing OrElse zestaw.Liczba = 0 Then Return 1
        Return Math.Max(1, zestaw.GrupyZapytan().Count)
    End Function

    ''' <summary>Rozmiar piksela poziomu powiększenia Web Mercator na danej szerokości geograficznej.</summary>
    Public Function PikselPoziomu(poziom As Integer, szerokoscGeo As Double) As Double
        Return 156543.034 * Math.Max(0.1, Math.Cos(szerokoscGeo * Math.PI / 180.0)) / Math.Pow(2, poziom)
    End Function

    ''' <summary>Pomija najniższe automatyczne poziomy, na których krótszy bok mapy ma mniej niż 96 pikseli.</summary>
    Public Function DopasujDolnePowiekszenie(zMin As Integer, zMax As Integer, szerokoscGeo As Double, krotszyBokMetry As Double) As Integer
        If Not Double.IsFinite(krotszyBokMetry) OrElse krotszyBokMetry <= 0 Then Return zMin
        Const MinPikseliNaBok As Integer = 96
        While zMin < zMax AndAlso krotszyBokMetry < MinPikseliNaBok * PikselPoziomu(zMin, szerokoscGeo)
            zMin += 1
        End While
        Return zMin
    End Function

    ''' <summary>
    ''' Plan mapy wieloskalowej: piksel i zakres powiększeń każdego stopnia skali. Najdokładniejszy stopień dostaje piksel
    ''' wybrany przez użytkownika; stopnie o pikselu nie większym od poprzedniego są pomijane. Każdy poziom powiększenia
    ''' trafia do stopnia o pikselu najbliższym rozdzielczości poziomu (w skali logarytmicznej), a najmniej dokładny
    ''' stopień obejmuje do 3 poziomów poniżej swojej rozdzielczości, zależnie od wymiarów mapy.
    ''' </summary>
    Public Function PlanStopni(szablon As SzablonMapy, pikselNajdokladniejszy As Double, szerokoscGeo As Double,
                               Optional zOpcjonalnym As Boolean = False, Optional krotszyBokMetry As Double = 0) As List(Of PlanStopnia)
        Dim plan As New List(Of PlanStopnia)()
        If szablon Is Nothing OrElse pikselNajdokladniejszy <= 0 Then Return plan
        Dim glowne = szablon.StopnieGlowne
        If glowne.Count = 0 Then Return plan
        plan.Add(New PlanStopnia With {.Stopien = glowne(0), .Piksel = pikselNajdokladniejszy})
        For i = 1 To glowne.Count - 1
            Dim st = glowne(i)
            'Wystarczy, że piksel rośnie. Dawny warunek „1,8 raza większy” odrzucał stopień 1:25 000 (2,65 m) przy pikselu
            'użytkownika 2 m, więc zoom 15 dostawał pomniejszoną mapę 1:10 000. Stopień bez poziomu usuwa RemoveAll niżej.
            If st.Piksel > plan.Last().Piksel Then plan.Add(New PlanStopnia With {.Stopien = st, .Piksel = st.Piksel})
        Next
        Dim cos = Math.Max(0.1, Math.Cos(szerokoscGeo * Math.PI / 180.0))
        Dim naturalny = Function(p As Double) CInt(Math.Round(Math.Log(156543.034 * cos / p, 2)))
        Dim zGora = Math.Max(6, Math.Min(20, naturalny(plan(0).Piksel)))
        Dim zDol = Math.Max(5, Math.Min(zGora, naturalny(plan.Last().Piksel) - 3))
        zDol = DopasujDolnePowiekszenie(zDol, zGora, szerokoscGeo, krotszyBokMetry)
        For Each ps In plan
            ps.PoziomMin = Integer.MaxValue
            ps.PoziomMax = Integer.MinValue
        Next
        For z = zDol To zGora
            Dim res = PikselPoziomu(z, szerokoscGeo)
            Dim najblizszy = plan.OrderBy(Function(ps) Math.Abs(Math.Log(res / ps.Piksel))).First()
            najblizszy.PoziomMin = Math.Min(najblizszy.PoziomMin, z)
            najblizszy.PoziomMax = Math.Max(najblizszy.PoziomMax, z)
        Next
        'stopień bez żadnego poziomu (np. piksel użytkownika zbliżony do następnego stopnia) nie jest pobierany
        plan.RemoveAll(Function(ps) ps.PoziomMin > ps.PoziomMax)
        If zOpcjonalnym Then
            Dim opcjonalny = PlanStopniaOpcjonalnego(szablon, plan, szerokoscGeo)
            If opcjonalny IsNot Nothing Then plan.Insert(0, opcjonalny)
        End If
        Return plan
    End Function

    ''' <summary>
    ''' Stopień opcjonalny szablonu nad najdokładniejszym stopniem planu: od następnego powiększenia do powiększenia
    ''' odpowiadającego pikselowi stopnia (co najmniej jeden poziom, najwyżej 20). Zaczyna się zaraz nad planem, bo na
    ''' północy kraju mapa 2 m kończy się na zoom 15 i stały zakres zostawiałby pusty poziom 16. Nothing - szablon nie ma
    ''' stopnia opcjonalnego albo plan jest już równie dokładny.
    ''' </summary>
    Public Function PlanStopniaOpcjonalnego(szablon As SzablonMapy, plan As IList(Of PlanStopnia), szerokoscGeo As Double) As PlanStopnia
        Dim st = szablon?.StopienOpcjonalny
        If st Is Nothing OrElse plan Is Nothing OrElse st.Piksel <= 0 Then Return Nothing
        Dim glowne = plan.Where(Function(ps) ps.Stopien Is Nothing OrElse Not ps.Stopien.Opcjonalny).ToList()
        If glowne.Count = 0 Then Return Nothing
        If st.Piksel * 1.8 > glowne.Min(Function(ps) ps.Piksel) Then Return Nothing
        Dim cos = Math.Max(0.1, Math.Cos(szerokoscGeo * Math.PI / 180.0))
        Dim naturalny = CInt(Math.Round(Math.Log(156543.034 * cos / st.Piksel, 2)))
        Dim zOd = glowne.Max(Function(ps) ps.PoziomMax) + 1
        If zOd > 20 Then Return Nothing
        Return New PlanStopnia With {.Stopien = st, .Piksel = st.Piksel, .PoziomMin = zOd, .PoziomMax = Math.Min(20, Math.Max(zOd, naturalny))}
    End Function

    ''' <summary>
    ''' Błąd planu skal ustawionego przez użytkownika (pusty tekst - plan poprawny): brak skal, zły piksel, zakres
    ''' powiększeń od > do, skala bez warstw albo nakładające się zakresy (kompilator nie wie, którą mapę pokazać).
    ''' </summary>
    Public Function SprawdzPlan(plan As IList(Of PlanStopnia)) As String
        If plan Is Nothing OrElse plan.Count = 0 Then Return "Zaznacz co najmniej jedną skalę."
        For Each ps In plan
            Dim nazwa = If(ps.Stopien IsNot Nothing, ps.Stopien.Opis, "?")
            If ps.Piksel <= 0 Then Return $"Skala {nazwa}: rozmiar piksela musi być większy od zera."
            If ps.PoziomMin < 0 OrElse ps.PoziomMax > 22 Then Return $"Skala {nazwa}: powiększenia muszą być w zakresie 0-22."
            If ps.PoziomMin > ps.PoziomMax Then Return $"Skala {nazwa}: powiększenie „od”” jest większe niż „do””."
            If ps.WarstwyEfektywne.Count = 0 Then Return $"Skala {nazwa}: zaznacz co najmniej jedną warstwę."
        Next
        Dim posortowane = plan.OrderByDescending(Function(ps) ps.PoziomMax).ToList()
        For i = 1 To posortowane.Count - 1
            If posortowane(i).PoziomMax >= posortowane(i - 1).PoziomMin Then
                Return $"Zakresy powiększeń skal {posortowane(i - 1).Stopien?.Opis} i {posortowane(i).Stopien?.Opis} nakładają się - każdy poziom może należeć tylko do jednej skali."
            End If
        Next
        Return ""
    End Function

    ''' <summary>Poziomy powiększenia między najniższym a najwyższym, które nie należą do żadnej skali planu (na nich mapa będzie pusta).</summary>
    Public Function LukiPlanu(plan As IList(Of PlanStopnia)) As List(Of Integer)
        Dim luki As New List(Of Integer)()
        If plan Is Nothing OrElse plan.Count = 0 Then Return luki
        For z = plan.Min(Function(ps) ps.PoziomMin) To plan.Max(Function(ps) ps.PoziomMax)
            Dim poziom = z
            If Not plan.Any(Function(ps) ps.PoziomMin <= poziom AndAlso poziom <= ps.PoziomMax) Then luki.Add(z)
        Next
        Return luki
    End Function

    ''' <summary>Dopasowuje bok segmentu małego obszaru bez zmiany rozmiaru piksela ani siatki dużych sesji.</summary>
    Public Function BokSegmentuKreatora(zasieg As Zasieg, piksel As Double) As Integer
        If Not zasieg.Poprawny OrElse piksel <= 0 Then Return 1024
        Return CInt(Math.Clamp(Math.Ceiling(Math.Max(zasieg.Szerokosc, zasieg.Wysokosc) / piksel / 16) * 16, 64, 1024))
    End Function

    ''' <summary>Łączny szacunek mapy wieloskalowej: suma segmentów, rozmiaru i czasu wszystkich stopni planu.</summary>
    Public Function SzacujWieloskalowo(plan As IList(Of PlanStopnia), zasieg As Zasieg, Optional korytarz As Korytarz = Nothing,
                                       Optional uklad As UkladWspolrzednych = Nothing, Optional liczbaZrodel As Integer = 1,
                                       Optional zrodlaStopni As IList(Of Integer) = Nothing) As SzacunekKreatora
        If plan Is Nothing OrElse plan.Count = 0 Then Return New SzacunekKreatora()
        Dim szacuj = Function(i As Integer) SzacujParametry(zasieg, plan(i).Piksel,
            If(zrodlaStopni Is Nothing, 1024, BokSegmentuKreatora(zasieg, plan(i).Piksel)),
            korytarz, uklad, RodzajEksportu.MBTiles, True, If(zrodlaStopni Is Nothing, liczbaZrodel, zrodlaStopni(i)),
            przyciety:=zrodlaStopni IsNot Nothing)
        Dim wynik = szacuj(0)
        Dim lacznyCzas As Long = wynik.SzacowanyCzasSekundy
        For i = 1 To plan.Count - 1
            Dim s = szacuj(i)
            wynik.LiczbaSegmentow += s.LiczbaSegmentow
            wynik.LiczbaSegmentowPelnych += s.LiczbaSegmentowPelnych
            wynik.SzacowanyRozmiarMbMin += s.SzacowanyRozmiarMbMin
            wynik.SzacowanyRozmiarMbMax += s.SzacowanyRozmiarMbMax
            wynik.SzacowanyRozmiarMb += s.SzacowanyRozmiarMb
            lacznyCzas += CLng(s.SzacowanyCzasSekundy)
            If s.PoziomOstrzezenia > wynik.PoziomOstrzezenia Then
                wynik.PoziomOstrzezenia = s.PoziomOstrzezenia
                wynik.Ostrzezenie = s.Ostrzezenie
            End If
        Next
        wynik.SzacowanyCzasSekundy = CInt(Math.Min(Integer.MaxValue, lacznyCzas))
        If wynik.LiczbaSegmentow > 6000 AndAlso wynik.PoziomOstrzezenia < 2 Then
            wynik.PoziomOstrzezenia = 2
            wynik.Ostrzezenie = "Bardzo duży obszar (ponad 6 000 segmentów): pobieranie potrwa długo. Zwiększ rozmiar piksela albo zmniejsz obszar."
        ElseIf wynik.LiczbaSegmentow > 2500 AndAlso wynik.PoziomOstrzezenia < 1 Then
            wynik.PoziomOstrzezenia = 1
            wynik.Ostrzezenie = "Duży obszar: potrzebne stabilne łącze i wolne miejsce na dysku. Większy rozmiar piksela zmniejszy plik."
        End If
        Return wynik
    End Function

    ''' <summary>
    ''' Oblicza szacunkową liczbę segmentów, wielkość pliku i czas trwania operacji z uwzględnieniem formatu i korytarza.
    ''' </summary>
    Public Function SzacujParametry(zasieg As Zasieg, piksel As Double, Optional bok As Integer = 1024,
                                   Optional korytarz As Korytarz = Nothing,
                                   Optional uklad As UkladWspolrzednych = Nothing,
                                   Optional formatDocelowy As RodzajEksportu = RodzajEksportu.MBTiles,
                                   Optional wielopoziomowy As Boolean = True,
                                   Optional liczbaZrodel As Integer = 1,
                                   Optional przyciety As Boolean = False) As SzacunekKreatora
        Dim wynik As New SzacunekKreatora()
        If Not zasieg.Poprawny OrElse piksel <= 0 OrElse bok <= 0 Then
            Return wynik
        End If

        Dim siatka As New Siatka(zasieg, piksel, bok)
        If Not siatka.Poprawna Then Return wynik

        wynik.SiatkaKolumny = siatka.LiczbaKolumn
        wynik.SiatkaWiersze = siatka.LiczbaWierszy
        wynik.SzerokoscPx = CLng(siatka.LiczbaKolumn) * bok
        wynik.WysokoscPx = CLng(siatka.LiczbaWierszy) * bok
        wynik.LiczbaSegmentowPelnych = siatka.LiczbaSegmentow

        If korytarz IsNot Nothing AndAlso uklad IsNot Nothing Then
            Dim segm = korytarz.Segmenty(siatka, uklad)
            wynik.LiczbaSegmentow = segm.Count
            wynik.CzyKorytarz = True
            If wynik.LiczbaSegmentowPelnych > 0 Then
                wynik.OszczednoscProcent = Math.Max(0, CInt(Math.Round((1.0 - (CDbl(wynik.LiczbaSegmentow) / CDbl(wynik.LiczbaSegmentowPelnych))) * 100.0)))
            End If
        Else
            wynik.LiczbaSegmentow = siatka.LiczbaSegmentow
            wynik.CzyKorytarz = False
        End If

        ' Współczynniki rozmiaru w MB na segment w zależności od formatu
        Dim mbMin As Double
        Dim mbMax As Double

        Select Case formatDocelowy
            Case RodzajEksportu.MBTiles, RodzajEksportu.SQLiteDB, RodzajEksportu.OruxMaps, RodzajEksportu.GeoPackage
                If przyciety Then
                    ' Kafle PNG z alfą, nawet dla mapy o pełnym kryciu wewnątrz obszaru.
                    mbMin = 1.0
                    mbMax = 2.6
                ElseIf wielopoziomowy Then
                    ' Piramida powiększeń dodaje ok. 33% kafelków z niższych zoomów
                    mbMin = 0.35
                    mbMax = 0.6
                Else
                    mbMin = 0.25
                    mbMax = 0.45
                End If
            Case RodzajEksportu.KmzGarmin
                ' JPEG 1024x1024, jakość ~80%
                mbMin = 0.15
                mbMax = 0.3
            Case RodzajEksportu.Jnx
                ' BirdsEye JPEG z poziomami
                mbMin = 0.2
                mbMax = 0.4
            Case RodzajEksportu.GeoTiff
                ' Scalony arkusz z kompresją JPEG/Deflate
                mbMin = 0.25
                mbMax = 0.5
            Case Else
                mbMin = 0.25
                mbMax = 0.45
        End Select

        Dim jednostkiRozmiaru As Double = wynik.LiczbaSegmentow
        If przyciety Then
            Dim obszarPx = Math.Ceiling(zasieg.Szerokosc / piksel) * Math.Ceiling(zasieg.Wysokosc / piksel)
            Dim jednostkaPx = 1024.0 * 1024
            jednostkiRozmiaru = Math.Max(0.05, Math.Min(obszarPx, CDbl(wynik.LiczbaSegmentow) * bok * bok) / jednostkaPx)
        End If
        Dim miejsca = If(przyciety, 2, 1)
        wynik.SzacowanyRozmiarMbMin = Math.Round(jednostkiRozmiaru * mbMin, miejsca)
        wynik.SzacowanyRozmiarMbMax = Math.Round(jednostkiRozmiaru * mbMax, miejsca)
        wynik.SzacowanyRozmiarMb = Math.Round((wynik.SzacowanyRozmiarMbMin + wynik.SzacowanyRozmiarMbMax) / 2.0, 1)

        ' Czas: pobieranie 4-wątkowe (ok. 4 zapytania/s), każde źródło zestawu to osobne zapytanie na segment
        Dim zapytania = wynik.LiczbaSegmentow * Math.Max(1, liczbaZrodel)
        Dim czasPobierania As Integer = CInt(Math.Min(Integer.MaxValue \ 2, Math.Max(1L, CLng(Math.Ceiling(zapytania / 4.0)))))
        Dim czasKompilacjiSurowy As Long = 0
        Select Case formatDocelowy
            Case RodzajEksportu.MBTiles, RodzajEksportu.SQLiteDB, RodzajEksportu.Jnx, RodzajEksportu.GeoPackage
                czasKompilacjiSurowy = CLng(Math.Ceiling(wynik.LiczbaSegmentow / 15.0))
            Case RodzajEksportu.GeoTiff, RodzajEksportu.KmzGarmin
                czasKompilacjiSurowy = CLng(Math.Ceiling(wynik.LiczbaSegmentow / 25.0))
        End Select
        Dim czasKompilacji As Integer = CInt(Math.Min(Integer.MaxValue \ 2, czasKompilacjiSurowy))
        wynik.SzacowanyCzasSekundy = CInt(Math.Min(CLng(Integer.MaxValue), CLng(czasPobierania) + czasKompilacji + If(przyciety, CLng(Math.Max(1, liczbaZrodel)) * 2L, 0L)))

        ' Progi ostrzeżeń są te same, co próg pytania przed generowaniem (WymagaPotwierdzenia = poziom >= 1)
        If formatDocelowy = RodzajEksportu.KmzGarmin AndAlso wynik.LiczbaSegmentow > LimitKafliGarmin Then
            wynik.PoziomOstrzezenia = If(wynik.LiczbaSegmentow > 5 * LimitKafliGarmin, 2, 1)
            wynik.Ostrzezenie = $"Odbiorniki Garmin wyświetlają łącznie {LimitKafliGarmin} kafli KMZ (nowsze modele 500), a ten obszar wymaga {wynik.LiczbaSegmentow:N0}. " &
                                "Zwiększ rozmiar piksela, zmniejsz obszar albo wybierz format JNX (BirdsEye)."
        ElseIf wynik.LiczbaSegmentow <= 500 Then
            wynik.PoziomOstrzezenia = 0
            wynik.Ostrzezenie = "Mały obszar: szybkie pobieranie i poręczny plik mapy."
        ElseIf wynik.LiczbaSegmentow <= 2500 Then
            wynik.PoziomOstrzezenia = 0
            wynik.Ostrzezenie = "Średni obszar: pobieranie potrwa kilka minut."
        ElseIf wynik.LiczbaSegmentow <= 6000 Then
            wynik.PoziomOstrzezenia = 1
            wynik.Ostrzezenie = "Duży obszar: potrzebne stabilne łącze i wolne miejsce na dysku. Większy rozmiar piksela zmniejszy plik."
        Else
            wynik.PoziomOstrzezenia = 2
            wynik.Ostrzezenie = "Bardzo duży obszar (ponad 6 000 segmentów): pobieranie potrwa długo. Zwiększ rozmiar piksela albo zmniejsz obszar."
        End If

        Return wynik
    End Function

    ''' <summary>
    ''' Format pliku dla celu i wariantu wybranego w kreatorze. Wariant zawsze decyduje o formacie - dawniej dla telefonu,
    ''' wydruku i CAD był ignorowany, a dla Garmina KMZ powyżej 100 kafli był po cichu zamieniany na JNX.
    ''' </summary>
    ''' <param name="wielopoziomowy">True - wariant kafli wieloskalowych (MBTiles, JNX); False - wariant pojedynczego pliku
    ''' (telefon: SQLiteDB, Garmin: KMZ, wydruk i CAD/GIS: GeoTIFF).</param>
    Public Function DopasujFormatDocelowy(cel As CelMapy, Optional wielopoziomowy As Boolean = True) As RodzajEksportu
        Select Case cel
            Case CelMapy.TelefonTablet
                Return If(wielopoziomowy, RodzajEksportu.MBTiles, RodzajEksportu.SQLiteDB)
            Case CelMapy.OdbiornikGarmin
                Return If(wielopoziomowy, RodzajEksportu.Jnx, RodzajEksportu.KmzGarmin)
            Case CelMapy.WydrukKomputer, CelMapy.ProjektCadGis
                Return If(wielopoziomowy, RodzajEksportu.MBTiles, RodzajEksportu.GeoTiff)
            Case CelMapy.ProjektCad
                Return RodzajEksportu.GeoTiff
            Case Else
                Return RodzajEksportu.MBTiles
        End Select
    End Function

    ''' <summary>
    ''' Sprawdza zgodność warstw zestawu z wybranym układem współrzędnych. Usługi kafelkowe WMTS (np. PL-1992) oraz XYZ/TMS
    ''' (Web Mercator) są przez silnik mapy automatycznie przeliczane na układ docelowy (w tym PL-2000 dla DXF), a serwery WMS
    ''' bez obsługi układu docelowego automatycznie przełączają się na PL-1992 / WGS84 z reprojekcją.
    ''' </summary>
    Public Function SprawdzZgodnoscUkladu(zestaw As ZestawWarstw, uklad As UkladWspolrzednych) As String
        Return ""
    End Function

    ''' <summary>Czy zestaw zawiera warstwy kafelkowe (WMTS / XYZ / TMS), które przy innym układzie niż źródłowy będą przeliczane na docelowy układ (np. PL-2000).</summary>
    Public Function CzyWymagaPrzeliczaniaKafli(zestaw As ZestawWarstw, uklad As UkladWspolrzednych) As Boolean
        If zestaw Is Nothing OrElse uklad Is Nothing Then Return False
        Dim czyPl2000 = (uklad.Epsg >= 2176 AndAlso uklad.Epsg <= 2179)
        If Not czyPl2000 Then Return False
        For i = 0 To zestaw.Liczba - 1
            Dim typ = zestaw(i).EfektywnyTyp
            If typ = TypUslugiMapowej.Wmts OrElse typ = TypUslugiMapowej.Xyz OrElse typ = TypUslugiMapowej.Tms Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>Nieblokująca informacja w kreatorze, że warstwy WMTS/XYZ zostaną automatycznie przeliczone do strefy PL-2000.</summary>
    Public Function InformacjaOPrzeliczaniuUkladu(zestaw As ZestawWarstw, uklad As UkladWspolrzednych) As String
        If Not CzyWymagaPrzeliczaniaKafli(zestaw, uklad) Then Return ""
        Return "Warstwy kafelkowe (WMTS / XYZ) zostaną automatycznie przeliczone na układ " & uklad.Nazwa & "."
    End Function

    ''' <summary>Czy zestaw zawiera warstwę mapy topograficznej WMTS z automatyczną zmianą skali (np. TOPO_WMTS GUGiK).</summary>
    Public Function CzyZawieraAutomatyczneWmtsTopo(zestaw As ZestawWarstw) As Boolean
        If zestaw Is Nothing Then Return False
        For i = 0 To zestaw.Liczba - 1
            Dim w = zestaw(i)
            If String.Equals(w.Zbior, "TOPO_WMTS", StringComparison.OrdinalIgnoreCase) OrElse
               (w.Adres IsNot Nothing AndAlso w.Adres.IndexOf("/wmts/TOPO", StringComparison.OrdinalIgnoreCase) >= 0) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>Wariant zalecany początkującym dla danego celu (True - wielopoziomowy).</summary>
    Public Function ZalecanyWariantWielopoziomowy(cel As CelMapy) As Boolean
        'Garmin: KMZ wymaga obsługi Custom Maps, JNX wymaga obsługi BirdsEye;
        'wydruk i CAD/GIS: jeden arkusz GeoTIFF
        Return cel = CelMapy.TelefonTablet
    End Function

    ''' <summary>Czy format składa się z kafli na wielu poziomach powiększenia (ma sens zakres zoom).</summary>
    Public Function CzyFormatWielopoziomowy(rodzaj As RodzajEksportu) As Boolean
        Select Case rodzaj
            Case RodzajEksportu.MBTiles, RodzajEksportu.SQLiteDB, RodzajEksportu.OruxMaps, RodzajEksportu.Jnx, RodzajEksportu.GeoPackage
                Return True
            Case Else
                Return False
        End Select
    End Function

    ''' <summary>Czytelna nazwa formatu dla użytkownika (zamiast nazwy wartości wyliczenia, np. KMZGARMIN).</summary>
    Public Function NazwaFormatu(rodzaj As RodzajEksportu) As String
        Select Case rodzaj
            Case RodzajEksportu.MBTiles : Return "MBTiles"
            Case RodzajEksportu.SQLiteDB : Return "SQLiteDB (RMaps)"
            Case RodzajEksportu.KmzGarmin : Return "Garmin KMZ (Custom Maps)"
            Case RodzajEksportu.Kmz : Return "KMZ"
            Case RodzajEksportu.Jnx : Return "Garmin JNX (BirdsEye)"
            Case RodzajEksportu.GeoTiff : Return "GeoTIFF"
            Case RodzajEksportu.GeoPackage : Return "GeoPackage"
            Case RodzajEksportu.OruxMaps : Return "OruxMaps"
            Case RodzajEksportu.TrekBuddy : Return "TrekBuddy (TAR)"
            Case Else : Return rodzaj.ToString()
        End Select
    End Function

    ''' <summary>Filtr okna zapisu pliku dla formatu (pierwsza pozycja - ten format, druga - wszystkie pliki).</summary>
    Public Function FiltrPliku(rodzaj As RodzajEksportu) As String
        Dim ext = RozszerzenieDlaRodzaju(rodzaj)
        Return $"{NazwaFormatu(rodzaj)} (*{ext})|*{ext}|Wszystkie pliki (*.*)|*.*"
    End Function

    ''' <summary>Krótka wskazówka, gdzie skopiować gotowy plik, żeby mapa pojawiła się w urządzeniu lub programie.</summary>
    Public Function WskazowkaWgrania(rodzaj As RodzajEksportu) As String
        Select Case rodzaj
            Case RodzajEksportu.MBTiles
                Return "Skopiuj plik do telefonu: Locus Map - folder Locus/mapsOnline lub Locus/maps, OruxMaps - oruxmaps/mapfiles; w QGIS przeciągnij plik na mapę."
            Case RodzajEksportu.SQLiteDB
                Return "Skopiuj plik do telefonu: OsmAnd - folder osmand/tiles, Locus Map - folder Locus/maps. Mapa pojawi się na liście map offline."
            Case RodzajEksportu.KmzGarmin, RodzajEksportu.Kmz
                Return "Podłącz odbiornik kablem USB i skopiuj plik do folderu Garmin/CustomMaps (przy karcie pamięci: Garmin/CustomMaps na karcie)."
            Case RodzajEksportu.Jnx
                Return "Podłącz odbiornik kablem USB i skopiuj plik do folderu Garmin/BirdsEye. Mapę włączysz w ustawieniach mapy odbiornika."
            Case RodzajEksportu.GeoTiff
                Return "Plik GeoTIFF otworzysz w QGIS, AutoCAD Map 3D, Avenza Maps lub QField; obraz zawiera georeferencję w układzie PL-1992."
            Case RodzajEksportu.GeoPackage
                Return "Plik GeoPackage (.gpkg) otworzysz w QGIS, QField i Mergin Maps."
            Case Else
                Return ""
        End Select
    End Function

    ''' <summary>
    ''' Zakres poziomów powiększenia Web Mercator dopasowany do rozmiaru piksela: najwyższy poziom ma piksel najbliższy
    ''' pikselowi mapy (dawniej stałe 10-16 - ortofotomapa 0,25 m traciła szczegóły, a mapa 4 m była rozdmuchana).
    ''' </summary>
    Public Function ZalecanyZakresPowiekszen(piksel As Double, szerokoscGeo As Double,
                                            Optional krotszyBokMetry As Double = 0) As Tuple(Of Integer, Integer)
        If piksel <= 0 Then Return Tuple.Create(10, 16)
        Dim cos = Math.Max(0.1, Math.Cos(szerokoscGeo * Math.PI / 180.0))
        Dim zMax = CInt(Math.Round(Math.Log(156543.034 * cos / piksel, 2)))
        zMax = Math.Max(6, Math.Min(20, zMax))
        Dim zMin = Math.Max(5, zMax - 6)
        Return Tuple.Create(DopasujDolnePowiekszenie(zMin, zMax, szerokoscGeo, krotszyBokMetry), zMax)
    End Function

    ''' <summary>
    ''' Najmniejszy rozmiar piksela, który jeszcze dodaje szczegółów: połowa zalecanego piksela najdokładniejszej warstwy
    ''' (0, gdy warstwy nie mają zalecanych rozmiarów). Mniejszy piksel tylko powiększa plik i rozmywa obraz.
    ''' </summary>
    Public Function NajmniejszyPrzydatnyPiksel(zestaw As ZestawWarstw) As Double
        If zestaw Is Nothing Then Return 0
        Dim w = zestaw.NajdokladniejszaWarstwa()
        Return If(w Is Nothing, 0, w.ZalecanyPiksel / 2.0)
    End Function

    ''' <summary>
    ''' Rozmiar wydruku arkusza przy 254 dpi (0,1 mm na piksel - ta sama rozdzielczość co <see cref="SkalaWydruku"/>)
    ''' i najmniejszy format papieru A, na którym się mieści (w dowolnej orientacji), np. „wydruk 42 × 30 cm – A3”.
    ''' </summary>
    Public Function OpisArkuszaWydruku(szerokoscM As Double, wysokoscM As Double, piksel As Double) As String
        If piksel <= 0 OrElse szerokoscM <= 0 OrElse wysokoscM <= 0 Then Return ""
        Dim szerMm = szerokoscM / piksel * 0.1
        Dim wysMm = wysokoscM / piksel * 0.1
        Dim krotszy = Math.Min(szerMm, wysMm), dluzszy = Math.Max(szerMm, wysMm)
        Dim formaty = {("A4", 210.0, 297.0), ("A3", 297.0, 420.0), ("A2", 420.0, 594.0), ("A1", 594.0, 841.0), ("A0", 841.0, 1189.0)}
        Dim rozmiar = String.Format(CultureInfo.CurrentCulture, "wydruk {0:0.#} × {1:0.#} cm", szerMm / 10, wysMm / 10)
        For Each f In formaty
            If krotszy <= f.Item2 AndAlso dluzszy <= f.Item3 Then Return rozmiar & " – mieści się na " & f.Item1
        Next
        Return rozmiar & " – większy niż A0 (wydruk z kilku arkuszy albo większy piksel)"
    End Function

    ''' <summary>Skala wydruku odpowiadająca pikselowi przy 254 dpi (0,1 mm na piksel) - np. 1 m -> 10 000.</summary>
    Public Function SkalaWydruku(piksel As Double) As Integer
        If piksel <= 0 Then Return 0
        Dim skala = piksel / 0.0001
        'zaokrąglenie do „okrągłych” wartości ułatwia porównanie z mapami papierowymi
        Dim rzad = Math.Pow(10, Math.Floor(Math.Log10(skala)))
        Return CInt(Math.Round(skala / (rzad / 2)) * (rzad / 2))
    End Function

    ''' <summary>Opis, co widać na mapie o danym rozmiarze piksela - zrozumiały dla początkujących.</summary>
    Public Function OpisSzczegolowosci(piksel As Double) As String
        If piksel <= 0 Then Return ""
        If piksel <= 0.3 Then Return "widać pojedyncze drzewa, samochody i granice działek"
        If piksel <= 0.7 Then Return "widać budynki, ogrody i wąskie ścieżki"
        If piksel <= 1.5 Then Return "widać ścieżki, budynki i drobne szczegóły terenu"
        If piksel <= 3.0 Then Return "dobra mapa turystyczna: szlaki, drogi i poziomice"
        If piksel <= 6.0 Then Return "mapa przeglądowa regionu"
        Return "mapa przeglądowa dużego obszaru"
    End Function

    ''' <summary>Polska forma liczebnika: Odmiana(1, "segment", "segmenty", "segmentów") = "segment", 3 - "segmenty", 5 i 12 - "segmentów".</summary>
    Public Function Odmiana(n As Long, jeden As String, kilka As String, wiele As String) As String
        Dim a = Math.Abs(n)
        If a = 1 Then Return jeden
        Dim j = a Mod 10, d = a Mod 100
        If j >= 2 AndAlso j <= 4 AndAlso (d < 12 OrElse d > 14) Then Return kilka
        Return wiele
    End Function

    ''' <summary>Zwraca domyślne rozszerzenie pliku dla danego rodzaju eksportu.</summary>
    Public Function RozszerzenieDlaRodzaju(rodzaj As RodzajEksportu) As String
        Select Case rodzaj
            Case RodzajEksportu.MBTiles : Return ".mbtiles"
            Case RodzajEksportu.KmzGarmin, RodzajEksportu.Kmz : Return ".kmz"
            Case RodzajEksportu.Jnx : Return ".jnx"
            Case RodzajEksportu.SQLiteDB : Return ".sqlitedb"
            Case RodzajEksportu.GeoTiff : Return ".tif"
            Case RodzajEksportu.GeoPackage : Return ".gpkg"
            Case RodzajEksportu.TrekBuddy : Return ".tar"
            Case Else : Return ".mbtiles"
        End Select
    End Function

    ''' <summary>
    ''' Tworzy zestaw fabrycznych szablonów MapoTero. Piksele, krycia i punkty próbek dobrane na podstawie pobranych
    ''' próbek (audyt 2026-11): piksel równy rozdzielczości warstwy podkładu, cieniowanie w trybie Rzeźba terenu
    ''' (mnożenie kładło szarą zasłonę na płaskim terenie, a przy kryciu 30-45% rzeźby prawie nie było widać),
    ''' mapy topograficzne i historyczne wieloskalowe - serwer TOPO GUGiK sam podaje 1:10 000 do 2 m, 1:25 000 przy 2,65 m,
    ''' 1:50 000 przy 6,6 m, 1:100 000 przy 13,2 m i 26,5 m oraz mapę przeglądową przy 66 m. Osobnego zestawu skanów map topograficznych
    ''' nie ma: skany z 1992 r. to te same mapy, które podaje TOPO, a wydania z 1965 r. są czarno-białe i nieczytelne.
    ''' </summary>
    ''' <summary>Opis stopnia opcjonalnego z ortofotomapą (szablony turystyczne).</summary>
    Public Const OpisStopniaOrtofotomapy As String = "ortofotomapa przy zbliżeniu"
    ''' <summary>
    ''' Piksel stopnia z ortofotomapą: 0,75 m odpowiada zoom 17 na całej szerokości Polski (49-55°N). Zoom 18 (0,4 m)
    ''' zwiększyłby plik jeszcze czterokrotnie, a na telefonie przegląda się go zwykle powiększeniem kafli zoom 17.
    ''' </summary>
    Public Const PikselStopniaOrtofotomapy As Double = 0.75

    Private Function UtworzDomyslneSzablony() As List(Of SzablonMapy)
        Dim lista As New List(Of SzablonMapy)()
        Const ZbiorCieniowania = "numer_mod_terenu_cieniowanie_WMTS"
        Const ZbiorHistoryczny = ZbiorMapHistorycznych
        Dim cien = Function(krycie As Integer) New WarstwaSzablonu(ZbiorCieniowania, "ISOK_Cien", krycie, True, TrybMieszania.RzezbaTerenu, "Cieniowanie rzeźby terenu")
        Dim topo = Function() New WarstwaSzablonu("TOPO_WMTS", "MAPA TOPOGRAFICZNA", 100, False, TrybMieszania.Zwykly, "Mapa topograficzna GUGiK")
        Dim szlakiPiesze = Function() New WarstwaSzablonu("Waymarked_Trails", "hiking", 100, True, TrybMieszania.Zwykly, "Szlaki piesze")
        Dim ortoPl = Function() New WarstwaSzablonu("ortofotomapa_WMTS", "ORTOFOTOMAPA", 100, False, TrybMieszania.Zwykly, "Ortofotomapa")

        ' 0. Domyślny styl: zwykła urzędowa mapa topograficzna GUGiK (WMTS, skala automatyczna)
        Dim sTopo As New SzablonMapy(
            "topo_gugik", "Mapa topograficzna GUGiK", "Topografia",
            "Urzędowa rastrowa mapa topograficzna GUGiK (WMTS) z automatycznie przełączaną skalą: od mapy przeglądowej i 1:100 000 po 1:50 000, 1:25 000 i 1:10 000 przy zbliżeniu.",
            "🗺️", 2.0, ProfilKorektyRastra.Brak, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer, CelMapy.ProjektCadGis) With {
            .ProbkaLat = 49.244, .ProbkaLon = 20.005,
            .UwagaPokrycia = "Mapa GUGiK obejmuje przede wszystkim Polskę. Wygląd skanów może się zmieniać na granicach arkuszy."}
        ' Piksele stopni = piksele poziomów WMTS TOPO (i ISOK, ta sama siatka EPSG:2180): 1,32 / 2,65 / 6,61 / 13,2 / 26,5 / 66 m.
        ' Dawne 2 / 5 / 10 / 25 / 60 m pobierały każde wydanie na górnej granicy zakresu, więc z13-z15 pokazywały mapę
        ' pomniejszoną ok. 2 razy i opisy były za drobne (audyt stylów 2026-12-09, docs-ai/audyt/10-style-kreatora.md).
        sTopo.DodajStopien("1:10 000", 2.0, topo())
        sTopo.DodajStopien("1:25 000", 2.65, topo())
        sTopo.DodajStopien("1:50 000", 6.6, topo())
        sTopo.DodajStopien("1:100 000", 13.2, topo())
        sTopo.DodajStopien("pośrednia", 26.5, topo())
        sTopo.DodajStopien("przeglądowa", 66.0, topo())
        sTopo.OpisKrotki = "Urzędowa mapa, skala zmienia się z powiększeniem"
        lista.Add(sTopo)

        ' 1. Turystyka piesza (próbka: Hala Gąsienicowa)
        Dim sPiesza As New SzablonMapy(
            "piesza_gory", "Szlaki piesze (GUGiK)", "Turystyka",
            "Urzędowa mapa topograficzna GUGiK z cieniowaniem rzeźby terenu i szlakami pieszymi (OpenStreetMap). Przy oddalaniu 1:10 000 przechodzi w 1:25 000, 1:50 000, 1:100 000 i mapę przeglądową.",
            "🥾", 2.0, ProfilKorektyRastra.Brak, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer) With {
            .ProbkaLat = 49.244, .ProbkaLon = 20.005,
            .UwagaPokrycia = "Poza zasięgiem mapy GUGiK mogą pozostać tylko szlaki i cieniowanie. Na wycieczki po obu stronach granicy wybierz styl Góry i pogranicze."}
        ' Piksele stopni jak w stylu topograficznym (poziomy WMTS TOPO i ISOK).
        sPiesza.DodajStopien("1:10 000", 2.0, topo(), cien(50), szlakiPiesze())
        sPiesza.DodajStopien("1:25 000", 2.65, topo(), cien(50), szlakiPiesze())
        ' 45%, bo 35% było na zieleni mapy 1:50 000 prawie niewidoczne (próbki: Bieszczady)
        sPiesza.DodajStopien("1:50 000", 6.6, topo(), cien(45), szlakiPiesze())
        ' 13,2 m obsługuje zoom 13, który dawniej dostawał stopień 1:50 000 ze szlakami - szlaki zostają
        sPiesza.DodajStopien("1:100 000", 13.2, topo(), cien(30), szlakiPiesze())
        ' pośrednia bez szlaków (przy 25 m linie szlaków zlewały się w gąszcz) i ze słabszym cieniowaniem (Tatry czerniały)
        sPiesza.DodajStopien("pośrednia", 26.5, topo(), cien(30))
        sPiesza.DodajStopien("przeglądowa", 66.0, topo())
        ' Na zoom 17 mapa 1:10 000 byłaby już tylko powiększonymi pikselami - na życzenie ortofotomapa ze szlakami
        ' (bez cieniowania, które na zdjęciu tylko przyciemnia). Poza Polską ortofotomapa GUGiK jest czarna.
        sPiesza.DodajStopienOpcjonalny(OpisStopniaOrtofotomapy, PikselStopniaOrtofotomapy, ortoPl(), szlakiPiesze())
        sPiesza.OpisKrotki = "Mapa GUGiK, cieniowanie, szlaki piesze"
        lista.Add(sPiesza)

        ' 2. Góry po obu stronach granicy (próbka: Śnieżka) - OpenTopoMap obejmuje też Czechy i Słowację
        Dim otm = Function() New WarstwaSzablonu("OpenTopoMap", "opentopomap", 100, False, TrybMieszania.Zwykly, "OpenTopoMap")
        Dim sGory As New SzablonMapy(
            "gory_poziomice", "Góry i pogranicze", "Turystyka",
            "Mapa po obu stronach granicy. OpenTopoMap z poziomicami i nazwami szczytów, szlaki Waymarked Trails oraz dodatkowe cieniowanie LiDAR w zakresie ISOK.",
            "⛰️", 2.0, ProfilKorektyRastra.Brak, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer) With {
            .ProbkaLat = 50.736, .ProbkaLon = 15.74}
        ' OpenTopoMap ma własne cieniowanie, ale przy 2 m pokazuje prawie same poziomice, więc rzeźbę daje ISOK. Przy 25%
        ' był prawie niewidoczny; 35% (wyżej wyraźniej widać granicę zasięgu ISOK na granicy państwa).
        ' Piksele stopni nie większe od piksela najdokładniejszego poziomu, który stopień obsługuje: kafle XYZ z14 mają
        ' 5,6-6,3 m, z12 - 22-25 m. Dawne 8 i 30 m dawały kafle z obrazu powiększonego 1,2-1,4 raza.
        sGory.DodajStopien("szczegółowa", 2.0, otm(), cien(35), szlakiPiesze())
        sGory.DodajStopien("średnia", 5.5, otm(), szlakiPiesze())
        sGory.DodajStopien("przeglądowa", 24.0, otm())
        ' Ortofotomapa przy zbliżeniu (próbki 2026-11-21: Śnieżka, Kasprowy Wierch, trójstyk przy Bogatyni). Polska na
        ' spodzie, bo poza Polską ma nieprzezroczystą czerń; Słowacja, Czechy i Saksonia nad nią są poza swoim krajem
        ' przezroczyste. Czechy z WMS, nie z kafli WMTS: kafle mają dziury przy granicy (HTTP 400 po polskiej stronie
        ' Karkonoszy od zoom 15), a brak kafla przerywa pobieranie segmentu.
        sGory.DodajStopienOpcjonalny(OpisStopniaOrtofotomapy, PikselStopniaOrtofotomapy, ortoPl(),
                                     New WarstwaSzablonu("slowacja_orto_wms", "1", 100, True, TrybMieszania.Zwykly, "Ortofotomapa Słowacji"),
                                     New WarstwaSzablonu("czechy_orto_wms", "0", 100, True, TrybMieszania.Zwykly, "Ortofotomapa Czech"),
                                     New WarstwaSzablonu("niemcy_saksonia_dop_wms", "sn_dop_020", 100, True, TrybMieszania.Zwykly, "Ortofotomapa Saksonii"),
                                     szlakiPiesze())
        sGory.OpisKrotki = "OpenTopoMap i szlaki, także Czechy i Słowacja"
        lista.Add(sGory)

        ' 3. Rower i MTB (próbka: Góry Izerskie, Świeradów-Zdrój - trasa rowerowa 13)
        Dim rower = Function() New WarstwaSzablonu("Waymarked_Trails", "cycling", 100, True, TrybMieszania.Zwykly, "Trasy rowerowe").ZGrupa("Trasy rowerowe")
        Dim mtb = Function() New WarstwaSzablonu("Waymarked_Trails", "mtb", 100, True, TrybMieszania.Zwykly, "Trasy MTB").ZGrupa("Trasy MTB")
        Dim sRower As New SzablonMapy(
            "rower_mtb", "Rower i MTB", "Turystyka",
            "Mapa topograficzna GUGiK z cieniowaniem oraz trasami rowerowymi i MTB z Waymarked Trails. Oba rodzaje tras można włączać osobno. Przy największym oddaleniu widać samą mapę topograficzną.",
            "🚲", 2.65, ProfilKorektyRastra.Brak, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer) With {
            .ProbkaLat = 50.873, .ProbkaLon = 15.334}
        ' Najdokładniejsza mapa 1:25 000 przy 2,65 m, nie 1:10 000 przy 2 m: rowerzysta jeździ szybciej, dane są o 43% mniejsze,
        ' a mapa 1:10 000 ma w wielu regionach stare wydanie bez zieleni lasów (próbki: Kampinos). Dalej poziomy WMTS TOPO.
        ' Cieniowanie 45% / 35%, bo 35% / 25% było na zieleni mapy 1:50 000 niewidoczne.
        sRower.DodajStopien("1:25 000", 2.65, topo(), cien(45), rower(), mtb())
        sRower.DodajStopien("1:50 000", 6.6, topo(), cien(35), rower(), mtb())
        sRower.DodajStopien("1:100 000", 13.2, topo(), rower(), mtb())
        sRower.DodajStopien("pośrednia", 26.5, topo())
        sRower.DodajStopien("przeglądowa", 66.0, topo())
        sRower.OpisKrotki = "Mapa GUGiK, cieniowanie, trasy rowerowe i MTB"
        lista.Add(sRower)

        ' 4. Dziedzictwo kulturowe (próbka: Ojców) - jednoskalowe, bo jego sensem są szczegóły terenu.
        ' Na dole cieniowanie LiDAR w pełnym kryciu, na nim mapa topograficzna przez mnożenie (biel mapy znika,
        ' rzeźba prześwituje), na wierzchu zabytki NID. Bez warstwy Immovable_Monuments (INSPIRE) - ma nieprzezroczyste
        ' szare tło i zasłaniała całą mapę; zasięgi zabytków nieruchomych są przezroczyste i barwne.
        Dim sDziedzictwo As New SzablonMapy(
            "dziedzictwo", "Zabytki i archeologia (NID)", "Historia",
            "Rzeźba terenu LiDAR z prześwitującą mapą topograficzną 1:10 000 oraz zabytkami NID: zabytki nieruchome z rejestru i ewidencji, rejestr i ewidencja stanowisk archeologicznych (grodziska, kurhany, osady).",
            "🏛️", 1.0, ProfilKorektyRastra.Brak, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer, CelMapy.ProjektCadGis, CelMapy.ProjektCad) With {
            .ProbkaLat = 50.205, .ProbkaLon = 19.828, .ProbkaPiksel = 1.5,
            .UwagaPokrycia = "Zabytki pokazują dane Narodowego Instytutu Dziedzictwa: zasięgi obiektów z rejestru i ewidencji oraz stanowiska archeologiczne. Ewidencje w usługach NID nie są kompletne (gminne ewidencje zabytków bywają szersze), a część obiektów ma tylko punkt bez zasięgu."}
        sDziedzictwo.Warstwy.Add(New WarstwaSzablonu(ZbiorCieniowania, "ISOK_Cien", 100, False, TrybMieszania.Zwykly, "Rzeźba terenu LiDAR"))
        ' Mapa topograficzna 30% (decyzja autora) - rzeźba LiDAR dominuje, mapa daje nazwy, drogi i zabudowę
        sDziedzictwo.Warstwy.Add(New WarstwaSzablonu("TOPO_WMTS", "MAPA TOPOGRAFICZNA", 30, True, TrybMieszania.Mnozenie, "Mapa topograficzna GUGiK").ZRegulacja(RodzajRegulacji.MapaTopograficzna))
        ' Ewidencja zabytków nieruchomych (usługa ZEN) pod rejestrem - obiekty rejestrowe są ważniejsze i rysowane na wierzchu;
        ' jedno pole „Zabytki nieruchome” włącza obie warstwy (dawniej styl miał tylko rejestr)
        sDziedzictwo.Warstwy.Add(New WarstwaSzablonu("zabytki_ewidencja_nieruchomych_NID", "Ewidencja_zabytkow_nieruchomych_I", 100, True, TrybMieszania.Zwykly, "Ewidencja zabytków nieruchomych").ZGrupa("Zabytki nieruchome"))
        sDziedzictwo.Warstwy.Add(New WarstwaSzablonu("zabytki_zasiegi_NID", "Zabytki_nieruchome_I", 100, True, TrybMieszania.Zwykly, "Zabytki nieruchome (zasięgi)").ZGrupa("Zabytki nieruchome"))
        sDziedzictwo.Warstwy.Add(New WarstwaSzablonu("zabytki_archeo_NID", "Archaeological_Monuments", 100, True, TrybMieszania.Zwykly, "Rejestr zabytków archeologicznych").ZGrupa("Zabytki archeologiczne"))
        sDziedzictwo.Warstwy.Add(New WarstwaSzablonu("zabytki_ewidencja_archeo_NID", "Ewidencja_zabytków_archeologicznych", 100, True, TrybMieszania.Zwykly, "Ewidencja stanowisk archeologicznych").ZGrupa("Zabytki archeologiczne"))
        sDziedzictwo.OpisKrotki = "LiDAR, mapa GUGiK, zabytki i stanowiska NID"
        lista.Add(sDziedzictwo)

        ' 6. Mapy WIG (próbka: Twierdza Modlin); 1:25 000 zachowała się tylko dla części kraju. W stopniu 1:25 000
        ' od dołu: WIG 1:100 000 (wypełnia miejsca bez arkuszy 1:25 000), Messtischblatt (ziemie dawnych Niemiec),
        ' na wierzchu WIG 1:25 000 - przykrywa Messtischblatt tam, gdzie są oba (decyzja autora 2026-11-21).
        ' Podgląd przy 6 m pokazuje barwną mapę 1:100 000.
        Dim wig100 = Function() New WarstwaSzablonu(ZbiorHistoryczny, "wig100k_2180", 100, False, TrybMieszania.Zwykly, "Mapa taktyczna WIG 1:100 000")
        Dim sWig As New SzablonMapy(
            "historia_wig", "Mapy WIG", "Historia",
            "Mapy Wojskowego Instytutu Geograficznego z lat 1918–1939. Przy zbliżeniu WIG 1:25 000, uzupełniana przez Messtischblatt i WIG 1:100 000. Przy oddalaniu mapy 1:100 000 i 1:300 000.",
            "📜", 2.0, ProfilKorektyRastra.StareMapyKontrast, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer) With {
            .ProbkaLat = 52.435, .ProbkaLon = 20.685, .ProbkaPiksel = 6.0,
            .UwagaPokrycia = "Pokrycie: WIG 1:25 000 zachowała się tylko dla części II RP, Messtischblatt obejmuje ziemie dawnych Niemiec, a WIG 1:100 000 - II RP i pas sąsiednich terenów. Poza arkuszami 1:25 000 przy zbliżeniu widać powiększoną mapę 1:100 000."}
        sWig.DodajStopien("1:25 000", 2.0, wig100(),
                          New WarstwaSzablonu(ZbiorHistoryczny, "m25k_2180", 100, True, TrybMieszania.Zwykly, "Messtischblatt 1:25 000"),
                          New WarstwaSzablonu(ZbiorHistoryczny, "wig25k_2180", 100, True, TrybMieszania.Zwykly, "Mapa szczegółowa WIG 1:25 000"), cien(50))
        sWig.DodajStopien("1:100 000", 6.0, wig100(), cien(50))
        ' 25 m, a nie 20 m: przy 20 m zoom 13 (11,8 m przy 52°) trafiał do mapy 1:300 000 powiększonej 1,7 raza,
        ' choć mapa 1:100 000 wygląda na nim dobrze (skan wig300k ma rozdzielczość ok. 20-25 m)
        sWig.DodajStopien("1:300 000", 25.0, New WarstwaSzablonu(ZbiorHistoryczny, "wig300k_3857", 100, False, TrybMieszania.Zwykly, "Mapa operacyjna WIG 1:300 000"))
        sWig.OpisKrotki = "Mapy WIG z lat 1918–1939, uzupełnione Messtischblatt"
        lista.Add(sWig)

        ' 7. Mapy niemieckie (próbka: Olsztyn); Messtischblatt tylko dla ziem dawnych Niemiec - pod nim Karte des
        ' Deutschen Reiches. Podgląd przy 6 m pokazuje kremową KdR z kreskowaniem rzeźby.
        Dim kdr = Function() New WarstwaSzablonu(ZbiorHistoryczny, "kdr_2180", 100, False, TrybMieszania.Zwykly, "Karte des Deutschen Reiches 1:100 000")
        Dim sNiem As New SzablonMapy(
            "historia_niemieckie", "Dawne mapy niemieckie", "Historia",
            "Mapy do 1945 r. Messtischblatt 1:25 000, Karte des Deutschen Reiches 1:100 000 i Übersichtskarte von Mitteleuropa 1:300 000.",
            "🏰", 2.0, ProfilKorektyRastra.StareMapyKontrast, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer) With {
            .ProbkaLat = 53.778, .ProbkaLon = 20.48, .ProbkaPiksel = 6.0,
            .UwagaPokrycia = "Zasięg zależy od skali. Na Pomorzu, Śląsku, w Prusach Wschodnich i części Wielkopolski dostępne są mapy szczegółowe. W centralnej Polsce może występować tylko mapa przeglądowa 1:300 000. Dla szczegółów sprawdź Mapy WIG."}
        sNiem.DodajStopien("1:25 000", 2.0, kdr(), New WarstwaSzablonu(ZbiorHistoryczny, "m25k_2180", 100, True, TrybMieszania.Zwykly, "Messtischblatt 1:25 000"), cien(50))
        ' KdR ma własne kreskowanie rzeźby, więc ISOK nic tu nie dodawał; Messtischblatt ma same poziomice i cieniowanie zostaje
        sNiem.DodajStopien("1:100 000", 6.0, kdr())
        ' 25 m jak w mapach WIG: zoom 13 dostaje mapę 1:100 000 zamiast powiększonej 1:300 000
        sNiem.DodajStopien("1:300 000", 25.0, New WarstwaSzablonu(ZbiorHistoryczny, "ukvme_2180", 100, False, TrybMieszania.Zwykly, "Übersichtskarte von Mitteleuropa 1:300 000"))
        sNiem.OpisKrotki = "Messtischblatt, KdR i ÜvM sprzed 1945 r."
        lista.Add(sNiem)

        ' 8. Działka i granice katastralne (próbka: Wieliczka)
        Dim sDzialka As New SzablonMapy(
            "dzialka_kataster", "Ortofotomapa z działkami", "Geodezja",
            "Ortofotomapa lotnicza z granicami i numerami działek ewidencyjnych (EGiB, Krajowa Integracja Ewidencji Gruntów GUGiK).",
            "📐", 0.25, ProfilKorektyRastra.Brak, CelMapy.ProjektCadGis, CelMapy.TelefonTablet, CelMapy.WydrukKomputer) With {
            .ProbkaLat = 49.987, .ProbkaLon = 20.065}
        sDzialka.Warstwy.Add(New WarstwaSzablonu("ortofotomapa_WMTS", "ORTOFOTOMAPA", 100, False, TrybMieszania.Zwykly, "Ortofotomapa"))
        sDzialka.Warstwy.Add(New WarstwaSzablonu("dzialki_ewid_EGIB", "dzialki", 100, True, TrybMieszania.Zwykly, "Granice działek"))
        sDzialka.Warstwy.Add(New WarstwaSzablonu("dzialki_ewid_EGIB", "numery_dzialek", 100, True, TrybMieszania.Zwykly, "Numery działek"))
        sDzialka.OpisKrotki = "Ortofotomapa z granicami i numerami działek"
        lista.Add(sDzialka)

        ' 9. Podkład CAD: Działki i ortofotomapa (WMS) - natywna obsługa układu PL-2000 i PL-1992
        Dim sCadDzialka As New SzablonMapy(
            "cad_dzialka", "Podkład CAD z działkami", "Geodezja i CAD",
            "Granice i numery działek EGiB naniesione na raster ortofotomapy WMS. Zapisuje DXF, skrypt SCR i podkład rastrowy dla AutoCAD, ZWCAD i BricsCAD w PL-2000 lub PL-1992.",
            "📐", 0.25, ProfilKorektyRastra.Brak, CelMapy.ProjektCad, CelMapy.ProjektCadGis) With {
            .ProbkaLat = 49.987, .ProbkaLon = 20.065}
        sCadDzialka.Warstwy.Add(New WarstwaSzablonu("ortofotomapa", "Raster", 100, False, TrybMieszania.Zwykly, "Ortofotomapa (WMS)"))
        sCadDzialka.Warstwy.Add(New WarstwaSzablonu("dzialki_ewid_EGIB", "dzialki", 100, True, TrybMieszania.Zwykly, "Granice działek"))
        sCadDzialka.Warstwy.Add(New WarstwaSzablonu("dzialki_ewid_EGIB", "numery_dzialek", 100, True, TrybMieszania.Zwykly, "Numery działek"))
        sCadDzialka.OpisKrotki = "Ortofotomapa i działki EGiB dla CAD (DXF, SCR)"
        lista.Add(sCadDzialka)

        ' 10. Własny zestaw z okna głównego
        Dim sWlasny As New SzablonMapy(
            "wlasny_zestaw", "Warstwy z okna głównego", "Zaawansowane",
            "Używa wybranych warstw z okna głównego wraz z kolejnością, kryciem i trybami mieszania.",
            "⚙️", 1.0, ProfilKorektyRastra.Brak, CelMapy.TelefonTablet, CelMapy.OdbiornikGarmin, CelMapy.WydrukKomputer, CelMapy.ProjektCadGis, CelMapy.ProjektCad)
        sWlasny.OpisKrotki = "Warstwy wybrane w oknie głównym"
        lista.Add(sWlasny)

        Return lista
    End Function

End Module
