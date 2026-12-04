# MapoTero

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue?style=flat-square)](LICENSE)
[![Platforma](https://img.shields.io/badge/.NET-10-purple?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Kompilacja i testy](https://img.shields.io/github/actions/workflow/status/Eksploracja/MapoTero/kompilacja.yml?style=flat-square&label=Kompilacja%20i%20testy)](https://github.com/Eksploracja/MapoTero/actions/workflows/kompilacja.yml)
[![Pobrania](https://img.shields.io/github/downloads/Eksploracja/MapoTero/total?style=flat-square&label=Pobrania&color=orange)](https://github.com/Eksploracja/MapoTero/releases)
[![Dokumentacja](https://img.shields.io/badge/Dokumentacja-Podr%C4%99cznik%20online-brightgreen.svg)](https://eksploracja.github.io/MapoTero/pomoc/)
[![Facebook](https://img.shields.io/badge/Facebook-MapoTero-1877F2?style=flat-square&logo=facebook&logoColor=white)](https://www.facebook.com/mapotero.opensource)
[![Wesprzyj](https://img.shields.io/badge/Wesprzyj-BuyCoffee-FFDD00?style=flat-square&logo=buy-me-a-coffee&logoColor=black)](https://buycoffee.to/mapy)

**MapoTero** to darmowy, otwartoźródłowy program dla systemu Windows do pobierania map rastrowych z usług **WMS, WMTS oraz XYZ/TMS**. Pozwala pobrać ortofotomapy, cieniowanie LiDAR/NMT, mapy topograficzne, historyczne i ewidencję działek (EGiB) → gotowe mapy offline na telefon, odbiorniki Garmin, do programów GIS oraz rysunków CAD.

[Pobierz](#pobieranie-i-wymagania) · [Szybki start](#szybki-start) · [Galeria warstw](https://eksploracja.github.io/MapoTero/pomoc/galeria-warstw/) · [Podręcznik online](https://eksploracja.github.io/MapoTero/pomoc/) · [Zgłoś błąd](https://github.com/Eksploracja/MapoTero/issues)

![Główne okno programu MapoTero](pomoc/obrazy/03-okno-glowne.png)

## Aktualności

**Warstwa uzupełniająca: podkład tylko w lukach mapy**

* Nowy tryb mieszania *8 Tylko w lukach* w oknie Warstwy - zaawansowane. Warstwa w tym trybie wypełnia miejsca, w których warstwa bezpośrednio nad nią nie ma danych (obszar poza zasięgiem, puste kafle, przezroczyste fragmenty). Program pobiera ją tylko dla segmentów z lukami, więc mapę o dziurawym zasięgu uzupełnisz bez pobierania drugiej warstwy na całym obszarze. Komunikat po pobraniu podaje, dla ilu segmentów pobrano warstwę uzupełniającą.

**Poprawki po audycie wersji 3.19**

* Dokładniejsze rozpoznawanie układów współrzędnych map OziExplorer, plików `.prj`, GeoJSON i GeoPackage oraz poprawione opisy siatek i ślady tras na wydrukach.
* Poprawki pobierania WMS i podglądu warstw w WGS84. Podkład mapy może korzystać z TLS 1.3, a UMP-pcPL jest pobierana przez HTTPS.
* Eksport mapy, Atlas PDF i Historyczne ortofotomapy uwzględniają skalowanie Windows. Atlas przerywa zapis PDF po anulowaniu pobierania, a odnośniki do arkuszy GeoTIFF są otwierane przez HTTP lub HTTPS.
* Skrypty SCR wskazują pełne ścieżki rastrów, więc można je uruchomić w rysunku zapisanym w innym folderze. Przy eksporcie SCR lub LISP program ostrzega o rastrach z niekwadratowymi pikselami.
* Poprawiona kolejność warstw MBTiles przekazywanych z kreatora. Poprawki eksportu KMZ, JNX i TrekBuddy oraz ochrony istniejących plików przy przerwaniu konwersji OziExplorer i GeoTIFF.
* Transfer Wi-Fi zgłasza brak lub blokadę pliku przed rozpoczęciem pobierania. Przy kopiowaniu na Garmina dysk stały trafia na listę po wykryciu pliku urządzenia lub mapy bazowej.
* Przycięte mapy JNX i konwersja OziExplorer do JNX zapisują kafle na dysku podczas pracy, ograniczając zużycie pamięci przy dużych mapach.
* Nakładka śladu na arkusz przyjmuje również `gx:Track` z KML i KMZ. Atlas PDF utrzymuje ten sam krok siatki w obu osiach, a Historyczne ortofotomapy uwzględniają otwory w pokryciu arkuszy.
* Kreator serwerów wykrywa powiększenia XYZ do poziomu 22 i poprawnie wybiera szablon REST dla WMTS z adresem KVP wskazującym na serwer lokalny. Ponowne dodanie folderu sesji do kompilatora MBTiles pomija sesję już widoczną na liście.
* Wielowarstwowy MBTiles i eksport do CAD obsługują sesje pobrane w trybie TrekBuddy (dawniej warstwa lub rysunek wychodziły puste). Kompilator MBTiles zgłasza błąd zamiast zapisywać bazę bez kafli, a w programie LISP polecenie U cofa całe wstawienie mapy.
* Konwerter GeoTIFF nie obcina pasa przy północnej krawędzi szerokich arkuszy i nie bierze układu bazowego za układ mapy w plikach z układem użytkownika.
* Wyszukiwarka rozpoznaje współrzędne typu „50.0614, E 19.9366”. GeoJSON z nagłówkiem CRS w postaci adresu OGC, KMZ z innym rozszerzeniem oraz GeoPackage w ETRS89 są wczytywane poprawnie.
* Kreator serwerów lepiej obsługuje nietypowe odpowiedzi GetCapabilities (kilka bloków DCPType, adresy lokalne w szablonach WMTS, formaty z parametrem MIME). Ślad trasy na arkuszu nie dzieli się na fragmenty.
* Program pobiera kafle XYZ, TMS i WMTS w formacie WebP (dawniej kreator serwerów odrzucał takie serwery). Do odczytu WebP potrzebny jest systemowy dodatek Rozszerzenia obrazów WebP, który jest zwykle zainstalowany w Windows 10 i 11; gdy go brakuje, program to zgłasza.

## Co zrobisz w MapoTero?

| Zastosowanie | Formaty wyjściowe | Przykładowe aplikacje i urządzenia |
| --- | --- | --- |
| **Mapy offline w telefonie** | MBTiles (także wielowarstwowe i wieloskalowe), OGC GeoPackage (`.gpkg`), SQLiteDB, OruxMaps | Locus Map, OsmAnd, OruxMaps, QField, Mergin Maps, Avenza Maps |
| **Odbiorniki Garmin** | Garmin BirdsEye (`.jnx` bez limitu 100 kafli), Garmin Custom Maps (`.kmz` z `z-order`, dzieleniem na tomy i przezroczystym PNG) | Urządzenia Garmin (bezpośredni zapis przez USB) |
| **Praca w GIS i wydruki** | Kafelkowany GeoTIFF z piramidą pomniejszeń (COG), scalony JPEG / PNG oraz pojedyncze segmenty z georeferencją | [QGIS](https://www.qgis.org/), ArcGIS, [Google Earth](https://www.google.pl/intl/pl/earth/) |
| **Podkłady do CAD** | Rysunek DXF (R2000) z obrysem, siatką i numeracją, skrypt SCR oraz program LISP (`.lsp`) | AutoCAD, AutoCAD LT, BricsCAD, ZWCAD |

![Przykład działania mapy wieloskalowej w telefonie – Góra Ślęża](pomoc/obrazy/11-mapa-wieloskalowa-przyklad.gif)

*Przykład działania mapy wieloskalowej w telefonie: jedna baza MBTiles lub GeoPackage automatycznie przełącza mapy wraz ze zmianą powiększenia (od skali 1:50 000 przez 1:25 000 i 1:10 000 po cieniowanie rzeźby LiDAR i ortofotomapę wysokiej rozdzielczości).*

### Najważniejsze możliwości

* **Mapy wieloskalowe w jednym pliku:** jedna baza MBTiles lub GeoPackage zastępuje kilka osobnych map – w telefonie przybliżasz, a mapa automatycznie przełącza się z widoku ogólnego na szczegółowe topo, cieniowanie rzeźby LiDAR i ortofotomapę wysokiej rozdzielczości.
* **Szybki kreator map (`Ctrl+K`)** prowadzi przez wybór celu, obszaru, stylu i zapis. Ma zwarty układ i wygląd wspólny z pozostałymi narzędziami. Duży podgląd pokazuje wybrany teren, a przed pobraniem również granice pliku wynikowego.
* **Transfer na telefon przez Wi-Fi i kod QR:** bez kabla USB i bez zewnętrznej chmury. Wystarczy zeskanować kod QR aparatem telefonu, aby pobrać mapę bezpośrednio przez sieć lokalną.
* **Własne kompozycje warstw:** łączenie warstw z różnych serwerów (WMS, WMTS i XYZ razem), regulacja krycia, tryby mieszania (w tym tryb *7 Rzeźba terenu* dla cieniowania LiDAR) oraz podgląd efektu na żywo przed pobieraniem.
* **Pobieranie tylko potrzebnego obszaru:** siatka segmentów (do 2048×2048 px) z przesuwanymi uchwytami, korytarz wzdłuż trasy GPX/KML/KMZ/GPKG, obrys z pliku `.gpkg` oraz wyszukiwarka miejscowości, adresów i działek ULDK (`Ctrl+F` nad mapą, `Ctrl+D` okno wyszukiwarki).
* **Układy współrzędnych i konwertery:** precyzyjne przeliczenia w locie dla PL-1992, PL-2000 (strefy 5–8), UTM (33N–35N) i WGS84 oraz wbudowany konwerter map OziExplorer (`.map`) i GeoTIFF (`.tif`) do formatów MBTiles, GeoPackage, SQLiteDB, OruxMaps, JNX i KMZ.

## Pobieranie i wymagania

Program działa w trybie **portable (bez instalacji)** jako pojedynczy plik `MapoTero.exe`, dostarczany w archiwum ZIP wraz z katalogiem `warstwy` (definicje zbiorów map) oraz plikiem `Readme.txt`:

* 📥 **[Pobierz najnowszą wersję MapoTero (ZIP, Windows 64-bit)](https://github.com/Eksploracja/MapoTero/releases/latest):** pobierz i rozpakuj archiwum ZIP, a następnie uruchom `MapoTero.exe` (folder `warstwy` musi znajdować się obok pliku `.exe`).
* 📦 **[Wszystkie wydania, kody źródłowe i historia zmian (GitHub Releases)](https://github.com/Eksploracja/MapoTero/releases):** pełne archiwum wydań oraz sumy kontrolne SHA-256.
* 📖 **[Podręcznik użytkownika online](https://eksploracja.github.io/MapoTero/pomoc/):** 42 rozdziały instrukcji krok po kroku z opisem narzędzi, formatów i konfiguracji.

**Wymagania systemowe:**
* System Windows (64-bitowy).
* Środowisko uruchomieniowe **[.NET Desktop Runtime 10 (x64)](https://dotnet.microsoft.com/download/dotnet/10.0)** (jeśli nie jest zainstalowane, Windows zaproponuje jego automatyczne pobranie przy pierwszym uruchomieniu).

> [!NOTE]
> **Pierwsze uruchomienie w systemie Windows (komunikat SmartScreen)**  
> MapoTero jest darmowym projektem otwartoźródłowym (GPLv3) i nie posiada płatnego podpisu cyfrowego, dlatego Windows może przy pierwszym uruchomieniu wyświetlić niebieski ekran *„System Windows ochronił ten komputer”*.  
> * **Jak uruchomić:** kliknij **„Więcej informacji”**, a następnie **„Uruchom mimo to”**.  
> * **Szybszy sposób (przed rozpakowaniem):** kliknij prawym przyciskiem myszy na pobranym pliku ZIP → **Właściwości** → zaznacz **„Odblokuj”** u dołu okna → **OK**.  
> * **Weryfikacja pliku:** w opisie każdego [wydania w Releases](https://github.com/Eksploracja/MapoTero/releases/latest) znajdziesz sumy kontrolne SHA-256 archiwum ZIP i `MapoTero.exe` oraz link do skanu w serwisie VirusTotal.

<details markdown="block">
<summary><b>Zobacz jak wygląda monit SmartScreen (zrzut ekranu)</b></summary>

![Okno SmartScreen: najpierw „Więcej informacji”, potem „Uruchom mimo to”](obrazy/smartscreen.png)

</details>

**Atlas PDF.** Pobierz zaznaczony obszar lub korytarz trasy i wybierz *Narzędzia → Atlas PDF…*. Domyślnie arkusze A4 mają pole mapy 200 × 287 mm. Podgląd pozwala obejrzeć skorowidz i każdy arkusz. Domyślnie skala dopasowuje się do obszaru lub trasy. Możesz wybrać gotową skalę od 1:1 000 lub wpisać własną. Opcjonalnie dołącz skorowidz jako pierwszą stronę, opisy, podziałkę liniową, siatkę UTM lub PL-1992 oraz zakładkę z edytowalną wartością (domyślnie 10% po włączeniu). Opcja UTM automatycznie dobiera strefę według środka obszaru lub trasy. Arkusze obszaru domyślnie stykają się krawędziami. Siatkę możesz narysować w całości albo oznaczyć kreskami i współrzędnymi przy ramce. Wzdłuż trasy GPX lub linii GeoPackage arkusze obracają się za przebiegiem trasy i nakładają na zakrętach. W oknie *Warstwy i korekta* można dołożyć pobrane sesje, ustawić krycie, tryb mieszania i wygląd każdej warstwy. Drukuj w rozmiarze rzeczywistym (100%).

**Powiadomienia o nowych wydaniach.** Po uruchomieniu MapoTero sprawdza w tle numer najnowszego pełnego wydania na GitHubie, najwyżej raz na 24 godziny. Gdy pojawi się wyższy numer, na dolnym pasku stanu zobaczysz odnośnik do wydania.

**Problemy z pobieraniem na mapie.** Po zakończeniu lub przerwaniu pobierania wybierz *Pokaż problemy na mapie* w karcie *Stan sesji*. Czerwony oznacza brak obrazu, a bursztynowy dostępny obraz z ostrzeżeniem, np. po nieudanym odświeżeniu. Przy oddaleniu program pokazuje kropki lub grupy z licznikiem. Kliknij grupę, aby ją przybliżyć, albo segment, aby zobaczyć przyczynę. Wynik można obejrzeć ponownie po otwarciu sesji. Przy awarii całego pobrania lub bardzo dużej liczbie problemów widać podsumowanie tekstowe.

**Moje obszary.** W karcie *Obszar pobierania* wybierz *Zmień → Moje obszary*, aby zapisać prostokątny zasięg i przywracać go przy pracy z różnymi warstwami. Profil wysokościowy oznacza przerwy między odcinkami śladu GPX i sumuje dystans oraz przewyższenia w obrębie odcinków.

**Siatka heksagonalna i współrzędnych.** W *Eksporcie mapy* (dla **Arkusza** oraz jednoskalowych map **KMZ**), w *Atlasie PDF* oraz w *Szybkim kreatorze mapy* (dla celów **Wydruk / komputer**, **Projekt GIS** i **Garmin KMZ** w *Opcjach zaawansowanych*) możesz nałożyć na wynikową mapę siatkę współrzędnych (**PL-1992**, **PL-2000** auto lub strefy **5–8**, **UTM** auto lub strefy **33N–35N** oraz **WGS84** w stopniach i minutach) i siatkę heksagonalną z numeracją pól. W obu oknach ustawień z podglądem na żywo zmienisz układ, rozstaw lub krok (*50 m–10 km* albo *15″–1°*), kolor, grubość, krycie i tryb mieszania (zwykły, mnożenie, ciemniej, jaśniej). Dla arkuszy i Atlasu PDF ustawisz też opisy współrzędnych przy ramce oraz styl ramki (**Cienka linia** lub topograficzna **Zebra** naprzemiennie czarno-biała co jedno oczko siatki), a dla pojedynczych arkuszy biały margines (300 DPI dla druku 100%) i opcjonalną **stopkę redakcyjną** z tytułem, opisem skali i podziałką liniową. Na kafelkach KMZ rysowane są same linie siatki oraz heksy z numerami. Ustawienia obu siatek zapisują się w folderze sesji i przechodzą między Eksportem, Kreatorem i Atlasem PDF (a w trybie CLI działają z flagami `--siatka-km` i `--siatka-heks`). Na zakładkach atlasu pola heksagonalne zachowują numery.

**Historyczne ortofotomapy (Geoportal).** Wybierz *Narzędzia → Historyczne ortofotomapy (Geoportal)…*, aby dla zaznaczonego obszaru lub widoku mapy sprawdzić w skorowidzu WFS GUGiK dostępne roczniki zdjęć lotniczych, obejrzeć ich pokrycie i podgląd wycinka z usług WMS-T oraz dodać wybrane daty do listy warstw (a starsze arkusze sprzed 1995 r. i zdjęcia CIR pobrać bezpośrednio jako pliki GeoTIFF).

## Szybki start

MapoTero otwiera się w wycentrowanym oknie dopasowanym do ekranu. Dwuklik na pasku tytułu maksymalizuje okno.

### Opcja A: Szybki kreator map (polecana na start)

1. Uruchom **Szybki kreator map** skrótem Ctrl+K. Wybierz przeznaczenie mapy (telefon, Garmin, wydruk, GIS lub projekt CAD), a karta obok od razu pokaże docelowe formaty i zastosowania.
2. Wyszukaj miejsce, wczytaj trasę albo zaznacz prostokąt na mapie OpenStreetMap. Kółko przybliża i oddala mapę, a przeciągnięcie prawym przyciskiem zaznacza obszar. Możesz też kliknąć **Zaznacz obszar** i wskazać dwa narożniki lub przeciągnąć lewym przyciskiem. Uchwyty na obrysie zmieniają granice, a środkowy przenosi całe zaznaczenie. Jeśli wczytano poprzedni obszar, mapa pokazuje Polskę do czasu jego potwierdzenia.
3. Wybierz styl z listy po lewej; nad dużym podglądem od razu widać opis, skład warstw, suwaki krycia oraz przyciski miksera i edycji skal. Przełączaj podgląd między całym obszarem a zbliżeniem.
4. Po lewej ustaw plik wynikowy, wariant formatu, szczegółowość i opcje zaawansowane, a po prawej od razu sprawdź podgląd wybranego zasięgu oraz szacowany rozmiar, czas i komunikaty przed pobraniem. Kliknij **Generuj mapę** (lub **Konfiguruj Atlas…** dla atlasu). Po zapisie obsługiwany format możesz od razu wysłać na telefon kodem QR.

### Opcja B: Tryb ręczny (pełna kontrola nad warstwami)

1. **Wybierz mapy i warstwy:** w drzewie *Wybierz mapy* po prawej stronie rozwiń grupę tematyczną (lub użyj pola *szukaj warstwy…*) i zaznacz warstwy. Pierwsza wybrana warstwa stanowi podkład, a kolejne nakładają się na nią. Możesz łączyć warstwy z różnych serwerów (WMS, WMTS i XYZ).
2. **Ustaw kolejność i krycie:** w panelu *Wybrane warstwy oraz ich kolejność* zmień kolejność przyciskami `▲` `▼` lub przeciągając myszą, dostosuj krycie albo kliknij `…`, aby otworzyć okno zaawansowane z trybami mieszania i podglądem na żywo.
3. **Zaznacz obszar:** kliknij **Zaznacz obszar** i wskaż dwa narożniki albo przeciągnij prawym przyciskiem myszy na mapie, wyszukaj miejscowość lub działkę (`Ctrl+F` nad mapą lub `Ctrl+D` w oknie) albo przeciągnij na okno plik trasy GPX/KML/KMZ/GPKG (lub poligon `.gpkg`), aby wyznaczyć korytarz wzdłuż trasy.
4. **Pobierz segmenty:** kliknij **„Pobierz segmenty”** w karcie *Stan sesji* albo naciśnij `F5`. Gdy czegoś brakuje (warstwy, obszaru, poprawnych parametrów), karta *Stan sesji* pokaże powód na czerwono. Format pobieranych segmentów oraz opcję *Przezroczyste tło* (dla PNG i GIF) wybierzesz bezpośrednio w karcie *Parametry segmentów*. Pliki trafią do osobnego podfolderu sesji wewnątrz katalogu `download` (ponowne kliknięcie wznawia sesję i dociąga wyłącznie brakujące segmenty).
5. **Wyeksportuj lub scal mapę:**
   * **Telefon, Garmin lub scalony arkusz:** otwórz *Eksport > Eksportuj mapę (telefon, Garmin, GIS)...* (`Ctrl+E`), *Eksport > Zapisz jako jeden arkusz...* (`Ctrl+L`) albo kliknij **Eksportuj pobraną mapę…** w karcie *Stan sesji* (przycisk jest widoczny także po pobraniu z brakami), aby zapisać mapę jako MBTiles, OGC GeoPackage (`.gpkg`), Garmin JNX/KMZ, SQLiteDB, OruxMaps albo scalony arkusz *GeoTIFF / JPEG / PNG* (format *Arkusz*). Z tego okna możesz także wysłać plik na telefon przez **Wi-Fi (kod QR)** lub zapisać prosto na podłączony **Garmin USB**.
   * **Łączenie pobranych sesji w mapę wieloskalową:** jeśli pobrałeś różne mapy dla tego samego terenu do osobnych folderów sesji, wybierz *Eksport > Połącz kilka sesji w mapę wieloskalową (MBTiles / GPKG)...* (lub kliknij *Wieloskalowy...* w oknie eksportu).
   * **Programy CAD:** wybierz *Eksport > Eksport do CAD* (albo kliknij *Eksport do CAD…* w oknie eksportu), aby utworzyć rysunek DXF, skrypt `SCRIPT` (`.scr`) lub program LISP (`APPLOAD`) wstawiający mapę na warstwy `MAPOTERO_...` (przy dużej liczbie segmentów skorzystaj w tym oknie z przycisku *Utwórz arkusz…*, który domyślnie podpowiada JPEG z world file; ten sam zestaw plików CAD tworzy też Szybki kreator mapy dla celu *Projekt CAD*).
   * **Gotowe mapy z dysku (OziExplorer, GeoTIFF):** wybierz *Eksport > Konwertuj mapę z dysku (OziExplorer, GeoTIFF)...* albo przeciągnij plik `.map` / `.tif` na okno programu, aby przeliczyć je na MBTiles, GeoPackage, SQLiteDB, OruxMaps, Garmin KMZ lub JNX (z korektą obrazu i wysyłką).

   Okno eksportu pamięta ostatnio wybrany format i ma pole **Plik wynikowy**: domyślna nazwa pochodzi od sesji (zamiast dawnego `_eksport_6x6`), przycisk *Zmień...* pozwala wybrać inną nazwę i folder, a przed zastąpieniem istniejącego pliku program pyta o zgodę.

Po zmianie skali ekranu w ustawieniach Windows podczas pracy uruchom MapoTero ponownie, aby okno zostało przeliczone dla nowej skali.

![Bezpośredni transfer mapy na telefon przez Wi-Fi i kod QR](pomoc/obrazy/16-wyslij-telefon.png)

<details markdown="block">
<summary><b>Więcej zrzutów ekranu (Eksport mapy, kompozycje warstw z cieniowaniem LiDAR)</b></summary>

### Eksport mapy (formaty mobilne, arkusze GeoTIFF, Garmin USB)
![Okno eksportu mapy](pomoc/obrazy/10-eksport-mapy.png)

### Kompozycje warstw, krycie i rzeźba terenu (LiDAR)
![Okno Warstwy - zaawansowane: mapa topograficzna 1:10 000 z cieniowaniem LiDAR w trybie mnożenia](pomoc/obrazy/03-warstwy-zaawansowane.png)

</details>

## Obsługiwane źródła map (WMS, WMTS, XYZ/TMS)

Program zawiera bogaty zestaw wbudowanych warstw pogrupowanych tematycznie oraz **kreator serwerów (`[+]`)** z katalogiem ponad 100 sprawdzonych usług publicznych, wyszukiwarką rejestru EZiUDP i możliwością dodania dowolnego własnego adresu WMS, WMTS lub XYZ/TMS.

Dostępne źródła map możesz także wygodnie przeglądać i dodawać do programu bezpośrednio z internetowej **[Galerii warstw](https://eksploracja.github.io/MapoTero/pomoc/galeria-warstw/)**.

Główne wbudowane źródła danych:

* **Geoportal (GUGiK):** ortofotomapy, TrueOrtho, skany map topograficznych, BDOT10k, cieniowanie i hipsometria NMT/LiDAR, ewidencja gruntów (EGiB), uzbrojenie terenu (KIUT/K-GESUT), granice i adresy (PRG).
* **Państwowy Instytut Geologiczny (PIG-PIB):** mapy geologiczne, regiony fizycznogeograficzne, osuwiska i jaskinie.
* **Generalna Dyrekcja Ochrony Środowiska (GDOŚ):** formy ochrony przyrody.
* **Narodowy Instytut Dziedzictwa (NID) i Instytut Historii PAN (IHPAN):** zabytki, pomniki historii, cmentarze wojenne oraz bogaty zbiór map historycznych (m.in. WIG 1:25k/1:100k, niemieckie mapy topograficzne, mapy XVIII–XX w., plany historyczne miast).
* **Mapy kafelkowe XYZ/TMS:** OSMapa.pl, UMP-pcPL, szlaki Waymarked Trails (piesze, rowerowe, MTB i inne), OpenTopoMap oraz usługi z katalogu QuickMapServices. Kafle mogą być w formacie PNG, JPEG lub WebP.
* **Służby geodezyjne krajów sąsiednich i Bałtyku:** Czechy (**ČÚZK**), Słowacja (**ZBGIS**, **Freemap**), Niemcy (**BKG**, **GeoBasis-BB Brandenburgia**, **GeoSN Saksonia**), Litwa (**INSPIRE**) oraz **EMODnet Bathymetry**.

<details markdown="block">
<summary><b>Wskazówki dla map w strefie przygranicznej (Czechy, Słowacja, Niemcy, Litwa)</b></summary>

* **Dobór układu współrzędnych:**
  * **Warstwy WMTS i XYZ** (np. czeska *ZTM_WM*, słowacka *Freemap Outdoor*, niemiecka *basemap.de*, *OpenTopoMap*): działają w każdym układzie (PL-1992, PL-2000, UTM, WGS84), ponieważ program przelicza je w locie na siatkę wybranego układu.
  * **Warstwy czystego WMS** (szczegółowe skany czeskie *ZTM 10/25/50*, słowackie *ZM10/25/50*, brandenburskie *DTK10/25/50*): serwery te nie obsługują polskiego układu PL-1992. Wybierz dla nich w oknie głównym układ **WGS84 (EPSG:4326)** lub strefę **UTM 33N/34N** (Saksonia dodatkowo wspiera bezpośrednio PL-1992).
* **Łączenie na granicy bez białych plam:**
  * Gdy zagraniczny serwer wypełnia obszar poza granicą białym kolorem zamiast przezroczystości (np. Saksonia lub Brandenburgia), w oknie *Warstwy zaawansowane* (przycisk `…`) zmień tryb mieszania górnej warstwy na **Mnożenie (Multiply)**. Biel stanie się niewidoczna, a drogi, warstwice i napisy obu map płynnie się połączą.

</details>

> [!TIP]
> **Własne zbiory map:** zaawansowani użytkownicy mogą dodawać i organizować własne pliki definicji warstw w katalogu `warstwy/` oraz konfigurować strukturę grup w pliku `katalog.txt`. Szczegółowy opis formatów znajdziesz w [Podręczniku online](https://eksploracja.github.io/MapoTero/pomoc/warstwy/).

<details markdown="block">
<summary><b>Budowanie ze źródeł i kompilacja (dla programistów)</b></summary>

**Wymagania:** **Visual Studio 2026 (18.0+)** z obsługą .NET 10 albo samo **.NET 10 SDK** (*Visual Studio 2022 nie kompiluje projektów .NET 10*).

**Struktura rozwiązania (`MapoTero.sln`):**
* `MapoTero.App`: aplikacja desktopowa (Windows Forms),
* `MapoTero.Core`: obliczenia geodezyjne, obsługa usług i formatów plików,
* `MapoTero.Silnik`: potok obrazów, nakładanie warstw, scalanie i eksport map,
* `MapoTero.Tests`: testy jednostkowe,
* `warstwy`: definicje zbiorów map i katalog warstw.

**Kompilacja, testy i publikacja jednego pliku `MapoTero.exe`:**

Program wydawany jest wyłącznie jako pojedynczy plik `MapoTero.exe` (projekt nie pozwala na publikację wersji wieloplikowej). Polecenie `dotnet publish` tworzy katalog `MapoTero_SingleFile` z plikiem `MapoTero.exe`, folderem `warstwy` i plikiem `Readme.txt`:

```powershell
# Sprawdzenie kompilacji (katalog bin zawiera tylko pliki pośrednie)
dotnet build MapoTero.App/MapoTero_v3.vbproj -c Release

# Uruchomienie testów jednostkowych
powershell -NoProfile -File MapoTero.Tests/uruchom.ps1

# Publikacja jednoplikowego wydania
dotnet publish MapoTero.App/MapoTero_v3.vbproj -c Release -o MapoTero_SingleFile
```

Każda zmiana w repozytorium jest automatycznie budowana i testowana w **GitHub Actions**. Aktualną kompilację testową (`MapoTero.exe` + `warstwy` + `Readme.txt`) można pobrać jako artefakt *MapoTero* w zakładce **Actions**.

</details>

## Dokumentacja, społeczność i wsparcie

* 📖 **[Podręcznik użytkownika online](https://eksploracja.github.io/MapoTero/pomoc/):** pełna dokumentacja okien, narzędzi i formatów oraz poradniki dla aplikacji mobilnych i CAD.
* 🌐 **[Internetowa Galeria warstw](https://eksploracja.github.io/MapoTero/pomoc/galeria-warstw/):** katalog gotowych źródeł map z podglądem i możliwością bezpośredniego dodania do programu.
* 🐛 **[Zgłaszanie błędów i propozycji (GitHub Issues)](https://github.com/Eksploracja/MapoTero/issues):** miejsce na raporty usterek i pomysły na nowe funkcje.
* 👥 **[Oficjalny profil na Facebooku](https://www.facebook.com/mapotero.opensource):** aktualności, informacje o wydaniach i ciekawostki.
* 💬 **[Pomorskie Forum Eksploracyjne](https://forum.eksploracja.pl/viewforum.php?f=205):** dyskusje i wsparcie techniczne w dziale *„Programy GPS/GIS wspierające eksplorację”*.
* 🤝 **Współtworzenie zbiorów map:** znasz ciekawy serwer WMS/WMTS albo chcesz poprawić/dodać warstwę? Zgłoś Issue lub wyślij Pull Request z nowym plikiem w katalogu `warstwy/`.
* ☕ **[Wesprzyj rozwój projektu (buycoffee.to/mapy)](https://buycoffee.to/mapy):** postaw kawę autorowi (link dostępny także w menu *Pomoc* w programie).

## Autorzy projektu

Program powstał w latach 2009–2014 z inicjatywy **„Pajakt”** z [Pomorskiego Forum Eksploracyjnego](https://forum.eksploracja.pl/), który stworzył jego pierwszą wersję. Od 2015 roku projekt prowadzi i rozwija **[Kazimierz Niecikowski](https://www.labgis.pl/)**, nadając MapoTero obecną architekturę i kształt (inne projekty mapowe autora: [Pikmapa](https://www.pikmapa.pl "Baza szczytów Polski i mapy hipsometryczne"), [LabGIS](https://www.labgis.pl/?download "Mapy hipsometryczne, wizualizacje i opracowania GIS do pobrania")).

Podziękowania za pomoc w programowaniu: **„Paweł\_gdn”**, **„AAA222”** (moduł NoTo, scalanie segmentów do wersji 3.11) oraz **† Edward Zadorski** (kod modułu przeliczania współrzędnych), a także dla użytkowników [Pomorskiego Forum Eksploracyjnego](https://forum.eksploracja.pl/viewforum.php?f=205) za liczne sugestie i uwagi.

## Licencja

Program jest wolnym oprogramowaniem udostępnianym na warunkach licencji **GNU General Public License v3 (GPLv3)**. Szczegóły znajdują się w pliku [LICENSE](LICENSE).
