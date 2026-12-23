---
title: Scalanie segmentów
nav_order: 11
description: "Złączenie pobranych segmentów w jeden duży arkusz GeoTIFF, GeoPDF, JPEG lub PNG z plikami kalibracji (format Arkusz w oknie Eksport mapy)."
---

# Scalanie segmentów
{: .no_toc }

Złączenie pobranych segmentów w jeden duży arkusz GeoTIFF, GeoPDF, JPEG lub PNG z plikami kalibracji (format *Arkusz* w oknie *Eksport mapy*).
{: .fs-5 .fw-300 }

**Gdzie w programie:** menu *Eksport > Zapisz jako jeden arkusz (GeoTIFF, JPEG, PNG)…* (<kbd>Ctrl</kbd>+<kbd>L</kbd>) albo okno *Eksport mapy* (<kbd>Ctrl</kbd>+<kbd>E</kbd>) z wybranym formatem *Arkusz*<br>
**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

{: .informacja }
Od wersji 3.19 scalanie nie ma osobnego okna. Polecenie *Scalanie segmentów* otwiera okno [*Eksport mapy*](../eksport/)
z zaznaczonym formatem *Arkusz*. Arkusz ma wszystkie formaty i pliki kalibracji dawnego okna scalania, a dodatkowo
nakładki z innych folderów, opcjonalną siatkę kilometrową, ślad trasy GPX/KML oraz korektę obrazu. W dolnym rogu okna dostępny jest przycisk **Pomoc** (klawisz <kbd>F1</kbd>)
z podręczną instrukcją parametrów scalania.

## Najkrótsza droga

1. Pobierz wszystkie segmenty mapy.
2. Naciśnij <kbd>Ctrl</kbd>+<kbd>L</kbd> (lub wybierz *Eksport > Zapisz jako jeden arkusz (GeoTIFF, JPEG, PNG)…*), żeby otworzyć okno *Eksport mapy* z zaznaczonym formatem *Arkusz*.
3. Wybierz format arkusza na liście obok (domyślnie **GeoTIFF (kompresja JPEG)**), ewentualnie zaznacz *piramidy w GeoTIFF* oraz pliki georeferencji: *world file i .prj*, *.map*, *.tab*, *.kml*.
4. Kliknij **Eksportuj**.
5. Gotowy plik `_scalone_segmenty_<kol>x<wier>.tif` (lub `.jpg`/`.png`) powstanie w folderze sesji.

---

## Folder sesji

