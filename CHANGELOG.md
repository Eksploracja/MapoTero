# Historia zmian (CHANGELOG)

Pełna lista zmian w kolejnych wydaniach programu **MapoTero**.

## 3.21 (2026-12-23)

* **Katalog warstw — Ulubione, Ostatnie i diagnostyka warstwy:**
  * Widoki **Ulubione** (`★`) i **Ostatnie** (`◷`) w nagłówku katalogu warstw oraz menu kontekstowe (`Shift+F10`) z porządkowaniem ulubionych i zarządzaniem historią (bezpieczne także przy dwóch równolegle uruchomionych kopiach programu).
  * Okno **Sprawdź działanie warstwy…** z miniaturą próbki i bezpiecznym raportem diagnostycznym.
  * Wskazywanie kolejnego kroku w pustej sesji: wyróżnienie nagłówka *Katalog warstw*, a po wyborze warstwy przycisku *Zaznacz obszar*.
* **Rysowanie i edycja obszarów na mapie:**
  * Rysowanie i edycja własnych obrysów: wielobok (także wieloczęściowy i z wykluczeniami/otworami), ręczny korytarz, koło oraz bufory wokół punktów GPX, zapisywane w `obszar.json` i w *Moich obszarach*.
  * Podgląd wczytanego poligonu podaje pełne nazwy układów współrzędnych (np. `PL-1992 (EPSG:2180)`), ostrzeżenie o geometrii sesji pojawia się także przy starcie programu, a wznawianie sesji wzdłuż trasy i eksport z poligonem w układzie metrowym działają poprawnie.
* **Biblioteka map „Moje mapy” i zarządzanie miejscem na dysku:**
  * Nowe okno **Narzędzia → Moje mapy… / Miejsce na dysku…** z lokalnym indeksem sesji, MBTiles i GeoTIFF, dwustronnymi powiązaniami eksportów z sesjami, zarządzaniem folderami i odczytem w tle.
  * Interaktywna **Mapa zasięgów** ze współdzielonymi filtrami, przełącznikiem rodzaju, legendą kolorów, wyborem nakładających się map po kliknięciu, otwieraniem dwuklikiem i opcjonalnym podkładem OpenStreetMap.
  * Zakładka **Miejsce na dysku** z wyborem woluminu, czytelnymi nazwami buforów, kontrolowanym zwalnianiem miejsca oraz ochroną kafli trwającego pobierania.
* **Kolejka zadań i serie map:**
  * Okna **Sesja pobierania → Kolejka zadań…** i **Przygotuj serię map…** z możliwością wstrzymania i wznowienia po restarcie programu, ochroną przed drugą kopią programu i eksportem innej mapy oraz obsługą parametru `--nadpisz` w serii z wiersza poleceń (`--seria`).
  * Przycisk **Do kolejki…** w oknie *Eksport mapy* zapisuje pełne ustawienia eksportu: format arkusza, tomy KMZ, georeferencję, białe tło, siatkę kilometrową i heksagonalną, opis mapy, ślad oraz nakładki wektorowe i nakładki z innych sesji; kolejka pozwala też zapisać tę samą mapę w kilku formatach arkusza.
  * Wygodniejsza obsługa listy zadań (przyciski *Edytuj…*, *Wyżej*, *Niżej*, *Wznów / ponów*, *Usuń z listy*, edycja dwuklikiem, potwierdzenie przed każdym usunięciem) oraz domyślne zaznaczenie tylko bieżącej kompozycji w oknie *Przygotuj serię map*.
* **Georeferencyjny PDF (GeoPDF ISO 32000) i nakładki wektorowe:**
  * Eksport georeferencyjnego PDF (GeoPDF ISO 32000) dla Avenza Maps i QGIS – w *Atlasie PDF* oraz jako pojedynczy arkusz w *Eksporcie mapy*.
  * Wypalanie własnych nakładek wektorowych (GPX w tym ślady `gx:Track`, KML, KMZ, GeoJSON z ostrzeżeniem o wątpliwym położeniu/układzie, GeoPackage z poprawnymi datami, punkty POI, ślady, poligony/działki z etykietami i notatki) na wszystkie formaty map i w Atlasie PDF.
