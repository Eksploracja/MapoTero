---
title: Narzędzia dodatkowe
nav_order: 16
description: "Szybki kreator mapy, wyszukiwarka działek i miejscowości ULDK, historyczne ortofotomapy, transfer Wi-Fi z kodem QR, konwertery OziExplorer i GeoTIFF, profil…"
---

# Narzędzia dodatkowe
{: .no_toc }

Szybki kreator mapy, wyszukiwarka działek i miejscowości ULDK, historyczne ortofotomapy (Geoportal), transfer Wi-Fi z kodem QR, konwertery OziExplorer i GeoTIFF, profil wysokościowy NMT oraz korekta obrazów i podgląd Garmin MIP.
{: .fs-5 .fw-300 }

**Gdzie w programie:** menu *Narzędzia*  
**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

## Szybki kreator mapy

**Gdzie:** menu *Eksport > Szybki kreator mapy (pobiera i zapisuje od razu)…*, skrót <kbd>Ctrl</kbd>+<kbd>K</kbd> albo przycisk **Szybki kreator…** na górnym pasku narzędzi nad mapą.

Kreator prowadzi w czterech krokach od pomysłu do gotowego pliku mapy, bez ręcznego ustawiania układu współrzędnych, siatki segmentów i parametrów eksportu. Duży podgląd pokazuje wybrany teren, kompozycję i granice wyniku. Między krokami możesz przechodzić także z klawiatury:

1. **Cel:** wybierz przeznaczenie mapy:
   * **Smartfon lub tablet (Locus Map, OsmAnd, OruxMaps):** plik MBTiles (albo SQLiteDB dla OsmAnd) z piramidą powiększeń do płynnego przybliżania i pracy offline,
   * **Odbiornik turystyczny lub zegarek Garmin (Fenix, GPSMAP, eTrex):** plik KMZ (Garmin Custom Maps) albo JNX (Garmin BirdsEye bez limitu 100 kafli),
   * **Arkusz graficzny do druku lub przeglądania na komputerze:** scalony arkusz GeoTIFF z georeferencją, ze wskazaniem rozmiaru wydruku (np. A4–A0),
   * **Systemy GIS i aplikacje mobilne (QGIS, QField, Avenza Maps):** arkusz GeoTIFF w układzie PL-1992 (albo baza kafelkowa GeoPackage `.gpkg`),
   * **Projekt CAD (AutoCAD, ZWCAD, BricsCAD):** podkład rastrowy w wybranym pasie PL-2000 (strefy 5–8) lub PL-1992 ze skryptem wpasowania (`.scr`).
2. **Obszar:** wskaż interesujący Cię teren:
   * Prostokąt zaznaczony bezpośrednio na mapie (jeśli wczytano poprzedni obszar lub zaznaczyłeś go przed otwarciem kreatora, mapa pokazuje Polskę do czasu potwierdzenia przyciskiem **Użyj obszaru z okna głównego**; możesz też zaznaczyć nowy obszar),
   * Miejscowość, adres, współrzędne (WGS84, PL-1992 lub PL-2000) albo działka ewidencyjna z promieniem (w km) lub prostokątem według granic z rejestru ULDK GUGiK (z bezpiecznym marginesem),
   * Pas wzdłuż trasy wycieczki (plik GPX, KML, KMZ albo wektor GeoPackage `.gpkg` wybrany przyciskiem lub przeciągnięty na okno). Przycisk **Profil…** pozwala od razu obejrzeć profil wysokościowy wczytanego śladu.