Okno pokazuje folder bieżącej sesji pobierania (podfolder `download\sesja_<zbior>_<timestamp>\` z plikiem `conf.txt`)
i wczytuje z `conf.txt` siatkę, format segmentów, przedrostek, styl numeracji i układ współrzędnych. Gdy folder bieżącej
sesji nie ma pliku `conf.txt`, okno otwiera najnowszą sesję z `download\` i pisze o tym w polu komunikatów.
Przycisk **Zmień folder** wskazuje inną sesję.

* **error.txt**: plik oznacza niedokończone pobieranie. Okno ostrzega o nim po otwarciu, a w arkuszu brakujące segmenty będą białymi polami. Dopobierz je przyciskiem **Pobierz segmenty** w oknie głównym.
* **Brakujące segmenty**: po zapisaniu arkusza okno podaje, ilu segmentów brakowało, i wymienia kilka z nich.

{: .informacja }
Jeśli sesja była pobierana wzdłuż trasy (korytarz GPX/KML), brak segmentów poza wyznaczonym pasem jest zamierzony i okno go nie zgłasza. Teren poza korytarzem zostaje biały (albo przezroczysty w formatach PNG i GeoTIFF bezstratny, gdy zaznaczono kafle PNG lub nakładkę).

---

## Format arkusza

| Format | Zastosowanie | Ograniczenia i cechy |
|---|---|---|
| **GeoTIFF (bezstratny)** | QGIS, ArcGIS, Global Mapper, archiwum bez utraty jakości | kompresja Deflate, wbudowana georeferencja, może zachować przezroczyste tło, automatyczny BigTIFF powyżej 4 GB |
| **GeoTIFF (kompresja JPEG)** *(domyślny)* | mniejsze pliki GeoTIFF dla ortofotomap, Avenza Maps | wbudowana georeferencja, kompresja stratna (pole *Jakość JPEG*), białe tło zamiast przezroczystości |
| **GeoPDF (ISO 32000)** | Avenza Maps, QGIS, wygodne udostępnianie i druk pojedynczego arkusza | plik `%PDF-1.7` z osadzoną georeferencją układu współrzędnych i zasięgu (zob. [GeoPDF](../eksport/formaty/#geopdf-iso-32000)) |
| **JPEG** | szybki podgląd, programy CAD (z plikiem `.jpgw`), zdjęcia | maksymalny bok obrazu **65 500 px**, białe tło zamiast przezroczystości |
| **PNG** | nakładki, mapy z przezroczystym tłem do grafiki lub CAD | bezstratny, może zachować przezroczystość, wymaga pliku kalibracji obok obrazu (`.pngw`, `.map` lub `.tab`) |

Jakość kompresji JPEG ustawia pole *Jakość JPEG* w dolnej części okna eksportu.

---

## Pliki georeferencji arkusza

Pola pod formatem *Arkusz* są zapamiętywane między uruchomieniami programu:

* *world file i .prj*: world file z rozszerzeniem dobranym do formatu (`.tifw`, `.jpgw`, `.pngw`, przy GeoTIFF także `.tfw` dla programów CAD) i plik `.prj` z definicją układu,
* *.map*: plik kalibracji OziExplorer,
* *.tab*: plik MapInfo,
* *.kml*: nakładka Google Earth.

{: .wskazowka }
Przycisk **Scal** w oknie *Eksport do CAD* otwiera okno eksportu z formatem *Arkusz* dla sesji z okna CAD.
Po zapisaniu arkusza i zamknięciu okna eksportu okno CAD wybiera ten arkusz do wstawienia. Zaznacz *world file i .prj*,
jeśli arkusz ma wstawiać program CAD bez obsługi GeoTIFF.

---

## Atlas PDF do druku

Aby przygotować wielostronicowy wydruk z pobranej sesji, wybierz *Eksport > Atlas PDF do druku…*. Atlas jest dostępny również z okna eksportu arkusza oraz z szybkiego kreatora. Wybierz format papieru, skalę i ewentualną zakładkę, a w podglądzie sprawdź skorowidz oraz poszczególne arkusze. Możesz dodać opisy, podziałkę, siatkę współrzędnych lub heksagonalną, ramkę i inne pobrane warstwy z korektą obrazu. Przycisk **Nakładki wektorowe…** pozwala wypalić na arkuszach własne pliki GPX, KML, KMZ, GeoJSON, GeoPackage oraz notatki (zob. [Nakładki wektorowe](../eksport/nakladki-wektorowe/)). Każdy wygenerowany plik zapisuje georeferencję **GeoPDF (ISO 32000)** dla wszystkich arkuszy (w tym obróconych wzdłuż trasy) oraz strony skorowidza, dzięki czemu otworzysz go ze współrzędnymi w **Avenza Maps** i **QGIS**. Dla trasy arkusze obracają się zgodnie z jej przebiegiem. Drukuj gotowy PDF w rozmiarze rzeczywistym (100%).

Podgląd atlasu przed pobraniem mapy topograficznej WMTS może różnić się skalą od końcowego pliku; program wyświetla wtedy ostrzeżenie. Podczas zapisu <kbd>Esc</kbd>, **Anuluj** i zamknięcie okna pytają o potwierdzenie przerwania.

## Opcje arkusza: siatki współrzędnych, stopka redakcyjna i ślad trasy

Po wybraniu formatu **Arkusz** poniżej sekcji formatu pojawiają się panele *Opcje arkusza* oraz *Siatki na mapie*:

* **Siatka km / geograficzna:** włącza wektorową siatkę współrzędnych (**PL-1992**, **PL-2000** z automatycznym doborem strefy i strefami **5–8**, **UTM** z automatycznym doborem strefy i strefami **33N–35N**, oraz **WGS84** w stopniach i minutach). W oknie *Ustawienia siatki…* z podglądem na żywo dobierzesz krok linii (*50 m–10 km* lub *15″–1°*), rysowanie samej ramki albo pełnej siatki, kolor, grubość, krycie i tryb mieszania. Możesz też włączyć **biały margines** (300 DPI dla wydruku 100%), topograficzny styl ramki **Zebra** (naprzemienne czarno-białe segmenty co jedno oczko siatki z cienką obwódką) oraz opcjonalną **stopkę redakcyjną** z tytułem, opisem skali i podziałką liniową.
* **Siatka heksagonalna:** nakłada siatkę sześciokątną z opcjonalną numeracją pól w układzie mapy lub innym układzie metrycznym.
* **Ślad trasy…:** wczytuje plik GPX, KML lub KMZ i rysuje jego trasę bezpośrednio na scalonym arkuszu (przydatne przy przygotowywaniu map do druku).

Ustawienia obu siatek zapisują się w folderze sesji (`siatka_kilometrowa.txt` oraz `siatka_heksagonalna.txt`), więc po otwarciu kolejnego eksportu, kreatora lub Atlasu PDF program odtwarza je automatycznie. W trybie wiersza poleceń (CLI) te same nakładki włączają flagi `--siatka-km` i `--siatka-heks`.

---

## Nakładki i korekta obrazu

Na arkusz można nałożyć warstwy z innych folderów sesji (grupa *Warstwy i przezroczystość*, na przykład granice działek na
ortofotomapę), nawet gdy mają inną siatkę i inny układ współrzędnych. Pole *Korekta obrazu* z przyciskiem *Korekta obrazu…*
poprawia kontrast, nasycenie i ostrość całego arkusza. Zob. [Nakładki](../eksport/nakladki/).

---

## Bardzo duże arkusze

MapoTero zapisuje arkusz pasami wierszy. Zużycie pamięci RAM zależy od szerokości arkusza, a nie od jego całkowitej powierzchni. Arkusz o boku kilkudziesięciu tysięcy pikseli i wadze powyżej 4 GB (zapisywany automatycznie w standardzie BigTIFF) wymaga tylko wolnego miejsca na dysku.

Program zapisuje arkusz najpierw do pliku tymczasowego. Przycisk **Przerwij** zatrzymuje zapis w dowolnej chwili, a poprzedni arkusz o tej samej nazwie zostaje na dysku.

---

➡️ **Kolejny krok:** [Eksport mapy dla aplikacji mobilnych i GPS →](../eksport/)

*Zobacz też: [Pliki kalibracji](../pliki-kalibracji/) · [Eksport do CAD](../cad/) · [Współpraca z innymi programami](../inne-programy/)*
