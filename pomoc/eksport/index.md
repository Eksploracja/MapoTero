---
title: Eksport mapy
nav_order: 12
has_children: true
description: "Zapis pobranej mapy w formatach dla odbiorników GPS i aplikacji mobilnych, kafelkowanego GeoTIFF, a także bezpośredni transfer przez Wi-Fi z kodem QR lub USB."
---

# Eksport mapy
{: .no_toc }

Zapis pobranej mapy w formatach dla odbiorników GPS i aplikacji mobilnych, kafelkowanego GeoTIFF, a także bezpośredni transfer przez Wi-Fi z kodem QR lub USB.
{: .fs-5 .fw-300 }

**Gdzie w programie:** menu *Eksport > Eksportuj mapę (telefon, Garmin, GIS)…* (<kbd>Ctrl</kbd>+<kbd>E</kbd>) albo przycisk **Eksportuj pobraną mapę…** w karcie *Stan sesji* okna głównego<br>
**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

## Najkrótsza droga

1. Pobierz segmenty mapy (sesja musi mieć plik `conf.txt`).
2. Naciśnij <kbd>Ctrl</kbd>+<kbd>E</kbd> (lub kliknij przycisk **Eksportuj pobraną mapę…**). Okno otworzy się z automatycznie wczytaną sesją.
3. Wybierz format docelowy (zob. [Wybór formatu](formaty/)).
4. Kliknij **Eksportuj**.
5. Po zakończeniu kliknij **Wyślij na telefon…** (dla kodów QR przez Wi-Fi albo wysyłki na Garmina przez USB). Pliki dla Garmina skopiujesz też przez *Eksport > Kopiuj mapę na Garmina (USB)…*.

![Okno eksportu mapy z ponumerowanymi sekcjami]({{ '/pomoc/obrazy/10-eksport-mapy.png' | relative_url }}){: loading="lazy" width="879" height="707"}

*Rysunek 1. Okno eksportu mapy programu MapoTero z ponumerowanymi sekcjami parametrów.*

| Nr | Sekcja okna | Opis |
|---|---|---|
| **1** | *Sesja źródłowa* | aktywna sesja (`conf.txt`), przycisk **Zmień sesję…** oraz zestawienie: siatka segmentów, rozdzielczość piksela, układ współrzędnych, źródło i folder |
| **2** | *Format mapy* | wybór formatu w trzech grupach: *Telefon i tablet* (**MBTiles**, **GeoPackage**, **SQLiteDB**, **OruxMaps**, **KMZ bez limitu**, **TrekBuddy `.tar`**), *Odbiornik Garmin* (**KMZ: Garmin Custom Maps**, **JNX: Garmin BirdsEye**) oraz *Arkusz rastrowy* (**GeoTIFF**, **GeoPDF ISO 32000**, **JPEG**, **PNG**) |
| **3** | *Opcje formatu* | dla formatów kafelkowych: poziomy powiększenia, kafle PNG, jakość JPEG oraz limit rozmiaru z przyciskiem **Dopasuj powiększenie** (dla *Arkusza* tutaj pojawiają się opcje arkusza i siatek) |
| **4** | *Wygląd, przezroczystość i nakładki* | korekta obrazu (m.in. filtr MIP dla Garmin), tryb nakładki, zamiana białego tła na przezroczyste, nakładki z innych folderów oraz przycisk **Nakładki wektorowe…** |
| **5** | *Plik wynikowy i podsumowanie* | nazwa pliku z przyciskiem **Zmień…**, szacowanie rozmiaru i dziennik komunikatów (tuż nad ramką znajduje się sekcja *Inne narzędzia eksportu*: **Atlas PDF…**, **Eksport do CAD…**, **Wieloskalowy MBTiles / GPKG…**) |
| **6** | Stały dolny pasek przycisków | **Pomoc** (<kbd>F1</kbd>), **Pokaż w folderze**, **Wyślij na telefon…**, **Do kolejki…** (zapisuje pełne ustawienia eksportu do [Kolejki zadań](../kolejka-zadan/)), **Eksportuj mapę** oraz **Zamknij** |

---

## Ważne możliwości eksportu

* **GeoPDF (ISO 32000):** w trybie *Arkusz* oraz w *Atlasie PDF* zapiszesz plik PDF z osadzoną georeferencją, gotowy do otwarcia w Avenza Maps i QGIS.
* **Nakładki wektorowe:** przycisk **Nakładki wektorowe…** pozwala wypalić na mapie własne pliki GPX, KML, KMZ, GeoJSON, GeoPackage i krótkie notatki (zob. [Nakładki wektorowe](nakladki-wektorowe/)).
* **Plik wynikowy i kolejka zadań:** pole **Plik wynikowy** z przyciskiem **Zmień…** pozwala wybrać nazwę i folder zapisu (przed nadpisaniem istniejącego pliku program pyta o zgodę). Przycisk **Do kolejki…** zapisuje w [Kolejce zadań](../kolejka-zadan/) te same ustawienia, których używa **Eksportuj mapę** (format arkusza, georeferencję, siatki, ślad, nakładki wektorowe i nakładki z innych sesji). Kolejny eksport do tego samego folderu automatycznie usuwa ukryte foldery robocze pozostałe po nagle zakończonym programie.
* **Podgląd pliku MBTiles offline:** po zapisie bazy `.mbtiles` (albo z menu *Eksport > Podgląd pliku MBTiles…*) możesz obejrzeć wygenerowane kafle bez internetu.

