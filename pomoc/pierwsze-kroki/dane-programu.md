---
title: Gdzie program zapisuje dane
nav_order: 2
parent: Pierwsze kroki
description: "Program zapisuje ustawienia i pobrane mapy obok siebie, a gdy tam nie może, w folderze użytkownika."
---

# Gdzie program zapisuje dane
{: .no_toc }

Program zapisuje ustawienia i pobrane mapy obok siebie, a gdy tam nie może, w folderze użytkownika.
{: .fs-5 .fw-300 }

**Dotyczy wersji:** {{ site.wersja_programu }}

<details open markdown="block">
<summary>Na tej stronie</summary>
{: .text-delta }
- TOC
{:toc}
</details>

## Folder danych

Przy każdym uruchomieniu program sprawdza możliwość zapisu plików w swoim folderze (tam, gdzie leży `MapoTero.exe`).

* **Tak** (np. `D:\MapoTero`): folderem danych jest bezpośrednio folder programu.
* **Nie** (np. program umieszczony w `C:\Program Files\MapoTero`): folderem danych staje się `%LocalAppData%\MapoTero` (ścieżka `C:\Users\<nazwa użytkownika>\AppData\Local\MapoTero`).

{: .wskazowka }
Aby otworzyć folder użytkownika, wpisz `%LocalAppData%\MapoTero` w pasku adresu Eksploratora plików i naciśnij Enter.

Folder bieżącej sesji jest widoczny w zakładce *Sesja* okna głównego (nazwa sesji także na pasku stanu).

---

## Pliki i foldery programu

| Plik lub folder | Gdzie | Zawartość |
|---|---|---|
| `MapoTero.exe` | folder programu | program |
| `warstwy\` | folder programu | zbiory map dostarczone z programem: plik `warstwy.txt` z indeksem zbiorów, `katalog.txt` ze strukturą grup i czytelnymi nazwami oraz pliki `.txt` poszczególnych zbiorów |
| `warstwy\` | folder danych (gdy inny niż folder programu) | zbiory map dodane [kreatorem](../../serwery/kreator/), gdy folder programu ma zablokowany zapis |
| `lastsettings.txt` | folder danych | konfiguracja programu: opcje z okna *Ustawienia*, widok mapy, szerokość panelu i parametry eksportu do CAD. Zapisywany przy zamykaniu programu i po kliknięciu *OK* w *Ustawieniach* |
| `szablony_wlasne.json` | folder danych | własne style kompozycji map zapisane w Szybkim kreatorze mapy (zob. [Narzędzia dodatkowe](../../narzedzia/#szybki-kreator-mapy)) |
| `ulubione_warstwy.json` | folder danych | lista i kolejność ulubionych warstw w katalogu |
| `historia_warstw.json` | folder danych | historia ostatnio używanych warstw w katalogu |
| `moje_geometrie.json` | folder danych | zapisane obszary z menu *Moje obszary* (wieloboki, koła, korytarze, bufory) |
| `kolejka.sqlite` | folder danych | stan [kolejki zadań](../../kolejka-zadan/) zapisywany między uruchomieniami programu |
| `*.mapotero-seria.json` | wskazany przez użytkownika | zapisane definicje serii map dla okna *Przygotuj serię map…* oraz CLI (`--seria`) |
| `download\` | folder danych | domyślny folder sesji oraz podfoldery kolejnych pobrań (zob. [Sesje pobierania](../../sesje/)) |
| `cache_katalogu\` | folder danych | lokalny bufor katalogu usług publicznych pobieranego w kreatorze serwerów |
| `galeria_cache\` | `%LocalAppData%\MapoTero` | lokalny bufor miniaturek i opisów używany przy podglądzie próbek warstw w drzewie |
| `awarie.log` | folder danych | rejestr nieoczekiwanych błędów programu, pomocny przy zgłaszaniu usterek (zob. [Problemy](../../problemy/)) |
| `GMap.NET\` | `%LocalAppData%\MapoTero` | pamięć podręczna kafli mapy bazowej (OpenStreetMap i inne podkłady w oknie mapy); wersje do 3.20 zapisywały ją we wspólnym folderze `%LocalAppData%\GMap.NET` |
| `SQLite.Interop.dll` | `%TEMP%\.net\MapoTero` | biblioteka natywna SQLite wypakowywana przez środowisko .NET z pliku jednoplikowego przy uruchomieniu |

Zawartość folderu pojedynczej sesji pobierania opisuje rozdział [Sesje pobierania](../../sesje/).

{: .uwaga }
Przycisk *Usuń pobrane* w zakładce **Sesja** (oraz polecenie *Usuń pobrane pliki bieżącej sesji* w menu *Sesja pobierania*) przenosi do Kosza systemu Windows wyłącznie pliki z folderu bieżącej sesji, a nie cały katalog `download`. Mapy zapisane w osobnych podfolderach sesji pozostają nienaruszone.

---

## Przenoszenie programu i danych

* **Na inny dysk lub komputer:** skopiuj cały folder programu (razem z plikiem `lastsettings.txt` i katalogiem `download`, jeśli tam się znajdują). Gdy dane były zapisywane w `%LocalAppData%\MapoTero`, skopiuj również ten katalog.
* **Kopia zapasowa map:** wystarczy skopiować podfoldery sesji z katalogu `download`. Każdy z nich zawiera kompletny plik `conf.txt`, co pozwala w dowolnej chwili [wczytać sesję](../../sesje/) i scalić arkusz lub wyeksportować mapę.
* **Własne zbiory map:** skopiuj ich pliki `.txt` z folderu `warstwy` i dopisz nazwy do `warstwy.txt` w docelowej instalacji.

---

➡️ **Kolejny krok:** [Pierwsza mapa krok po kroku →](../pierwsza-mapa/)

*Zobacz też: [Instalacja i uruchomienie](../instalacja/) · [Sesje pobierania](../../sesje/) · [Formaty plików](../../formaty-plikow/)*