3. **Szablon:** wybierz gotową kompozycję dopasowaną do celu i aktywności:
   * **Szlaki piesze (GUGiK):** mapa topograficzna GUGiK z cieniowaniem rzeźby terenu i szlakami pieszymi,
   * **Góry i pogranicze:** OpenTopoMap z warstwicami i cieniowaniem, także po czeskiej i słowackiej stronie granicy,
   * **Rower i MTB:** sieć szlaków rowerowych na podkładzie OSMapa z cieniowaniem rzeźby terenu — możesz osobno zaznaczyć **Trasy rowerowe** oraz **Trasy MTB** (przy największym oddaleniu plik zawiera samą topografię GUGiK),
   * **Dziedzictwo kulturowe:** rzeźba terenu LiDAR z prześwitującą mapą topograficzną i zabytkami Narodowego Instytutu Dziedzictwa (rejestr i ewidencja zabytków nieruchomych oraz stanowisk archeologicznych),
   * **Mapy WIG 1918–1939:** archiwalne arkusze Wojskowego Instytutu Geograficznego uzupełnione mapami 1:25 000 tam, gdzie brakuje arkuszy WIG,
   * **Mapy niemieckie do 1945:** *Messtischblatt* 1:25 000 i *Karte des Deutschen Reiches* 1:100 000,
   * **Działka i granice katastralne:** ortofotomapa z granicami i numerami działek EGiB (oraz warianty dla CAD/GIS),
   * **Moje warstwy z okna głównego:** kompozycja wybrana aktualnie w oknie głównym programu.
   * Suwaki w panelu po prawej regulują krycie warstw (np. cieniowania i szlaków), przycisk **Mikser warstw…** otwiera pełny mikser, a przycisk **Zapisz jako szablon…** utrwala własny zestaw na liście szablonów (**Usuń szablon** go usuwa).
4. **Zapis:** sprawdzenie szacunków i generowanie mapy:
   * Wybierasz szczegółowość mapy, strukturę pliku (wielopoziomowa piramida powiększeń albo pojedynczy raster), nazwę mapy i folder docelowy w osobnych polach oraz opcje zaawansowane (korektę obrazu, własny zakres powiększeń, rozmiar piksela, układ CAD, siatkę współrzędnych i heksagonalną, podział KMZ na tomy, a dla formatów wieloskalowych przycisk **Dodaj skale…** / **Ustawienia skal…** oraz **Zakresy powiększeń i warstwy…**),
   * Program szacuje liczbę segmentów, rozmiar i czas,
   * Kliknięcie **Generuj mapę** pobiera dane i zapisuje wynik z szacowanym czasem do końca, a po ukończeniu udostępnia przyciski **Pokaż w folderze**, **Podgląd mapy** (dla zapisanego MBTiles, bez internetu) oraz **Przejdź do mapy w oknie głównym**.

W kroku wyboru stylu **Wybierz w oknie…** przy stylu *Moje warstwy z okna głównego* pozwala zmienić zestaw w oknie głównym. Podczas zaznaczania tam obszaru zakończ pracę przyciskiem **Gotowe**, zanim rozpoczniesz pobieranie lub zmienisz sesję. W krokach 2–4 zamknięcie kreatora klawiszem <kbd>Esc</kbd> albo krzyżykiem wymaga potwierdzenia; <kbd>Esc</kbd> w polu wyszukiwania czyści tekst.

### Mapy wieloskalowe (Multi-Scale)
Formaty MBTiles, GeoPackage, SQLiteDB i JNX mogą być tworzone jako **mapy wieloskalowe** – gotowe plany skal mają szablony turystyczne i historyczne, a do każdego stylu jednoskalowego możesz dodać własne skale przyciskiem **Dodaj skale…** (w kroku 4 zmienia on napis na **Ustawienia skal…** lub **Ustawienia skal (własne)**):
* Przy dużym zbliżeniu widoczna jest mapa szczegółowa 1:10 000,
* W miarę oddalania widok płynnie przełącza się na mapy 1:25 000, 1:50 000, 1:100 000 aż po mapę przeglądową, bez zlewających się napisów.
* Okno **Ustawienia skal mapy wieloskalowej** wyświetla tabelę poziomów z kolumnami *Użyj*, *Skala źródłowa*, *Piksel [m]*, *Powiększenie od*, *Powiększenie do* i *Wł. warstwy* oraz przyciski **Dodaj skalę**, **Usuń skalę**, **Edytuj warstwy skali…** i **Dobierz automatycznie**.
* **Dodaj skalę** zachowuje ręcznie ustawione zakresy powiększeń; **Dobierz automatycznie** pyta przed ich zastąpieniem.
* Przycisk **Zakresy powiększeń i warstwy…** w kroku 4 otwiera okno *Podgląd kafli i dopasowanie warstw kreatora*, w którym sprawdzisz gotowe kafle na różnych poziomach zoom oraz zmienisz krycie i tryby mieszania przed pobraniem.