* **Bezpośredni transfer Wi-Fi z kodem QR:** po wygenerowaniu mapy przycisk **Wyślij na telefon…** uruchamia lokalny serwer i wyświetla kod QR. Skieruj aparat smartfona na ekran, aby pobrać mapę do telefonu bez kabla USB i bez wysyłania plików do chmury.
* **Wykrywanie odbiorników Garmin przez USB:** dla wyeksportowanych plików `.jnx` i `.kmz` przycisk **Wyślij na telefon…** (oraz polecenie *Eksport > Kopiuj mapę na Garmina (USB)…*) wykrywa podłączony odbiornik w trybie pamięci masowej USB i kopiuje plik do odpowiedniego folderu (`Garmin/CustomMaps` lub `Garmin/BirdsEye`).
* **Format OGC GeoPackage (.gpkg):** standard otwartej bazy danych kafelków Web Mercator (EPSG:3857), obsługiwany bezpośrednio przez aplikacje mobilne GIS (QField, Mergin Maps) oraz turystyczne (Locus Map, OruxMaps, QGIS).
* **Kafelkowany GeoTIFF z piramidami (Cloud-Optimized GeoTIFF):** po wybraniu *Arkusz > GeoTIFF* i zaznaczeniu *piramidy w GeoTIFF* powstaje plik z kafelkowaniem 256×256 i wewnętrznym łańcuchem pomniejszeń (IFD reduced overviews), który w QGIS, ArcGIS czy Avenza Maps otwiera się bez wczytywania całego obrazu do RAM.
* **Automatyczny podział KMZ na tomy:** przy eksporcie map przekraczających limit 100 kafli odbiornika Garmin program dzieli wynik na tomy (`_garmin_tom01_z_03.kmz`, `_garmin_tom02_z_03.kmz` itd.) bez obniżania rozdzielczości.
* **Dopasowanie do mniejszych ekranów:** na niskim ekranie przewijają się wyłącznie opcje eksportu, a dolny pasek z przyciskami **Eksportuj mapę**, **Do kolejki…** i **Zamknij** pozostaje stale widoczny.

---

## Komunikaty przy otwieraniu sesji

* *Segmenty gotowe do eksportu.* Wszystkie pliki sesji są kompletne.
* *W folderze jest plik error.txt: zestaw segmentów jest niekompletny…* Brakujące segmenty będą pustymi miejscami na mapie. Warto najpierw [dopobrać je w oknie głównym](../pobieranie/przebieg/#wznawianie).
* *Segmenty pobrane wzdłuż trasy (korytarz)…* Poza korytarzem trasy mapa będzie pusta (przezroczysta w kaflach PNG lub biała w JPEG).

---

## Pliki wynikowe

Domyślna nazwa pliku wynikowego (pole **Plik wynikowy** z przyciskiem **Zmień…**) pochodzi z nazwy folderu sesji (np. dla folderu `sesja_ortofotomapa_2026-11-25_101233`), dzięki czemu mapy zapisywane są od razu w folderze bieżącej sesji pod czytelnymi nazwami:

| Format | Przykładowa nazwa pliku |
|---|---|
| KMZ dla Garmin | `ortofotomapa_2026-11-25_101233_garmin.kmz` (lub `..._garmin_tom01_z_03.kmz`) |
| KMZ | `ortofotomapa_2026-11-25_101233.kmz` |
| Garmin BirdsEye | `ortofotomapa_2026-11-25_101233.jnx` |
| MBTiles | `ortofotomapa_2026-11-25_101233.mbtiles` |
| OGC GeoPackage | `ortofotomapa_2026-11-25_101233.gpkg` |
| SQLiteDB | `ortofotomapa_2026-11-25_101233.sqlitedb` |
| OruxMaps | folder `ortofotomapa_2026-11-25_101233_oruxmaps` |
| Arkusz GeoTIFF | `_scalone_segmenty_10x8.tif` |
| Paczka TrekBuddy | `ortofotomapa_2026-11-25_101233_trekbuddy.tar` |

W polu **Plik wynikowy** możesz przed eksportem wpisać własną nazwę lub wskazać inną lokalizację przyciskiem **Zmień…**.

---

## Czas trwania eksportu

Eksport trwa zazwyczaj od kilkunastu sekund do kilku minut, w zależności od liczby generowanych kafelków i wybranego formatu kompresji. Gdy plan przekracza 2 miliony kafli, program wyświetla ostrzeżenie z pytaniem o potwierdzenie. Puste kafle (np. poza wyznaczonym korytarzem trasy) są automatycznie pomijane, co znacząco skraca czas eksportu i zmniejsza rozmiar pliku.

---

➡️ **Kolejny krok:** [Szczegółowy przegląd formatów eksportu →](formaty/)

*Zobacz też: [Wieloskalowy MBTiles](../mbtiles-wielowarstwowy/) · [Eksport do CAD](../cad/) · [Scalanie segmentów w arkusz](../scalanie/)*