* **Spójny wygląd okien, pomoc (`F1`) i usprawnienia kreatora:**
  * Ujednolicony wygląd wszystkich okien narzędzi (ikona programu, przyciski, kolory błędów, ostrzeżeń i potwierdzeń, m.in. czytelniejszy komunikat o niewykrytym odbiorniku Garmin), pełny podgląd stylu nakładek oraz lepsza obsługa niskich ekranów w oknach eksportu, kolejki i serii map.
  * Przycisk **Pomoc** i obsługa klawisza `F1` we wszystkich nowych oknach, zaktualizowana instrukcja wbudowana oraz podręcznik online (46 stron, nowe zrzuty ekranu).
  * Szybki kreator mapy pokazuje nazwy warstw z katalogu zamiast nazw technicznych, ostrzega przed pustym podglądem, synchronizuje suwak krycia z mikserem i używa 70% domyślnego krycia zabytków w stylu *Zabytki i archeologia (NID)*; mikser warstw ma podpisane kolumny, spójny wygląd z oknem głównym i ostrzeżenie o zasłoniętej warstwie.
  * Poprawki m.in. drzewa warstw po „Nowej sesji”, listy podpowiedzi w wyszukiwarce miejsc, usuwania ukrytych folderów roboczych przy kolejnym eksporcie oraz ręczny audyt okien z raportami w GitHub Actions.
* **Nowszy SQLite, prostsza deinstalacja i bezpieczniejszy proces wydania:**
  * Nowszy silnik SQLite (3.46.1) do otwierania map MBTiles, GeoPackage i SQLiteDB oraz usunięcie nieużywanego `sni.dll` z paczki.
  * Bufor kafli mapy bazowej przeniesiony do `%LocalAppData%\MapoTero` (zamiast wspólnego `%LocalAppData%\GMap.NET`), co upraszcza deinstalację; zaktualizowana polityka prywatności i instrukcja deinstalacji pod wniosek SignPath.
  * Bezpieczniejszy proces wydania w GitHub Actions: rozdzielone zadania kompilacji i publikacji, pliki blokady NuGet (`packages.lock.json`), poświadczenie pochodzenia (build provenance) oraz zwięzły opis wydania z pełną historią w `CHANGELOG.md`.
* **Stabilność i testy:** ponad 1800 testów automatycznych (.NET 10 x64), w tym testy okien uruchamiane na izolowanym ukrytym pulpicie.

## 3.20 (2026-12-11)

* **Nowe okno powitalne („Jak chcesz zacząć?”):** czytelne karty wyboru między *Szybkim kreatorem mapy* (zalecanym) a *Oknem głównym (trybem zaawansowanym)* przy pierwszym uruchomieniu oraz w menu *Pomoc → Sposób pracy przy starcie…*.
* **Ponawianie pustych warstw:** automatyczne wykrywanie i ponawianie pustego podkładu lub cieniowania z serwerów WMS (np. skany map topograficznych 1:10 000 z 1965 r.) w trzech rundach z rosnącą przerwą (domyślnie 30 s, 2 min i 5 min), ponowne składanie przy wznowieniu sesji oraz raport z opcją „Ponów jeszcze raz” albo „Scal mimo to” przed eksportem.
* **Kontrola widoczności warstw w mikserze i dobór cieniowania:** pomiar na próbce podglądu wykrywający warstwy całkowicie zasłonięte lub tryby mieszania bez efektu, ulepszone „Ułóż automatycznie” bez nadpisywania ręcznych ustawień, automatyczny dobór łagodniejszego cieniowania (*Mnożenie* 70%) na jasnych mapach z przewagą białego papieru oraz poprawny podgląd najniższej warstwy w trybach *Ekran* i *Jaśniej*.
* **Podgląd zapisanych map MBTiles offline:** wbudowana przeglądarka zapisanych plików `.mbtiles` (przesuwanie, zmiana powiększenia kółkiem, wybór poziomu `z`), dostępna bezpośrednio po zapisie oraz w menu *Eksport → Podgląd pliku MBTiles…*.
* **Usprawnienia Szybkiego kreatora mapy (`Ctrl+K`):** skrócone, czytelne opisy stylów na liście z pełnym składem i skalami w podpowiedzi po najechaniu, automatyczny dobór najniższego powiększenia do rozmiaru obszaru, niezależne przełączniki tras rowerowych i MTB w stylu *Rower i MTB*, lżejsze cieniowanie w stylach pieszym i górskim, pełne skale map topograficznych, poprawny zapis krycia cieniowania we własnych stylach oraz informacja o skalach bez podkładu historycznego.
* **Wygodniejszy eksport, pobieranie i dodawanie serwerów:**
  * Dwie zakładki w oknie dodawania serwera (*Katalog usług publicznych* i *Własny adres URL* z automatycznym wykryciem linku w schowku).
  * Pobieranie obszaru z poligonu (KML, GeoJSON, GPKG) pobiera wyłącznie segmenty przecinające poligon.
  * Ochrona przed pomyłkami i blokowaniem okna: pytanie przed bardzo dużym pobieraniem (ponad 20 000 segmentów), walidacja wpisanych współrzędnych zasięgu, start bardzo dużego pobierania w tle bez zawieszania okna głównego oraz pytanie przed zamknięciem okna korekty folderu w trakcie pracy.
  * Podpowiadanie ostatniego zapisanego pliku w oknach transferu Wi-Fi i Garmin USB (w tym wybór tomu przy mapach wielotomowych oraz wskazówka o VPN), kopiowanie i wklejanie zestawów z archiwalną ortofotomapą WMS-T, wczytywanie starszych sesji `conf.txt` bez adresu serwera oraz czytelniejsze komunikaty po polsku.
