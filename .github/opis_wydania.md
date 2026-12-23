## Najważniejsze zmiany w wersji 3.21

* **Katalog warstw — Ulubione, Ostatnie i diagnostyka:** widoki **Ulubione** (`★`) i **Ostatnie** (`◷`) w katalogu warstw, menu kontekstowe (`Shift+F10`) oraz okno **Sprawdź działanie warstwy…** z miniaturą próbki i bezpiecznym raportem diagnostycznym.
* **Rysowanie i edycja obszarów na mapie:** własne obrysy (wielobok, korytarz, koło, bufory punktów GPX) zapisywane w `obszar.json` i w *Moich obszarach*, z podglądem układów współrzędnych.
* **Moje mapy i Miejsce na dysku:** lokalny indeks sesji, MBTiles i GeoTIFF (*Narzędzia → Moje mapy…*), interaktywna **Mapa zasięgów** z filtrami i podkładem OSM, dwustronne powiązania eksportów z sesjami oraz kontrolowane zwalnianie miejsca w buforach.
* **Kolejka zadań i serie map:** wstrzymywanie i wznawianie kolejki po restarcie, przycisk **Do kolejki…** w oknie *Eksport mapy* (z pełnymi ustawieniami arkusza, siatek, śladu i nakładek) oraz przygotowywanie serii map dla wielu stylów i formatów.
* **GeoPDF (ISO 32000) i nakładki wektorowe:** eksport georeferencyjnego PDF dla Avenza Maps i QGIS (w *Atlasie PDF* i jako pojedynczy arkusz) oraz wypalanie własnych nakładek wektorowych (GPX, KML/KMZ, GeoJSON, GeoPackage, punkty POI, działki z etykietami i notatki) na wszystkie formaty map.
* **Spójny interfejs, pomoc (`F1`) i Szybki kreator:** ujednolicony wygląd okien narzędzi (także na niskich ekranach), przycisk **Pomoc** i skrót `F1` we wszystkich nowych oknach, nazwy warstw z katalogu i ostrzeżenie o pustym podglądzie w Szybkim kreatorze.
* **Nowszy SQLite, prostsza deinstalacja i bezpieczniejsze wydania:** silnik SQLite 3.46.1, przeniesienie bufora kafli mapy bazowej do `%LocalAppData%\MapoTero`, usunięcie nieużywanego `sni.dll` oraz pliki blokady NuGet i poświadczenie pochodzenia (build provenance) w GitHub Actions.

<!-- SHA256 -->

---

**Pobieranie:** [MapoTero_v3.21.zip](https://github.com/Eksploracja/MapoTero/releases/download/v3.21/MapoTero_v3.21.zip) — rozpakuj i uruchom `MapoTero.exe` (tryb portable, wymaga [.NET Desktop Runtime 10 x64](https://dotnet.microsoft.com/download/dotnet/10.0)).  
[Instrukcja instalacji, SmartScreen i deinstalacja](https://eksploracja.github.io/MapoTero/pomoc/pierwsze-kroki/instalacja/) · [Pełna historia zmian (CHANGELOG)](https://github.com/Eksploracja/MapoTero/blob/master/CHANGELOG.md) · [Code signing policy](https://github.com/Eksploracja/MapoTero/blob/master/CODE_SIGNING_POLICY.md) · [Security policy](https://github.com/Eksploracja/MapoTero/blob/master/SECURITY.md) · [Third-party notices](https://github.com/Eksploracja/MapoTero/blob/master/THIRD_PARTY_NOTICES.md)
