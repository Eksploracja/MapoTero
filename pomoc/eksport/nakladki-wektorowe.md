---
title: Nakładki wektorowe (GPX, KML, GeoJSON)
nav_order: 3.5
parent: Eksport mapy
description: "Wypalanie własnych punktów POI, śladów, poligonów i notatek bezpośrednio na eksportowanych mapach i w Atlasie PDF."
---

# Nakładki wektorowe (GPX, KML, GeoJSON)
{: .no_toc }

Nakładki wektorowe pozwalają nanieść na eksportowaną mapę własne punkty POI, ślady wycieczek, poligony z numerami działek oraz krótkie notatki. Elementy są wypalane bezpośrednio w obrazie mapy we wszystkich formatach eksportu i w Atlasie PDF.
{: .fs-5 .fw-300 }

**Gdzie w programie:** przycisk **Nakładki wektorowe…** w oknie *Eksport mapy* oraz w oknie *Atlas PDF*.  
**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

## Obsługiwane pliki

* **GPX** (`.gpx`): punkty (waypointy), trasy i ślady,
* **KML i KMZ** (`.kml`, `.kmz`): punkty, linie, poligony oraz opisy z Google Earth i aplikacji mobilnych,
* **GeoJSON** (`.geojson`, `.json`): obiekty punktowe, liniowe i powierzchniowe z atrybutami,
* **GeoPackage** (`.gpkg`): warstwy wektorowe (wybierasz konkretną warstwę, jeśli plik zawiera ich kilka).

---

## Najkrótsza droga

![Okno Nakładki wektorowe]({{ '/pomoc/obrazy/20-nakladki-wektorowe.png' | relative_url }}){: loading="lazy" width="862" height="622"}

*Rysunek 1. Okno Nakładki wektorowe z listą warstw, ustawieniami stylu oraz podglądem na żywo.*

1. Otwórz *Eksport > Eksportuj mapę (telefon, Garmin, GIS)…* (<kbd>Ctrl</kbd>+<kbd>E</kbd>) albo *Atlas PDF*.
2. Kliknij **Nakładki wektorowe…**.
3. Kliknij **Dodaj plik…** i wskaż plik GPX, KML, KMZ, GeoJSON lub GeoPackage. Możesz też dodać własny tekst przyciskiem **Dodaj notatkę…**.
4. Ustaw kolejność warstw przyciskami **▲** i **▼**, dopasuj styl oraz etykiety, a następnie zatwierdź okno.
5. Uruchom eksport. Nakładki trafią na gotowe kafelki, arkusz GeoTIFF lub strony Atlasu PDF.

---

## Własne notatki

Przycisk **Dodaj notatkę…** tworzy krótki punkt z etykietą bezpośrednio na mapie. Przycisk **Zapisz notatki…** zapisuje je do osobnego pliku, żeby można było użyć ich ponownie przy kolejnym eksporcie lub innej sesji.

{: .wskazowka }
Rysowanie i wypalanie nakładek działa równolegle na wielu rdzeniach procesora. Jeśli dodajesz bardzo duży plik poligonów (na przykład całą gminę), najpierw sprawdź efekt na mniejszym zbliżeniu albo wyeksportuj mniejszy fragment mapy.

---

*Zobacz też: [Nakładki rastrowe i łączenie warstw](../nakladki/) · [Wybór formatu](../formaty/) · [Atlas PDF do druku](../../scalanie/#atlas-pdf-do-druku)*
