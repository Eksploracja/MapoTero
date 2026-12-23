'Copyright (C) <2015>  pajakt
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

'Copyright (C) <2015>  pajakt
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Tematy pomocy dedykowanej dla poszczególnych narzędzi programu.</summary>
Public Enum TematPomocy
    Mbtiles
    Scalanie
    Eksport
    EksportCad
    DodajSerwer
    Szukaj
    Korytarz
    ProfilNmt
    Ustawienia
    KorektaFolderu
    ''' <summary>Podgląd korekty obrazu (kontrast, gamma, nasycenie, wyostrzanie).</summary>
    KorektaObrazu
    Kreator
    WarstwyZaawansowane
    ''' <summary>Przesyłanie mapy na telefon (Wi-Fi) i kopiowanie do Garmina (USB).</summary>
    PrzeslijMape
    ''' <summary>Okno współrzędnych zasięgu pobierania.</summary>
    Wspolrzedne
    ''' <summary>Narzędzie wyboru historycznych ortofotomap z Geoportalu (WFS + WMS-T).</summary>
    OrtoArchiwalne
    ''' <summary>Zunifikowany konwerter map z dysku (OziExplorer .map oraz GeoTIFF .tif).</summary>
    KonwerterMapy
    ''' <summary>Atlas PDF do druku wielostronicowego.</summary>
    AtlasPdf
    ''' <summary>Nakładki wektorowe wypalane na mapach i w Atlasie PDF.</summary>
    NakladkiWektorowe
    ''' <summary>Biblioteka map, mapa zasięgów i analiza miejsca na dysku.</summary>
    MojeMapy
    ''' <summary>Kolejka zadań i serie map.</summary>
    Kolejka
    ''' <summary>Wbudowany podgląd zapisanych plików MBTiles offline.</summary>
    PodgladMbtiles
    ''' <summary>Diagnostyka pojedynczej warstwy katalogu.</summary>
    DiagnostykaWarstwy
End Enum

''' <summary>
''' Okno pomocy i instrukcji dedykowanej dla narzędzi MapoTero z aktywnym odnośnikiem do podręcznika online.
''' </summary>
Public Class FormPomocMbtiles

    Private _temat As TematPomocy = TematPomocy.Mbtiles
    Private _urlOnline As String = "https://eksploracja.github.io/MapoTero/pomoc/"

    Public Sub New()
        InitializeComponent()
        _temat = TematPomocy.Mbtiles
    End Sub

    Public Sub New(temat As TematPomocy)
        InitializeComponent()
        _temat = temat
    End Sub

    ''' <summary>Otwiera modalne okno pomocy dla wskazanego narzędzia.</summary>
    Public Shared Sub Pokaz(wlasciciel As IWin32Window, temat As TematPomocy)
        Using dlg As New FormPomocMbtiles(temat)
            dlg.ShowDialog(wlasciciel)
        End Using
    End Sub

    Private Sub FormPomocMbtiles_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        StylOkien.StylDialogu(Me)
        rtbTresc.Clear()
        GenerujTrescPomocy()
        rtbTresc.SelectionStart = 0
        rtbTresc.SelectionLength = 0
        rtbTresc.ScrollToCaret()
    End Sub

    Private Sub btnZamknij_Click(sender As Object, e As EventArgs) Handles btnZamknij.Click
        Close()
    End Sub

    Private Sub btnOnline_Click(sender As Object, e As EventArgs) Handles btnOnline.Click
        OtworzUrl(_urlOnline)
    End Sub

    Private Sub rtbTresc_LinkClicked(sender As Object, e As LinkClickedEventArgs) Handles rtbTresc.LinkClicked
        If Not String.IsNullOrEmpty(e.LinkText) Then
            OtworzUrl(e.LinkText)
        End If
    End Sub

    Private Sub OtworzUrl(url As String)
        Try
            Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show("Nie udało się otworzyć adresu w przeglądarce: " & Global.MapoTero.Core.OpisBledu.Z(ex),
                            "Pomoc online", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub GenerujTrescPomocy()
        Select Case _temat
            Case TematPomocy.Mbtiles : PomocMbtiles()
            Case TematPomocy.Scalanie : PomocScalanie()
            Case TematPomocy.Eksport : PomocEksport()
            Case TematPomocy.EksportCad : PomocEksportCad()
            Case TematPomocy.DodajSerwer : PomocDodajSerwer()
            Case TematPomocy.Szukaj : PomocSzukaj()
            Case TematPomocy.Korytarz : PomocKorytarz()
            Case TematPomocy.ProfilNmt : PomocProfilNmt()
            Case TematPomocy.Ustawienia : PomocUstawienia()
            Case TematPomocy.KorektaFolderu : PomocKorektaFolderu()
            Case TematPomocy.KorektaObrazu : PomocKorektaObrazu()
            Case TematPomocy.Kreator : PomocKreator()
            Case TematPomocy.WarstwyZaawansowane : PomocWarstwyZaawansowane()
            Case TematPomocy.PrzeslijMape : PomocPrzeslijMape()
            Case TematPomocy.Wspolrzedne : PomocWspolrzedne()
            Case TematPomocy.OrtoArchiwalne : PomocOrtoArchiwalne()
            Case TematPomocy.KonwerterMapy : PomocKonwerterMapy()
            Case TematPomocy.AtlasPdf : PomocAtlasPdf()
            Case TematPomocy.NakladkiWektorowe : PomocNakladkiWektorowe()
            Case TematPomocy.MojeMapy : PomocMojeMapy()
            Case TematPomocy.Kolejka : PomocKolejka()
            Case TematPomocy.PodgladMbtiles : PomocPodgladMbtiles()
            Case TematPomocy.DiagnostykaWarstwy : PomocDiagnostykaWarstwy()
            Case Else : PomocMbtiles()
        End Select
    End Sub

#Region "Treści pomocy dla poszczególnych narzędzi"

    Private Sub PomocScalanie()
        Me.Text = "Pomoc i instrukcja - Scalanie segmentów"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/scalanie/"

        DodajTytul("Scalanie pobranych segmentów w jeden arkusz mapy")
        DodajAkapit("Scalanie łączy segmenty z folderu sesji w jeden arkusz mapy. Polecenie Zapisz jako jeden arkusz (Ctrl+L) w menu Eksport otwiera okno Eksport mapy " &
                    "z formatem Arkusz; parametry siatki program wczytuje z pliku conf.txt w folderze sesji.")

        DodajNaglowek1("1. Formaty wynikowe arkusza")
        DodajPunktor("GeoTIFF / BigTIFF (bezstratny Deflate): branżowy standard GIS (QGIS, ArcGIS, CAD). Posiada bezpośrednio zaszytą georeferencję w nagłówkach pliku.")
        DodajPunktor("GeoTIFF (kompresja JPEG): wysoka jakość wizualna przy wielokrotnie mniejszym rozmiarze pliku na dysku (zalecane dla dużych arkuszy ortofotomapy).")
        DodajPunktor("GeoPDF (ISO 32000): georeferencyjny plik PDF (%PDF-1.7) dla Avenza Maps, QGIS oraz wygodnego druku i udostępniania.")
        DodajPunktor("JPEG: uniwersalny obraz z osobnymi plikami kalibracji (World File .jgw, KML, MAP, TAB). Maksymalny wymiar boku to 65 500 pikseli.")
        DodajPunktor("PNG: format z obsługą pełnej przezroczystości (kanał alfa). Idealny, gdy pobrano warstwy nakładkowe (np. same granice, rzeki lub cieniowanie rzeźby).")

        DodajNaglowek1("2. Pliki georeferencji (kalibracji)")
        DodajPunktor("World file i .prj (.tifw i .tfw, .jpgw, .pngw): plik współrzędnych piksela dla programów CAD i GIS.")
        DodajPunktor("KML (Google Earth): plik nakładki naziemnej do natychmiastowego wyświetlenia arkusza w trójwymiarowym globusie Google Earth.")
        DodajPunktor("MAP (OziExplorer / TrekBuddy): kalibracja punktowa dla tradycyjnych programów nawigacyjnych.")
        DodajPunktor("TAB (MapInfo Professional): plik tabeli georeferencyjnej dla środowiska MapInfo.")

        DodajNaglowek1("3. Wskazówki i rozwiązywanie problemów")
        DodajPunktor("Plik error.txt w folderze oznacza, że nie pobrano wszystkich segmentów - okno ostrzega o nim, a w arkuszu brakujące segmenty będą białymi polami. Uzupełnij je przyciskiem Pobierz w oknie głównym.")
        DodajPunktor("Na arkusz można nałożyć warstwy z innych folderów (grupa Warstwy i przezroczystość), własne nakładki wektorowe (przycisk Nakładki wektorowe…), siatki współrzędnych i heksagonalną oraz poprawić obraz polem Korekta obrazu.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocEksport()
        Me.Text = "Pomoc i instrukcja - Eksport mapy (Garmin, MBTiles, Locus, Orux)"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/eksport/"

        DodajTytul("Eksport mapy do formatów urządzeń GPS i aplikacji mobilnych")
        DodajAkapit("Narzędzie przetwarza pobrane segmenty do gotowych do wgrania pakietów mapowych dla nawigacji turystycznych Garmin oraz aplikacji na smartfony (Locus Map, OruxMaps, OsmAnd).")

        DodajNaglowek1("1. Obsługiwane formaty")
        DodajPunktor("Garmin BirdsEye (JNX v4): wielopoziomowy raster z piramidą powiększeń bez limitu 100 kafli (zalecany dla odbiorników Garmin z odblokowanym firmware). Plik .jnx kopiuje się do folderu Garmin/BirdsEye.")
        DodajPunktor("Garmin Custom Maps (KMZ): standardowy format Garmina. Posiada ograniczenie do 100 kafli na plik - w razie potrzeby włącz opcję 'automatyczny podział na tomy', a program utworzy spójne części mieszczące się w limicie urządzenia.")
        DodajPunktor("MBTiles: mapa kafelkowa dla Locus Map i OruxMaps. Dla OsmAnd wybierz SQLiteDB.")
        DodajPunktor("GeoPackage (.gpkg): otwarty standard OGC kafelkowej mapy rastrowej dla mobilnego GIS (QField, Mergin Maps, SW Maps) i QGIS.")
        DodajPunktor("OruxMaps: folder z bazą kafli i plikiem XML gotowy do wrzucenia do katalogu map OruxMaps.")
        DodajPunktor("Arkusz (scalanie segmentów): jeden plik GeoTIFF, GeoPDF (ISO 32000 dla Avenza Maps i QGIS), JPEG albo PNG z georeferencją. Rysunek DXF, skrypt SCR i program LISP dla programów CAD tworzy przycisk Eksport do CAD... (lub menu Eksport > Eksport do CAD).")
        DodajPunktor("TrekBuddy / Locus Map: archiwum .tar z kaflami 512 px, plikiem .map i listą .set - z dowolnej pobranej sesji.")

        DodajNaglowek1("2. Piramida powiększeń (powiększenie od - do)")
        DodajPunktor("Dla formatów kafelkowych (JNX, MBTiles, GeoPackage, SQLiteDB) program generuje automatyczną piramidę powiększeń od poziomu przeglądowego do szczegółowego.")
        DodajPunktor("Suwakiem jakości możesz dobrać optymalny kompromis między ostrością a rozmiarem pliku (zalecane 75-85%).")

        DodajNaglowek1("3. Nakładki wektorowe, siatki i kolejka zadań")
        DodajPunktor("Przycisk Nakładki wektorowe… pozwala wypalić na mapie własne pliki GPX, KML, KMZ, GeoJSON, GeoPackage (punkty POI, ślady, poligony z etykietami) oraz krótkie notatki.")
        DodajPunktor("Dla Arkusza i jednoskalowych map KMZ możesz włączyć siatkę współrzędnych (PL-1992, PL-2000, UTM, WGS84) oraz siatkę heksagonalną z numeracją pól.")
        DodajPunktor("Przycisk Do kolejki… zapisuje zadanie eksportu z bieżącymi ustawieniami okna (format, georeferencja, siatki, ślad, nakładki). Po zapisie MBTiles kliknij Podgląd mapy, aby obejrzeć kafle bez internetu.")

        DodajNaglowek1("4. Filtr MIP dla ekranów Garmin")
        DodajPunktor("Opcja korekcji MIP optymalizuje kontrast, nasycenie i ostrość splotową dla ekranów transflektywnych Garmina, zapewniając doskonałą czytelność w pełnym słońcu.")
        DodajPunktor("Przycisk 'Korekta obrazu...' obok pola Korekta obrazu pozwala wybrać profil i obejrzeć efekt na próbce mapy przed eksportem.")

        DodajNaglowek1("5. Dostosowanie do ekranu")
        DodajPunktor("Na niskim ekranie przewijają się wyłącznie opcje eksportu, a przyciski Eksportuj mapę, Do kolejki… i Zamknij pozostają stale widoczne u dołu okna.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocEksportCad()
        Me.Text = "Pomoc i instrukcja - Eksport do programów CAD"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/cad/"

        DodajTytul("Eksport podkładów rastrowych i siatek do środowisk CAD")
        DodajAkapit("Narzędzie przygotowuje kompletny projekt dla programów inżynierskich (AutoCAD, BricsCAD, ZWCAD, GstarCAD itp.). " &
                    "Generuje pliki wymiany DXF z warstwami wektorowymi, skrypty SCR oraz program LISP automatyzujący wstawianie rastrów.")

        DodajNaglowek1("1. Odwrócona konwencja osi w CAD")
        DodajPunktor("WAŻNE: W programach geodezyjnych i w MapoTero X oznacza oś północną (pionową), a Y oś wschodnią (poziomą).")
        DodajPunktor("W środowiskach CAD konwencja matematyczna jest odwrotna: X to oś pozioma (wschód), a Y to oś pionowa (północ). Program automatycznie przelicza i zamienia osie przy eksporcie do CAD!")

        DodajNaglowek1("2. Typy eksportu")
        DodajPunktor("Scalony arkusz (zalecany): wstawia pojedynczy połączony arkusz JPEG/PNG z plikiem world file lub GeoTIFF wrysowany precyzyjnie w punkcie wstawienia. Przycisk 'Utwórz arkusz...' domyślnie podpowiada format JPEG z plikiem world file. Najbardziej wydajny dla CAD.")
        DodajPunktor("Siatka segmentów: wstawia poszczególne segmenty kafli na dedykowanej warstwie CAD.")
        DodajPunktor("Tylko siatka wektorowa: rysuje same ramki arkuszy, numery segmentów i zasięg bez dołączania plików rastrowych.")

        DodajNaglowek1("3. Uruchomienie w programie CAD")
        DodajPunktor("Otwórz zapisany plik .dxf bezpośrednio w programie CAD (do istniejącego rysunku obiekty wkleisz poleceniem PASTEORIG na właściwych współrzędnych).")
        DodajPunktor("W AutoCAD / BricsCAD / ZWCAD możesz też wpisać polecenie SCRIPT (lub _SCRIPT) i wskazać wygenerowany plik .scr.")
        DodajPunktor("Alternatywnie załaduj plik .lsp poleceniem APPLOAD i wpisz polecenie MAPOTERO_WSTAW.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocDodajSerwer()
        Me.Text = "Pomoc i instrukcja - Kreator dodawania serwerów WMS/WMTS"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/serwery/kreator/"

        DodajTytul("Kreator dodawania serwerów WMS, WMTS, XYZ i TMS")
        DodajAkapit("Kreator pozwala rozszerzyć bazę map o dowolne publiczne lub prywatne serwery mapowe. " &
                    "Zawiera wbudowany katalog publicznych usług infrastruktury informacji przestrzennej (Geoportal, EZiUDP, powiaty, gminy).")

        DodajNaglowek1("1. Wybór z katalogu usług lub własny adres URL")
        DodajPunktor("Okno ma dwie zakładki. Zakładka 'Katalog usług publicznych' zawiera wykaz usług GUGiK, e-mapa oraz portali powiatowych i gminnych z wyszukiwarką i filtrem kategorii.")
        DodajPunktor("Zakładka 'Własny adres URL' służy do wklejenia adresu GetCapabilities serwera WMS/WMTS, bazowego adresu serwera albo szablonu kafelków XYZ (np. https://serwer/{z}/{x}/{y}.png). Przycisk 'Wklej ze schowka' wstawia adres, a 'Dalej: pobierz listę warstw' łączy się z serwerem.")
        DodajPunktor("Jeśli w schowku jest adres http(s), okno otwiera się od razu na zakładce własnego adresu z wklejonym linkiem. W pozostałych przypadkach otwiera ostatnio używaną zakładkę.")

        DodajNaglowek1("2. Konfiguracja warstwy")
        DodajPunktor("Kreator automatycznie pobierze metadane, sprawdzi dostępne formaty rastra (PNG z przezroczystością, JPEG) oraz obsługiwane układy współrzędnych.")
        DodajPunktor("Zalecany piksel [m/pix]: optymalna rozdzielczość terenowa, przy której mapa zachowuje idealną ostrość bez interpolacji i rozmycia.")
        DodajPunktor("Nowa usługa zostanie zapisana w folderze 'warstwy/' i pojawi się w Katalogu warstw w oknie głównym.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocSzukaj()
        Me.Text = "Pomoc i instrukcja - Wyszukiwarka miejscowości i działek"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/obszar/zaznaczanie/#wyszukiwarka-miejscowości-adresów-i-działek-katastralnych"

        DodajTytul("Wyszukiwarka miejscowości, adresów i działek katastralnych")
        DodajAkapit("Narzędzie pozwala szybko zlokalizować dowolny punkt w Polsce i wycentrować na nim mapę główną, " &
                    "bądź precyzyjnie wyznaczyć obszar pobierania na podstawie urzędowych granic działki ewidencyjnej.")

        DodajNaglowek1("1. Wyszukiwanie miejscowości i adresów")
        DodajPunktor("Wpisz nazwę miasta, wsi, gminy lub ulicy (np. 'Kraków', 'Zakopane Krupówki', 'Gdańsk Długa').")
        DodajPunktor("Program odnajdzie współrzędne geograficzne i automatycznie przesunie mapę, ustawiając optymalny poziom zbliżenia.")

        DodajNaglowek1("2. Wyszukiwanie działek katastralnych (ULDK GUGiK)")
        DodajPunktor("Wpisz pełny identyfikator działki TERYT (np. 022503_5.0003.134) albo nazwę obrębu i numer działki (np. 'Krzewina 134').")
        DodajPunktor("Usługa ULDK pobierze dokładną geometrię granic działki z państwowego rejestru EGiB.")
        DodajPunktor("Margines [m]: bezpieczny bufor terenu wokół granic działki, aby na pobranej mapie widoczne było również najbliższe otoczenie i dojazd.")
        DodajPunktor("Automatyczne włączenie warstw: zaznaczenie opcji automatycznie aktywuje ortofotomapę wysokiej rozdzielczości oraz urzędową siatkę granic działek ewidencyjnych.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocKorytarz()
        Me.Text = "Pomoc i instrukcja - Obszar wzdłuż trasy (korytarz)"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/obszar/korytarz/"

        DodajTytul("Obszar pobierania wzdłuż trasy (Korytarz GPX/KML/GPKG)")
        DodajAkapit("Zamiast pobierać wielki prostokątny obszar terenu (z którego większość to niepotrzebne połacie), " &
                    "korytarz ogranicza pobieranie mapy wyłącznie do wąskiego pasa terenu wzdłuż planowanej trasy wędrówki lub spływu.")

        DodajNaglowek1("1. Obsługiwane pliki tras")
        DodajPunktor("Pliki GPX (.gpx): ślady (trk), trasy (rte) oraz punkty trasy (wpt).")
        DodajPunktor("Pliki Google Earth (.kml / .kmz): ścieżki LineString oraz gx:Track.")
        DodajPunktor("Pliki GeoPackage (.gpkg): wybrane warstwy liniowe lub poligonowe (np. z QGIS).")

        DodajNaglowek1("2. Szerokość bufora korytarza")
        DodajPunktor("Wpisz szerokość korytarza w metrach (np. 500 m, 1000 m lub 2000 m).")
        DodajPunktor("Program wyznaczy pas o tej szerokości po obu stronach śladu i wybierze tylko te segmenty siatki, przez które przebiega bufor.")
        DodajPunktor("Oszczędność czasu i pamięci: korytarz pozwala zredukować liczbę pobieranych kafelków nawet o 80-90%!")

        DodajAkapit("Profil wysokościowy trasy (wysokości z NMT) jest osobnym narzędziem w menu Narzędzia.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocProfilNmt()
        Me.Text = "Pomoc i instrukcja - Profil wysokościowy trasy"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/narzedzia/#profil-wysokościowy-trasy"

        DodajTytul("Profil wysokościowy trasy (NMT / LIDAR)")
        DodajAkapit("Narzędzie pobiera wysokości terenu z numerycznego modelu terenu GUGiK (lotniczy skaning laserowy) dla punktów trasy " &
                    "z pliku GPX, KML lub KMZ. Dane obejmują tylko obszar Polski - punkty za granicą zostają bez wysokości.")
        DodajPunktor("Przycisk 'Pobierz wysokości z NMT' odpytuje usługę wysokościową Geoportalu dla wszystkich punktów trasy.")
        DodajPunktor("Wykres pokazuje profil terenu wzdłuż trasy z wysokością najniższą i najwyższą oraz sumą podejść i zejść.")
        DodajPunktor("Przycisk 'Zapisz GPX z wysokościami' zapisuje ślad z tagami <ele> dla odbiorników i zegarków turystycznych; " &
                     "z pliku GPX zostają czasy punktów, punkty wpt i nazwy.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocKorektaObrazu()
        Me.Text = "Pomoc i instrukcja - Korekta obrazu (profil i podgląd)"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/narzedzia/#podgląd-mip-ekrany-garmin-memory-in-pixel"

        DodajTytul("Korekta obrazu - profil, kontrast, nasycenie i ostrość")
        DodajAkapit("Okno pozwala dobrać parametry obrazu wyjściowego i natychmiast porównać efekt na próbce z bieżącej mapy (Po korekcji / Oryginał).")

        DodajNaglowek1("Profile i suwaki")
        DodajPunktor("Garmin MIP (Fenix/Enduro/Instinct): zwiększa kontrast i nasycenie oraz delikatnie wyostrza, poprawiając czytelność w pełnym słońcu na ekranach transreflektywnych.")
        DodajPunktor("Gamma i Kontrast: regulują jasność tonów średnich i dynamikę (szczególnie pomocne przy wyblakłych skanach map).")
        DodajPunktor("Nasycenie i Wyostrzanie: wzmacniają kolory i kontury dróg/napisów przed zapisem kafli lub arkuszy.")
        DodajPunktor("Resetuj korektę wyłącza modyfikacje i przywraca neutralne parametry (obraz oryginalny).")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocPrzeslijMape()
        Me.Text = "Pomoc i instrukcja - Przesyłanie mapy na telefon i do Garmina"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/narzedzia/#przesyłanie-mapy-na-telefon-przez-wi-fi-i-kod-qr"

        DodajTytul("Przesyłanie mapy na telefon i do Garmina")
        DodajNaglowek1("Telefon przez Wi-Fi")
        DodajPunktor("Program uruchamia na chwilę serwer w sieci lokalnej i pokazuje kod QR. Telefon musi być w tej samej sieci Wi-Fi co komputer.")
        DodajPunktor("Zeskanuj kod aparatem telefonu i pobierz plik; potem otwórz go w aplikacji (Locus Map, QField, OsmAnd, OruxMaps, Avenza Maps).")
        DodajPunktor("Przerwane pobieranie można wznowić. Link działa tylko, dopóki okno jest otwarte.")
        DodajNaglowek1("Garmin przez USB")
        DodajPunktor("Program wykrywa odbiornik Garmin lub kartę microSD podłączoną jako pamięć masowa i kopiuje plik KMZ do Garmin/CustomMaps, " &
                     "a plik JNX do Garmin/BirdsEye.")
        DodajPunktor("Odbiornik widoczny jako odtwarzacz przenośny (tryb MTP) trzeba przełączyć w tryb pamięci masowej w ustawieniach urządzenia.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocWspolrzedne()
        Me.Text = "Pomoc i instrukcja - Współrzędne zasięgu pobierania"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/obszar/zaznaczanie/"

        DodajTytul("Współrzędne zasięgu pobierania")
        DodajAkapit("Wpisz granice prostokąta w układzie współrzędnych bieżącej sesji. Pola są ułożone jak strony świata: północ u góry, " &
                    "zachód po lewej, wschód po prawej, południe na dole.")
        DodajPunktor("W układach PL-1992, PL-2000 i UTM X oznacza północ, a Y wschód (konwencja geodezyjna), w metrach.")
        DodajPunktor("W WGS84 wpisujesz stopnie: X - szerokość geograficzną, Y - długość geograficzną.")
        DodajPunktor("'Zaokrąglij do km' wyrównuje granice do pełnych kilometrów (nie działa w WGS84).")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocKorektaFolderu()
        Me.Text = "Pomoc i instrukcja - Korekta obrazów w folderze"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/narzedzia/#korekta-obrazów-w-folderze"

        DodajTytul("Korekta obrazów w folderze")
        DodajAkapit("Narzędzie poprawia naraz wszystkie obrazy PNG, JPEG i TIFF z wybranego folderu (np. segmenty sesji) " &
                    "według wybranego profilu: kontrast, korekcja gamma, nasycenie barw i wyostrzanie krawędzi. " &
                    "Oryginały zostają bez zmian - poprawione kopie trafiają do folderu wynikowego (domyślnie podfolder ""korekta"").")

        DodajNaglowek1("1. Profil korekty")
        DodajPunktor("Przycisk ""Korekta obrazu…"" otwiera podgląd na próbce z folderu. Możesz wybrać gotowy profil (np. Garmin MIP, Podkład CAD, Skan CAD) albo ustawić własne wartości suwaków.")
        DodajPunktor("Profil ""Brak"" nie zmienia obrazów, więc w tym oknie nie można go wybrać.")

        DodajNaglowek1("2. Georeferencja")
        DodajPunktor("Opcja ""Kopiuj pliki georeferencji"" kopiuje obok poprawionych obrazów pliki .jpgw, .pngw, .tifw, .wld, .prj, .map, .gmi, .tab, .kml i inne oraz conf.txt sesji.")
        DodajPunktor("GeoTIFF zachowuje georeferencję zapisaną w pliku, gdy program zna jego układ współrzędnych.")

        DodajNaglowek1("3. Przerwanie i błędy")
        DodajPunktor("Przycisk ""Przerwij"" albo zamknięcie okna przerywa przetwarzanie; już zapisane kopie zostają w folderze wynikowym.")
        DodajPunktor("Plik, którego nie da się odczytać, jest pomijany, a jego nazwę program podaje po zakończeniu pracy.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocUstawienia()
        Me.Text = "Pomoc i instrukcja - Ustawienia programu"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/ustawienia/"

        DodajTytul("Ustawienia programu MapoTero (lastsettings.txt)")
        DodajAkapit("W oknie ustawień konfigurujesz globalne parametry programu, zachowanie interfejsu oraz domyślne właściwości nowych sesji pobierania.")

        DodajNaglowek1("1. Start i nowa sesja")
        DodajPunktor("Domyślny układ współrzędnych: PL-1992 (EPSG:2180) dla całej Polski, PL-2000 (strefy 5-8) dla prac geodezyjnych i działek EGiB oraz UTM (33N-35N) i WGS84.")
        DodajPunktor("Pytaj o sposób pracy przy starcie: pokazuje przy uruchomieniu okno wyboru między Szybkim kreatorem mapy a oknem głównym.")

        DodajNaglowek1("2. Widok okna głównego")
        DodajPunktor("Współrzędne WGS84 przy kursorze i zaznaczenia w WGS84: wyświetlają dodatkowo stopnie geograficzne obok odczytu pod mapą.")
        DodajPunktor("Siatka segmentów na mapie: włącza rysowanie siatki kafli bezpośrednio na podkładzie mapowym.")

        DodajNaglowek1("3. Nazwy plików i kalibracja segmentów")
        DodajPunktor("Przedrostek i numeracja segmentów określają nazwy plików zapisywanych w folderze sesji (przykład widać na bieżąco pod listą).")
        DodajPunktor("Pliki kalibracji segmentów (World file + .prj, .kml, .map, .tab, .wld/.points, .gmi) są potrzebne tylko dla zewnętrznych programów GIS - wbudowane scalanie i eksport korzystają z conf.txt.")

        DodajNaglowek1("4. Pobieranie i serwery WMS/WMTS")
        DodajPunktor("Liczba prób, przerwa między próbami, równoczesne pobrania i limit czasu: dopasowują tempo pobierania do możliwości serwera.")
        DodajPunktor("Jakość JPEG przy składaniu: dotyczy segmentów składanych z kafli WMTS/XYZ, z kilku serwerów WMS albo z warstw o kryciu poniżej 100 %.")
        DodajPunktor("Pusta warstwa: ponów po [s]: przerwy przed rundami ponawiania segmentów, w których podkład lub cieniowanie wróciło puste (np. 30; 120; 300; puste pole wyłącza ponawianie).")
        DodajPunktor("Zachowuj kafle WMTS/XYZ w sesji: pozostawia pobrane kafelki w podfolderze _kafle_wmts, co pozwala złożyć ten sam obszar ponownie bez łączenia z serwerem.")

        DodajNaglowek1("5. Otwieranie okna")
        DodajPunktor("Okno otwiera pozycja Narzędzia > Ustawienia... (Ctrl+,). Format i przezroczystość segmentów zmienisz w karcie Parametry segmentów okna głównego.")
        DodajPunktor("W trakcie pobierania można zmienić tylko opcje startu i widoku współrzędnych; pozostałe opcje są wyłączone do końca pobierania.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocMbtiles()
        Me.Text = "Pomoc i instrukcja - Mapa wieloskalowa"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/mbtiles-wielowarstwowy/"

        DodajTytul("Mapa wieloskalowa (MBTiles / GeoPackage)")
        DodajAkapit("Narzędzie łączy wcześniej pobrane sesje w jeden plik MBTiles lub GeoPackage. " &
                    "Dzięki niemu w aplikacjach mobilnych (np. OruxMaps i Locus Map) możesz w zależności od poziomu powiększenia oglądać zupełnie inne mapy " &
                    "(np. z daleka przeglądową topo 1:100k, w zbliżeniu szczegółową topo 1:10k, a w maksymalnym powiększeniu ortofotomapę) lub łączyć je ze sobą.")

        DodajNaglowek1("1. Przygotowanie sesji")
        DodajPunktor("Każdą mapę (warstwę) pobierz wcześniej w głównym oknie MapoTero do osobnego folderu (np. 'sesja_topo25', 'sesja_topo10', 'sesja_orto').")
        DodajPunktor("Pobierane foldery muszą obejmować ten sam rejon geograficzny i zawierać plik konfiguracyjny conf.txt oraz pobrane kafelki.")
        DodajPunktor("Aby od razu pobrać i zapisać mapę, użyj Szybkiego kreatora (Ctrl+K).")

        DodajNaglowek1("2. Dodawanie warstw do projektu")
        DodajPunktor("Kliknij 'Dodaj folder sesji...' i wskaż folder z sesją mapy pobraną wcześniej w oknie głównym.")
        DodajPunktor("Możesz także wskazać folder nadrzędny (np. 'download') - program wykryje wszystkie podfoldery z sesjami i zaproponuje dodanie ich wszystkich naraz.")
        DodajPunktor("Program automatycznie odczyta rozdzielczość piksela i zaproponuje optymalne poziomy powiększeń (powiększenie od - do).")

        DodajNaglowek1("3. Zakresy wyświetlania warstw")
        DodajPunktor("Kolumny 'Powiększenie od' i 'Powiększenie do' określają, na których poziomach powiększenia będzie widoczna dana warstwa.")
        DodajPunktor("Przykładowa konfiguracja wieloskalowa:" & vbCrLf &
                     "  • Poziom 11 - 13: Mapa topograficzna ogólna 1:100 000" & vbCrLf &
                     "  • Poziom 14 - 15: Mapa topograficzna 1:25 000" & vbCrLf &
                     "  • Poziom 16 - 17: Mapa topograficzna 1:10 000" & vbCrLf &
                     "  • Poziom 18 - 19: Ortofotomapa o wysokiej rozdzielczości")
        DodajPunktor("Dwie lub więcej warstw mogą mieć ten sam zakres powiększeń - zostaną wtedy wymieszane (nałożone na siebie).")

        DodajNaglowek1("4. Hierarchia i kolejność warstw (Stos warstw)")
        DodajPunktor("GÓRA TABELI = WIERZCH MAPY (tak samo jak w programach GIS, np. QGIS czy Photoshopie).")
        DodajPunktor("DÓŁ TABELI = SPÓD / PODKŁAD (warstwa bazowa, tło).")
        DodajPunktor("Użyj przycisków 'W górę' i 'W dół':" & vbCrLf &
                     "  • 'W górę' - wynosi warstwę wyżej (przesuwa na wierzch stosu)," & vbCrLf &
                     "  • 'W dół' - spycha warstwę niżej (pod spód, jako podkład).")

        DodajNaglowek1("5. Przezroczystość, odcienie szarości i tryby mieszania (Styl QGIS)")
        DodajPunktor("Krycie %: określa krycie warstwy od 0% (niewidoczna) do 100% (pełne krycie).")
        DodajPunktor("Szarość: konwertuje kolorową warstwę do odcieni szarości. Świetne jako neutralny podkład satelitarny dla kolorowych szlaków lub do stonowania pstrej mapy topo.")
        DodajPunktor("Białe przezr.: zamienia białe tło (np. skanów papierowych lub WMS bez obsługi kanału alfa) w przezroczyste.")
        DodajPunktor("Tryb mieszania (kolumna 'Mieszanie'):" & vbCrLf &
                     "  • 1 Zwykły (Normal) - standardowe nakładanie z kryciem." & vbCrLf &
                     "  • 2 Mnożenie (Multiply) - tryb znany z QGIS i Photoshopa. Mnoży kolory warstwy przez podkład. " &
                     "Białe tło staje się całkowicie niewidoczne, a czarne napisy, rzędne wysokościowe i poziomice zachowują maksymalny kontrast na tle ortofotomapy (brak wypłowienia i 'mlecznej mgły')!" & vbCrLf &
                     "  • 3 Ciemniej (Darken) - wybiera ciemniejszy odcień z obu warstw." & vbCrLf &
                     "  • 4 Jaśniej (Lighten) - wybiera jaśniejszy kolor z obu warstw (np. jasne drogi/cieki wodne na ciemnym tle)." & vbCrLf &
                     "  • 5 Ekran (Screen) - rozjaśnia tło, czerń znika (odwrotność mnożenia, np. dla nocnych świateł czy radarów)." & vbCrLf &
                     "  • 6 Nakładka (Overlay) - łączy mnożenie i ekran, podbijając kontrast (idealne dla cieniowania rzeźby terenu / hillshade)." & vbCrLf &
                     "  • 7 Rzeźba terenu - dedykowany dla cieniowania rzeźby NMT: jasność 180 płaskiego terenu jest neutralna, stoki ciemnieją/jaśnieją bez szarej zasłony.")

        DodajNaglowek1("6. Symulator podglądu na żywo")
        DodajPunktor("Przesuwaj suwak 'Powiększenie' w prawym panelu, aby podejrzeć kafel podglądu dla każdego powiększenia.")
        DodajPunktor("Podgląd uwzględnia kolejność warstw, przezroczystości, krycie oraz tryb mnożenia w czasie rzeczywistym.")

        DodajNaglowek1("7. Parametry kompresji i zapis pliku")
        DodajPunktor("Format Smart Hybrid (zalecany): kafle bez przezroczystości zapisuje jako mały JPEG, a kafle z przezroczystością (lub na krawędziach) jako PNG.")
        DodajPunktor("Szybka piramida w pasmach: generuje niższe powiększenia przez szybkie zmniejszanie (downscale 2x), skracając czas zapisu.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocKreator()
        Me.Text = "Pomoc i instrukcja - Szybki kreator mapy"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/narzedzia/#szybki-kreator-mapy"

        DodajTytul("Szybki kreator generowania map")
        DodajAkapit("Kreator prowadzi krok po kroku przez cały proces przygotowania gotowej mapy: od wyboru urządzenia docelowego, " &
                    "przez gotowy zestaw warstw i wskazanie obszaru, po automatyczne pobranie i zapisanie pliku wynikowego.")

        DodajNaglowek1("1. Krok po kroku")
        DodajPunktor("Krok 1: Cel. Wybierz, gdzie będziesz używać mapy: telefon lub tablet (MBTiles, SQLiteDB), odbiornik Garmin, wydruk, program GIS albo projekt CAD (gotowy rysunek DXF, skrypt SCR / LISP i podkład JPEG, PNG lub GeoTIFF z world file i .prj w wybranej strefie PL-2000 5–8 lub PL-1992). Program dobierze format pliku i parametry.")
        DodajPunktor("Krok 2: Obszar. Gdy wczytano poprzedni obszar lub zaznaczyłeś go przed otwarciem kreatora, mapa pokazuje Polskę do czasu potwierdzenia przyciskiem Użyj obszaru z okna głównego (możesz też zaznaczyć nowy obszar). Wyszukaj miejscowość i wybierz promień, zaznacz prostokąt na mapie albo wskaż plik trasy GPX/KML/KMZ/GPKG (program pobierze tylko pas wzdłuż trasy). Plik trasy można przeciągnąć myszą na okno. W polu wyszukiwania można wkleić współrzędne punktu, np. 50.0614, 19.9366 (WGS84) albo X Y w PL-1992 lub PL-2000, albo działkę: identyfikator TERYT lub 'działka Wieliczka 123/4' (obszar to działka z pasem 150 m). Pozycja wg granic na liście promieni bierze prostokąt miejscowości z wyszukiwarki. Przycisk Profil... pokazuje profil wysokościowy wczytanej trasy.")
        DodajPunktor("Krok 3: Styl. Gotowe zestawy warstw z podglądem: turystyka piesza, góry z poziomicami (także za granicą), rower i MTB (osobne przełączniki dla tras rowerowych i MTB), dziedzictwo kulturowe z zabytkami NID (rejestr i ewidencja), mapy WIG 1918–1939, mapy niemieckie do 1945, działki EGiB albo własne warstwy z okna głównego. Suwaki regulują krycie cieniowania, szlaków, mapy topograficznej i zabytków (krycie z okna zaawansowanego jest nadrzędne); w dziedzictwie kulturowym pola wyboru włączają zabytki archeologiczne i nieruchome; pod treścią kroku widać ograniczenia pokrycia map historycznych. Przycisk w rogu podglądu otwiera duży podgląd w skali 1:1. Zapisz jako mój styl zapisuje bieżącą kompozycję pod własną nazwą (kategoria Moje style), Usuń mój styl ją usuwa.")
        DodajPunktor("Krok 4: Zapis. Wybierz format (zalecany jest zaznaczony), sprawdź szacowany rozmiar i czas, a potem kliknij Generuj mapę. Po zapisie MBTiles możesz od razu otworzyć Podgląd mapy bez internetu. Korekta obrazu jest domyślnie wyłączona: zaznacz pole Korekta obrazu albo kliknij przycisk Korekta obrazu…, żeby ją ustawić (okno podpowiada profil, np. Garmin MIP; przycisk Resetuj korektę przywraca obraz bez zmian).")

        DodajNaglowek1("2. Wskazówki")
        DodajPunktor("Rozmiar piksela jest dobrany do rozdzielczości danych stylu. Opis obok pola podaje odpowiadającą skalę wydruku. Jeśli piksel jest mniejszy niż dane, kreator to pokaże - mniejszy piksel tylko powiększa plik.")
        DodajPunktor("Garmin: KMZ wymaga obsługi Custom Maps. Większość zgodnych urządzeń obsługuje do 100 obrazów JPEG, wybrane modele do 500. Przy większym obszarze zmniejsz rozdzielczość albo wybierz JNX, jeśli urządzenie obsługuje ten format.")
        DodajPunktor("Każde powiększenie gotowej mapy ma ten sam wybrany zasięg. W MBTiles i SQLiteDB fragmenty kafli poza nim są przezroczyste. Kafle JPEG dla Garmina mieszczą się w prostokącie wpisanym w obszar.")
        DodajPunktor("Wydruk: kreator podaje rozmiar arkusza GeoTIFF w centymetrach i najmniejszy format papieru A. Po zakończeniu przycisk Otwórz mapę otwiera plik w programie przypisanym w Windows.")
        DodajPunktor("Mapa wieloskalowa (MBTiles, SQLiteDB i Garmin JNX): style topograficzne i historyczne przy oddalaniu przełączają się na mapy w mniejszej skali, np. 1:10 000, 1:50 000, 1:100 000. Kreator pobiera każdą skalę osobno. Przycisk Ustawienia skal... (lub Dodaj skale... dla stylów jednoskalowych i własnych warstw) pozwala dodać lub wyłączyć skalę, zmienić jej piksel, powiększenia i warstwy.")
        DodajPunktor("Opcje zaawansowane (korekta obrazu, zakres powiększeń, siatki współrzędnych i heksagonalna, ustawienia Garmin, MBTiles wieloskalowy) są zwinięte - zwykle nie trzeba ich zmieniać.")
        DodajPunktor("Podczas pobierania kreator pokazuje pozostały czas liczony z rzeczywistej prędkości pobierania.")
        DodajPunktor("Gdy części fragmentów nie uda się pobrać, program najpierw automatycznie próbuje uzupełnić braki (wolniej i mniejszą liczbą wątków), a potem pokazuje dokładną liczbę brakujących segmentów, przyczynę błędów oraz przycisk Ponów pobieranie (informujący, ile braków udało się uzupełnić). Wstecz wraca do ustawień bez utraty wyborów.")
        DodajPunktor("Pobrane segmenty kreator zapisuje w folderze download (podfolder Kreator_...). Przycisk Przejdź do mapy w oknie głównym wczytuje je jako sesję.")
        DodajPunktor("Po zakończeniu kreator podpowiada, do którego folderu w telefonie lub odbiorniku skopiować plik.")
        DodajPunktor("Przy pierwszym uruchomieniu programu okno 'Jak chcesz zacząć?' pozwala od razu otworzyć Szybki kreator mapy albo przejść do okna głównego. Pole 'Nie pokazuj ponownie' wyłącza to okno. Włączysz je znowu w menu Pomoc, pozycja 'Sposób pracy przy starcie…'.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocWarstwyZaawansowane()
        Me.Text = "Pomoc i instrukcja - Mikser warstw (krycie i mieszanie)"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/pobieranie/kompozycje/"

        DodajTytul("Zaawansowane zarządzanie warstwami, kryciem i trybami mieszania")
        DodajAkapit("Okno pozwala precyzyjnie dostosować parametry wielowarstwowej kompozycji mapy: kolejność nakładania warstw (od podkładu po warstwę najwyższą), " &
                    "stopień przezroczystości (krycie od 0 do 100%) oraz algorytm łączenia pikseli (tryb mieszania).")

        DodajNaglowek1("1. Tryby mieszania warstw")
        DodajPunktor("1 Zwykły (Normal): standardowe nakładanie z kryciem. Warstwa przykrywa elementy leżące pod nią zgodnie z wartością suwaka.")
        DodajPunktor("2 Mnożenie (Multiply): ciemne elementy warstwy przyciemniają tło, biel staje się przezroczysta. Idealny do nakładania skanów starych map (np. WIG) lub granic na ortofotomapę.")
        DodajPunktor("3 Ciemniej (Darken) / 4 Jaśniej (Lighten): zachowuje ciemniejsze lub jaśniejsze piksele między warstwami.")
        DodajPunktor("5 Ekran (Screen): rozjaśnia podkład; czerń staje się przezroczysta. Doskonały do nakładania jasnych elementów i etykiet na ciemniejsze podkłady.")
        DodajPunktor("6 Nakładka (Overlay): łączy mnożenie i ekran, zwiększając ogólny kontrast kompozycji.")
        DodajPunktor("7 Rzeźba terenu (Hillshade): specjalny tryb mnożenia z zachowaniem nasycenia kolorów (HSV). Rekomendowany do łączenia cieniowania rzeźby terenu ISOK z barwną ortofotomapą.")
        DodajPunktor("8 Tylko w lukach: warstwa uzupełniająca pod mapą z brakującym zasięgiem. Jest pobierana wyłącznie dla segmentów, w których mapa nad nią ma przezroczyste luki (biel nie jest uznawana za lukę).")

        DodajNaglowek1("2. Układanie automatyczne i ostrzeżenia")
        DodajPunktor("Przycisk 'Ułóż automatycznie' sortuje warstwy (podkłady, cieniowanie, hipsometria, nakładki) i dobiera domyślne krycie oraz tryb mieszania (np. Mnożenie 70% dla cieniowania na mapie z przewagą białego papieru).")
        DodajPunktor("Program sprawdza próbkę podglądu i ostrzega pod listą warstw, gdy któraś warstwa jest całkowicie zasłonięta albo ma niekorzystny tryb mieszania.")

        DodajNaglowek1("3. Podgląd na żywo i lupa rastrowa")
        DodajPunktor("Przycisk 'Odśwież podgląd' wczytuje rzeczywisty wycinek terenu w bieżącej konfiguracji warstw.")
        DodajPunktor("Przyciski +, - oraz 1:1 (lub kółko myszy nad podglądem) pozwalają przybliżać i oddalać próbkę w lupie rastrowej.")
        DodajPunktor("Przycisk 'Korekta obrazu...' pozwala dodatkowo nałożyć profil korekcji kolorystycznej (np. Garmin MIP, wyostrzanie, podbicie kontrastu).")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocOrtoArchiwalne()
        Me.Text = "Pomoc i instrukcja - Historyczne ortofotomapy (Geoportal)"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/narzedzia/#historyczne-ortofotomapy-geoportal"

        DodajTytul("Historyczne ortofotomapy z Geoportalu (GUGiK)")
        DodajAkapit("Narzędzie sprawdza w skorowidzu WFS Geoportalu, z których lat dostępne są zdjęcia lotnicze dla wybranego obszaru, pokazuje podgląd wycinka i dodaje wybrane roczniki do listy warstw w oknie głównym.")

        DodajNaglowek1("1. Lista nalotów i pokrycie obszaru")
        DodajPunktor("Dla bardzo dużych zasięgów badanie obejmuje wycinek 20 × 20 km wokół środka obszaru.")
        DodajPunktor("Kolumna Pokrycie mówi, jaką część zaznaczonego prostokąta obejmują arkusze z danego roku. Gdy pokrycie wynosi mniej niż 100%, usługa WMS-T uzupełnia brakujące fragmenty najnowszym starszym zdjęciem.")
        DodajPunktor("Zaznacz pola wyboru przy kilku latach, aby dodać całą serię do wybranych warstw (np. do porównania zmian przez zmianę krycia), albo wybierz jeden wiersz i kliknij Dodaj do wybranych warstw.")

        DodajNaglowek1("2. Podgląd i porównywanie lat (Przed / Po)")
        DodajPunktor("Lista Zakres ustawia stałą skalę podglądu (Cały obszar z ramką zasięgu, ~300 m, ~150 m, ~75 m albo Natywny). Dzięki stałej skali przełączanie lat nie zmienia kadru i korzysta z pamięci podręcznej.")
        DodajPunktor("Podgląd możesz przesuwać lewym przyciskiem myszy oraz przybliżać przyciskami lupy (100%, 200%, 400%) lub kółkiem myszy; przycisk 100% przywraca też środek kadru.")
        DodajPunktor("Przycisk Przypnij do porównania utrwala wybrany rocznik. Po kliknięciu innego roku suwak podziału przesuwa kurtynę między oboma zdjęciami, a przytrzymanie prawego przycisku myszy na podglądzie chwilowo pokazuje przypięty rok.")

        DodajNaglowek1("3. Usługi WMS-T i układy współrzędnych")
        DodajPunktor("Zdjęcia od 1995 r. w standardowej rozdzielczości korzystają z usługi StandardResolutionTime (obsługuje PL-1992, PL-2000 oraz WGS84).")
        DodajPunktor("Zdjęcia od 2012 r. o rozdzielczości 5–10 cm korzystają z usługi HighResolutionTime, która działa wyłącznie w układach PL-1992 i WGS84. Przy innym układzie sesji program zaproponuje przełączenie na PL-1992.")

        DodajNaglowek1("4. Zdjęcia sprzed 1995 r., CIR i oryginalne pliki GeoTIFF")
        DodajPunktor("Archiwalia sprzed 1995 r. oraz zdjęcia w podczerwieni (CIR) nie są udostępniane w usługach WMS-T. Możesz pobrać ich oryginalne arkusze GeoTIFF przez przycisk Linki GeoTIFF…, a następnie przygotować z nich mapę konwerterem map z dysku w menu Eksport.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocKonwerterMapy()
        Me.Text = "Pomoc i instrukcja - Konwerter map z dysku (OziExplorer, GeoTIFF)"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/narzedzia/"

        DodajTytul("Konwerter map z dysku (OziExplorer i GeoTIFF)")
        DodajAkapit("Narzędzie zamienia gotowe, skalibrowane mapy zapisane na dysku na paczki kafelków dla smartfonów i odbiorników Garmin.")

        DodajNaglowek1("1. Obsługiwane źródła wejściowe")
        DodajPunktor("OziExplorer (.map + obraz JPG/PNG/TIF): pojedynczy skan mapy albo cały folder z wieloma plikami .map (tryb hurtowy). Program automatycznie przelicza historyczne układy odniesienia (Borowa Góra, Potsdam, Pulkovo 1942).")
        DodajPunktor("GeoTIFF (.tif, .tiff): arkusz z MapoTero albo mapa z programu GIS (np. QGIS). Jeśli plik nie zawiera tagu EPSG ani pliku .prj, wybierz układ współrzędnych ręcznie z listy.")
        DodajPunktor("Plik .map, .tif albo cały folder możesz po prostu przeciągnąć na okno konwertera albo na główne okno mapy.")

        DodajNaglowek1("2. Formaty docelowe i korekta obrazu")
        DodajPunktor("Formaty wynikowe: MBTiles (Locus Map, OruxMaps), GeoPackage (.gpkg dla QField i QGIS), SQLiteDB (OsmAnd, Locus Map), OruxMaps (folder), Garmin KMZ (z podziałem na tomy po 100 kafli) oraz Garmin BirdsEye JNX.")
        DodajPunktor("Dla plików GeoTIFF (poza KMZ) możesz ustawić zakres poziomów powiększenia od-do; dla formatów Garmin KMZ i JNX ustawisz kolejność rysowania (drawOrder).")
        DodajPunktor("Pole Korekta obrazu z przyciskiem Korekta obrazu… pozwala poprawić kontrast, gammę, nasycenie i ostrość zarówno dla skanów OziExplorer, jak i GeoTIFF.")

        DodajNaglowek1("3. Przesłanie na telefon lub Garmina")
        DodajPunktor("Po konwersji możesz od razu otworzyć folder z wynikiem przyciskiem Pokaż w folderze albo przesłać plik na telefon (Wi-Fi / kod QR) czy skopiować na podłączony odbiornik Garmin (USB).")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocAtlasPdf()
        Me.Text = "Pomoc i instrukcja - Atlas PDF do druku"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/scalanie/#atlas-pdf-do-druku"

        DodajTytul("Atlas PDF do druku wielostronicowego")
        DodajAkapit("Tworzy gotowy do druku wielostronicowy atlas PDF (lub serię plików JPEG/PNG) z pobranej sesji mapy i opcjonalnego śladu GPX/KML/GPKG. Każdy zapisany PDF zawiera georeferencję GeoPDF (ISO 32000) dla Avenza Maps i QGIS.")

        DodajNaglowek1("1. Źródło mapy i układ arkuszy")
        DodajPunktor("Wskaż folder pobranej sesji (z plikiem conf.txt). Opcjonalnie dodaj trasę GPX/KML/KMZ albo warstwę liniową GeoPackage, aby wygenerować tylko arkusze wzdłuż szlaku.")
        DodajPunktor("Przycisk Warstwy i korekta… pozwala nałożyć dodatkowe sesje (np. szlaki lub cieniowanie rzeźby), ustawić krycie, tryby mieszania i korektę obrazu.")
        DodajPunktor("Przycisk Nakładki wektorowe… pozwala wypalić na arkuszach własne pliki GPX, KML, KMZ, GeoJSON, GeoPackage oraz notatki.")
        DodajPunktor("Wybierz rozmiar papieru (A5–A1 lub własny), orientację i skalę (automatyczną, z listy lub własny mianownik).")

        DodajNaglowek1("2. Skorowidz, siatki i podgląd")
        DodajPunktor("Możesz włączyć stronę skorowidza z obrysami arkuszy, podziałkę liniową, zakładkę między stronami, margines na oprawę, siatkę współrzędnych (PL-1992, PL-2000, UTM, WGS84) oraz siatkę heksagonalną z numeracją pól.")
        DodajPunktor("Wszystkie arkusze (także obrócone wzdłuż trasy) oraz strona skorowidza zachowują współrzędne w standardzie GeoPDF (ISO 32000).")
        DodajPunktor("Opcja Wypełnij puste obszary mapą (przycisk Dopełnij…) dociąga brakujące fragmenty wokół trasy lub prostokąta obszaru, aby brzegi kartek nie były białe.")
        DodajPunktor("Przy drukowaniu w przeglądarce PDF wybierz skalowanie 100% (rozmiar rzeczywisty), aby zachować dokładną skalę mapy.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocNakladkiWektorowe()
        Me.Text = "Pomoc i instrukcja - Nakładki wektorowe"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/eksport/nakladki-wektorowe/"

        DodajTytul("Nakładki wektorowe (GPX, KML, GeoJSON, GeoPackage)")
        DodajAkapit("Pozwala wypalić na eksportowanej mapie lub w Atlasie PDF własne punkty POI, ślady wycieczek, poligony z numerami działek oraz krótkie notatki.")

        DodajNaglowek1("1. Obsługiwane pliki")
        DodajPunktor("GPX (.gpx): punkty, trasy i ślady.")
        DodajPunktor("KML i KMZ (.kml, .kmz): punkty, linie (LineString, gx:Track), poligony i opisy.")
        DodajPunktor("GeoJSON (.geojson, .json): obiekty punktowe, liniowe i powierzchniowe. Jeśli układ lub kolejność współrzędnych budzi wątpliwości, program poprosi o sprawdzenie położenia nakładki.")
        DodajPunktor("GeoPackage (.gpkg): wybrane warstwy wektorowe (np. działki z kolumną etykiet).")

        DodajNaglowek1("2. Styl i własne notatki")
        DodajPunktor("Przyciskiem Dodaj plik… dodasz warstwę z dysku, a Dodaj notatkę… utworzy krótki punkt z etykietą. Zapisz notatki… zapisuje je do ponownego użycia.")
        DodajPunktor("Kolejność rysowania zmienisz przyciskami ▲ i ▼ (najwyższa warstwa na liście rysuje się na wierzchu).")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocMojeMapy()
        Me.Text = "Pomoc i instrukcja - Moje mapy i miejsce na dysku"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/moje-mapy/"

        DodajTytul("Moje mapy i miejsce na dysku")
        DodajAkapit("Zbiera w jednym miejscu wszystkie pobrane sesje, gotowe pliki eksportów, interaktywną mapę zasięgów oraz analizę zajętego miejsca na dysku.")

        DodajNaglowek1("1. Zakładka Biblioteka")
        DodajPunktor("Pokazuje sesje pobierania (foldery z conf.txt) oraz gotowe mapy (MBTiles, GeoPackage, GeoTIFF, SQLiteDB, KMZ, JNX, OruxMaps, PDF) wraz z powiązaniami między nimi.")
        DodajPunktor("Przycisk Foldery… pozwala zarządzać obserwowanymi katalogami. Dwuklik wiersza otwiera mapę lub wczytuje sesję.")

        DodajNaglowek1("2. Zakładka Mapa zasięgów")
        DodajPunktor("Wyświetla obrysy wszystkich zaindeksowanych map i sesji na jednym widoku. Kliknięcie nakładających się obrysów otwiera listę wyboru.")
        DodajPunktor("Opcjonalny przełącznik włącza podkład OpenStreetMap online; bez niego mapa zasięgów działa lokalnie.")

        DodajNaglowek1("3. Zakładka Miejsce na dysku i zwalnianie buforów")
        DodajPunktor("Po kliknięciu Analizuj pokazuje osobno zajętość sesji, gotowych eksportów oraz odtwarzalnych buforów.")
        DodajPunktor("Okno czyszczenia buforów usuwa wyłącznie dane tymczasowe (miniatury, podgląd galerii, kafle WMTS zakończonych sesji i opcjonalnie bufor map tła przy starcie) — gotowe mapy i segmenty zostają nietknięte.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocKolejka()
        Me.Text = "Pomoc i instrukcja - Kolejka zadań i serie map"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/kolejka-zadan/"

        DodajTytul("Kolejka zadań i serie map")
        DodajAkapit("Wykonuje kolejno wiele pobrań i eksportów bez pilnowania każdego etapu. Stan kolejki zapisuje się w kolejka.sqlite, więc zadania możesz wstrzymać i wznowić po restarcie programu.")

        DodajNaglowek1("1. Zarządzanie zadaniami")
        DodajPunktor("Przycisk + Dodaj z okna głównego dodaje bieżącą sesję; przycisk Do kolejki… w oknie Eksport mapy zapisuje pełne ustawienia eksportu (format, siatki, ślad, nakładki).")
        DodajPunktor("Pod listą zadań znajdziesz przyciski Edytuj… (także dwuklik), Wyżej, Niżej, Wznów / ponów oraz Usuń z listy (klawisz Delete, zawsze z potwierdzeniem).")
        DodajPunktor("Stan Wymaga decyzji pojawia się, gdy plik śladu, widocznej nakładki albo folder nakładki z innej sesji zmienił się lub zniknął po dodaniu zadania.")

        DodajNaglowek1("2. Przygotuj serię map i CLI")
        DodajPunktor("Okno Przygotuj serię map… tworzy serię zadań dla wielu stylów (domyślnie zaznaczona jest bieżąca kompozycja), wielu obszarów lub wielu formatów wynikowych.")
        DodajPunktor("Zapisany plik *.mapotero-seria.json uruchomisz z wiersza poleceń: MapoTero.exe --seria ""plik.mapotero-seria.json"" (opcjonalnie z flagą --nadpisz).")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocPodgladMbtiles()
        Me.Text = "Pomoc i instrukcja - Podgląd pliku MBTiles"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/eksport/#ważne-możliwości-eksportu"

        DodajTytul("Podgląd zapisanej mapy MBTiles offline")
        DodajAkapit("Pozwala sprawdzić zawartość zapisanego pliku .mbtiles całkowicie bez połączenia z internetem.")
        DodajPunktor("Przesuwaj mapę lewym przyciskiem myszy.")
        DodajPunktor("Zmieniaj poziom powiększenia kółkiem myszy albo listą Poziom z na górnym pasku.")
        DodajPunktor("Przycisk Pokaż cały zasięg dopasowuje widok do granic zapisanej mapy. W miejscach bez kafli widać neutralne tło.")

        DodajStopkeOnline(_urlOnline)
    End Sub

    Private Sub PomocDiagnostykaWarstwy()
        Me.Text = "Pomoc i instrukcja - Sprawdź działanie warstwy"
        _urlOnline = "https://eksploracja.github.io/MapoTero/pomoc/okno-glowne/#katalog-map-i-lista-warstw"

        DodajTytul("Sprawdź działanie warstwy")
        DodajAkapit("Testuje pojedynczą warstwę katalogu w bieżącym obszarze lub na środku widoku mapy i pomaga szybko rozpoznać błędy serwera, braku zasięgu lub układu współrzędnych.")
        DodajPunktor("Pokaże listę sprawdzonych kroków, podgląd pobranej próbki (z przyciskiem Powiększ próbkę…) oraz wskazówkę, co zrobić w razie problemu.")
        DodajPunktor("Przycisk Kopiuj raport kopiuje bezpieczny opis diagnostyczny bez kluczy w adresach i bez współrzędnych — gotowy do wklejenia w zgłoszeniu błędu.")

        DodajStopkeOnline(_urlOnline)
    End Sub

#End Region

#Region "Formatowanie tekstu RichTextBox"

    Private Sub DodajTytul(tekst As String)
        Using f As New Font("Segoe UI", 13.0!, FontStyle.Bold)
            rtbTresc.SelectionFont = f
            rtbTresc.SelectionColor = StylOkien.Akcent
            rtbTresc.AppendText(tekst & vbCrLf & vbCrLf)
        End Using
    End Sub

    Private Sub DodajNaglowek1(tekst As String)
        Using f As New Font("Segoe UI", 10.5!, FontStyle.Bold)
            rtbTresc.SelectionFont = f
            rtbTresc.SelectionColor = StylOkien.TekstNaglowka
            rtbTresc.AppendText(vbCrLf & tekst & vbCrLf)
        End Using
    End Sub

    Private Sub DodajAkapit(tekst As String)
        Using f As New Font("Segoe UI", 9.5!, FontStyle.Regular)
            rtbTresc.SelectionFont = f
            rtbTresc.SelectionColor = StylOkien.TekstGlowny
            rtbTresc.AppendText(tekst & vbCrLf)
        End Using
    End Sub

    Private Sub DodajPunktor(tekst As String)
        Using f As New Font("Segoe UI", 9.5!, FontStyle.Regular)
            rtbTresc.SelectionFont = f
            rtbTresc.SelectionColor = StylOkien.TekstGlowny
            rtbTresc.AppendText(" • " & tekst & vbCrLf)
        End Using
    End Sub

    Private Sub DodajStopkeOnline(url As String)
        rtbTresc.AppendText(vbCrLf)
        Using fNaglowek As New Font("Segoe UI", 10.0!, FontStyle.Bold)
            rtbTresc.SelectionFont = fNaglowek
            rtbTresc.SelectionColor = StylOkien.SukcesTekst
            rtbTresc.AppendText("Szczegółowy podręcznik online:" & vbCrLf)
        End Using

        Using fLink As New Font("Segoe UI", 9.5!, FontStyle.Underline)
            rtbTresc.SelectionFont = fLink
            rtbTresc.SelectionColor = Color.Blue
            rtbTresc.AppendText(url & vbCrLf & vbCrLf)
        End Using

        Using fUwaga As New Font("Segoe UI", 8.5!, FontStyle.Italic)
            rtbTresc.SelectionFont = fUwaga
            rtbTresc.SelectionColor = Color.Gray
            rtbTresc.AppendText("Kliknij powyższy odnośnik lub przycisk 'Pomoc online' na dole okna, aby otworzyć rozdział w przeglądarce." & vbCrLf)
        End Using
    End Sub

#End Region

End Class

''' <summary>
''' Narzędzia integracji pomocy kontekstowej dla okien programu MapoTero.
''' </summary>
Public Module PomocProgramu

    ''' <summary>
    ''' Dodaje standardowy przycisk „Pomoc” w dolnym lewym rogu okna narzędzia i podpina zdarzenie otwarcia pomocy.
    ''' </summary>
    ''' <summary>Wymiary czcionki, w których zaprojektowano okna (AutoScaleDimensions w plikach *.Designer.vb).</summary>
    Friend ReadOnly WymiarProjektanta As New SizeF(6.0!, 13.0!)

    ''' <summary>
    ''' Skala okna względem wymiarów projektu (czcionka 6 x 13 albo 96 DPI).
    ''' </summary>
    Friend Function SkalaProjektanta(form As Form) As SizeF
        If form.AutoScaleMode = AutoScaleMode.Dpi Then
            Dim skala = form.DeviceDpi / 96.0!
            Return New SizeF(skala, skala)
        End If
        If form.AutoScaleMode = AutoScaleMode.Font Then
            Dim biezace As SizeF = form.CurrentAutoScaleDimensions
            If biezace.Width > 0 AndAlso biezace.Height > 0 Then
                Return New SizeF(biezace.Width / WymiarProjektanta.Width, biezace.Height / WymiarProjektanta.Height)
            End If
        End If
        Return New SizeF(1.0!, 1.0!)
    End Function

    Public Function DodajPrzyciskPomocy(form As Form, temat As TematPomocy, Optional x As Integer = 12, Optional y As Integer = -1) As Button
        'okna otwierane jako domyślna instancja (np. FormEksport.ShowDialog()) nie są niszczone po zamknięciu, a zdarzenie
        'Load zachodzi przy każdym otwarciu - bez tego sprawdzenia każde otwarcie dokładało kolejny przycisk
        Dim istniejacy = TryCast(form.Controls("btnPomoc"), Button)
        If istniejacy IsNot Nothing Then Return istniejacy
        Dim btn As New Button()
        btn.Name = "btnPomoc"
        btn.Text = "Pomoc"
        'Okno jest już przeskalowane, więc późno dodany przycisk potrzebuje tej samej skali.
        Dim skala As SizeF = SkalaProjektanta(form)
        Dim sx As Single = skala.Width, sy As Single = skala.Height
        btn.Size = New Size(CInt(Math.Round(75 * sx)), CInt(Math.Round(26 * sy)))
        btn.Font = New Font("Segoe UI", 9.0!, FontStyle.Regular)
        btn.UseVisualStyleBackColor = True
        x = CInt(Math.Round(x * sx))
        If y < 0 Then
            btn.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            y = form.ClientSize.Height - btn.Height - CInt(Math.Round(12 * sy))
        Else
            'położenie z projektu - kotwica jak u sąsiednich przycisków z projektu (Top, Left); z kotwicą do dołu
            'przycisk w oknie eksportu po włączeniu przewijania na niskim ekranie wypadał poniżej zawartości okna
            btn.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            y = CInt(Math.Round(y * sy))
        End If
        btn.Location = New Point(x, y)
        AddHandler btn.Click, Sub() FormPomocMbtiles.Pokaz(form, temat)
        'klawisz F1 - pomoc online opisywała go w oknach narzędzi, a działał tylko w wielowarstwowym MBTiles
        form.KeyPreview = True
        AddHandler form.KeyDown, Sub(s As Object, e As KeyEventArgs)
                                     If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None AndAlso Not e.Handled Then
                                         e.Handled = True
                                         FormPomocMbtiles.Pokaz(form, temat)
                                     End If
                                 End Sub
        form.Controls.Add(btn)
        btn.BringToFront()
        Return btn
    End Function

    ''' <summary>
    ''' Okno o stałym rozmiarze, wyższe lub szersze niż ekran roboczy (np. laptop 1366 x 768 - 728 px nad paskiem zadań),
    ''' zmniejszane do ekranu z paskami przewijania - dawniej przyciski u dołu okna były poza ekranem.
    ''' Tylko dla okien bez kontrolek zakotwiczonych do dołu lub prawej (przy przewijaniu przesuwałyby się na zawartość).
    ''' </summary>
    Public Sub DopasujDoEkranu(form As Form)
        Dim ekran As Rectangle = Screen.FromControl(form).WorkingArea
        If form.Height <= ekran.Height AndAlso form.Width <= ekran.Width Then Return
        Dim klient As Size = form.ClientSize
        form.AutoScroll = True
        form.AutoScrollMinSize = klient
        Dim zaWysokie As Boolean = form.Height > ekran.Height
        Dim zaSzerokie As Boolean = form.Width > ekran.Width
        Dim w As Integer = Math.Min(form.Width + If(zaWysokie, SystemInformation.VerticalScrollBarWidth, 0), ekran.Width)
        Dim h As Integer = Math.Min(form.Height + If(zaSzerokie, SystemInformation.HorizontalScrollBarHeight, 0), ekran.Height)
        form.StartPosition = FormStartPosition.Manual
        form.Bounds = New Rectangle(ekran.Left + (ekran.Width - w) \ 2, ekran.Top + (ekran.Height - h) \ 2, w, h)
    End Sub

    Private ReadOnly _oknaZEsc As New Runtime.CompilerServices.ConditionalWeakTable(Of Form, Object)()

    ''' <summary>
    ''' Klawisz Esc zamyka okno narzędzia (jak przycisk zamykania okna) - w 8 oknach bez przycisku Anuluj/Zamknij nie działał.
    ''' Okna z pracą w tle same pytają w FormClosing, czy przerwać. Esc przy rozwiniętej liście zwija tylko listę.
    ''' Wywoływane w Load - okna otwierane jako domyślna instancja dostają obsługę tylko raz.
    ''' </summary>
    Public Sub ZamykanieKlawiszemEsc(form As Form, Optional rozmiarMinimalny As Boolean = False)
        'tylko przy pierwszym otwarciu - dawniej rozmiar minimalny brany był przy każdym otwarciu z rozmiaru, do którego
        'użytkownik powiększył okno poprzednio, więc okna nie dało się już zmniejszyć
        Dim znacznik As Object = Nothing
        If _oknaZEsc.TryGetValue(form, znacznik) Then Return
        _oknaZEsc.Add(form, New Object())
        If rozmiarMinimalny Then form.MinimumSize = form.Size
        If form.CancelButton IsNot Nothing Then Return
        form.KeyPreview = True
        AddHandler form.KeyDown, Sub(s As Object, e As KeyEventArgs)
                                     If e.KeyCode <> Keys.Escape OrElse e.Modifiers <> Keys.None OrElse e.Handled Then Return
                                     Dim lista = TryCast(form.ActiveControl, ComboBox)
                                     If lista IsNot Nothing AndAlso lista.DroppedDown Then Return
                                     e.Handled = True
                                     form.Close()
                                 End Sub
    End Sub

End Module
