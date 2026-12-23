---
title: Moje mapy i miejsce na dysku
nav_order: 8.5
description: "Lokalna biblioteka pobranych sesji i gotowych map, mapa zasięgów oraz kontrola zajętości dysku i czyszczenie buforów."
---

# Moje mapy i miejsce na dysku
{: .no_toc }

Okno *Moje mapy* zbiera w jednym miejscu pobrane sesje, gotowe pliki eksportów i informacje o zajętym miejscu na dysku. Pozwala wyszukiwać mapy po nazwie lub warstwie, obejrzeć ich zasięgi na jednej mapie oraz bezpiecznie wyczyścić bufory tymczasowe.
{: .fs-5 .fw-300 }

**Gdzie w programie:** menu *Narzędzia > Moje mapy…* oraz *Narzędzia > Miejsce na dysku…* (skrót do zakładki dysku). Także menu *Zmień ▾ > Znajdź moje mapy w tym obszarze…* w karcie *Obszar pobierania*.  
**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

## Najkrótsza droga

1. Otwórz menu *Narzędzia > Moje mapy…*.
2. Przy pierwszym uruchomieniu program indeksuje folder pobrań i zapisuje lokalny indeks w pliku SQLite.
3. Na liście **Biblioteka** wyszukaj mapę po nazwie albo warstwie. Możesz też przełączyć się na zakładkę **Mapa zasięgów** i kliknąć obrys interesującego Cię terenu.
4. Dwuklik wiersza lub obrysu otwiera wybraną mapę albo wczytuje jej sesję do okna głównego.

---

## Zakładka Biblioteka

![Okno Moje mapy — zakładka Biblioteka]({{ '/pomoc/obrazy/18-moje-mapy.png' | relative_url }}){: loading="lazy" width="1046" height="693"}

*Rysunek 1. Okno Moje mapy z listą zaindeksowanych sesji i gotowych map oraz przełącznikami widoków.*

Zakładka pokazuje wszystkie odnalezione sesje pobierania (foldery z plikiem `conf.txt`) oraz gotowe pliki map (`MBTiles`, `GeoPackage`, `GeoTIFF`, `SQLiteDB`, `KMZ`, `JNX`, `OruxMaps`, `PDF`).

| Element | Działanie |
|---|---|
| *Szukaj nazwy lub warstwy…* | filtruje wpisy według nazwy pliku, folderu sesji albo nazwy warstwy |
| Szybkie filtry rodzaju | przełączają widok między wszystkimi pozycjami, gotowymi mapami i sesjami pobierania |
| *Odśwież bibliotekę* | ponownie skanuje przypisane foldery i aktualizuje indeks oraz powiązania |
| *Foldery…* | otwiera okno zarządzania monitorowanymi katalogami (*Dodaj folder…*, *Zmień lokalizację…*, *Odłącz*, *Skanuj wybrany folder*) |
| Sortowanie kolumn | porządkuje listę według nazwy, rodzaju, rozmiaru, daty albo kompletności |

### Powiązania eksportów z sesjami

Gdy eksportujesz mapę z sesji, program zapisuje dwustronne powiązanie w pliku `powiazania.json`. W oknie *Moje mapy* widać, które gotowe pliki powstały z danej sesji i z której sesji pochodzi wskazany plik. Zaznaczenie wiersza wyświetla szczegóły źródła, lokalizację na dysku i stan kompletności segmentów.

---

## Zakładka Mapa zasięgów

Mapa zasięgów wyświetla obrysy wszystkich zaindeksowanych sesji i gotowych map na jednym widoku. Korzysta ze wspólnych filtrów i przełącznika rodzaju ustawionych na zakładce *Biblioteka*.

* **Kolory obrysów:** osobny kolor oznacza gotowe mapy, sesje kompletne i sesje z brakami. Obrys narysowany linią przerywaną oznacza zasięg szacowany na podstawie dostępnych metadanych.
* **Podkład OpenStreetMap:** opcjonalny przełącznik włącza podkład online. Gdy jest wyłączony, mapa zasięgów działa lokalnie bez połączenia z internetem.
* **Nakładające się mapy:** kliknięcie w miejscu, gdzie leży kilka obrysów, otwiera listę wyboru konkretnej mapy.
* **Nawigacja:** dwuklik na obrysie otwiera mapę albo sesję. Przycisk **Pokaż na liście** przenosi zaznaczenie do zakładki *Biblioteka*, a **Pokaż wszystkie zasięgi** dopasowuje widok do całości zbioru.

---

## Zakładka Miejsce na dysku

Zakładka pokazuje rozkład zajętego miejsca dla wybranego woluminu (dysku). Przed pierwszym użyciem kliknij **Analizuj**. Po zmianie monitorowanych folderów albo przerwaniu skanowania program oznacza raport jako nieaktualny i prosi o kliknięcie **Odśwież analizę**.

Na liście zobaczysz osobno:

* pobrane segmenty sesji,
* gotowe pliki eksportów,
* bufory tymczasowe (miniatury biblioteki, obrazy podglądu galerii `galeria_cache`, tymczasowe kafle `_kafle_wmts`).

### Czyszczenie buforów

Przycisk otwiera okno **Czyszczenie buforów**, w którym zaznaczasz tylko te kategorie, które chcesz usunąć:

* **Miniatury w oknie „Moje mapy”** (program utworzy je ponownie przy kolejnym skanowaniu),
* **Obrazy podglądu w galerii warstw** (folder `galeria_cache`, z zachowaniem pliku `warstwy.json`),
* **Kafle WMTS zakończonych sesji** (foldery `_kafle_wmts`; gotowe segmenty map zostają),
* **Zapamiętane mapy tła**: przycisk *Usuń zapamiętane mapy tła przy starcie* usuwa bufor podkładów okna głównego przed otwarciem okna głównego podczas kolejnego uruchomienia, gdy pliki nie są zajęte przez kontrolkę mapy.

{: .uwaga }
Czyszczenie buforów usuwa wyłącznie dane odtwarzalne i tymczasowe. Twoje sesje pobierania (`conf.txt`, segmenty) oraz wyeksportowane pliki map zostają na dysku.

---

*Zobacz też: [Sesje pobierania](../sesje/) · [Gdzie program zapisuje dane](../pierwsze-kroki/dane-programu/) · [Kolejka zadań i serie map](../kolejka-zadan/)*
