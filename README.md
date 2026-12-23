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

**W przygotowaniu.** W pustej sesji program wyróżnia nagłówek „Katalog warstw”. Po wybraniu warstwy wskazuje przycisk „Zaznacz obszar”, jeśli brakuje obszaru i zaznaczanie na mapie jest dostępne. Katalog warstw zyskał widoki **Ulubione** (`★`) i **Ostatnie** (`◷`) w nagłówku karty, menu pod prawym przyciskiem myszy (`Shift+F10`) z porządkowaniem ulubionych i zarządzaniem historią oraz okno **Sprawdź działanie warstwy…** z miniaturą próbki i bezpiecznym raportem diagnostycznym. Dodano także **rysowanie i edycję obszarów** (wielobok, korytarz, koło) zapisywanych w `obszar.json` oraz w „Moich obszarach”, okno **Moje mapy** (w menu **Narzędzia → Moje mapy… / Miejsce na dysku…**: lokalny indeks, dwustronne powiązania map i sesji, zarządzanie folderami, interaktywna **Mapa zasięgów** ze współdzielonymi filtrami, szybkim przełącznikiem rodzaju, legendą kolorów, wyborem nakładających się map po kliknięciu, otwieraniem dwuklikiem i opcjonalnym podkładem OpenStreetMap oraz zakładka **Miejsce na dysku** z wyborem woluminu i kontrolowanym zwalnianiem miejsca), **kolejkę zadań i serie map** z możliwością wstrzymania i wznowienia po restarcie, eksport **georeferencyjnego PDF (GeoPDF ISO 32000)** dla Avenza Maps i QGIS (w *Atlasie PDF* oraz jako pojedynczy arkusz w *Eksporcie mapy*) oraz **wypalanie własnych nakładek wektorowych** (GPX, KML, KMZ, GeoJSON, GeoPackage, punkty POI, ślady, działki z numerami i notatki) na wszystkie formaty map i w Atlasie PDF. Przycisk **Do kolejki…** w oknie *Eksport mapy* zapisuje w zadaniu te same ustawienia, których używa „Eksportuj mapę”: format arkusza, georeferencję, siatki, ślad oraz nakładki wektorowe i nakładki z innych sesji. Kolejny eksport do tego samego folderu usuwa ukryte foldery robocze pozostałe po nagle zakończonym programie. Na niskim ekranie w oknie *Eksport mapy* przewijają się same opcje, a przyciski „Eksportuj mapę”, „Do kolejki…” i „Zamknij” są stale widoczne. Okno *Kolejka zadań* ma pod listą przyciski **Edytuj…**, **Wyżej**, **Niżej**, **Wznów / ponów** i **Usuń z listy**, dwuklik otwiera edycję zadania, a klawisz `Delete` usuwa je po potwierdzeniu. Okno *Przygotuj serię map* zaznacza na początku tylko bieżącą kompozycję i pokazuje na przycisku, ile zadań trafi do kolejki. Okno zwalniania miejsca opisuje bufory zrozumiałymi nazwami. Okna narzędzi mają teraz jednakowy wygląd: białe przyciski, granatowy przycisk głównej czynności, ikonę programu i te same kolory błędów, ostrzeżeń i potwierdzeń. Komunikat o niewykrytym odbiorniku Garmin jest dzięki temu czytelny. Kolejka zadań pyta o potwierdzenie przy każdym usuwaniu zadania z listy, także przyciskiem i z menu, a podgląd wczytanego poligonu podaje pełne nazwy układów, np. „PL-1992 (EPSG:2180)”. Szybki kreator mapy pokazuje nazwy warstw z katalogu zamiast nazw technicznych i ostrzega, gdy serwer nie ma danych w wybranym miejscu.