---

## Wyszukiwarka miejscowości, adresów i działek ULDK

**Gdzie:** menu *Narzędzia > Wyszukaj miejscowość lub działkę…*, skróty **Ctrl+F** (miejscowość/adres) i **Ctrl+D** (działka) lub pole wyszukiwania na pasku nad mapą.

![Wyszukiwarka miejscowości i działek katastralnych ULDK]({{ '/pomoc/obrazy/16-szukaj-dzialki.png' | relative_url }}){: loading="lazy" width="562" height="454"}

*Rysunek 1. Okno zintegrowanej wyszukiwarki miejscowości, adresów i działek ewidencyjnych ULDK.*

Wyszukiwarka pozwala szybko ustawić mapę i siatkę pobierania na miejscowości, adresie (Nominatim), współrzędnych (WGS84, PL-1992, PL-2000) albo wybranej działce ewidencyjnej ULDK GUGiK (z obrysem działki i regulowanym buforem). Szczegółową instrukcję wyszukiwania i przykłady zapytań opisuje rozdział [Wyszukiwarka miejscowości i działek katastralnych](../obszar/zaznaczanie/#wyszukiwarka-miejscowości-adresów-i-działek-katastralnych).

---

## Przesyłanie mapy na telefon przez Wi-Fi i kod QR

**Gdzie:** menu *Eksport > Prześlij mapę na telefon (Wi-Fi)…* oraz przycisk **Wyślij na telefon…** w oknie eksportu mapy.

![Bezpośredni transfer mapy na telefon przez sieć Wi-Fi i kod QR]({{ '/pomoc/obrazy/16-wyslij-telefon.png' | relative_url }}){: loading="lazy" width="462" height="557"}

*Rysunek 2. Wbudowany serwer Wi-Fi wyświetla kod QR umożliwiający natychmiastowe pobranie mapy na smartfon.*

Narzędzie rozwiązuje problem niewygodnego podłączania kabli USB i wysyłania wielogigabajtowych map do chmury:
1. Po wygenerowaniu pliku `.mbtiles`, `.gpkg`, `.kmz`, `.tif`, `.sqlitedb` lub `.tar` program uruchamia lekki serwer w lokalnej sieci Wi-Fi i wyświetla na ekranie duży kod QR (własny generator bez zewnętrznych zależności).
2. Wystarczy skierować aparat telefonu na ekran komputera i dotknąć powiadomienia, aby otworzyć bezpieczną stronę transferu.
3. Jedno kliknięcie na telefonie pobiera mapę wprost do pamięci urządzenia (Locus Map, QField, OsmAnd, OruxMaps, Avenza Maps).
4. Serwer obsługuje wznawianie przerwanych transferów (nagłówek HTTP Range), automatycznie wybiera kartę Wi-Fi przed połączeniami VPN i zabezpiecza transmisję jednorazowym tokenem kryptograficznym.

---

## Konwerter map OziExplorer (.map)

**Gdzie:** menu *Eksport > Konwertuj mapę z dysku (OziExplorer, GeoTIFF)…* albo przeciągnięcie pliku `.map` lub całego folderu na okno programu (Drag & Drop).

![Konwerter kalibrowanych map OziExplorer]({{ '/pomoc/obrazy/16-konwerter-ozi.png' | relative_url }}){: loading="lazy" width="552" height="576"}

*Rysunek 3. Konwerter kalibrowanych map OziExplorer do formatów mobilnych i GPS.*

Narzędzie przetwarza kalibrowane skany papierowych map turystycznych i archiwalnych (pliki `.map` wraz z rastrami JPG, PNG, TIF lub BMP) do nowoczesnych formatów mobilnych: **Garmin BirdsEye (JNX v4)**, **Garmin Custom Maps (KMZ)**, **MBTiles**, **GeoPackage**, **SQLiteDB** oraz **OruxMaps**:
* **Automatyczna transformacja Datum (elipsoid historycznych):** program automatycznie wykrywa i przelicza historyczne elipsoidy odniesienia do współczesnej WGS84:
  * **Borowa Góra** (mapy Wojskowego Instytutu Geograficznego WIG 1:100 000 i 1:25 000),
  * **Potsdam / Rauenberg** (niemieckie mapy Messtischblatt 1:25 000 i Grossblatt),
  * **Pulkovo 1942 / Układ 1965 / Układ 1942** (mapy topograficzne z okresu PRL).
  Zapobiega to przesunięciu arkusza o 100–200 m względem śladu GPS.
* **Modele kalibracji nieliniowej:** dla dużych arkuszy stosowany jest model rzutowy (4–6 punktów) lub wielomian 2. stopnia (7+ punktów), korygujący zniekształcenia skanera papieru.
* **Pełna piramida powiększeń:** bazy JNX i MBTiles tworzone są z kompletem 5 poziomów skali.
* **Praca wsadowa (Batch):** po wskazaniu całego folderu program automatycznie przetwarza dziesiątki arkuszy jeden po drugim.

---

## Konwerter map GeoTIFF

**Gdzie:** menu *Eksport > Konwertuj mapę z dysku (OziExplorer, GeoTIFF)…*

![Okno konwertera map GeoTIFF]({{ '/pomoc/obrazy/16-konwerter-geotiff.png' | relative_url }}){: loading="lazy" width="556" height="457"}

*Rysunek 4. Okno konwersji pliku GeoTIFF do formatów map mobilnych i odbiorników Garmin.*

Przekształca pojedynczy plik GeoTIFF (`.tif` lub `.tiff`, na przykład arkusz wyeksportowany wcześniej z MapoTero albo wyrenderowany w QGIS) w gotową mapę mobilną lub paczkę dla odbiornika Garmin:

* **Wczytywanie georeferencji:** program automatycznie odczytuje zasięg, rozdzielczość oraz układ współrzędnych z nagłówka GeoTIFF (albo z plików `.tfw` / `.prj`), a gdy brakuje kodu EPSG, pozwala wybrać układ z listy.
* **Obsługiwane formaty wynikowe:** **MBTiles** (Locus Map, OsmAnd), **GeoPackage (`.gpkg`)** (QField, Mergin Maps), **KMZ** (Garmin Custom Maps, z opcją podziału na tomy po 100 kafli), **JNX** (Garmin BirdsEye), **SQLiteDB** (OsmAnd) oraz **OruxMaps**.
* **Parametry konwersji:** ustawisz tu zakres poziomów powiększeń (**powiększenie od–do**) i **jakość JPEG**.

{: .wskazowka }
Aby zapisać kafelkowany plik GeoTIFF z wewnętrznymi piramidami powiększeń (Cloud-Optimized GeoTIFF), wybierz w oknie [Eksport mapy]({{ '/pomoc/eksport/' | relative_url }}) format **Arkusz** i zaznacz opcję *piramidy w GeoTIFF*.

---

## Historyczne ortofotomapy (Geoportal)

**Gdzie:** menu *Narzędzia > Historyczne ortofotomapy (Geoportal)…*

![Okno Historyczne ortofotomapy (Geoportal)]({{ '/pomoc/obrazy/16-orto-archiwalne.png' | relative_url }}){: loading="lazy" width="898" height="670"}

*Rysunek 5. Okno Historyczne ortofotomapy (Geoportal) z listą roczników, podglądem i narzędziem porównywania lat.*

Narzędzie sprawdza w skorowidzu WFS GUGiK, z jakich lat dostępne są zdjęcia lotnicze dla wybranego obszaru, pozwala porównać wybrane roczniki na podglądzie i dodać je prosto do listy *Wybrane warstwy* w oknie głównym.

1. **Lista nalotów i pokrycie obszaru:** dla bardzo dużych zasięgów badanie ogranicza się do wycinka `20 × 20 km` wokół środka obszaru. Kolumna **Pokrycie** pokazuje, jaką część zaznaczonego prostokąta obejmują arkusze z danego roku (gdy pokrycie wynosi mniej niż 100%, usługa WMS-T uzupełnia braki najnowszym starszym zdjęciem). Zaznacz pola wyboru przy kilku latach, aby dodać całą serię do wybranych warstw (np. do porównania zmian przez zmianę krycia), albo zaznacz jeden wiersz i kliknij **Dodaj do wybranych warstw**.
2. **Podgląd i porównywanie lat (Przed / Po):** lista **Zakres** ustawia stałą skalę podglądu (*Cały obszar* z ramką zasięgu, `~300 m`, `~150 m`, `~75 m` albo *Natywny*), dzięki czemu przełączanie lat nie zmienia kadru i korzysta z pamięci podręcznej. Obraz możesz przesuwać lewym przyciskiem myszy i przybliżać przyciskami lupy (**100%**, **200%**, **400%**) lub kółkiem myszy; przycisk **100%** przywraca środek kadru. Kliknij **Przypnij do porównania**, aby utrwalić jeden rocznik, a po wybraniu drugiego przesuwaj suwak podziału (kurtynę) albo przytrzymaj prawy przycisk myszy na podglądzie, by chwilowo zobaczyć przypięty rok.
3. **Usługi WMS-T i układy współrzędnych:** zdjęcia standardowej rozdzielczości od 1995 r. korzystają z usługi `StandardResolutionTime` (układy PL-1992, PL-2000 oraz WGS84). Zdjęcia wysokiej rozdzielczości (5–10 cm) od 2012 r. korzystają z usługi `HighResolutionTime`, która działa wyłącznie w układach PL-1992 i WGS84 — przy innym układzie sesji program zaproponuje przełączenie na PL-1992.
4. **Archiwalia sprzed 1995 r., CIR i oryginalne pliki GeoTIFF:** starsze zdjęcia sprzed 1995 r. oraz obrazy w podczerwieni (CIR) nie są udostępniane w usługach WMS-T. Możesz wyświetlić i pobrać ich oryginalne arkusze przyciskiem **Linki GeoTIFF…**, a następnie przetworzyć je do mapy mobilnej [Konwerterem map GeoTIFF](#konwerter-map-geotiff) w menu *Eksport*.

---

## Profil wysokościowy trasy

**Gdzie:** menu *Narzędzia > Profil wysokościowy trasy (GPX, KML)…*

![Profil wysokościowy trasy z NMT LIDAR]({{ '/pomoc/obrazy/16-profil-nmt.png' | relative_url }}){: loading="lazy" width="562" height="405"}

*Rysunek 6. Profil wysokościowy trasy ze skaningu laserowego NMT LIDAR GUGiK.*

1. Przyciskiem **Wybierz…** wskaż plik trasy wycieczki (GPX, KML, KMZ lub warstwę liniową wektora GeoPackage `.gpkg`).
2. Kliknij **Pobierz wysokości z NMT**. Program łączy się z państwową usługą wysokościową NMT GUGiK (lotniczy skaning laserowy LIDAR) i pobiera rzeczywiste rzędne terenu dla każdego punktu trasy (dla obszaru Polski).
3. Wykres prezentuje profil podłużny terenu wraz z kluczowymi statystykami: wysokością minimalną i maksymalną, dystansem oraz sumą podejść i zejść.
4. Przycisk **Zapisz GPX z wysokościami…** tworzy plik GPX ze znacznikami `<ele>`. Jeśli brak danych NMT dla wszystkich punktów, zapis jest niedostępny; przy częściowym pokryciu program podaje liczbę punktów z wysokościami. Przerwy między odcinkami śladu GPX są zaznaczone na wykresie, a dystans i przewyższenia liczone w obrębie odcinków.

---

## Korekta obrazów w folderze

**Gdzie:** menu *Narzędzia > Korekta obrazów w folderze…* albo przycisk w oknie [Eksport do CAD](../cad/).

![Korekta i optymalizacja obrazów w folderze]({{ '/pomoc/obrazy/16-korekta-folderu.png' | relative_url }}){: loading="lazy" width="552" height="360"}

*Rysunek 7. Wsadowa korekta i optymalizacja kontrastu, gamma i wyostrzania dla całego katalogu obrazów.*

Narzędzie przetwarza wsadowo wszystkie pliki rastrowe (PNG, JPEG, TIFF) znajdujące się w wybranym folderze:
1. Wskaż folder źródłowy oraz docelowy (domyślnie podkatalog `korekta`),
2. Przyciskiem **Korekta obrazu…** wybierz dedykowany profil:
   * **Garmin MIP**: optymalizacja kontrastu i nasycenia pod ekrany transrefleksyjne,
   * **Wyostrzenie krawędzi**: filtr splotowy Laplaciana 3×3 podkreślający drogi, poziomice i napisy,
   * **Stare mapy i skany**: redukcja zażółceń papieru i podbicie czytelności tuszu,
   * **Rozjaśnienie lasów**: redukcja ciemnej zieleni utrudniającej odczyt warstwic,
   * **Podkład CAD / Skan CAD**: konwersja pod kątem czytelnego podkładu pod wektoryzację.
3. Opcja *Kopiuj pliki georeferencji* dba o to, by obok poprawionych obrazów znalazły się wszystkie towarzyszące pliki kalibracji (`.tfw`, `.jpgw`, `.pngw`, `.map`, `.prj`, `.tab`, `.kml`) oraz `conf.txt` sesji.

---

## Podgląd MIP (ekrany Garmin Memory-In-Pixel)

**Gdzie:** okno [Mikser warstw](../okno-glowne/#okno-mikser-warstw), [Eksport mapy](../eksport/) oraz [Szybki kreator mapy](#szybki-kreator-mapy).

![Podgląd MIP dla odbiorników Garmin]({{ '/pomoc/obrazy/10-podglad-mip.png' | relative_url }}){: loading="lazy" width="526" height="367"}

*Rysunek 8. Moduł podglądu post-processingu MIP z symulacją czytelności w ostrym świetle słonecznym.*

Ekrany transrefleksyjne Garmin Memory-In-Pixel (seria Fenix, Epix, Forerunner, Edge, GPSMAP, Montana) są dobrze czytelne w słońcu, lecz standardowe rastry komputerowe wyglądają na nich blado. Moduł MIP stosuje krzywą gamma, podbicie nasycenia barw oraz filtr wyostrzający krawędzie bez artefaktów na brzegach kafelków, poprawiając czytelność mapy w terenie.

---

## Kopiowanie mapy do odbiornika Garmin (USB)

**Gdzie:** menu *Eksport > Kopiuj mapę na Garmina (USB)…* oraz przycisk **Wyślij na telefon…** w oknie eksportu po wygenerowaniu `.jnx` lub `.kmz`.

Automatycznie skanuje podłączone do komputera napędy wymienne, wykrywa odbiorniki turystyczne Garmin pracujące w trybie pamięci masowej USB (oraz karty microSD) i jednym kliknięciem kopiuje wygenerowany plik `.kmz` lub `.jnx` bezpośrednio do właściwego folderu systemowego:
* pliki KMZ trafiają automatycznie do `Garmin/CustomMaps`,
* pliki JNX (BirdsEye) trafiają do `Garmin/BirdsEye`.

Gdy odbiornik pracuje w nowszym trybie MTP (widocznym w Windows jako odtwarzacz przenośny), program wyświetla czytelną instrukcję, jak przełączyć urządzenie w tryb pamięci masowej (*Konfiguracja > System > Interfejs > Garmin Spanning / Pamięć masowa*).

---

## Usunięte narzędzia

W ramach porządkowania architektury programu w nowszych wersjach usunięto przestarzałe narzędzia, których funkcje przejęły nowocześniejsze moduły:
* **Usuwanie pustych segmentów**: silnik pobierania automatycznie wykrywa i ponawia białe segmenty, eksport pomija puste kafle, a korytarz trasy nie generuje segmentów poza pasem. Dawne narzędzie kasowało pliki po rozmiarze, co mogło uszkodzić jasne mapy ewidencyjne.
* **Nakładanie dwóch map PNG na siebie**: zastąpione wielowarstwową kompozycją w oknie głównym oraz obsługą nakładek w oknie eksportu.
* **Osobny tryb TrekBuddy w Ustawieniach**: paczki `.tar` generuje teraz bezpośrednio uniwersalne okno eksportu mapy.

---

➡️ **Kolejny krok:** [Katalog zbiorów map dostarczanych z programem →](../zbiory-map/)

*Zobacz też: [Błędy pobierania](../pobieranie/bledy/) · [Nakładki i łączenie warstw](../eksport/nakladki/) · [Sesje pobierania](../sesje/)*
