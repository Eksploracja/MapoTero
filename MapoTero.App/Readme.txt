MapoTero - program do pobierania map rastrowych WMS, WMTS i XYZ/TMS
Strona projektu: https://github.com/Eksploracja/MapoTero
Podręcznik online: https://eksploracja.github.io/MapoTero/pomoc/
========================================================================

JAK URUCHOMIĆ PROGRAM:
1. Rozpakuj całe archiwum ZIP do wybranego folderu (np. C:\MapoTero).
2. Upewnij się, że folder "warstwy" znajduje się w tym samym katalogu
   co plik "MapoTero.exe" (bez niego lista map w programie będzie pusta).
3. Uruchom MapoTero.exe.
4. Na początek naciśnij Ctrl+K, aby uruchomić Szybki kreator map.

PIERWSZE URUCHOMIENIE (SMARTSCREEN):
Program jest darmowy i otwartoźródłowy (kod na GitHubie), ale nie posiada
płatnego podpisu cyfrowego. Jeśli Windows wyświetli niebieskie okno
"System Windows ochronił ten komputer":
-> Kliknij odnośnik "Więcej informacji", a następnie przycisk "Uruchom mimo to".

WYMAGANIA SYSTEMOWE:
- System Windows (64-bitowy).
- Środowisko .NET Desktop Runtime 10 (x64). Jeśli nie jest zainstalowane,
  system zaproponuje jego pobranie przy pierwszym uruchomieniu.

DEINSTALACJA:
Program działa w trybie portable (bez instalatora i bez wpisów w Rejestrze Windows).
Aby go usunąć w całości, skasuj folder z programem oraz opcjonalnie:
- %LocalAppData%\MapoTero (ustawienia, bufor galerii i pobrane mapy),
- %LocalAppData%\GMap.NET (bufor kafli mapy bazowej),
- %TEMP%\.net\MapoTero (natywna biblioteka SQLite.Interop.dll wypakowywana przez .NET).

LICENCJA, BEZPIECZEŃSTWO I KOD ŹRÓDŁOWY:
Program jest wolnym oprogramowaniem udostępnianym na warunkach licencji GNU GPLv3.
Kod źródłowy, historia wydań i zgłaszanie uwag:
https://github.com/Eksploracja/MapoTero
Code signing policy i prywatność:
https://github.com/Eksploracja/MapoTero/blob/master/CODE_SIGNING_POLICY.md
Zgłaszanie podatności (SECURITY.md):
https://github.com/Eksploracja/MapoTero/blob/master/SECURITY.md
