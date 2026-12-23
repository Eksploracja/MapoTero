---
title: Kolejka zadań i serie map
nav_order: 8.7
description: "Automatyczne pobieranie i eksport wielu map po kolei, wstrzymywanie i wznawianie po restarcie oraz tworzenie serii map w oknie i wierszu poleceń."
---

# Kolejka zadań i serie map
{: .no_toc }

Kolejka zadań wykonuje po kolei wiele pobrań i eksportów bez pilnowania każdego etapu. Zapisuje swój stan na dysku w bazie `kolejka.sqlite`, więc przerwane zadania wznowisz po ponownym uruchomieniu programu.
{: .fs-5 .fw-300 }

**Gdzie w programie:** menu *Sesja pobierania > Dodaj do kolejki…*, *Sesja pobierania > Przygotuj serię map…* oraz *Sesja pobierania > Kolejka zadań…* (przy aktywnych zadaniach nazwa pozycji pokazuje ich liczbę).  
**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

## Najkrótsza droga

1. Ustaw warstwy, obszar i parametry pobierania w oknie głównym.
2. Wybierz *Sesja pobierania > Dodaj do kolejki…* albo przycisk **+ Dodaj z okna głównego** w oknie kolejki.
3. Wskaż rodzaj zadania (pobranie segmentów, pobranie z eksportem do MBTiles albo eksport istniejącej sesji).
4. Powtórz dla kolejnych obszarów lub map i kliknij **▶ Uruchom** w oknie **Kolejka zadań**.

---

## Okno Kolejka zadań

![Okno Kolejka zadań]({{ '/pomoc/obrazy/19-kolejka-zadan.png' | relative_url }}){: loading="lazy" width="846" height="513"}

*Rysunek 1. Okno Kolejka zadań z przyciskami sterowania, zarządzania listą i podglądu postępu.*

Kolejka uruchamia zadania jedno po drugim, sprawdzając wolne miejsce na dysku i blokując zasoby, z których akurat korzysta inne okno. Przy polityce bez nadpisywania zapisuje nowe pliki obok istniejących, zamiast je zastępować.

| Przycisk lub polecenie | Działanie |
|---|---|
| **▶ Uruchom** | uruchamia oczekujące zadania w kolejności z listy |
| **⏸ Wstrzymaj po zadaniu** | kończy bieżące zadanie i zatrzymuje kolejkę przed następnym |
| **■ Przerwij i wstrzymaj** | natychmiast przerywa aktywne pobieranie albo eksport i zachowuje stan do wznowienia |
| **+ Dodaj z okna głównego** | otwiera okno dodawania zadania dla bieżącej sesji |
| **Edytuj…** (pod listą) | zmienia nazwę lub lokalizację zaznaczonego zadania; to samo robi dwuklik na liście |
| **Wyżej**, **Niżej** | zmienia kolejność wykonywania |
| **Wznów / ponów** | wznawia wstrzymane zadanie albo ponawia zadanie z błędem |
| **Usuń z listy** | usuwa zadanie z kolejki po potwierdzeniu; tak samo działa klawisz `Delete` |
| **Raport** | otwiera podsumowanie wykonania zadań z przyciskami **Kopiuj raport** i **Ponów nieudane** |

Menu kontekstowe wiersza (prawy przycisk myszy) zawiera polecenia *Zmień nazwę lub lokalizację…*, *Przesuń wyżej*, *Przesuń niżej*, *Wznów / Ponów*, *Powiel zadanie*, *Anuluj zadanie*, *Otwórz folder sesji*, *Pokaż folder wyniku* oraz *Usuń z listy*.

{: .informacja }
Jeśli zamkniesz program podczas pracy kolejki, pojawi się pytanie o wstrzymanie po bieżącym zadaniu i bezpieczne zamknięcie. Po kolejnym uruchomieniu zadania czekają na wznowienie.

---

## Dodawanie eksportu z okna Eksport mapy

W oknie [Eksport mapy](../eksport/) możesz kliknąć **Do kolejki…** zamiast natychmiastowego eksportu. Zadanie zapisuje pełny zestaw ustawień używanych przez przycisk **Eksportuj mapę**: format arkusza, podział KMZ na tomy, pliki georeferencji, usuwanie białego tła, siatkę kilometrową i heksagonalną, ślad trasy oraz nakładki wektorowe i nakładki z innych sesji. Kolejka nie przyjmuje sesji pobranych w dawnym trybie TrekBuddy.

* **Stan „Wymaga decyzji”:** jeśli po dodaniu zadania plik śladu, plik widocznej nakładki wektorowej albo folder nakładki z innej sesji zmieni się lub zniknie, zadanie zatrzymuje się w stanie **Wymaga decyzji** z nazwą tego pliku lub folderu, a mapa nie powstaje. Przywróć brakujący plik i użyj **Wznów / ponów** albo dodaj eksport ponownie.

---

## Przygotuj serię map

Okno *Przygotuj serię map…* generuje od razu cały zestaw zadań do kolejki i pozwala zapisać szablon serii w pliku `*.mapotero-seria.json`. Obsługuje trzy tryby pracy:

1. **Jeden obszar, wiele wariantów rozdzielczości/formatu:** dla tego samego terenu tworzy osobne zadania o różnych parametrach lub stylach z szablonów. Na początku zaznaczona jest tylko bieżąca kompozycja; zaznacz kolejne style, które chcesz dodać.
2. **Jeden styl, wiele obszarów:** pobiera wybraną kompozycję warstw dla listy wskazanych obszarów.
3. **Jedno pobranie, wiele formatów wynikowych:** najpierw raz pobiera segmenty sesji, a potem eksportuje je do kilku wskazanych formatów (na przykład MBTiles, GeoPackage, JNX, CAD lub Atlas PDF).

Przycisk dodawania podaje liczbę zadań, na przykład **Dodaj do kolejki: 3 zadania**. Zapisana seria wielu stylów zawiera tylko zaznaczone style.

Przycisk **Odśwież podgląd** pokazuje pełną listę zadań, które trafią do kolejki, razem z szacowanym rozmiarem.

### Uruchamianie serii z wiersza poleceń (CLI)

Zapisany plik serii `*.mapotero-seria.json` możesz uruchomić bez ręcznego przeklikiwania okien, przekazując parametr `--seria`:

```text
MapoTero.exe --seria "C:\Mapy\wycieczka.mapotero-seria.json"
```

Opcjonalna flaga `--nadpisz` pozwala zastępować istniejące pliki wynikowe bez pytania (pozostałe flagi wiersza poleceń opisuje rozdział [Formaty plików](../formaty-plikow/)).

---

*Zobacz też: [Sesje pobierania](../sesje/) · [Moje mapy i miejsce na dysku](../moje-mapy/) · [Eksport mapy](../eksport/)*