**Wydanie 3.20 (grudzień 2026).** Pełna lista zmian i archiwum do pobrania w [GitHub Releases (v3.20)](https://github.com/Eksploracja/MapoTero/releases/tag/v3.20).

* **Nowe okno powitalne („Jak chcesz zacząć?”):** czytelny wybór między *Szybkim kreatorem mapy* a *Oknem głównym (trybem zaawansowanym)* przy pierwszym starcie oraz w menu *Pomoc → Sposób pracy przy starcie…*.
* **Ponawianie pustych warstw:** gdy serwer WMS chwilowo odeśle pusty podkład lub cieniowanie (np. skany map z 1965 r.), program automatycznie ponawia warstwę i składa segment od nowa w trzech rundach z rosnącą przerwą, a przed scaleniem pozwala ponowić brakujące warstwy.
* **Kontrola widoczności warstw i dobór cieniowania:** mikser sprawdza na próbce podglądu, czy żadna warstwa nie jest całkowicie zasłonięta, i dobiera łagodniejsze cieniowanie (*Mnożenie* 70%) dla map z przewagą białego papieru.
* **Podgląd zapisanych map MBTiles offline:** wbudowana przeglądarka zapisanych plików `.mbtiles` (przesuwanie, przybliżanie kółkiem, przełączanie poziomów `z`), dostępna od razu po zapisie oraz w menu *Eksport*.
* **Usprawnienia Szybkiego kreatora mapy i eksportu:** krótkie opisy stylów na liście z pełnym składem w podpowiedzi, automatyczne najniższe powiększenie dobrane do obszaru, dwie zakładki dodawania serwerów (*Katalog* i *Własny adres URL*), pomijanie segmentów poza obrysem poligonu oraz ochrona przed przypadkowym uruchomieniem bardzo dużego pobierania.
* **Prywatność i przejrzystość wydań:** usunięto automatyczne sprawdzanie aktualizacji w tle (brak połączeń bez działania użytkownika), dodano dokumentację bezpieczeństwa i licencji ([CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md), [SECURITY.md](SECURITY.md), [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)) oraz ujednolicono metadane pliku `MapoTero.exe`.

## Co zrobisz w MapoTero?

| Zastosowanie | Formaty wyjściowe | Przykładowe aplikacje i urządzenia |
| --- | --- | --- |
| **Mapy offline w telefonie** | MBTiles (także wielowarstwowe i wieloskalowe), OGC GeoPackage (`.gpkg`), SQLiteDB, OruxMaps | Locus Map, OsmAnd, OruxMaps, QField, Mergin Maps, Avenza Maps |
| **Odbiorniki Garmin** | Garmin BirdsEye (`.jnx` bez limitu 100 kafli), Garmin Custom Maps (`.kmz` z `z-order`, dzieleniem na tomy i przezroczystym PNG) | Urządzenia Garmin (bezpośredni zapis przez USB) |
| **Praca w GIS i wydruki** | Atlas PDF (A4, GeoPDF), pojedynczy arkusz GeoPDF (ISO 32000), kafelkowany GeoTIFF z piramidą pomniejszeń (COG), scalony JPEG / PNG oraz pojedyncze segmenty z georeferencją | [QGIS](https://www.qgis.org/), ArcGIS, Avenza Maps, [Google Earth](https://www.google.pl/intl/pl/earth/) |
| **Podkłady do CAD** | Rysunek DXF (R2000) z obrysem, siatką i numeracją, skrypt SCR oraz program LISP (`.lsp`) | AutoCAD, AutoCAD LT, BricsCAD, ZWCAD |

![Przykład działania mapy wieloskalowej w telefonie – Góra Ślęża](pomoc/obrazy/11-mapa-wieloskalowa-przyklad.gif)

*Przykład działania mapy wieloskalowej w telefonie: jedna baza MBTiles lub GeoPackage automatycznie przełącza mapy wraz ze zmianą powiększenia (od skali 1:50 000 przez 1:25 000 i 1:10 000 po cieniowanie rzeźby LiDAR i ortofotomapę wysokiej rozdzielczości).*

### Najważniejsze możliwości

* **Mapy wieloskalowe w jednym pliku:** jedna baza MBTiles lub GeoPackage zastępuje kilka osobnych map – w telefonie przybliżasz, a mapa automatycznie przełącza się z widoku ogólnego na szczegółowe topo, cieniowanie rzeźby LiDAR i ortofotomapę wysokiej rozdzielczości.
* **Szybki kreator map (`Ctrl+K`):** prowadzi przez wybór celu, obszaru, stylu i zapisu, z dużym podglądem terenu i granic pliku wynikowego przed pobraniem.
* **Transfer na telefon przez Wi-Fi i kod QR:** bez kabla USB i bez zewnętrznej chmury. Wystarczy zeskanować kod QR aparatem telefonu, aby pobrać mapę bezpośrednio przez sieć lokalną.
* **Własne kompozycje i szybki wybór warstw:** łączenie warstw z różnych serwerów (WMS, WMTS i XYZ razem), widoki *Ulubione* (`★`) i *Ostatnie* (`◷`) w katalogu, wbudowana diagnostyka pojedynczej warstwy (*Sprawdź działanie warstwy…*), regulacja krycia, tryby mieszania (w tym *7 Rzeźba terenu* dla cieniowania LiDAR) oraz podgląd efektu na żywo.
* **Pobieranie tylko potrzebnego obszaru:** siatka segmentów (do 2048×2048 px) z przesuwanymi uchwytami, rysowanie i edycja własnych obrysów (wielobok – także wieloczęściowy i z wykluczeniami/otworami, ręczny korytarz, koło, bufory wokół punktów GPX), korytarz wzdłuż trasy GPX/KML/KMZ/GPKG, obrys z pliku `.gpkg`, zapis w *Moich obszarach* oraz wyszukiwarka miejscowości, adresów i działek ULDK (`Ctrl+F` nad mapą, `Ctrl+D` okno wyszukiwarki).
* **Biblioteka map, miejsce na dysku i kolejka zadań:** okno *Narzędzia → Moje mapy…* / *Miejsce na dysku…* (lokalny indeks sesji, MBTiles i GeoTIFF, mapa zasięgów, powiązania eksportów z sesjami i kontrolowane czyszczenie buforów) oraz *Sesja pobierania → Kolejka zadań…* / *Przygotuj serię map…* (z wstrzymywaniem, wznowieniem po restarcie, eksportem wielu stylów/obszarów/formatów i obsługą `--seria` w CLI).
* **Układy współrzędnych i konwertery:** precyzyjne przeliczenia w locie dla PL-1992, PL-2000 (strefy 5–8), UTM (33N–35N) i WGS84 oraz wbudowany konwerter map OziExplorer (`.map`) i GeoTIFF (`.tif`) do formatów MBTiles, GeoPackage, SQLiteDB, OruxMaps, JNX i KMZ.

## Pobieranie i wymagania

Program działa w trybie **portable (bez instalacji)** jako pojedynczy plik `MapoTero.exe`, dostarczany w archiwum ZIP wraz z katalogiem `warstwy` (definicje zbiorów map) oraz plikiem `Readme.txt`:

* 📥 **[Pobierz najnowszą wersję MapoTero (ZIP, Windows 64-bit)](https://github.com/Eksploracja/MapoTero/releases/latest):** pobierz i rozpakuj archiwum ZIP, a następnie uruchom `MapoTero.exe` (folder `warstwy` musi znajdować się obok pliku `.exe`).
* 📦 **[Wszystkie wydania, kody źródłowe i historia zmian (GitHub Releases)](https://github.com/Eksploracja/MapoTero/releases):** pełne archiwum wydań oraz sumy kontrolne SHA-256.
* 📖 **[Podręcznik użytkownika online](https://eksploracja.github.io/MapoTero/pomoc/):** 46 stron instrukcji krok po kroku z opisem narzędzi, formatów i konfiguracji.

**Wymagania i pierwsze uruchomienie:**
* System Windows (64-bitowy).
* Środowisko uruchomieniowe **[.NET Desktop Runtime 10 (x64)](https://dotnet.microsoft.com/download/dotnet/10.0)** (jeśli nie jest zainstalowane, Windows zaproponuje jego automatyczne pobranie przy pierwszym uruchomieniu).
* **Okno Windows SmartScreen:** program open source nie ma płatnego certyfikatu wydawcy, więc przy pierwszym starcie może pojawić się monit *System Windows ochronił ten komputer* (kliknij **Więcej informacji** → **Uruchom mimo to**).

**Deinstalacja:** program nie używa instalatora ani nie zapisuje ustawień w Rejestrze Windows. Aby go usunąć w całości, skasuj folder z plikiem `MapoTero.exe`, a opcjonalnie także katalogi `%LocalAppData%\MapoTero` (ustawienia, bufor kafli mapy bazowej i bufor galerii) oraz `%TEMP%\.net\MapoTero` (gdzie .NET wypakowuje natywną bibliotekę `SQLite.Interop.dll`). Wersje do 3.20 zapisywały bufor kafli w `%LocalAppData%\GMap.NET`: ten folder możesz usunąć, jeśli nie używasz innych programów opartych na bibliotece GMap.NET.

<details>
<summary>Opcja „Odblokuj” przed rozpakowaniem i weryfikacja pliku (SHA-256, VirusTotal)</summary>

Zamiast przeklikiwać okno SmartScreen przy pierwszym starcie, możesz przed rozpakowaniem kliknąć plik ZIP prawym przyciskiem myszy → **Właściwości** → zaznaczyć **Odblokuj** → **OK**.

Sumy kontrolne SHA-256 i wynik skanu VirusTotal znajdziesz w opisie każdego [wydania w Releases](https://github.com/Eksploracja/MapoTero/releases/latest), a ilustrowaną instrukcję krok po kroku w [podręczniku instalacji](https://eksploracja.github.io/MapoTero/pomoc/pierwsze-kroki/instalacja/#pierwsze-uruchomienie).

Kod jest publiczny, a plik `MapoTero.exe` powstaje automatycznie w GitHub Actions (nie na prywatnym komputerze). Jeśli masz wątpliwości, możesz sprawdzić wynik skanu VirusTotal, poprosić asystenta AI o przegląd repozytorium albo uruchomić program na próbę w **Piaskownicy systemu Windows (Windows Sandbox)** lub na maszynie wirtualnej.

</details>

## Szybki start

### Opcja A: Szybki kreator map (polecana na start)

1. Uruchom **Szybki kreator map** skrótem `Ctrl+K`. Wybierz przeznaczenie mapy (telefon, Garmin, wydruk, GIS lub projekt CAD), a karta obok od razu pokaże docelowe formaty i zastosowania.
2. Wyszukaj miejsce, wczytaj trasę albo zaznacz prostokąt na mapie OpenStreetMap. Kółko przybliża i oddala mapę, a przeciągnięcie prawym przyciskiem zaznacza obszar. Możesz też kliknąć **Zaznacz obszar** i wskazać dwa narożniki lub przeciągnąć lewym przyciskiem. Uchwyty na obrysie zmieniają granice, a środkowy przenosi całe zaznaczenie. Jeśli wczytano poprzedni obszar, mapa pokazuje Polskę do czasu jego potwierdzenia.
3. Wybierz styl z listy po lewej; nad dużym podglądem od razu widać opis, skład warstw, suwaki krycia oraz przyciski miksera i edycji skal. Przełączaj podgląd między całym obszarem a zbliżeniem.
   W stylu **Rower i MTB** możesz osobno zaznaczyć **Trasy rowerowe** oraz **Trasy MTB**. Przy największym oddaleniu plik zawiera samą topografię GUGiK.
4. Po lewej ustaw plik wynikowy, wariant formatu, szczegółowość i opcje zaawansowane, a po prawej od razu sprawdź podgląd wybranego zasięgu oraz szacowany rozmiar, czas i komunikaty przed pobraniem. Kliknij **Generuj mapę** (lub **Konfiguruj Atlas…** dla atlasu). Po zapisie obsługiwany format możesz od razu wysłać na telefon kodem QR.
   Dla map kafelkowych kreator dobiera oddalenie tak, by krótszy bok mapy miał od około 96 pikseli, o ile pozwala na to rozdzielczość. Aby dodać dalsze oddalenie, zmień **Powiększenie od** w ustawieniach skal lub włącz **Własny zakres powiększeń kafli** dla mapy jednoskalowej.

### Opcja B: Tryb ręczny (pełna kontrola nad warstwami)

1. **Wybierz mapy i warstwy.** W wyróżnionym *Katalogu warstw* po prawej stronie rozwiń grupę tematyczną (na samej górze czeka gałąź *★ Ulubione*, zwinięta gdy pusta i rozwijana po dodaniu ulubionych), przełącz widok na *Ulubione* (`★`) lub *Ostatnie* (`◷`) albo użyj pola *Szukaj warstwy…*. Pod prawym przyciskiem myszy (`Shift+F10`) przypniesz ulubione i sprawdzisz działanie pojedynczej warstwy (*Sprawdź działanie warstwy…*). Zaznacz pole przy nazwie warstwy — pierwsza wybrana warstwa stanowi podkład, a kolejne nakładają się na nią (WMS, WMTS i XYZ razem).
2. **Ustaw kolejność i krycie:** w panelu *Wybrane warstwy oraz ich kolejność* zmień kolejność przyciskami `▲` `▼` lub przeciągając myszą, dostosuj krycie albo kliknij `…`, aby otworzyć okno zaawansowane z trybami mieszania i podglądem na żywo.
3. **Zaznacz obszar:** kliknij **Zaznacz obszar** i wskaż dwa narożniki albo przeciągnij prawym przyciskiem myszy na mapie, użyj menu **Zmień ▾** (rysowanie wieloboku z częściami i wykluczeniami, korytarza, koła lub punktów buforowych, import GPX/KML/GeoJSON/GPKG, *Moje obszary*, *Znajdź moje mapy w tym obszarze…*) albo wyszukaj miejscowość/działkę (`Ctrl+F` nad mapą lub `Ctrl+D`).
4. **Pobierz segmenty (albo dodaj do kolejki):** kliknij **„Pobierz segmenty”** w karcie *Stan sesji* (`F5`) albo dodaj mapę/serię do **Kolejki zadań** (*Sesja pobierania → Dodaj do kolejki…* / *Przygotuj serię map…*). Gdy czegoś brakuje, karta *Stan sesji* pokaże powód na czerwono. Pliki trafią do podfolderu sesji w `download` wraz z geometrią obszaru (`obszar.json`), a ponowne uruchomienie dociąga wyłącznie brakujące segmenty. Zapisane sesje, mapy i zajętość dysku przeglądasz w *Narzędzia → Moje mapy…* oraz *Miejsce na dysku…*.
5. **Wyeksportuj lub scal mapę:**
   * **Telefon, Garmin lub scalony arkusz:** otwórz *Eksport > Eksportuj mapę (telefon, Garmin, GIS)...* (`Ctrl+E`), *Eksport > Zapisz jako jeden arkusz...* (`Ctrl+L`) albo kliknij **Eksportuj pobraną mapę…** w karcie *Stan sesji* (przycisk jest widoczny także po pobraniu z brakami), aby zapisać mapę jako MBTiles, OGC GeoPackage (`.gpkg`), Garmin JNX/KMZ, SQLiteDB, OruxMaps albo scalony arkusz *GeoTIFF / JPEG / PNG / GeoPDF* (format *Arkusz*). Przycisk **Nakładki wektorowe…** pozwala nałożyć przed eksportem własne pliki GPX, KML, KMZ, GeoJSON, GeoPackage (punkty POI, ślady, poligony/działki z etykietami) oraz krótkie notatki. Gdy układ lub kolejność współrzędnych w pliku GeoJSON budzi wątpliwości, program po wczytaniu prosi o sprawdzenie położenia nakładki. Z tego okna możesz także wysłać plik na telefon przez **Wi-Fi (kod QR)** lub zapisać prosto na podłączony **Garmin USB**.
   * **Eksport przez kolejkę:** w oknie eksportu kliknij **Do kolejki…** zamiast *Eksportuj mapę*, a potem **Uruchom** w oknie *Sesja pobierania → Kolejka zadań…*. Mapa powstaje z tymi samymi ustawieniami co przy eksporcie z okna, także po ponownym uruchomieniu programu. Kolejność zadań zmienisz przyciskami **Wyżej** i **Niżej**, a zadanie z błędem uruchomisz jeszcze raz przyciskiem **Wznów / ponów** i poleceniem **Uruchom**. Gdy plik śladu, plik widocznej nakładki albo folder nakładki z innej sesji zmieni się lub zniknie po dodaniu zadania, zadanie dostaje stan „Wymaga decyzji” z nazwą tego pliku lub folderu i mapa nie powstaje. Przywróć wtedy plik i wznów zadanie albo dodaj eksport ponownie. Kolejka nie nadpisuje istniejących map, ale arkusze tej samej mapy w kilku formatach mogą mieć wspólny plik `.prj`. Nie przyjmuje sesji pobranych w dawnym trybie TrekBuddy.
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
