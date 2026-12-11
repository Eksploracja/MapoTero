# MapoTero

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue?style=flat-square)](LICENSE)
[![Platforma](https://img.shields.io/badge/.NET-10-purple?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Kompilacja i testy](https://img.shields.io/github/actions/workflow/status/Eksploracja/MapoTero/kompilacja.yml?style=flat-square&label=Kompilacja%20i%20testy)](https://github.com/Eksploracja/MapoTero/actions/workflows/kompilacja.yml)
[![Pobrania](https://img.shields.io/github/downloads/Eksploracja/MapoTero/total?style=flat-square&label=Pobrania&color=orange)](https://github.com/Eksploracja/MapoTero/releases)
[![Dokumentacja](https://img.shields.io/badge/Dokumentacja-Podr%C4%99cznik%20online-brightgreen.svg)](https://eksploracja.github.io/MapoTero/pomoc/)
[![Facebook](https://img.shields.io/badge/Facebook-MapoTero-1877F2?style=flat-square&logo=facebook&logoColor=white)](https://www.facebook.com/mapotero.opensource)
[![Wesprzyj](https://img.shields.io/badge/Wesprzyj-BuyCoffee-FFDD00?style=flat-square&logo=buy-me-a-coffee&logoColor=black)](https://buycoffee.to/mapy)

**Polski** · [English](README.en.md)

**MapoTero** to darmowy, otwartoźródłowy program dla systemu Windows do pobierania map rastrowych z usług **WMS, WMTS oraz XYZ/TMS**. Pozwala pobrać ortofotomapy, cieniowanie LiDAR/NMT, mapy topograficzne, historyczne i ewidencję działek (EGiB) → gotowe mapy offline na telefon, odbiorniki Garmin, do programów GIS oraz rysunków CAD.

[Pobierz](#pobieranie-i-wymagania) · [Szybki start](#szybki-start) · [Galeria warstw](https://eksploracja.github.io/MapoTero/pomoc/galeria-warstw/) · [Podręcznik online](https://eksploracja.github.io/MapoTero/pomoc/) · [Zgłoś błąd](https://github.com/Eksploracja/MapoTero/issues)

![Główne okno programu MapoTero](pomoc/obrazy/03-okno-glowne.png)

## Aktualności

**Ponawianie pustych warstw.** Serwery Geoportalu (np. skany map topograficznych 1:10 000 z 1965 r.) potrafią chwilowo odesłać pusty obraz dla obszaru z danymi. Gdy w segmencie złożonym z kilku warstw podkład albo cieniowanie wróci puste, program od razu ponawia tę warstwę, a po pobraniu składa taki segment od nowa w trzech rundach z rosnącą przerwą (domyślnie 30 s, 2 min i 5 min; *Ustawienia → Pobieranie → Pusta warstwa: ponów po [s]*). Puste nakładki (szlaki, działki, zabytki) są normalne i nie są ponawiane. Jeśli warstwa pozostanie pusta, przed scaleniem i eksportem program pokaże listę warstw z liczbą segmentów i zapyta: „Ponów jeszcze raz” albo „Scal mimo to”. Wznowienie pobierania sesji także składa te segmenty od nowa.

**Mikser sprawdza, czy każda warstwa jest widoczna.** Program mierzy na próbce podglądu, czy usunięcie warstwy zmienia obraz. Jeśli warstwa jest całkowicie zasłonięta (np. drugi podkład z kryciem 100% w trybie „Zwykły”, „Tylko w lukach” pod warstwą bez luk) albo jej tryb mieszania nic nie zmienia (np. ortofotomapa w trybie „Jaśniej” nad jasną mapą), pod listą warstw pojawia się ostrzeżenie. Ostrzeżenie dostają też: krycie 10% i mniej, dwa cieniowania naraz, tryby „Ekran” i „Jaśniej” na białym papierze, „Tylko w lukach” na wierzchu oraz najniższa warstwa z kryciem poniżej 100%. „Ułóż automatycznie” zmienia tylko ustawienia domyślne. Wyższy podkład, który zasłania niższy, dostaje „Mnożenie” (dwie mapy), „Nakładkę” (mapa nad ortofotomapą) albo „Mnożenie 70%” (ortofotomapa nad mapą). Hipsometria nad mapą barwną i ortofotomapą dostaje „Nakładkę”, bo nie przyciemnia mapy, a na białym papierze zostaje „Mnożenie”. Krycie i tryby wybrane ręcznie zostają. Podgląd najniższej warstwy w trybie „Ekran” lub „Jaśniej” pokazywał biel zamiast mapy, choć pobrana mapa była poprawna; teraz podgląd zgadza się z pobraną mapą.

**Cieniowanie rzeźby dobrane do mapy.** Cieniowanie dodane na mapę z przewagą białego papieru (np. skany map 1:10 000 z 1965 r.) dostaje tryb „Mnożenie” z kryciem 70%. Rzeźba jest wtedy łagodniejsza i widać obie strony stoku. Na mapach barwnych i ortofotomapie zostaje tryb „Rzeźba terenu”, który nie szarzy kolorów. Program mierzy udział bieli w próbce podglądu, a „Ułóż automatycznie” dobiera tryb ponownie. Tak samo działa szybki kreator: na poziomie 1:10 000 mapy topograficznej GUGiK (w dużej części skan z 1965 r.) styl dostaje mnożenie o tej samej sile rzeźby. Kreator pobiera też podkład bez przezroczystego tła, chyba że jest to mapa historyczna z lukami między arkuszami.

**Podgląd zapisanej mapy MBTiles.** Po zapisie wybierz „Podgląd mapy”, aby obejrzeć na komputerze rzeczywiste kafle i przejścia między poziomami powiększenia. Wcześniejszy plik otworzysz z menu Eksport, w sekcji „Z gotowych plików na dysku”.

**Wybór sposobu pracy przy pierwszym starcie.** Nowy użytkownik widzi okno „Jak chcesz zacząć?” z dwoma wejściami: Szybki kreator mapy (zalecany) albo okno główne. Pole „Nie pokazuj ponownie” wyłącza to okno, a menu Pomoc → „Sposób pracy przy starcie…” otwiera je ponownie.

**Dwie zakładki w oknie dodawania serwera.** „Katalog usług publicznych” zawiera wbudowane usługi, a „Własny adres URL” służy do wklejenia adresu WMS/WMTS lub szablonu XYZ, z przyciskiem „Wklej ze schowka”. Gdy w schowku jest adres http(s), okno otwiera się od razu na tej zakładce. Przyciski otwierające korektę obrazu mają w całym programie jedną nazwę „Korekta obrazu…”, a foldery sesji kreatora nie powtarzają już daty.

**Najniższe powiększenie zależy od obszaru.** Przy małym zaznaczeniu szybki kreator pomija poziomy, na których mapa byłaby zbyt mała. Możesz nadal ustawić zakres ręcznie.

**Gotowe style w szybkim kreatorze.** „Rower i MTB” łączy mapę topograficzną GUGiK z niezależnie włączanymi trasami rowerowymi i MTB. Style pieszy i górski mają lżejsze cieniowanie. Po zapisie mapy historycznej kreator wskazuje skale, w których wybrany obszar nie ma podkładu historycznego.

**Lokalne zmiany po wydaniu 3.19.** Kreator pokazuje obszar do potwierdzenia z przyciskiem w tej samej karcie. Eksport, CAD i Atlas PDF informują o automatycznym otwarciu innej sesji. Dla OsmAnd wybierz SQLiteDB. Kopiowanie na Garmina przyjmuje mapy KMZ i JNX.

**Czytelniejszy eksport i wybór mapy do transferu.** Polecenia Wi-Fi i Garmin w menu Eksport podpowiadają ostatni pasujący plik zapisany w tym uruchomieniu programu, także po zwykłym eksporcie. Przy mapie w kilku tomach możesz wybrać tom w oknie wyboru pliku. W zakładce Sesja oraz w oknach Eksport i CAD pola tylko do odczytu pokazują nazwy plików lub folderów. Po ustawieniu fokusu na polu skrót Ctrl+C kopiuje pełną ścieżkę. Przycisk „Własny adres URL…” jest nad katalogiem serwerów, a instrukcja bez internetu zaczyna się od „Pierwsza mapa w 3 krokach”.

W oknie Eksport mapy skróty do Atlasu PDF, CAD i łączenia sesji znajdują się w sekcji „Inne narzędzia eksportu”. Atlas pokazuje źródło i zasięg, a korekta obrazu oznacza podgląd oparty na przykładowym obrazie. W korekcie folderu nazwa folderu wynikowego jest widoczna nad edytowalną ścieżką.

**Wydanie 3.19 (grudzień 2026).** Pełna lista zmian, poprawek i archiwum do pobrania w [GitHub Releases (v3.19)](https://github.com/Eksploracja/MapoTero/releases/tag/v3.19).

* **Szybki kreator map (`Ctrl+K`) i odświeżony interfejs:** tworzenie map wieloskalowych w 4 krokach z podglądem na żywo i szacowaniem rozmiaru, wyszukiwarka miejsc i działek (`Ctrl+F`) nad mapą, zapisane zasięgi *Moje obszary* oraz podgląd problemów z pobieraniem na mapie.
* **Atlas PDF i siatki kartograficzne:** wielostronicowe arkusze A4 do druku (obszar lub korytarz trasy z obrotem stron) oraz nakładanie siatek współrzędnych (PL-1992, PL-2000, UTM, WGS84) i numerowanej siatki heksagonalnej z ramką *Zebra*, marginesem 300 DPI i stopką redakcyjną.
* **Historyczne ortofotomapy (Geoportal):** wyszukiwanie archiwalnych roczników zdjęć lotniczych, podgląd pokrycia i porównanie przed/po, dodawanie wybranych lat do warstw oraz pobieranie starszych arkuszy (sprzed 1995 r. i CIR) jako GeoTIFF.
* **Nowe formaty i wysyłka map:** eksport i wczytywanie OGC GeoPackage (`.gpkg`), kafelkowany GeoTIFF z piramidą pomniejszeń (COG), obsługa kafli **WebP**, transfer na telefon przez Wi-Fi (kod QR) oraz bezpośredni zapis USB do `Garmin/CustomMaps` i `Garmin/BirdsEye`.
* **Kompozycja warstw i nowe zbiory map:** tryby mieszania **7 Rzeźba terenu** (LiDAR) i **8 Tylko w lukach** (warstwa uzupełniająca pobierana tylko tam, gdzie brakuje danych), 7 nowych zbiorów WMS Lasów Państwowych (Bank Danych o Lasach) oraz podgląd zasięgów w [Galerii warstw online](https://eksploracja.github.io/MapoTero/pomoc/galeria-warstw/).

## Co zrobisz w MapoTero?

| Zastosowanie | Formaty wyjściowe | Przykładowe aplikacje i urządzenia |
| --- | --- | --- |
| **Mapy offline w telefonie** | MBTiles (także wielowarstwowe i wieloskalowe), OGC GeoPackage (`.gpkg`), SQLiteDB, OruxMaps | Locus Map, OsmAnd, OruxMaps, QField, Mergin Maps, Avenza Maps |
| **Odbiorniki Garmin** | Garmin BirdsEye (`.jnx` bez limitu 100 kafli), Garmin Custom Maps (`.kmz` z `z-order`, dzieleniem na tomy i przezroczystym PNG) | Urządzenia Garmin (bezpośredni zapis przez USB) |
| **Praca w GIS i wydruki** | Atlas PDF (A4), kafelkowany GeoTIFF z piramidą pomniejszeń (COG), scalony JPEG / PNG oraz pojedyncze segmenty z georeferencją | [QGIS](https://www.qgis.org/), ArcGIS, [Google Earth](https://www.google.pl/intl/pl/earth/) |
| **Podkłady do CAD** | Rysunek DXF (R2000) z obrysem, siatką i numeracją, skrypt SCR oraz program LISP (`.lsp`) | AutoCAD, AutoCAD LT, BricsCAD, ZWCAD |

![Przykład działania mapy wieloskalowej w telefonie – Góra Ślęża](pomoc/obrazy/11-mapa-wieloskalowa-przyklad.gif)

*Przykład działania mapy wieloskalowej w telefonie: jedna baza MBTiles lub GeoPackage automatycznie przełącza mapy wraz ze zmianą powiększenia (od skali 1:50 000 przez 1:25 000 i 1:10 000 po cieniowanie rzeźby LiDAR i ortofotomapę wysokiej rozdzielczości).*

### Najważniejsze możliwości

* **Mapy wieloskalowe w jednym pliku:** jedna baza MBTiles lub GeoPackage zastępuje kilka osobnych map – w telefonie przybliżasz, a mapa automatycznie przełącza się z widoku ogólnego na szczegółowe topo, cieniowanie rzeźby LiDAR i ortofotomapę wysokiej rozdzielczości.
* **Szybki kreator map (`Ctrl+K`):** prowadzi przez wybór celu, obszaru, stylu i zapisu, z dużym podglądem terenu i granic pliku wynikowego przed pobraniem.
* **Transfer na telefon przez Wi-Fi i kod QR:** bez kabla USB i bez zewnętrznej chmury. Wystarczy zeskanować kod QR aparatem telefonu, aby pobrać mapę bezpośrednio przez sieć lokalną.
* **Własne kompozycje warstw:** łączenie warstw z różnych serwerów (WMS, WMTS i XYZ razem), regulacja krycia, tryby mieszania (w tym tryb *7 Rzeźba terenu* dla cieniowania LiDAR) oraz podgląd efektu na żywo przed pobieraniem.
* **Pobieranie tylko potrzebnego obszaru:** siatka segmentów (do 2048×2048 px) z przesuwanymi uchwytami, korytarz wzdłuż trasy GPX/KML/KMZ/GPKG, obrys z pliku `.gpkg` oraz wyszukiwarka miejscowości, adresów i działek ULDK (`Ctrl+F` nad mapą, `Ctrl+D` okno wyszukiwarki).
* **Układy współrzędnych i konwertery:** precyzyjne przeliczenia w locie dla PL-1992, PL-2000 (strefy 5–8), UTM (33N–35N) i WGS84 oraz wbudowany konwerter map OziExplorer (`.map`) i GeoTIFF (`.tif`) do formatów MBTiles, GeoPackage, SQLiteDB, OruxMaps, JNX i KMZ.

## Pobieranie i wymagania

Program działa w trybie **portable (bez instalacji)** jako pojedynczy plik `MapoTero.exe`, dostarczany w archiwum ZIP wraz z katalogiem `warstwy` (definicje zbiorów map) oraz plikiem `Readme.txt`:

* 📥 **[Pobierz najnowszą wersję MapoTero (ZIP, Windows 64-bit)](https://github.com/Eksploracja/MapoTero/releases/latest):** pobierz i rozpakuj archiwum ZIP, a następnie uruchom `MapoTero.exe` (folder `warstwy` musi znajdować się obok pliku `.exe`).
* 📦 **[Wszystkie wydania, kody źródłowe i historia zmian (GitHub Releases)](https://github.com/Eksploracja/MapoTero/releases):** pełne archiwum wydań oraz sumy kontrolne SHA-256.
* 📖 **[Podręcznik użytkownika online](https://eksploracja.github.io/MapoTero/pomoc/):** 42 rozdziały instrukcji krok po kroku z opisem narzędzi, formatów i konfiguracji.

**Wymagania i pierwsze uruchomienie:**
* System Windows (64-bitowy).
* Środowisko uruchomieniowe **[.NET Desktop Runtime 10 (x64)](https://dotnet.microsoft.com/download/dotnet/10.0)** (jeśli nie jest zainstalowane, Windows zaproponuje jego automatyczne pobranie przy pierwszym uruchomieniu).
* **Okno Windows SmartScreen:** program open source nie ma płatnego certyfikatu wydawcy, więc przy pierwszym starcie może pojawić się monit *System Windows ochronił ten komputer* (kliknij **Więcej informacji** → **Uruchom mimo to**).

**Deinstalacja:** program nie używa instalatora ani nie zapisuje ustawień w Rejestrze Windows. Aby go usunąć, skasuj folder z plikiem `MapoTero.exe` (oraz opcjonalnie katalog danych użytkownika `%LocalAppData%\MapoTero`).

<details>
<summary>Opcja „Odblokuj” przed rozpakowaniem i weryfikacja pliku (SHA-256, VirusTotal)</summary>

Zamiast przeklikiwać okno SmartScreen przy pierwszym starcie, możesz przed rozpakowaniem kliknąć plik ZIP prawym przyciskiem myszy → **Właściwości** → zaznaczyć **Odblokuj** → **OK**.

Sumy kontrolne SHA-256 i wynik skanu VirusTotal znajdziesz w opisie każdego [wydania w Releases](https://github.com/Eksploracja/MapoTero/releases/latest), a ilustrowaną instrukcję krok po kroku w [podręczniku instalacji](https://eksploracja.github.io/MapoTero/pomoc/pierwsze-kroki/instalacja/#pierwsze-uruchomienie).

</details>

## Szybki start

### Opcja A: Szybki kreator map (polecana na start)

1. Uruchom **Szybki kreator map** skrótem `Ctrl+K`. Wybierz przeznaczenie mapy (telefon, Garmin, wydruk, GIS lub projekt CAD), a karta obok od razu pokaże docelowe formaty i zastosowania.
2. Wyszukaj miejsce, wczytaj trasę albo zaznacz prostokąt na mapie OpenStreetMap. Kółko przybliża i oddala mapę, a przeciągnięcie prawym przyciskiem zaznacza obszar. Możesz też kliknąć **Zaznacz obszar** i wskazać dwa narożniki lub przeciągnąć lewym przyciskiem. Uchwyty na obrysie zmieniają granice, a środkowy przenosi całe zaznaczenie. Jeśli wczytano poprzedni obszar, mapa pokazuje Polskę do czasu jego potwierdzenia.
3. Wybierz styl z listy po lewej; nad dużym podglądem od razu widać opis, skład warstw, suwaki krycia oraz przyciski miksera i edycji skal. Przełączaj podgląd między całym obszarem a zbliżeniem.
   W stylu **Rower i MTB** możesz osobno zaznaczyć **Trasy rowerowe** oraz **Trasy MTB**. Przy największym oddaleniu plik zawiera samą topografię GUGiK.
4. Po lewej ustaw plik wynikowy, wariant formatu, szczegółowość i opcje zaawansowane, a po prawej od razu sprawdź podgląd wybranego zasięgu oraz szacowany rozmiar, czas i komunikaty przed pobraniem. Kliknij **Generuj mapę** (lub **Konfiguruj Atlas…** dla atlasu). Po zapisie obsługiwany format możesz od razu wysłać na telefon kodem QR.
   Dla map kafelkowych kreator dobiera oddalenie tak, by krótszy bok mapy miał od około 96 pikseli, o ile pozwala na to rozdzielczość. Aby dodać dalsze oddalenie, zmień **Zoom od** w ustawieniach skal lub włącz **Własny zakres powiększeń kafli** dla mapy jednoskalowej.

### Opcja B: Tryb ręczny (pełna kontrola nad warstwami)

1. **Wybierz mapy i warstwy:** w drzewie *Wybierz mapy* po prawej stronie rozwiń grupę tematyczną (lub użyj pola *szukaj warstwy…*) i zaznacz warstwy. Pierwsza wybrana warstwa stanowi podkład, a kolejne nakładają się na nią. Możesz łączyć warstwy z różnych serwerów (WMS, WMTS i XYZ).
2. **Ustaw kolejność i krycie:** w panelu *Wybrane warstwy oraz ich kolejność* zmień kolejność przyciskami `▲` `▼` lub przeciągając myszą, dostosuj krycie albo kliknij `…`, aby otworzyć okno zaawansowane z trybami mieszania i podglądem na żywo.
3. **Zaznacz obszar:** kliknij **Zaznacz obszar** i wskaż dwa narożniki albo przeciągnij prawym przyciskiem myszy na mapie, wyszukaj miejscowość lub działkę (`Ctrl+F` nad mapą lub `Ctrl+D` w oknie) albo przeciągnij na okno plik trasy GPX/KML/KMZ/GPKG (lub poligon `.gpkg`), aby wyznaczyć korytarz wzdłuż trasy.
4. **Pobierz segmenty:** kliknij **„Pobierz segmenty”** w karcie *Stan sesji* albo naciśnij `F5`. Gdy czegoś brakuje (warstwy, obszaru, poprawnych parametrów), karta *Stan sesji* pokaże powód na czerwono. Format pobieranych segmentów oraz opcję *Przezroczyste tło* (dla PNG i GIF) wybierzesz bezpośrednio w karcie *Parametry segmentów*. Pliki trafią do osobnego podfolderu sesji wewnątrz katalogu `download` (ponowne kliknięcie wznawia sesję i dociąga wyłącznie brakujące segmenty).
5. **Wyeksportuj lub scal mapę:**
   * **Telefon, Garmin lub scalony arkusz:** otwórz *Eksport > Eksportuj mapę (telefon, Garmin, GIS)...* (`Ctrl+E`), *Eksport > Zapisz jako jeden arkusz...* (`Ctrl+L`) albo kliknij **Eksportuj pobraną mapę…** w karcie *Stan sesji* (przycisk jest widoczny także po pobraniu z brakami), aby zapisać mapę jako MBTiles, OGC GeoPackage (`.gpkg`), Garmin JNX/KMZ, SQLiteDB, OruxMaps albo scalony arkusz *GeoTIFF / JPEG / PNG* (format *Arkusz*). Z tego okna możesz także wysłać plik na telefon przez **Wi-Fi (kod QR)** lub zapisać prosto na podłączony **Garmin USB**.
   * **Łączenie pobranych sesji w mapę wieloskalową:** jeśli pobrałeś różne mapy dla tego samego terenu do osobnych folderów sesji, wybierz *Eksport > Połącz kilka sesji w mapę wieloskalową (MBTiles / GPKG)...* (lub kliknij *Wieloskalowy...* w oknie eksportu).
   * **Sprawdzenie zapisanego MBTiles.** Kliknij *Podgląd mapy* po zapisie lub wybierz *Eksport → Podgląd pliku MBTiles…*. Przesuwaj mapę myszą, zmieniaj powiększenie kółkiem lub wybierz poziom `z` z listy. Podgląd działa offline, a w miejscach bez zapisanych kafli widać tło.
   * **Programy CAD:** wybierz *Eksport > Eksport do CAD* (albo kliknij *Eksport do CAD…* w oknie eksportu), aby utworzyć rysunek DXF, skrypt `SCRIPT` (`.scr`) lub program LISP (`APPLOAD`) wstawiający mapę na warstwy `MAPOTERO_...` (przy dużej liczbie segmentów skorzystaj w tym oknie z przycisku *Utwórz arkusz…*, który domyślnie podpowiada JPEG z world file; ten sam zestaw plików CAD tworzy też Szybki kreator mapy dla celu *Projekt CAD*).
   * **Gotowe mapy z dysku (OziExplorer, GeoTIFF):** wybierz *Eksport > Konwertuj mapę z dysku (OziExplorer, GeoTIFF)...* albo przeciągnij plik `.map` / `.tif` na okno programu, aby przeliczyć je na MBTiles, GeoPackage, SQLiteDB, OruxMaps, Garmin KMZ lub JNX (z korektą obrazu i wysyłką).

   Okno eksportu pamięta ostatnio wybrany format i ma pole **Plik wynikowy**: domyślna nazwa pochodzi od sesji, przycisk *Zmień...* pozwala wybrać inną nazwę i folder, a przed zastąpieniem istniejącego pliku program pyta o zgodę.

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
* **Lasy Państwowe (Bank Danych o Lasach):** strefy *Zanocuj w lesie*, infrastruktura turystyczna i wiaty, dojazdy pożarowe, drzewostany, siedliska oraz obwody łowieckie.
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

Program jest wolnym oprogramowaniem udostępnianym na warunkach licencji **GNU General Public License v3 (GPLv3)**. Szczegóły znajdują się w pliku [LICENSE](LICENSE), a zestawienie bibliotek zewnętrznych w pliku [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

Zasady zgłaszania podatności opisuje [Polityka bezpieczeństwa (SECURITY.md)](SECURITY.md), a zasady podpisywania plików wykonywalnych i prywatności dokument [Code signing policy](CODE_SIGNING_POLICY.md).
