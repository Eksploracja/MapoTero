---
title: Ustawienia
nav_order: 9
description: "Wszystkie opcje okna Ustawienia: co robi każda, jaka jest wartość domyślna i kiedy warto ją zmienić."
---

# Ustawienia
{: .no_toc }

Wszystkie opcje okna *Ustawienia*: co robi każda, jaka jest wartość domyślna i kiedy warto ją zmienić.
{: .fs-5 .fw-300 }

**Gdzie w programie:** menu *Narzędzia > Ustawienia*  
**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

## Jak działa okno

![Okno Ustawienia z ponumerowanymi grupami opcji]({{ '/pomoc/obrazy/07-ustawienia.png' | relative_url }}){: loading="lazy" width="782" height="458"}

*Rysunek 1. Okno Ustawienia programu MapoTero z ponumerowanymi grupami opcji.*

| Nr | Sekcja okna | Zawartość |
|---|---|---|
| **1** | [Start i nowa sesja](#start-i-nowa-sesja) | domyślny układ współrzędnych oraz okno wyboru sposobu pracy przy starcie (`lastsettings.txt`) |
| **2** | [Widok okna głównego](#widok-okna-głównego) | etykiety współrzędnych WGS84 i wyświetlanie siatki segmentów na mapie |
| **3** | [Nazwy plików segmentów](#nazwy-plików-segmentów) | przedrostek i numeracja segmentów z podglądem przykładowej nazwy (`conf.txt`) |
| **4** | [Pliki kalibracji segmentów](#pliki-kalibracji-segmentów) | dodatkowe pliki georeferencji: world file + `.prj`, `.kml`, `.map`, `.tab`, `.wld` + `.points`, `.gmi` |
| **5** | [Pobieranie](#pobieranie) | liczba prób, przerwy, równoczesne pobrania, limit czasu, jakość JPEG, ponawianie pustych warstw i zachowywanie kafli WMTS/XYZ |

Okienko grupuje zarówno parametry zapisywane dla konkretnej sesji pobierania (`conf.txt`), jak i ogólne opcje pracy programu (`lastsettings.txt`).

* **OK**: zatwierdza parametry, stosuje zmiany od razu i zapisuje je w plikach konfiguracyjnych.
* **Anuluj** (lub naciśnięcie klawisza <kbd>Esc</kbd>): odrzuca wszystkie zmiany wprowadzone od otwarcia okna.
* **Przywróć domyślne...**: po potwierdzeniu przywraca ustawienia fabryczne (w tym widok mapy, domyślny zbiór *skany_map_topograficznych*, bok `2000 px`, piksel `1 m/px`, układ `PL-1992`, korektę obrazu i układ paneli). Tej operacji nie można cofnąć przyciskiem **Anuluj**.
* **Pomoc** (oraz klawisz <kbd>F1</kbd>): otwiera okno podręcznej pomocy ze zwięzłym opisem wszystkich sekcji i bezpośrednim odnośnikiem do tego rozdziału.

{: .informacja }
W trakcie pobierania okno *Ustawienia* pozwala zmienić tylko opcje widoku współrzędnych oraz domyślny układ nowej sesji. Pozostałe opcje są zablokowane, aby nie zmienić formatu, numeracji ani siatki w trakcie trwania aktywnej sesji.

---

## Start i nowa sesja

| Opcja | Domyślnie | Zakres / wartości | Co robi |
|---|---|---|---|
| *Domyślny układ współrzędnych* | `PL-1992` | `PL-1992`, `PL-2000` (5–8), `UTM` (33N–35N), `WGS84` | Układ wybierany automatycznie przy starcie czystego programu oraz po kliknięciu ikony nowej sesji. |
| *Pytaj o sposób pracy przy starcie* | wyłączone | tak / nie | Pokazuje przy uruchomieniu programu okno wyboru między *Szybkim kreatorem mapy* a oknem głównym. |

---

## Widok okna głównego

| Opcja | Domyślnie | Co robi |
|---|---|---|
| *Współrzędne WGS84 przy kursorze* | wyłączone | Wyświetla dodatkowo stopnie geograficzne bezpośrednio przy wskaźniku myszy. Współrzędne w układzie pobierania pod mapą są zawsze widoczne. |
| *Współrzędne zaznaczenia w WGS84* | wyłączone | Pokazuje granice zaznaczonego obszaru w stopniach WGS84. |
| *Siatka segmentów na mapie* | włączone | Rysuje niebieską siatkę poszczególnych segmentów na mapie (do 3000 segmentów). Po wyłączeniu widać same znaczniki narożników. |

---

## Nazwy plików segmentów

Te ustawienia opisują sposób nazywania segmentów bieżącej sesji i trafiają do jej pliku `conf.txt` (pod listą numeracji widać na bieżąco przykład wynikowej nazwy pliku):

| Opcja | Domyślnie | Zakres / wartości | Co robi i kiedy zmienić |
|---|---|---|---|
| *Przedrostek nazw segmentów* | `_` | do 50 znaków (może być pusty) | Początek nazwy każdego pliku segmentu (np. `_03_12.jpg`). Niedozwolone są znaki systemowe (`\ / : * ? " < > |`). |
| *Numeracja segmentów* | `Wiersz–kolumna` | `Wiersz–kolumna`, `Kolejna (01, 02…)`, `Kolejna (1, 2…)` | Styl numerowania segmentów w nazwach plików. Szczegóły i przykłady opisuje rozdział [Sesje pobierania](../sesje/#nazwy-segmentów). |

---

## Pliki kalibracji segmentów

Domyślnie **wszystkie pola są wyłączone**, ponieważ wbudowane scalanie i eksport korzystają bezpośrednio z pliku `conf.txt`.
Włącz wybrane formaty tylko wtedy, gdy chcesz otwierać pojedyncze, niescalone segmenty w zewnętrznym oprogramowaniu (QGIS, ArcGIS,
OziExplorer, MapInfo, Google Earth, GPS Tuner). Opis każdego formatu znajdziesz w rozdziale [Pliki kalibracji](../pliki-kalibracji/).

---

## Pobieranie

| Opcja | Domyślnie | Zakres | Co robi i kiedy zmienić |
|---|---|---|---|
| *Liczba prób pobrania* | `3` | `1–20` | Łączna liczba rund pobierania. W każdej kolejnej rundzie program ponawia tylko brakujące segmenty. Zwiększ przy niestabilnym łączu lub wolnym serwerze. |
| *Przerwa między próbami [s]* | `5` | `0–300` | Czas oczekiwania między kolejnymi rundami prób. Przy błędach przeciążenia serwera (HTTP 429/503) warto wydłużyć np. do `30–60 s`. |
| *Równoczesne pobrania* | `4` | `1–16` | Maksymalna liczba jednoczesnych zapytań do jednego serwera (obejmuje też pojedyncze kafle WMTS/XYZ/TMS). Dla wolnych serwerów (np. map historycznych IHPAN) zmniejsz do `1–2`. |
| *Limit czasu odpowiedzi [s]* | `120` | `10–600` (krok 10) | Maksymalny czas oczekiwania na odpowiedź na pojedyncze zapytanie. Zwiększ np. do `240–300 s`, jeśli serwer długo generuje duże segmenty. |
| *Jakość JPEG przy składaniu* | `90` | `50–100` | Jakość kompresji segmentów JPEG, które program składa z kilku obrazów (z kafli WMTS/XYZ/TMS, z kilku serwerów WMS albo z warstw o kryciu poniżej 100% lub innym trybem mieszania). Segment z jednego zapytania WMS zapisuje bez ponownej kompresji. |
| *Pusta warstwa: ponów po [s]* | `30; 120; 300` | do 10 liczb `0–3600` (lub puste) | Przerwy w sekundach przed kolejnymi próbami złożenia segmentu, w którym podkład lub cieniowanie wróciło z serwera puste. Puste pole wyłącza rundy ponawiania. |
| *Zachowuj kafle WMTS/XYZ w sesji* | wyłączone | tak / nie | Pozostawia pobrane kafle usług kafelkowych w podfolderze `_kafle_wmts` po zakończeniu pobierania. Ułatwia powtórne złożenie tego samego obszaru z innym bokiem segmentu bez ponownego pobierania z sieci, ale zajmuje miejsce na dysku. |

---

## Przeniesione i usunięte opcje

* **Format segmentów i przezroczyste tło**: przeniesione do karty *Parametry segmentów* w [oknie głównym](../okno-glowne/).
* **Współrzędne kursora i środka mapy**: usunięta jako osobny wyłącznik. Współrzędne pod mapą są zawsze widoczne.

* **Ignoruj błędy certyfikatu SSL** (dla starszych serwerów gminnych i uczelnianych z samopodpisanymi lub niekompletnymi certyfikatami): opcja została przeniesiona do [kreatora dodawania serwerów](../serwery/kreator/), gdzie ustawia się ją osobno dla konkretnej usługi.
* **Tryb TrekBuddy**: paczki `.tar` generuje bezpośrednio okno [Eksport mapy](../eksport/aplikacje/#trekbuddy) z dowolnej sesji (stare sesje z trybem w `conf.txt` nadal wznawiają się poprawnie).
* **Zamień kolejność X i Y w zapytaniu**: usunięta, ponieważ żaden ze współczesnych serwerów jej nie wymaga (a pozostawiona włączona psuła pobieranie z Geoportalu).
* **Pobieraj tylko segmenty o numerze wyższym niż ostatni**: usunięta, ponieważ program automatycznie pomija istniejące już pliki na dysku i bezbłędnie uzupełnia brakujące luki.

---

➡️ **Kolejny krok:** [Pliki kalibracji segmentów i georeferencja →](../pliki-kalibracji/)

*Zobacz też: [Okno główne](../okno-glowne/) · [Ochrona serwerów map](../pobieranie/serwery/)*