* **Bezpieczeństwo, prywatność i przejrzystość wydań:** usunięto automatyczne sprawdzanie aktualizacji w tle (brak połączeń sieciowych bez działania użytkownika), dodano dokumentację [Code signing policy](CODE_SIGNING_POLICY.md), [Security policy](SECURITY.md) i [Third-party notices](THIRD_PARTY_NOTICES.md), ujednolicono metadane pliku `MapoTero.exe` (`ProductName = MapoTero`) oraz zaktualizowano środowisko budowania w GitHub Actions.
* **Stabilność i testy:** ponad 1620 testów automatycznych (.NET 10 x64), w tym testy okien uruchamiane na izolowanym ukrytym pulpicie.

## 3.19 (2026-12-04)

* **Szybki kreator map (`Ctrl+K`):** prowadzi w 4 krokach przez wybór urządzenia (smartfon, Garmin, wydruk, GIS, projekt CAD), zaznaczenie obszaru na mapie OpenStreetMap, wybór gotowego lub własnego stylu z podglądem na żywo i zapis gotowego pliku. Automatycznie tworzy mapy wieloskalowe (MBTiles, GeoPackage, SQLiteDB, JNX), pozwala dodać ortofotomapę przy dużym zbliżeniu oraz szacuje rozmiar pliku i czas pobierania.
* **Atlas PDF:** wielostronicowe arkusze A4 do druku dla zaznaczonego obszaru lub korytarza trasy GPX/GeoPackage (z obrotem stron wzdłuż trasy). Zawiera podgląd skorowidza i poszczególnych stron, wybór skali, podziałkę liniową, siatkę UTM lub PL-1992, zakładki na łączeniach oraz nakładanie dodatkowych warstw z innych sesji.
* **Siatka współrzędnych i siatka heksagonalna:** nakładanie wektorowej siatki współrzędnych (PL-1992, PL-2000 auto/strefy 5–8, UTM auto/strefy 33N–35N, WGS84 stopnie/minuty) oraz numerowanej siatki heksagonalnej w Eksporcie mapy (Arkusz i KMZ), Atlasie PDF, Szybkim kreatorze mapy oraz CLI (`--siatka-km`, `--siatka-heks`). Konfiguracja z podglądem na żywo (krok/rozstaw, kolor, grubość, krycie, tryb mieszania), wybór stylu ramki (cienka linia lub topograficzna *Zebra*), biały margines (300 DPI) i opcjonalna stopka redakcyjna z tytułem, skalą i podziałką liniową.
* **Historyczne ortofotomapy (Geoportal):** sprawdzanie w skorowidzu WFS GUGiK dostępnych roczników zdjęć lotniczych dla wybranego terenu, podgląd pokrycia i wycinków z usług WMS-T (z porównaniem przed/po) oraz dodawanie wybranych lat do listy warstw lub pobieranie starszych arkuszy (sprzed 1995 r. i CIR) jako GeoTIFF.
* **Transfer map na telefon przez Wi-Fi (kod QR) i zapis USB na Garmin:** bezpośrednie przesyłanie gotowych plików (`.mbtiles`, `.gpkg`, `.tif`, `.kmz`, `.sqlitedb`, `.tar`) przez lokalną sieć Wi-Fi po zeskanowaniu kodu QR, bez kabla i chmury. Dla odbiorników Garmin program wykrywa urządzenie lub kartę microSD i zapisuje mapy wprost do `Garmin/CustomMaps` lub `Garmin/BirdsEye`.
* **OGC GeoPackage (`.gpkg`) i Cloud-Optimized GeoTIFF:** eksport kafelków rastrowych do standardu OGC GeoPackage 1.3 (QField, Mergin Maps, QGIS, Locus Map, OruxMaps) oraz wczytywanie poligonów i tras z plików `.gpkg` jako obszaru pobierania. Arkusze GeoTIFF zapisywane są w formacie kafelkowanym (256×256) z wewnętrzną piramidą pomniejszeń, co przyspiesza otwieranie dużych map w GIS, CAD i Avenza Maps.
* **Nowy układ okna głównego, eksportu i narzędzi:**
  * Pasek wyszukiwania miejsc, adresów, działek ULDK i współrzędnych (`Ctrl+F`) nad mapą, zapisane zasięgi *Moje obszary* oraz podgląd brakujących lub problematycznych segmentów na mapie po zakończeniu pobierania.
  * Scalanie segmentów zintegrowane w oknie *Eksport mapy* (format *Arkusz*), wybór pliku wynikowego z zapamiętywaniem formatu, łączenie sesji w wieloskalowe MBTiles/GeoPackage oraz wspólny konwerter gotowych map z dysku (OziExplorer `.map` i GeoTIFF `.tif`).
  * Tryb mieszania *7 Rzeźba terenu* dla cieniowania LiDAR, który nie przyciemnia płaskich obszarów, tryb *8 Tylko w lukach* (pobieranie warstwy uzupełniającej wyłącznie dla segmentów z lukami w warstwie nad nią) oraz powiadomienia o nowszych wydaniach na pasku stanu.
  * Obsługa kafli XYZ, TMS i WMTS w formacie WebP (pobieranie i podgląd w kreatorze serwerów; wymaga systemowego dodatku *Rozszerzenia obrazów WebP*).
