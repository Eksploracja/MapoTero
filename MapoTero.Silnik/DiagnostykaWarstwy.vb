'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Diagnostics
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Runtime.InteropServices
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Xml.Linq
Imports MapoTero.Core

Public NotInheritable Class OdpowiedzHttpDiagnostyki
    Public Property KodHttp As Integer
    Public Property ContentType As String = ""
    Public Property Bajty As Byte()
    Public Property BladTransportu As String = ""
    Public Property PrzekroczonoCzas As Boolean
End Class

Public Delegate Function KlientHttpDiagnostykiDelegate(url As String, ignorujSsl As Boolean, ct As CancellationToken) As Task(Of OdpowiedzHttpDiagnostyki)

''' <summary>
''' Silnik diagnostyki pojedynczej warstwy WMS, WMTS, XYZ i TMS.
''' Nie zmienia konfiguracji sesji, nie stosuje ponowień ani zastępowania kafli poziomem nadrzędnym,
''' i oddziela limit czasu opisu usługi (5 s) od pobrania próbki obrazu (10 s).
''' </summary>
Public NotInheritable Class DiagnostykaWarstwy

    Private Sub New()
    End Sub

    Public Shared Async Function SprawdzAsync(parametry As ParametryDiagnostykiWarstwy,
                                              ct As CancellationToken,
                                              Optional klient As KlientHttpDiagnostykiDelegate = Nothing) As Task(Of WynikDiagnostykiWarstwy)
        Dim wynik As New WynikDiagnostykiWarstwy()
        If parametry Is Nothing OrElse parametry.Plik Is Nothing Then
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Komunikat = "Brak definicji źródła warstwy."
            wynik.Zalecenie = "Sprawdź plik zbioru map w katalogu warstwy."
            Return wynik
        End If

        Dim plik = parametry.Plik
        Dim typ = plik.EfektywnyTyp
        wynik.WersjaProgramu = If(parametry.WersjaProgramu, "")
        wynik.RodzajUslugi = typ
        wynik.NazwaWarstwy = If(parametry.NazwaWarstwy, "")
        wynik.NazwaWyswietlana = If(parametry.NazwaWyswietlana, "")
        wynik.IgnorujSsl = plik.IgnorujSsl
        wynik.Crs = "EPSG:" & parametry.Uklad.Epsg
        wynik.SkalaOpis = FormatujPiksel(parametry.RozmiarPiksela, parametry.Uklad.Geograficzny)

        If String.IsNullOrWhiteSpace(plik.Adres) Then
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Komunikat = "Zbiór map nie zawiera adresu serwera."
            wynik.Zalecenie = "Uzupełnij adres serwera w definicji zbioru map."
            Return wynik
        End If

        If String.IsNullOrWhiteSpace(parametry.NazwaWarstwy) Then
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Komunikat = "Brak nazwy technicznej warstwy."
            Return wynik
        End If

        Dim uzytyKlient As KlientHttpDiagnostykiDelegate = If(klient IsNot Nothing, klient, New KlientHttpDiagnostykiDelegate(Function(url, ssl, token) PobierzDomyslnieAsync(url, ssl, plik.Referer, token)))
        Dim lacznyLimit = Math.Max(3, parametry.LimitCapabilitiesSek + parametry.LimitProbkiSek)
        Using ctsLaczny = CancellationTokenSource.CreateLinkedTokenSource(ct)
            ctsLaczny.CancelAfter(TimeSpan.FromSeconds(lacznyLimit))
            Dim stoper = Stopwatch.StartNew()
            Try
                Select Case typ
                    Case TypUslugiMapowej.Wms
                        Await SprawdzWmsAsync(parametry, wynik, uzytyKlient, ctsLaczny.Token).ConfigureAwait(False)
                    Case TypUslugiMapowej.Wmts
                        Await SprawdzWmtsAsync(parametry, wynik, uzytyKlient, ctsLaczny.Token).ConfigureAwait(False)
                    Case TypUslugiMapowej.Xyz, TypUslugiMapowej.Tms
                        Await SprawdzXyzAsync(parametry, wynik, uzytyKlient, ctsLaczny.Token).ConfigureAwait(False)
                    Case Else
                        wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
                        wynik.Komunikat = "Nierozpoznany typ usługi mapowej."
                        wynik.Zalecenie = "Sprawdź adres serwera oraz typ usługi w zbiorze map."
                End Select
            Catch ex As OperationCanceledException When ct.IsCancellationRequested
                wynik.Status = StatusDiagnostykiWarstwy.Anulowano
                wynik.Komunikat = "Sprawdzanie warstwy zostało anulowane."
                wynik.Zalecenie = ""
            Catch ex As OperationCanceledException
                wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
                wynik.Komunikat = "Przekroczono łączny limit czasu diagnostyki (" & lacznyLimit & " s)."
                wynik.Zalecenie = "Sprawdź połączenie z internetem lub spróbuj ponownie później."
            Catch ex As Exception
                wynik.Status = StatusDiagnostykiWarstwy.NieRozstrzygnieto
                wynik.Komunikat = "Nie udało się dokończyć sprawdzania: " & OpisBledu.Z(ex)
                wynik.Zalecenie = "Sprawdź adres serwera w definicji zbioru map."
            Finally
                stoper.Stop()
                wynik.CzasOdpowiedziMs = CInt(Math.Min(Integer.MaxValue, stoper.ElapsedMilliseconds))
            End Try
        End Using

        ' Serwery powtarzają klucz lub hasło w treści błędu, a komunikat trafia i do okna, i do raportu
        Dim sekrety = MetadaneMapy.SekretyZAdresu(plik.Adres)
        wynik.Komunikat = MetadaneMapy.UkryjTeksty(MetadaneMapy.MaskujSekrety(wynik.Komunikat), sekrety)
        wynik.TekstyUkrywane.AddRange(sekrety)
        Dim serwer = Regex.Match(plik.Adres, "://(?:[^@/?#]*@)?(?:[^/:?#]*\}\.?)?([^/:?#{}]+)")
        If serwer.Success AndAlso serwer.Groups(1).Value.Length >= 4 Then wynik.TekstyUkrywane.Add(serwer.Groups(1).Value)
        Return wynik
    End Function

    Private Shared Async Function SprawdzWmsAsync(parametry As ParametryDiagnostykiWarstwy,
                                                wynik As WynikDiagnostykiWarstwy,
                                                klient As KlientHttpDiagnostykiDelegate,
                                                ct As CancellationToken) As Task
        Dim plik = parametry.Plik
        Dim adres = Wms.UzupelnijAdres(plik.Adres)
        wynik.WersjaUslugi = Wms.Wersja(adres)
        Dim format = If(String.IsNullOrWhiteSpace(parametry.FormatObrazu), "png", parametry.FormatObrazu.Trim().ToLowerInvariant())
        Dim polowa = PolowaOknaProbki(parametry)
        Dim zasieg = New Zasieg(parametry.PunktTestowy.X - polowa, parametry.PunktTestowy.Y - polowa,
                                parametry.PunktTestowy.X + polowa, parametry.PunktTestowy.Y + polowa)
        Dim urlGetMap = Wms.ZapytanieGetMap(adres, {parametry.NazwaWarstwy}, parametry.Uklad, zasieg, format, 256, 256,
                                            zamienOsie:=False, przezroczystosc:=True)

        Dim adresCap = KlientCapabilities.AdresCapabilitiesWmsZAdresuPliku(plik.Adres)
        Dim capTask = PobierzZKrokiemLimituAsync(adresCap,
                                                 plik.IgnorujSsl, Math.Max(2, parametry.LimitCapabilitiesSek), klient, ct)
        Dim mapTask = PobierzZKrokiemLimituAsync(urlGetMap, plik.IgnorujSsl, Math.Max(3, parametry.LimitProbkiSek), klient, ct)

        Await Task.WhenAll(capTask, mapTask).ConfigureAwait(False)
        Dim odpCap = capTask.Result
        Dim odpMap = mapTask.Result

        ' Analiza GetCapabilities (opcjonalna dla WMS — timeout nie blokuje wyniku próbki)
        Dim warstwaWCatalogu As Boolean? = Nothing
        Dim ukladWCatalogu As Boolean? = Nothing
        If odpCap IsNot Nothing AndAlso odpCap.KodHttp >= 200 AndAlso odpCap.KodHttp < 300 AndAlso odpCap.Bajty IsNot Nothing AndAlso odpCap.Bajty.Length > 0 Then
            Try
                Dim cap As UslugaWmsInfo
                Using ms As New MemoryStream(odpCap.Bajty)
                    cap = WmsCapabilities.Wczytaj(ms, adresCap)
                End Using
                wynik.OpisUslugiPotwierdzony = True
                If Not String.IsNullOrWhiteSpace(cap.Wersja) Then wynik.WersjaUslugi = cap.Wersja
                wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Odczyt opisu usługi (GetCapabilities)", .Stan = StanKrokuDiagnostyki.Ok})
                Dim znaleziona = cap.WszystkieWarstwyDoPobrania().FirstOrDefault(Function(w) String.Equals(w.Nazwa, parametry.NazwaWarstwy, StringComparison.Ordinal))
                If znaleziona IsNot Nothing Then
                    warstwaWCatalogu = True
                    wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Warstwa istnieje w katalogu usługi", .Stan = StanKrokuDiagnostyki.Ok})
                    If MaDeklaracjeUkladu(znaleziona) Then
                        Dim oczekiwany = "EPSG:" & parametry.Uklad.Epsg
                        ukladWCatalogu = znaleziona.ObslugujeEpsg(parametry.Uklad.Epsg)
                        wynik.Kroki.Add(New KrokDiagnostyki With {
                            .Tytul = If(ukladWCatalogu.Value, "Układ współrzędnych jest obsługiwany", "Układ " & oczekiwany & " nie figuruje na liście usługi"),
                            .Stan = If(ukladWCatalogu.Value, StanKrokuDiagnostyki.Ok, StanKrokuDiagnostyki.Ostrzezenie)
                        })
                    End If
                Else
                    warstwaWCatalogu = False
                    wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Warstwa nie została znaleziona w opisie usługi", .Stan = StanKrokuDiagnostyki.Ostrzezenie})
                End If
            Catch
                wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Nie udało się odczytać opisu usługi", .Stan = StanKrokuDiagnostyki.Ostrzezenie})
            End Try
        ElseIf odpCap IsNot Nothing AndAlso odpCap.PrzekroczonoCzas Then
            wynik.Kroki.Add(New KrokDiagnostyki With {
                .Tytul = "Nie udało się odczytać opisu usługi w ciągu " & parametry.LimitCapabilitiesSek & " s",
                .Stan = StanKrokuDiagnostyki.Ostrzezenie
            })
        Else
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Brak odpowiedzi opisu usługi (GetCapabilities)", .Stan = StanKrokuDiagnostyki.Ostrzezenie})
        End If

        AnalizujOdpowiedzObrazu(odpMap, urlGetMap, wynik, warstwaWCatalogu, ukladWCatalogu)
    End Function

    Private Shared Async Function SprawdzWmtsAsync(parametry As ParametryDiagnostykiWarstwy,
                                                 wynik As WynikDiagnostykiWarstwy,
                                                 klient As KlientHttpDiagnostykiDelegate,
                                                 ct As CancellationToken) As Task
        Dim plik = parametry.Plik
        Dim adresCap = KlientCapabilities.AdresCapabilitiesWmts(plik.Adres)
        Dim odpCap = Await PobierzZKrokiemLimituAsync(adresCap, plik.IgnorujSsl, Math.Max(2, parametry.LimitCapabilitiesSek), klient, ct).ConfigureAwait(False)

        If odpCap.KodHttp > 0 Then wynik.KodHttp = odpCap.KodHttp
        If odpCap.PrzekroczonoCzas Then
            wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Przekroczono czas opisu usługi WMTS (" & parametry.LimitCapabilitiesSek & " s)", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Serwer WMTS nie zwrócił opisu macierzy kafli w wyznaczonym czasie."
            wynik.Zalecenie = "Spróbuj ponownie później lub sprawdź dostępność serwera."
            Exit Function
        End If
        If Not String.IsNullOrEmpty(odpCap.BladTransportu) OrElse odpCap.KodHttp < 200 OrElse odpCap.KodHttp >= 300 OrElse odpCap.Bajty Is Nothing Then
            ZastosujBladHttpLubTransportu(odpCap, wynik, "Nie udało się pobrać opisu usługi WMTS.")
            Exit Function
        End If

        Dim usluga As UslugaWmts
        Try
            Using ms As New MemoryStream(odpCap.Bajty)
                usluga = UslugaWmts.Wczytaj(XDocument.Load(ms), adresCap)
            End Using
            wynik.OpisUslugiPotwierdzony = True
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Odczyt opisu usługi WMTS", .Stan = StanKrokuDiagnostyki.Ok})
        Catch ex As Exception
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Nieprawidłowy dokument GetCapabilities WMTS", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Serwer zwrócił nieprawidłowy opis WMTS."
            wynik.Zalecenie = "Sprawdź adres usługi WMTS w zbiorze map."
            Exit Function
        End Try

        Dim plan As PlanWmts
        Try
            Dim polowa = Math.Max(0.1, parametry.RozmiarPiksela) * 128.0
            Dim zasieg = New Zasieg(parametry.PunktTestowy.X - polowa, parametry.PunktTestowy.Y - polowa,
                                    parametry.PunktTestowy.X + polowa, parametry.PunktTestowy.Y + polowa)
            plan = New PlanWmts(usluga, parametry.NazwaWarstwy, parametry.Uklad, zasieg, parametry.RozmiarPiksela, parametry.FormatObrazu)
        Catch ex As Exception
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Brak zgodnej warstwy lub macierzy WMTS", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = OpisBledu.Z(ex)
            wynik.Zalecenie = "Sprawdź nazwę warstwy lub zmień układ współrzędnych."
            Exit Function
        End Try

        wynik.ZestawMacierzy = If(plan.Zestaw?.Identyfikator, "")
        wynik.PoziomKafla = If(plan.Macierz?.Identyfikator, "")
        wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Warstwa i macierz kafli dopasowane", .Stan = StanKrokuDiagnostyki.Ok})

        Dim pKafla = plan.DoUkladuKafli(parametry.PunktTestowy)
        Dim kolumna As Double, wiersz As Double
        plan.PikselMacierzy(pKafla, kolumna, wiersz)
        Dim ixKol = CInt(Math.Floor(kolumna / Math.Max(1, plan.Macierz.SzerokoscKafla)))
        Dim ixWiersz = CInt(Math.Floor(wiersz / Math.Max(1, plan.Macierz.WysokoscKafla)))
        If Not plan.KafelDostepny(ixWiersz, ixKol) Then
            wynik.Status = StatusDiagnostykiWarstwy.BrakWidocznychDanych
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Wskazany punkt leży poza zadeklarowanym zakresem macierzy", .Stan = StanKrokuDiagnostyki.Ostrzezenie})
            wynik.Komunikat = "W wybranym miejscu i poziomie powiększenia brak kafla w granicach macierzy WMTS."
            wynik.Zalecenie = "Przesuń test w obszar objęty warstwą lub zmień rozdzielczość."
            Exit Function
        End If

        Dim urlKafla = plan.AdresKafla(ixWiersz, ixKol)
        Dim odpKafel = Await PobierzZKrokiemLimituAsync(urlKafla, plik.IgnorujSsl, Math.Max(3, parametry.LimitProbkiSek), klient, ct).ConfigureAwait(False)
        AnalizujOdpowiedzObrazu(odpKafel, urlKafla, wynik, True, True)
    End Function

    Private Shared Async Function SprawdzXyzAsync(parametry As ParametryDiagnostykiWarstwy,
                                                wynik As WynikDiagnostykiWarstwy,
                                                klient As KlientHttpDiagnostykiDelegate,
                                                ct As CancellationToken) As Task
        Dim plik = parametry.Plik
        Dim plan As PlanWmts
        Try
            Dim usl = KafleXyz.UtworzUslugeZbioru(plik.Adres, {parametry.NazwaWarstwy}, plik, plik.EfektywnyTyp)
            Dim polowa = Math.Max(0.1, parametry.RozmiarPiksela) * 128.0
            Dim zasieg = New Zasieg(parametry.PunktTestowy.X - polowa, parametry.PunktTestowy.Y - polowa,
                                    parametry.PunktTestowy.X + polowa, parametry.PunktTestowy.Y + polowa)
            plan = New PlanWmts(usl.Usluga, parametry.NazwaWarstwy, parametry.Uklad, zasieg, parametry.RozmiarPiksela, parametry.FormatObrazu)
        Catch ex As Exception
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Nieprawidłowa konfiguracja źródła kafelkowego", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = OpisBledu.Z(ex)
            wynik.Zalecenie = "Sprawdź szablon adresu i zakres powiększeń w definicji zbioru."
            Exit Function
        End Try

        wynik.ZestawMacierzy = If(plan.Zestaw?.Identyfikator, "")
        wynik.PoziomKafla = If(plan.Macierz?.Identyfikator, "")
        wynik.OpisUslugiPotwierdzony = True

        Dim pKafla = plan.DoUkladuKafli(parametry.PunktTestowy)
        Dim kolumna As Double, wiersz As Double
        plan.PikselMacierzy(pKafla, kolumna, wiersz)
        Dim ixKol = CInt(Math.Floor(kolumna / Math.Max(1, plan.Macierz.SzerokoscKafla)))
        Dim ixWiersz = CInt(Math.Floor(wiersz / Math.Max(1, plan.Macierz.WysokoscKafla)))

        If Not plan.KafelDostepny(ixWiersz, ixKol) Then
            wynik.Status = StatusDiagnostykiWarstwy.BrakWidocznychDanych
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Wskazany punkt leży poza zakresem kafli", .Stan = StanKrokuDiagnostyki.Ostrzezenie})
            wynik.Komunikat = "W wybranym miejscu i poziomie powiększenia brak kafla."
            wynik.Zalecenie = "Sprawdź inne miejsce lub zmień rozdzielczość."
            Exit Function
        End If

        Dim urlKafla = plan.AdresKafla(ixWiersz, ixKol)
        Dim odpKafel = Await PobierzZKrokiemLimituAsync(urlKafla, plik.IgnorujSsl, Math.Max(3, parametry.LimitProbkiSek), klient, ct).ConfigureAwait(False)
        AnalizujOdpowiedzObrazu(odpKafel, urlKafla, wynik, True, True)
    End Function

    Private Shared Sub AnalizujOdpowiedzObrazu(odp As OdpowiedzHttpDiagnostyki,
                                                adresZapytania As String,
                                                wynik As WynikDiagnostykiWarstwy,
                                                warstwaWCatalogu As Boolean?,
                                                ukladWCatalogu As Boolean?)
        If odp Is Nothing Then
            wynik.Status = StatusDiagnostykiWarstwy.NieRozstrzygnieto
            wynik.Komunikat = "Nie otrzymano odpowiedzi."
            Exit Sub
        End If
        ' Bez kodu próbki raport podawałby kod wcześniejszej odpowiedzi z opisem usługi (np. 200 przy braku kafla)
        wynik.KodHttp = If(odp.KodHttp > 0, odp.KodHttp, CType(Nothing, Integer?))

        If odp.PrzekroczonoCzas Then
            wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Przekroczono limit czasu pobrania próbki", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Serwer nie dostarczył próbki obrazu w wyznaczonym czasie."
            wynik.Zalecenie = "Spróbuj ponownie później lub zmień obszar testu."
            Exit Sub
        End If

        If Not String.IsNullOrEmpty(odp.BladTransportu) Then
            ZastosujBladHttpLubTransportu(odp, wynik, odp.BladTransportu)
            Exit Sub
        End If

        Dim komunikatSerwera = WyciagnijWyjatekXml(odp.Bajty)
        Dim brakKafla = wynik.RodzajUslugi <> TypUslugiMapowej.Wms AndAlso
                        (odp.KodHttp = 404 OrElse (odp.KodHttp >= 400 AndAlso komunikatSerwera.Contains("TileOutOfRange", StringComparison.OrdinalIgnoreCase)))
        If Not brakKafla AndAlso odp.KodHttp >= 400 AndAlso komunikatSerwera <> "" AndAlso odp.KodHttp <> 401 AndAlso odp.KodHttp <> 403 AndAlso odp.KodHttp <> 429 Then
            OpiszWyjatekUslugi(komunikatSerwera, "Serwer zwrócił błąd HTTP " & odp.KodHttp & ".", wynik)
            Exit Sub
        End If

        If odp.KodHttp = 404 AndAlso wynik.RodzajUslugi = TypUslugiMapowej.Wms Then
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Pod tym adresem nie ma usługi (HTTP 404)", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Serwer nie znalazł usługi WMS pod adresem zapisanym w zbiorze map (HTTP 404)."
            wynik.Zalecenie = "Sprawdź adres serwera w definicji zbioru map — usługa mogła zostać przeniesiona."
            Exit Sub
        End If

        If brakKafla Then
            wynik.Status = StatusDiagnostykiWarstwy.BrakWidocznychDanych
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Serwer odpowiedział kodem " & odp.KodHttp & " (brak kafla)", .Stan = StanKrokuDiagnostyki.Ostrzezenie})
            wynik.Komunikat = "Brak kafla w sprawdzanym miejscu i poziomie powiększenia (HTTP " & odp.KodHttp & ")."
            wynik.Zalecenie = "Przesuń test w inne miejsce albo zmień rozdzielczość."
            Exit Sub
        End If

        If odp.KodHttp < 200 OrElse odp.KodHttp >= 300 Then
            ZastosujBladHttpLubTransportu(odp, wynik, "Serwer zwrócił kod HTTP " & odp.KodHttp & ".")
            Exit Sub
        End If

        wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Połączenie z serwerem (HTTP " & odp.KodHttp & ")", .Stan = StanKrokuDiagnostyki.Ok})

        Dim szerPx As Integer, wysPx As Integer
        Dim bladFormatu = KafleXyz.DiagnozujOdpowiedzKafla(odp.Bajty, odp.ContentType, szerPx, wysPx, adresZapytania)
        If Not String.IsNullOrEmpty(bladFormatu) Then
            If komunikatSerwera <> "" Then
                OpiszWyjatekUslugi(komunikatSerwera, bladFormatu, wynik)
            Else
                wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
                wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Nieoczekiwana odpowiedź zamiast obrazu", .Stan = StanKrokuDiagnostyki.Blad})
                wynik.Komunikat = bladFormatu
                wynik.Zalecenie = "Sprawdź konfigurację formatu, układu współrzędnych lub adres usługi."
            End If
            Exit Sub
        End If

        ' Rozmiar pochodzi z nagłówka pliku, więc obraz ucięty w połowie trzeba jeszcze spróbować odczytać
        Dim bladKodeka As Boolean = False
        Dim czyPusta = SprawdzCzyPustyObraz(odp.Bajty, bladKodeka)
        If Not czyPusta.HasValue Then
            wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Nie udało się odczytać pobranego obrazu", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = If(bladKodeka, DekoderWebp.KomunikatBrakuKodeka, "Serwer zwrócił uszkodzony lub niepełny obraz.")
            wynik.Zalecenie = If(bladKodeka, "", "Sprawdź ponownie. Jeśli błąd się powtarza, zmień format obrazu.")
            Exit Sub
        End If

        wynik.SzerokoscPx = szerPx
        wynik.WysokoscPx = wysPx
        wynik.FormatObrazu = KafleXyz.WykryjMimeZObrazu(odp.Bajty, odp.ContentType)
        wynik.BajtyObrazu = odp.Bajty
        wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Pobrano prawidłowy obraz (" & szerPx & "×" & wysPx & " px)", .Stan = StanKrokuDiagnostyki.Ok})

        wynik.CzyJednolityLubPusty = czyPusta.Value
        If czyPusta.Value Then
            wynik.Status = StatusDiagnostykiWarstwy.BrakWidocznychDanych
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Próbka jest pusta, jednolita lub całkowicie przezroczysta", .Stan = StanKrokuDiagnostyki.Ostrzezenie})
            wynik.Komunikat = "Serwer zwrócił poprawny obraz, ale w sprawdzanym miejscu nie widać treści (próbka jest jednolita lub przezroczysta)."
            wynik.Zalecenie = "Przesuń test w inne miejsce albo zmień rozdzielczość — warstwa może nie pokrywać tego terenu."
        ElseIf warstwaWCatalogu.HasValue AndAlso Not warstwaWCatalogu.Value Then
            wynik.Status = StatusDiagnostykiWarstwy.OtrzymanoObraz
            wynik.Komunikat = "Próbka została pobrana, choć nazwa warstwy nie widniała w odczytanym opisie usługi."
            wynik.Zalecenie = "Sprawdź podgląd próbki obok — obraz jest dostępny."
        ElseIf ukladWCatalogu.HasValue AndAlso Not ukladWCatalogu.Value Then
            wynik.Status = StatusDiagnostykiWarstwy.OtrzymanoObraz
            wynik.Komunikat = "Próbka została pobrana, mimo że układ nie był wymieniony w opisie usługi."
            wynik.Zalecenie = "Sprawdź podgląd próbki obok."
        Else
            wynik.Status = StatusDiagnostykiWarstwy.OtrzymanoObraz
            wynik.Komunikat = "Warstwa odpowiedziała poprawnym obrazem dla badanej konfiguracji."
            wynik.Zalecenie = "Jeśli na docelowym arkuszu brakuje treści, sprawdź inne miejsce lub rozdzielczość."
        End If
    End Sub

    Private Shared Sub OpiszWyjatekUslugi(komunikatSerwera As String, opis As String, wynik As WynikDiagnostykiWarstwy)
        If KlientCapabilities.CzyBladNieznanejWarstwy(komunikatSerwera) Then
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Serwer odrzucił nazwę warstwy", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Usługa zgłosiła błąd nieznanej warstwy: " & komunikatSerwera
            wynik.Zalecenie = "Sprawdź techniczną nazwę warstwy w pliku zbioru map."
        Else
            wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Usługa zwróciła komunikat o błędzie zamiast obrazu", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = opis & " (" & komunikatSerwera & ")"
            wynik.Zalecenie = "Sprawdź konfigurację formatu, układu współrzędnych lub adres usługi."
        End If
    End Sub

    ''' <summary>Czy warstwa albo jej grupa nadrzędna podaje w opisie usługi jakikolwiek układ współrzędnych.</summary>
    Private Shared Function MaDeklaracjeUkladu(warstwa As WarstwaWmsInfo) As Boolean
        While warstwa IsNot Nothing
            If warstwa.ObslugiwaneCrs.Count > 0 Then Return True
            warstwa = warstwa.Rodzic
        End While
        Return False
    End Function

    Private Shared Sub ZastosujBladHttpLubTransportu(odp As OdpowiedzHttpDiagnostyki, wynik As WynikDiagnostykiWarstwy, domyslnyOpis As String)
        If odp.KodHttp = 429 Then
            wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Ograniczenie tempa po stronie serwera (HTTP 429)", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Serwer tymczasowo odrzuca kolejne zapytania (HTTP 429)."
            wynik.Zalecenie = "Odczekaj chwilę przed kolejnym sprawdzeniem lub zmniejsz liczbę wątków pobierania."
        ElseIf odp.KodHttp = 401 OrElse odp.KodHttp = 403 Then
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Brak dostępu lub wymagana autoryzacja (HTTP " & odp.KodHttp & ")", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Serwer odmówił dostępu (HTTP " & odp.KodHttp & ")."
            wynik.Zalecenie = "Sprawdź wymagany nagłówek Referer, klucz dostępu lub uprawnienia konta."
        ElseIf odp.KodHttp >= 500 Then
            wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Błąd po stronie serwera (HTTP " & odp.KodHttp & ")", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = "Usługa zgłosiła błąd wewnętrzny (HTTP " & odp.KodHttp & ")."
            wynik.Zalecenie = "Awaria leży po stronie serwera mapowego — spróbuj ponownie później."
        ElseIf odp.KodHttp >= 400 Then
            wynik.Status = StatusDiagnostykiWarstwy.ProblemKonfiguracji
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Serwer odrzucił zapytanie (HTTP " & odp.KodHttp & ")", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = domyslnyOpis & If(domyslnyOpis.Contains("HTTP"), "", " (HTTP " & odp.KodHttp & ")")
            wynik.Zalecenie = "Sprawdź adres serwera, nazwę warstwy, układ współrzędnych i format w definicji zbioru map."
        Else
            wynik.Status = StatusDiagnostykiWarstwy.BladUslugi
            wynik.Kroki.Add(New KrokDiagnostyki With {.Tytul = "Błąd połączenia z usługą", .Stan = StanKrokuDiagnostyki.Blad})
            wynik.Komunikat = domyslnyOpis
            wynik.Zalecenie = "Sprawdź połączenie z internetem, adres serwera oraz ustawienia zapory."
        End If
    End Sub

    ''' <summary>Czy obraz jest pusty lub jednolity; Nothing - obrazu nie da się odczytać. WebP wymaga dekodera programu, bo GDI+ go nie zna.</summary>
    Private Shared Function SprawdzCzyPustyObraz(bajty As Byte(), ByRef bladKodeka As Boolean) As Boolean?
        Try
            Using bmp = DekoderWebp.DekodujZBajtow(bajty, bladKodeka)
                If bmp Is Nothing Then Return Nothing
                Dim w = bmp.Width
                Dim h = bmp.Height
                Dim dane = bmp.LockBits(New Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb)
                Try
                    Dim piksele(w * h - 1) As Integer
                    For y As Integer = 0 To h - 1
                        Marshal.Copy(IntPtr.Add(dane.Scan0, y * dane.Stride), piksele, y * w, w)
                    Next
                    Return PustaWarstwa.CzyPusta(piksele)
                Finally
                    bmp.UnlockBits(dane)
                End Try
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    ''' <summary>
    ''' Treść wyjątku usługi (WMS ServiceException, OWS Exception) razem z kodem z atrybutu. Dokument czytany jest z bajtów,
    ''' więc działa kodowanie z deklaracji XML. Kod jest potrzebny, bo np. GeoServer podaje LayerNotDefined tylko w atrybucie.
    ''' </summary>
    Private Shared Function WyciagnijWyjatekXml(bajty As Byte()) As String
        If bajty Is Nothing OrElse bajty.Length = 0 OrElse bajty.Length > 1024 * 1024 Then Return ""
        Try
            Dim doc As XDocument
            Using ms As New MemoryStream(bajty)
                doc = XDocument.Load(ms)
            End Using
            Dim elem = doc.Descendants().FirstOrDefault(Function(e) e.Name.LocalName = "ServiceException" OrElse e.Name.LocalName = "Exception")
            If elem Is Nothing Then Return ""
            Dim tresc = String.Join(" ", elem.Value.Split(DirectCast(Nothing, Char()), StringSplitOptions.RemoveEmptyEntries))
            Dim kod = If(elem.Attribute("code")?.Value, If(elem.Attribute("exceptionCode")?.Value, "")).Trim()
            If kod <> "" AndAlso tresc.IndexOf(kod, StringComparison.OrdinalIgnoreCase) < 0 Then
                tresc = If(tresc = "", kod, kod & ": " & tresc)
            End If
            Return If(tresc.Length > 300, tresc.Substring(0, 300) & "…", tresc)
        Catch
            Return ""
        End Try
    End Function

    Private Shared Async Function PobierzZKrokiemLimituAsync(url As String,
                                                             ignorujSsl As Boolean,
                                                             limitSek As Integer,
                                                             klient As KlientHttpDiagnostykiDelegate,
                                                             ctZewnetrzny As CancellationToken) As Task(Of OdpowiedzHttpDiagnostyki)
        Using ctsKrok = CancellationTokenSource.CreateLinkedTokenSource(ctZewnetrzny)
            ctsKrok.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, limitSek)))
            Try
                Return Await klient(url, ignorujSsl, ctsKrok.Token).ConfigureAwait(False)
            Catch ex As OperationCanceledException When Not ctZewnetrzny.IsCancellationRequested
                Return New OdpowiedzHttpDiagnostyki With {.PrzekroczonoCzas = True}
            End Try
        End Using
    End Function

    Private Shared Async Function PobierzDomyslnieAsync(url As String, ignorujSsl As Boolean, referer As String, ct As CancellationToken) As Task(Of OdpowiedzHttpDiagnostyki)
        Try
            Using handler As New HttpClientHandler()
                handler.AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate
                If ignorujSsl Then
                    handler.ServerCertificateCustomValidationCallback = Function(req, cert, chain, errs) True
                End If
                Using klient As New HttpClient(handler)
                    klient.Timeout = Timeout.InfiniteTimeSpan
                    klient.DefaultRequestHeaders.UserAgent.ParseAdd(UstawieniaSilnika.UserAgent)
                    If Not String.IsNullOrWhiteSpace(referer) Then
                        klient.DefaultRequestHeaders.TryAddWithoutValidation("Referer", referer.Trim())
                    End If
                    Using resp = Await klient.GetAsync(url, ct).ConfigureAwait(False)
                        Dim bajty = Await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(False)
                        Dim ctHeader = If(resp.Content.Headers.ContentType?.MediaType, "")
                        Return New OdpowiedzHttpDiagnostyki With {
                            .KodHttp = CInt(resp.StatusCode),
                            .ContentType = ctHeader,
                            .Bajty = bajty
                        }
                    End Using
                End Using
            End Using
        Catch ex As OperationCanceledException
            Throw
        Catch ex As Exception When ct.IsCancellationRequested
            ' przerwane połączenie zgłasza czasem IOException - to nadal anulowanie albo limit czasu, nie błąd serwera
            Throw New OperationCanceledException(ct)
        Catch ex As Exception
            Return New OdpowiedzHttpDiagnostyki With {.BladTransportu = OpisBledu.Z(ex)}
        End Try
    End Function

    Private Shared Function PolowaOknaProbki(parametry As ParametryDiagnostykiWarstwy) As Double
        Dim geogr = parametry.Uklad IsNot Nothing AndAlso parametry.Uklad.Geograficzny
        Dim minPiksel = If(geogr, 0.000001, 0.1)
        Dim piksel = If(parametry.RozmiarPiksela > 0, parametry.RozmiarPiksela, If(geogr, 0.00005, 1.0))
        Return Math.Max(minPiksel, piksel) * 128.0
    End Function

    Private Shared Function FormatujPiksel(piksel As Double, geograficzny As Boolean) As String
        If piksel <= 0 Then Return ""
        If geograficzny Then Return piksel.ToString("0.######", Globalization.CultureInfo.CurrentCulture) & "°/px"
        Return piksel.ToString("0.##", Globalization.CultureInfo.CurrentCulture) & " m/px"
    End Function
End Class