* **Internetowa galeria warstw i nowe zbiory Lasów Państwowych:** w [Galerii warstw online](https://eksploracja.github.io/MapoTero/pomoc/galeria-warstw/) dodano podgląd zasięgu przestrzennego każdej warstwy na mapie wektorowej, plakietki terytorialne oraz rozwijaną sekcję *Adres usługi źródłowej* z możliwością skopiowania adresu WMS/WMTS/XYZ i otwarcia dokumentu GetCapabilities. Baza warstw została rozbudowana o 7 nowych zbiorów WMS z Banku Danych o Lasach (m.in. strefy *Zanocuj w lesie*, wiaty, dojazdy pożarowe, drzewostany, siedliska i obwody łowieckie).
* **Stabilność i jakość:** ponad 1560 testów automatycznych (.NET 10 x64), obsługa polskich znaków w ścieżkach przy dowolnych ustawieniach regionalnych Windows i bezpieczne przenoszenie usuwanych plików sesji do Kosza.

## 3.18

* **Wyszukiwarka miejscowości, adresów i działek ULDK (`Ctrl+F`, `Ctrl+D`):** szukanie po adresie, kodzie TERYT lub nazwie obrębu i numerze działki, z obrysem działki na mapie i automatyczną siatką pobierania z buforem.
* **Podgląd zestawu warstw na żywo:** miniatura wybranych warstw z lupą w prawym dolnym rogu okna głównego, pokazująca krycie i mieszanie warstw przed pobieraniem.
* **Korekta obrazu i profile Garmin MIP:** poprawa kontrastu, nasycenia i ostrości z podglądem na żywo dla ekranów Garmin MIP, gotowe profile korekty oraz narzędzie do zbiorczej korekty obrazów w folderze.
* **Konwerter map OziExplorer (`.map` na JNX, KMZ i MBTiles):** konwersja pojedynczych plików i całych folderów (także przez przeciągnięcie na okno programu) z korektą historycznych układów współrzędnych.
* **Profil wysokościowy trasy (NMT LiDAR):** wykres wysokości i suma podejść dla śladu GPX w oknie korytarza oraz zapis pliku GPX z uzupełnionymi wysokościami.
* **Bezpośredni eksport do GeoTIFF:** zapis mapy wprost do GeoTIFF (dla Avenza Maps, QField, GIS i CAD) z georeferencją.
* **Automatyczne dzielenie dużych map KMZ na tomy:** podział map przekraczających limit 100 kafli Garmin na kolejne pliki bez obniżania rozdzielczości.
* **Wygoda i niezawodność:** podręczna pomoc (`F1`) w oknach narzędzi, przycisk *Nowa sesja* oraz wykrywanie i ponawianie pustych białych segmentów zwracanych przez serwery WMS.

## 3.17 (2026-11-12)

* **Kreator dodawania serwerów – wbudowany katalog gotowych usług publicznych i rejestr EZiUDP:**
  * Okno kreatora otwiera się od razu na katalogu z listą ponad 100 sprawdzonych usług dodatkowych bez uciążliwych skorowidzów (m.in. archiwalne ortofotomapy GUGiK, BDOT10k/BDOO/TOPO, NMT cieniowanie i hipsometria, K-GESUT, osnowy podstawowe i specjalne, INSPIRE, hydrografia i zagrożenie powodziowe PGW Wody Polskie, osuwiska SOPO, jaskinie, złoża MIDAS i geologia PIG-PIB, mapy hałasu i pożary lasów Ekoportalu, IMGW, GUS oraz kafelki XYZ z katalogu NextGIS QMS: ESRI, Sentinel-2 2024, OpenTopoMap, CyclOSM, Freemap.sk).
  * Bezpośredni dostęp online do oficjalnego wykazu Geoportal.gov.pl oraz rejestru EZiUDP z wyszukiwarką usług powiatowych i gminnych po nazwie lub kodzie TERYT.
  * Opcja wpisania własnego adresu URL serwera WMS/WMTS/XYZ (przycisk pod listą lub wklejenie linku w polu wyszukiwania) oraz możliwość powrotu z podglądu warstw do katalogu.
  * Warstwy zapisane kreatorem zachowują w grupie *Dodane serwery* i na liście wybranych warstw swoje czytelne nazwy.
* **Obsługa kafelków XYZ / TMS:**
  * Bezpośrednie pobieranie map z serwerów kafli `{z}/{x}/{y}` i TMS (`{-y}`), w tym wbudowane zbiory *OSMapa.pl*, *UMP-pcPL* i przezroczyste nakładki szlaków turystycznych *Waymarked Trails* (piesze, rowerowe, MTB, konne, rolkowe, narciarskie).
  * Rozpoznawanie szablonów `{z}/{x}/{y}`, parametrów `{quadkey}` i `{r}`, metadanych TileJSON oraz specyfikacji `tilemapresource.xml`.
  * Podkład dodany po nakładce automatycznie trafia na spód stosu warstw, a pobieranie samych nakładek w pełni obsługuje przezroczyste tło PNG.
  * Ostrzeżenie przed pobieraniem obszaru leżącego w całości poza zasięgiem mapy, inteligentne zastępowanie brakujących kafli (HTTP 404) powiększonym fragmentem z niższego poziomu powiększenia oraz natychmiastowe zatrzymanie z podpowiedzią przy odmowie dostępu (HTTP 403).
* **Drzewo warstw w grupach tematycznych i wyszukiwarka:**
  * Zbiory map z folderu `warstwy` pogrupowane w czytelnym drzewie według definicji w `warstwy/katalog.txt`.
  * Szybka wyszukiwarka warstw i grup tematycznych w panelu map (niewrażliwa na wielkość liter i polskie znaki diakrytyczne).
* **Nowy panel wybranych warstw i zaawansowana kompozycja:**
  * Warstwy z różnych serwerów WMS i WMTS można łączyć w jedną kompozycję („kanapkę”) – wybór kolejnej warstwy nie czyści już wcześniej zaznaczonych.
  * Nowe okno *Warstwy – zaawansowane* z suwakami krycia (0–100%), zmianą kolejności warstw, licznikiem zapytań i podglądem na żywo.
  * Automatyczne dobieranie rozmiaru piksela według najdokładniejszej z wybranych warstw.
  * Możliwość przeciągania myszą paska bocznego w celu poszerzenia panelu danych i wygodnego czytania długich nazw warstw.
* **Bezpieczeństwo danych i ułatwienia sesji:**
  * Przycisk *Usuń pobrane* przenosi pliki do systemowego Kosza (zamiast bezpowrotnego kasowania) i dotyczy wyłącznie aktywnej sesji.
  * Żółta ikona folderu otwiera bezpośrednio folder bieżącej sesji.
  * Program ostrzega przed utratą przezroczystości w formacie JPEG przy warstwach o kryciu < 100% lub nakładkach i proponuje automatyczne przełączenie na format PNG.
  * Ochrona programów CAD przed zawieszeniem – ostrzeżenie i potwierdzenie przy próbie wygenerowania skryptu z ponad 1000 pojedynczych rastrów.
  * Diagnostyka WMS – czytelne wychwytywanie i raportowanie błędów serwera dotyczących nieobsługiwanego układu współrzędnych (CRS/SRS).
* **Pełna dokumentacja i pomoc online:**
  * 39 rozdziałów instrukcji obsługi w serwisie GitHub Pages z nowoczesnym motywem Just the Docs, ilustracjami, tabelami parametrów i wyszukiwarką pod adresem [eksploracja.github.io/MapoTero/pomoc/](https://eksploracja.github.io/MapoTero/pomoc/).
* **Testy jednostkowe:** 731 testów zakończonych sukcesem.

## 3.16 (2026-11-09)

* **Eksport do CAD** (menu *Narzędzia > Eksport do CAD*):
  * Rysunek DXF (R2000) z odnośnikami do rastrów na właściwych współrzędnych - segmenty sesji albo scalony arkusz (world file lub GeoTIFF); obrys, siatka i numery segmentów, trasa korytarza i opis mapy na warstwach `MAPOTERO_...`; ścieżki względne do rastrów.
  * Skrypt SCR dla AutoCAD, AutoCAD LT, BricsCAD i ZWCAD (polecenie `SCRIPT`) wstawiający mapę do otwartego rysunku pod istniejące obiekty, jako jedna operacja cofania.
  * Program LISP (polecenie `APPLOAD`; AutoCAD, BricsCAD, ZWCAD, AutoCAD LT od wersji 2024) - wstawia też numery segmentów i opis, nie zmienia układu UCS i przywraca ustawienia rysunku także po Esc.
  * Obrys samego zaznaczenia, gdy jest mniejsze od siatki; przycisk *scal teraz...* (złączenie segmentów w arkusz z plikiem world file) i *otwórz folder*; zapamiętywanie opcji eksportu.
* **Ochrona serwerów map przed przeciążeniem:**
  * Łączna liczba jednoczesnych zapytań do jednego serwera nie przekracza liczby wątków z ustawień - także przy pobieraniu kafli WMTS, które wysyłało dotąd do 4 zapytań na wątek.
  * Po odpowiedzi HTTP 429, 502, 503, 504 albo serii przekroczeń czasu program robi przerwę w zapytaniach do serwera (z uwzględnieniem nagłówka `Retry-After`) i zmniejsza liczbę jednoczesnych zapytań o połowę, a po udanych odpowiedziach stopniowo ją przywraca; informuje o tym w oknie programu.
  * Oczekiwanie w kolejce nie wlicza się do limitu czasu odpowiedzi serwera; przerwanie pobierania zatrzymuje też zapytania czekające w kolejce.
* **.NET 10:** program wymaga środowiska .NET Desktop Runtime 10 (x64) - wsparcie .NET 8 kończy się 10.11.2026. Z programu usunięto nieużywany klient MS SQL ze znanymi lukami bezpieczeństwa.
* **Obsługa awarii:** opis nieoczekiwanego błędu (wersja programu, system, stos wywołań) zapisywany jest w pliku `awarie.log` w folderze danych programu; okno komunikatu podaje adres zgłoszeń i pozwala kontynuować pracę.
* **Poprawki:** położenie arkuszy GeoTIFF zapisanych jako *PixelIsPoint* (przesunięcie o pół piksela).
* **Testy jednostkowe:** 638 testów zakończonych sukcesem.

## 3.15 (2026-10-23)

* **Kreator dodawania serwerów WMS i WMTS** (menu *Narzędzia* lub przycisk `[+]` przy liście map): analiza dokumentu `GetCapabilities` (WMS 1.3.0, WMS 1.1.1, WMTS 1.0.0), drzewo warstw z wyszukiwarką, zalecany rozmiar piksela ze skali minimalnej, sprawdzenie obsługiwanych układów, podgląd próbnego kafla i zapis nowego zbioru map do folderu `warstwy`; ponawianie chwilowych błędów HTTP i poprawne polskie znaki w dokumentach ISO-8859-2.
* **Siatka segmentów na mapie i zmiana zasięgu uchwytami:**
  * Po zaznaczeniu obszaru prawym przyciskiem myszy na mapie rysowana jest siatka segmentów (opcję można wyłączyć w ustawieniach).
  * Uchwyty w narożnikach i na środkach boków przesuwają krawędzie o pełne segmenty, uchwyt w środku przesuwa całą siatkę; Esc przywraca poprzedni zasięg.
* **Wielowarstwowy i wieloskalowy MBTiles** (menu *Narzędzia*): kompilacja kilku pobranych sesji do jednego pliku MBTiles - każda warstwa widoczna w wybranym zakresie powiększeń (np. z daleka topo 1:100k, w zbliżeniu topo 1:10k, najbliżej ortofotomapa) albo nałożona na inne z kryciem, trybem mieszania i odcieniami szarości; podgląd poziomu powiększenia i wbudowana pomoc.
* **Bezpieczniejsze pobieranie:**
  * W trakcie pobierania nie można zmienić warstw, dodać serwera, wczytać innej sesji, scalać ani nakładać map.
  * Błąd jednego segmentu (np. zapisu georeferencji) nie przerywa całego pobierania; obsługa obszarów do 10 mln segmentów, usuwanie starych plików `.tmp`.
  * Szybkie wyznaczanie korytarza trasy także przy małym segmencie.
  * Pobieranie innego obszaru do folderu z segmentami innej sesji proponuje nowy podfolder; przedrostek nazw segmentów nie może zawierać znaków niedozwolonych w nazwach plików.
* **Poprawki:**
  * Opcja *pobieraj tylko segmenty o numerze wyższym niż ostatni pobrany* działa zgodnie z opisem.
  * Scalanie zachowuje przezroczystość w PNG i GeoTIFF bezstratnym i ogranicza zużycie pamięci; poprawny plik `.wld` dla układu WGS84.
  * Usuwanie pustych segmentów z potwierdzeniem, do Kosza, z informacją o wyniku.
  * Zapamiętywanie opcji widoku okna głównego oraz przedrostka, formatu i przezroczystości nowej sesji; warstwy sesji z `conf.txt` nie znikają po ponownym uruchomieniu.
  * Eksport: średnik w ścieżce, stare pliki `-wal`; domyślny limit czasu odpowiedzi serwera 120 s.
* **Zbiory map:** zbiór *ortofotomapa* korzysta z usługi Geoportalu HighResolution, adresy zbiorów map z protokołem https.
* **Jeden plik programu:** program to pojedynczy plik `MapoTero.exe`, obok którego leży folder `warstwy`.
* **Testy jednostkowe:** 593 testy zakończone sukcesem.

## 3.14 (2026-10-20)

* **Obszar pobierania wzdłuż trasy (korytarz GPX/KML/KMZ):**
  * Nowa funkcja w menu *Sesja pobierania*: po wczytaniu pliku śladu (GPX, KML lub KMZ z Mapy.com, Komoot, Locus Map itp.) i zdefiniowaniu szerokości bufora, program pobiera wyłącznie segmenty przecinające korytarz trasy zamiast całego prostokąta otaczającego.
  * Wielokrotna oszczędność transferu i czasu przy trasach krętych lub ukośnych.
  * Wizualizacja trasy i wybranych segmentów korytarza bezpośrednio na mapie.
  * Zapis definicji korytarza w pliku sesji `korytarz.txt` i jego automatyczne wznawianie.
* **Przezroczyste nakładki i przezroczystość tła:**
  * Nowa opcja *przezroczyste tło* w ustawieniach (parametr `TRANSPARENT=TRUE` zapytań WMS dla formatów PNG/GIF).
  * Opcja *nakładka* w oknie eksportu (kafle PNG, typ `overlay` w MBTiles).
  * Opcja automatycznej zamiany jednolitego białego tła na przezroczyste dla serwerów WMS nieobsługujących kanału alfa.
* **Łączenie warstw podczas eksportu:**
  * Możliwość nakładania na eksportowaną mapę dodatkowych warstw z innych folderów sesji (np. cieniowanie rzeźby terenu lub granice działek nałożone na ortofotomapę) z płynną regulacją przezroczystości/krycia – także dla sesji pobranych w różnych układach współrzędnych.
* **Nowe formaty eksportu map mobilnych:**
  * **SQLiteDB:** format bazodanowy kafli RMaps (kompatybilny z aplikacjami Locus Map oraz OsmAnd).
  * **OruxMaps:** eksport do natywnego formatu offline OruxMaps (folder z bazą `OruxMapsImages.db` i plikiem kalibracji `.otrk2.xml`).
  * Automatyczne ustawianie flagi tylko do odczytu dla bezpiecznego otwierania baz kafli.
* **Rozmiar i opis mapy:**
  * Szacowanie wielkości wynikowego pliku mapy przed rozpoczęciem eksportu (próbne pobranie kafli) i dobór maksymalnego poziomu powiększenia mieszczącego się w zadanym limicie MB.
  * Zapis daty pobrania sesji i źródła danych w `conf.txt` oraz metadanych eksportu (nazwa, opis, atrybucja w MBTiles/KMZ).
  * Opcja *odśwież mapę*: ponowne pobranie wszystkich segmentów sesji z bezpiecznym zastąpieniem plików dopiero po pomyślnym pobraniu nowych.
* **Usprawnienia interfejsu (WinForms):**
  * Okno główne o zmiennym rozmiarze z automatycznym dopasowaniem do wysokości ekranu (rozciągana lista warstw WMS z przewijanym panelem).
  * Przywrócenie klasycznej czcionki Microsoft Sans Serif 8,25 pt (.NET Framework) dla maksymalnej czytelności na każdym ekranie.
  * Automatyczne oddalanie podglądu mapy do zasięgu siatki, gdy znaczniki narożników wykraczają poza okno.
* **Testy jednostkowe:** 507 testów jednostkowych zakończonych sukcesem.

## 3.13 (2026-10-08)

* **Wydajność scalania segmentów:** eliminacja wielokrotnego odczytu i dekodowania plików kafli z dysku poprzez buforowanie wiersza segmentów w pamięci RAM; wielokrotne przyspieszenie łączenia arkuszy.
* **Eksport MBTiles:** naprawa powiązania transakcji SQLite z zapytaniami (rozwiązanie wyjątku `InvalidOperationException`), jednorazowa alokacja parametrów SQL, włączenie trybów `PRAGMA synchronous = OFF` oraz `WAL` dla szybkiego zapisu, buforowanie kodeka JPEG.
* **Odporność pobierania:** naprawa wznawiania sesji – brakujące segmenty są identyfikowane na podstawie fizycznego istnienia plików na dysku (brak pomijania kafli w przypadku restartu lub błędów sieci); atomowe przenoszenie plików tymczasowych.
* **Izolacja współbieżności WMTS:** token anulowania nie wpływa na współdzielone pobierania kafli w pamięci podręcznej.
* **Zarządzanie pamięcią i zasobami natywnymi:**
  * Eliminacja wycieków uchwytów plików KMZ (`FileStream`) w bloku `Try...Finally`.
  * Bezpieczne zamykanie i zwalnianie biblioteki LibTiff w eksporcie GeoTIFF.
  * Obsługa paletowych obrazów PNG (8-bit) przed nałożeniem przezroczystości `MakeTransparent`.
  * Poprawne zwalnianie zasobów GDI+ dla znaczników `GMarkerGoogle` przy odświeżaniu mapy i zamykaniu okna.
* **Stabilność interfejsu (WinForms):** zabezpieczenie asynchronicznych operacji w oknach scalania i eksportu przed `ObjectDisposedException` przy zamknięciu okna w trakcie pracy w tle.
* **Narzędzia i UI:**
  * Dokładne porównywanie rozmiaru plików w bajtach w oknie usuwania pustych segmentów (rozwiązanie problemu zaokrąglania przy ułamkowych progach kB) oraz eliminacja obciążenia UI przez buforowanie listy plików w RAM.
  * Nowe okno ustawień programu: bezpieczne stosowanie zmian przyciskiem OK, walidowane pola liczbowe, listy wyboru, ochrona przed utratą boku segmentu w trybie TrekBuddy.
  * Otwieranie forum pomocy w domyślnej przeglądarce internetowej systemu z protokołem HTTPS (zamiast przestarzałego silnika IE Trident).
* **Aktualizacja zbiorów map:** dodanie nowych warstw WMTS (m.in. BDOT10k, ortofotomapa wysokiej rozdzielczości, TrueOrtho) oraz uporządkowanie nieaktywnych źródeł w katalogu `_archiwalne`.
* **Testy jednostkowe:** 482 testy zakończone sukcesem.

## 3.12 (2026-10-07)

* Przejście na platformę .NET 8 (program 64-bitowy) i aktualizacja bibliotek zależnych (GMap.NET, SQLite); automatyczna kompilacja i testy w GitHub Actions.
* Pobieranie z usług WMTS: wystarczy podać w pliku zbioru map adres usługi WMTS (przykład: zbiór *ortofotomapa_WMTS*); program sam wybiera poziom kafli odpowiadający rozmiarowi piksela, a segmenty składa z kafli i w razie potrzeby przelicza do wybranego układu.
* Wybór układu współrzędnych segmentów: PL-1992, PL-2000 (strefy 5–8), UTM 33N–35N, WGS84 — współrzędne obszaru i rozmiar piksela przeliczane są przy zmianie układu, a pliki georeferencji zapisywane w wybranym układzie.
* Wbudowane scalanie segmentów do GeoTIFF (także BigTIFF, kompresja Deflate lub JPEG), JPEG i PNG — zamiast zewnętrznego programu NoToCONS; arkusz zapisywany jest strumieniowo, więc jego wielkość nie jest ograniczona pamięcią RAM.
* Eksport mapy (menu *Narzędzia > Eksport mapy*, `Ctrl+E`) do KMZ dla odbiorników Garmin (kafle do 1024 px, limit liczby kafli), KMZ dla Locus Map / OruxMaps i MBTiles z piramidą poziomów powiększenia.
* Kilka segmentów pobieranych jednocześnie (liczba wątków w ustawieniach), przerywanie pobierania w dowolnej chwili, okno programu nie zamraża się podczas pobierania i scalania.
* Parametr `SERVICE=WMS` dodawany do zapytań (wymagany przez serwery MapServer i GeoServer), kolejność osi w zapytaniach WMS 1.3.0 zgodna z definicją układu, a opcja zamiany X i Y dotyczy tylko zapytania — nie zamienia współrzędnych zapisywanych w plikach georeferencji.
* Domyślny podkład mapy OpenStreetMap, ostre wyświetlanie okien na ekranach o dużej rozdzielczości (skalowanie DPI).
* Przeliczenia współrzędnych w jednej, dokładnej implementacji (szereg Krügera, zgodność z biblioteką PROJ do 1 mm) i testy jednostkowe biblioteki `MapoTero.Core`.
* Uporządkowanie struktury projektu i usunięcie przestarzałego kodu v2; poprawki konfiguracji kompilacji.
* Naprawa ponawiania pobierania nieudanych segmentów; limit czasu połączenia, zapis obrazu bez ponownej kompresji JPEG, przyczyna błędu zapisywana w pliku `error.txt`.
* Naprawa wznawiania pobierania przy numeracji segmentów `NrWiersza_NrKolumny`, wczytywania `conf.txt` oraz zawieszania się przy starcie dla nieistniejącego zbioru map.
* Poprawki scalania, nakładania map (PNG8), usuwania pustych segmentów (brak limitu 10 000 plików) oraz zapisu ustawień do `%LocalAppData%\MapoTero`, gdy katalog programu jest tylko do odczytu.
* Dokładna kalibracja plików KML (`gx:LatLonQuad`, zbieżność południków), poprawne world file (środek lewego górnego piksela), zapis liczb z kropką dziesiętną niezależnie od ustawień regionalnych.
* Usunięcie nieużywanych bibliotek i wersji testowych (preview) bibliotek.
