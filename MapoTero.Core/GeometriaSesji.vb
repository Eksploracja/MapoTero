Option Strict On
Option Explicit On
Option Infer On

Imports System.Globalization
Imports System.IO
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Serialization

''' <summary>Status weryfikacji zgodności geometrii obszaru sesji z plikiem conf.txt.</summary>
Public Enum StatusWeryfikacjiObszaru
    Zgodny = 0
    BrakPlikuGeometrii = 1
    UszkodzonaGeometria = 2
    ZmienionyPlan = 3
End Enum

''' <summary>Wynik weryfikacji obszaru sesji przy otwieraniu lub wznawianiu.</summary>
Public NotInheritable Class WynikWeryfikacjiObszaru
    Public ReadOnly Property Status As StatusWeryfikacjiObszaru
    Public ReadOnly Property Obszar As ObszarPobierania
    Public ReadOnly Property Plan As PlanSegmentowObszaru
    Public ReadOnly Property Komunikat As String

    Public ReadOnly Property Poprawny As Boolean
        Get
            Return Status = StatusWeryfikacjiObszaru.Zgodny
        End Get
    End Property

    Public Sub New(status As StatusWeryfikacjiObszaru, obszar As ObszarPobierania, plan As PlanSegmentowObszaru, komunikat As String)
        Me.Status = status
        Me.Obszar = obszar
        Me.Plan = plan
        Me.Komunikat = If(komunikat, "")
    End Sub
End Class

''' <summary>
''' Trwały zapis i odczyt geometrii obszaru sesji w pliku obszar.json (UTF-8 bez BOM)
''' oraz weryfikacja spójności między conf.txt, obszar.json i korytarz.txt.
''' </summary>
Public Module GeometriaSesji

    Public Const NazwaPlikuObszaru As String = "obszar.json"
    Public Const AktualnaWersjaPliku As Integer = 1

    Private NotInheritable Class DtoZasieg
        <JsonPropertyName("xDol")>
        Public Property XDol As Double
        <JsonPropertyName("yLewy")>
        Public Property YLewy As Double
        <JsonPropertyName("xGora")>
        Public Property XGora As Double
        <JsonPropertyName("yPrawy")>
        Public Property YPrawy As Double
    End Class

    Private NotInheritable Class DtoWielokat
        <JsonPropertyName("obrys")>
        Public Property Obrys As Double()()
        <JsonPropertyName("otwory")>
        Public Property Otwory As Double()()()
    End Class

    Private NotInheritable Class DtoObszarSesji
        <JsonPropertyName("wersja")>
        Public Property Wersja As Integer = AktualnaWersjaPliku
        <JsonPropertyName("wersjaRegul")>
        Public Property WersjaRegul As Integer = PlanSegmentowObszaru.WersjaRegulWyboru
        <JsonPropertyName("rodzaj")>
        Public Property Rodzaj As String = ""
        <JsonPropertyName("nazwa")>
        Public Property Nazwa As String = ""
        <JsonPropertyName("ukladEpsg")>
        Public Property UkladEpsg As Integer
        <JsonPropertyName("zasieg")>
        Public Property Zasieg As DtoZasieg
        <JsonPropertyName("wielokaty")>
        Public Property Wielokaty As List(Of DtoWielokat)
        <JsonPropertyName("srodekWgs84")>
        Public Property SrodekWgs84 As Double()
        <JsonPropertyName("promienMetry")>
        Public Property PromienMetry As Double?
        <JsonPropertyName("punktyWgs84")>
        Public Property PunktyWgs84 As Double()()
        ''' <summary>Trasa korytarza w formacie pliku korytarz.txt (w definicji zadania kolejki; folder sesji ma osobny plik).</summary>
        <JsonPropertyName("korytarz")>
        Public Property Korytarz As String
    End Class

    Private ReadOnly OpcjeJson As New JsonSerializerOptions With {
        .WriteIndented = True,
        .DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    }

    ''' <summary>Serializuje obszar pobierania do tekstu JSON (UTF-8 bez BOM przy zapisie).</summary>
    Public Function DoJson(obszar As ObszarPobierania) As String
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        Dim dto As New DtoObszarSesji With {
            .Wersja = AktualnaWersjaPliku,
            .WersjaRegul = PlanSegmentowObszaru.WersjaRegulWyboru,
            .Rodzaj = obszar.Rodzaj.ToString(),
            .Nazwa = obszar.Nazwa
        }
        Select Case obszar.Rodzaj
            Case RodzajObszaruPobierania.Prostokat
                If obszar.ZasiegZrodlowy.HasValue Then
                    Dim z = obszar.ZasiegZrodlowy.Value
                    dto.UkladEpsg = If(obszar.UkladZrodlowy IsNot Nothing, obszar.UkladZrodlowy.Epsg, 0)
                    dto.Zasieg = New DtoZasieg With {.XDol = z.XDol, .YLewy = z.YLewy, .XGora = z.XGora, .YPrawy = z.YPrawy}
                End If
            Case RodzajObszaruPobierania.Poligon
                dto.UkladEpsg = CInt(obszar.Poligon.WykrytyUklad)
                dto.Wielokaty = New List(Of DtoWielokat)()
                For Each w In obszar.Poligon.Wielokaty
                    Dim dW As New DtoWielokat With {
                        .Obrys = PierscienNaTablice(w.ObrysZewnetrzny)
                    }
                    If w.Dziury IsNot Nothing AndAlso w.Dziury.Count > 0 Then
                        dW.Otwory = w.Dziury.Select(Function(d) PierscienNaTablice(d)).ToArray()
                    End If
                    dto.Wielokaty.Add(dW)
                Next
            Case RodzajObszaruPobierania.Korytarz
                dto.UkladEpsg = 4326
                'bez trasy kolejka nie mogła odtworzyć korytarza i pobierała cały prostokąt wokół niego
                dto.Korytarz = obszar.Korytarz.DoTekstu()
            Case RodzajObszaruPobierania.Kolo
                dto.UkladEpsg = 4326
                If obszar.SrodekKola.HasValue Then
                    dto.SrodekWgs84 = {obszar.SrodekKola.Value.Szerokosc, obszar.SrodekKola.Value.Dlugosc}
                End If
                dto.PromienMetry = obszar.PromienMetry
            Case RodzajObszaruPobierania.Punkty
                dto.UkladEpsg = 4326
                dto.PromienMetry = obszar.PromienMetry
                If obszar.PunktyWgs84 IsNot Nothing Then
                    dto.PunktyWgs84 = obszar.PunktyWgs84.Select(Function(p) New Double() {p.Szerokosc, p.Dlugosc}).ToArray()
                End If
        End Select
        Return JsonSerializer.Serialize(dto, OpcjeJson)
    End Function

    ''' <summary>Deserializuje obszar pobierania z tekstu JSON.</summary>
    Public Function ZJson(tekst As String) As ObszarPobierania
        If String.IsNullOrWhiteSpace(tekst) Then Throw New InvalidDataException("Plik geometrii obszaru jest pusty.")
        Dim dto As DtoObszarSesji
        Try
            dto = JsonSerializer.Deserialize(Of DtoObszarSesji)(tekst)
        Catch ex As JsonException
            Throw New InvalidDataException("Nieprawidłowy format JSON pliku geometrii obszaru.", ex)
        End Try
        If dto Is Nothing Then Throw New InvalidDataException("Nie udało się odczytać geometrii obszaru.")
        If dto.Wersja <= 0 OrElse dto.Wersja > AktualnaWersjaPliku Then
            Throw New InvalidDataException($"Nieobsługiwana wersja pliku geometrii obszaru ({dto.Wersja}).")
        End If
        Dim rodzaj As RodzajObszaruPobierania
        If Not [Enum].TryParse(dto.Rodzaj, ignoreCase:=True, result:=rodzaj) Then
            Throw New InvalidDataException($"Nieznany rodzaj obszaru: '{dto.Rodzaj}'.")
        End If
        Select Case rodzaj
            Case RodzajObszaruPobierania.Prostokat
                If dto.Zasieg Is Nothing Then Throw New InvalidDataException("Brak współrzędnych prostokąta w pliku obszaru.")
                Dim z As New Zasieg(dto.Zasieg.XDol, dto.Zasieg.YLewy, dto.Zasieg.XGora, dto.Zasieg.YPrawy)
                If Not z.Poprawny Then Throw New InvalidDataException("Zasięg prostokąta w pliku obszaru jest nieprawidłowy.")
                'ZKodu zwraca PL-1992 dla nieznanego kodu, więc obszar trafiłby w inne miejsce (PD-04)
                Dim uklad = If(dto.UkladEpsg > 0, UkladWspolrzednych.SprobujZKodu(dto.UkladEpsg), Nothing)
                If dto.UkladEpsg > 0 AndAlso uklad Is Nothing Then Throw NieznanyUklad(dto.UkladEpsg)
                Return ObszarPobierania.ZProstokata(z, uklad, dto.Nazwa)

            Case RodzajObszaruPobierania.Poligon
                If dto.Wielokaty Is Nothing OrElse dto.Wielokaty.Count = 0 Then
                    Throw New InvalidDataException("Plik poligonu nie zawiera żadnego wielokąta.")
                End If
                Dim rodzina As RodzinaUkladuPoligonu = RodzinaUkladuPoligonu.Wgs84
                If [Enum].IsDefined(GetType(RodzinaUkladuPoligonu), dto.UkladEpsg) Then
                    rodzina = CType(dto.UkladEpsg, RodzinaUkladuPoligonu)
                ElseIf dto.UkladEpsg <> 0 Then
                    Throw NieznanyUklad(dto.UkladEpsg)
                End If
                Dim wielokaty As New List(Of Wielokat)()
                For Each dW In dto.Wielokaty
                    If dW Is Nothing OrElse dW.Obrys Is Nothing Then
                        Throw New InvalidDataException("Brak obrysu zewnętrznego wielokąta w pliku obszaru.")
                    End If
                    Dim obrys = TablicaNaPierscien(dW.Obrys)
                    Dim dziury As IEnumerable(Of PierscienPoligonu) = Nothing
                    If dW.Otwory IsNot Nothing AndAlso dW.Otwory.Length > 0 Then
                        dziury = dW.Otwory.Select(Function(o) TablicaNaPierscien(o)).ToArray()
                    End If
                    wielokaty.Add(New Wielokat(obrys, dziury))
                Next
                Dim zestaw As New ZestawPoligonow(wielokaty) With {.WykrytyUklad = rodzina}
                Return ObszarPobierania.ZPoligonu(zestaw, dto.Nazwa)

            Case RodzajObszaruPobierania.Kolo
                If dto.SrodekWgs84 Is Nothing OrElse dto.SrodekWgs84.Length < 2 OrElse Not dto.PromienMetry.HasValue Then
                    Throw New InvalidDataException("Niepełne dane koła w pliku geometrii.")
                End If
                WalidujPunktWgs84(dto.SrodekWgs84(0), dto.SrodekWgs84(1))
                If Not Double.IsFinite(dto.PromienMetry.Value) OrElse dto.PromienMetry.Value <= 0 Then
                    Throw New InvalidDataException("Nieprawidłowy promień koła w pliku geometrii.")
                End If
                Return ObszarPobierania.ZKola(New PunktGeo(dto.SrodekWgs84(0), dto.SrodekWgs84(1)), dto.PromienMetry.Value, dto.Nazwa)

            Case RodzajObszaruPobierania.Punkty
                If dto.PunktyWgs84 Is Nothing OrElse dto.PunktyWgs84.Length = 0 OrElse Not dto.PromienMetry.HasValue Then
                    Throw New InvalidDataException("Niepełne dane punktów w pliku geometrii.")
                End If
                If Not Double.IsFinite(dto.PromienMetry.Value) OrElse dto.PromienMetry.Value <= 0 Then
                    Throw New InvalidDataException("Nieprawidłowy promień bufora punktów w pliku geometrii.")
                End If
                Dim lista As New List(Of PunktGeo)(dto.PunktyWgs84.Length)
                For Each pt In dto.PunktyWgs84
                    If pt Is Nothing OrElse pt.Length < 2 Then Throw New InvalidDataException("Nieprawidłowy punkt w pliku geometrii.")
                    WalidujPunktWgs84(pt(0), pt(1))
                    lista.Add(New PunktGeo(pt(0), pt(1)))
                Next
                Return ObszarPobierania.ZPunktow(lista, dto.PromienMetry.Value, dto.Nazwa)

            Case RodzajObszaruPobierania.Korytarz
                If String.IsNullOrWhiteSpace(dto.Korytarz) Then Throw New InvalidDataException("Brak trasy korytarza w zapisanej geometrii obszaru.")
                Dim kor = Korytarz.ZTekstuZapisu(dto.Korytarz)
                If Not kor.Poprawny Then Throw New InvalidDataException("Trasa korytarza w zapisanej geometrii obszaru jest nieprawidłowa.")
                Return ObszarPobierania.ZKorytarza(kor, dto.Nazwa)

            Case Else
                Throw New InvalidDataException($"Rodzaj '{rodzaj}' nie jest obsługiwany w pliku {NazwaPlikuObszaru}.")
        End Select
    End Function

    ''' <summary>Atomowo zapisuje obszar.json w folderze sesji (dla korytarza zapisuje korytarz.txt).</summary>
    Public Sub ZapiszWFolderze(folder As String, obszar As ObszarPobierania)
        If String.IsNullOrEmpty(folder) Then Throw New ArgumentNullException(NameOf(folder))
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        If obszar.Rodzaj = RodzajObszaruPobierania.Korytarz Then
            obszar.Korytarz.Zapisz(Path.Combine(folder, Korytarz.NazwaPliku))
            Return
        End If
        Dim sciezka = Path.Combine(folder, NazwaPlikuObszaru)
        ZapisAtomowy.Tekst(sciezka, DoJson(obszar), New UTF8Encoding(encoderShouldEmitUTF8Identifier:=False))
    End Sub

    ''' <summary>
    ''' Zapisuje spójną parę obszar.json + conf.txt (lub usuwa nieaktualny obszar.json dla prostokąta)
    ''' z kopią zapasową i przywróceniem poprzedniego stanu w razie błędu drugiego zapisu.
    ''' </summary>
    Public Sub ZapiszPareSesjiAtomowo(folder As String,
                                      conf As KonfiguracjaSesji,
                                      kodowanie As Encoding,
                                      obszar As ObszarPobierania)
        If String.IsNullOrEmpty(folder) Then Throw New ArgumentException("Brak ścieżki folderu.", NameOf(folder))
        If conf Is Nothing Then Throw New ArgumentNullException(NameOf(conf))
        If kodowanie Is Nothing Then Throw New ArgumentNullException(NameOf(kodowanie))

        Directory.CreateDirectory(folder)
        Dim sciezkaConf = Path.Combine(folder, "conf.txt")
        Dim sciezkaObszaru = Path.Combine(folder, NazwaPlikuObszaru)
        Dim kopiaConf = Path.Combine(folder, "conf.txt.bak." & Guid.NewGuid().ToString("N"))
        Dim kopiaObszaru = Path.Combine(folder, NazwaPlikuObszaru & ".bak." & Guid.NewGuid().ToString("N"))
        Dim mialConf = File.Exists(sciezkaConf)
        Dim mialObszar = File.Exists(sciezkaObszaru)

        If mialConf Then File.Copy(sciezkaConf, kopiaConf, overwrite:=True)
        If mialObszar Then File.Copy(sciezkaObszaru, kopiaObszaru, overwrite:=True)

        Try
            If obszar IsNot Nothing AndAlso obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat AndAlso
               obszar.Rodzaj <> RodzajObszaruPobierania.Korytarz Then
                ZapiszWFolderze(folder, obszar)
            ElseIf mialObszar Then
                File.Delete(sciezkaObszaru)
            End If
            conf.Zapisz(sciezkaConf, kodowanie)
        Catch
            Try
                If mialConf AndAlso File.Exists(kopiaConf) Then File.Copy(kopiaConf, sciezkaConf, overwrite:=True)
                If mialObszar AndAlso File.Exists(kopiaObszaru) Then
                    File.Copy(kopiaObszaru, sciezkaObszaru, overwrite:=True)
                ElseIf Not mialObszar AndAlso File.Exists(sciezkaObszaru) Then
                    File.Delete(sciezkaObszaru)
                End If
            Catch
            End Try
            Throw
        Finally
            Try
                If File.Exists(kopiaConf) Then File.Delete(kopiaConf)
                If File.Exists(kopiaObszaru) Then File.Delete(kopiaObszaru)
            Catch
            End Try
        End Try
    End Sub

    ''' <summary>
    ''' Odczytuje obszar z folderu sesji: najpierw obszar.json, potem korytarz.txt,
    ''' a przy ich braku zwraca Nothing (zwykła sesja prostokątna z conf.txt).
    ''' </summary>
    Public Function WczytajZFolderu(folder As String) As ObszarPobierania
        If String.IsNullOrEmpty(folder) Then Return Nothing
        Dim sciezkaObszaru = Path.Combine(folder, NazwaPlikuObszaru)
        If File.Exists(sciezkaObszaru) Then
            Return ZJson(File.ReadAllText(sciezkaObszaru, Encoding.UTF8))
        End If
        Dim kor = Korytarz.ZFolderu(folder)
        If kor IsNot Nothing Then
            Return ObszarPobierania.ZKorytarza(kor)
        End If
        Return Nothing
    End Function

    ''' <summary>
    ''' Weryfikuje spójność między conf.txt, obszar.json / korytarz.txt i wyznaczonym planem segmentów.
    ''' Zabezpiecza przed przypadkowym pobraniem całego prostokąta po utracie lub uszkodzeniu pliku geometrii.
    ''' </summary>
    Public Function WeryfikujSesje(folder As String,
                                   conf As KonfiguracjaSesji,
                                   siatka As Siatka,
                                   uklad As UkladWspolrzednych) As WynikWeryfikacjiObszaru
        If conf Is Nothing Then Throw New ArgumentNullException(NameOf(conf))
        If siatka Is Nothing Then Throw New ArgumentNullException(NameOf(siatka))
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))

        Dim wymagaObszaruJson = String.Equals(conf.WymaganaGeometria, NazwaPlikuObszaru, StringComparison.OrdinalIgnoreCase)
        Dim sciezkaObszaru = Path.Combine(folder, NazwaPlikuObszaru)

        If wymagaObszaruJson AndAlso Not File.Exists(sciezkaObszaru) Then
            Return New WynikWeryfikacjiObszaru(
                StatusWeryfikacjiObszaru.BrakPlikuGeometrii,
                Nothing,
                Nothing,
                $"Brak wymaganego pliku geometrii '{NazwaPlikuObszaru}' w folderze sesji. Wskaż plik geometrii lub utwórz nową sesję.")
        End If

        Dim obszar As ObszarPobierania = Nothing
        Try
            obszar = WczytajZFolderu(folder)
        Catch ex As Exception
            Return New WynikWeryfikacjiObszaru(
                StatusWeryfikacjiObszaru.UszkodzonaGeometria,
                Nothing,
                Nothing,
                $"Nie można odczytać geometrii obszaru ({NazwaPlikuObszaru}): {ex.Message}")
        End Try

        'plik trasy istnieje, ale nie da się go odczytać
        Dim nieczytelnyKorytarz = obszar Is Nothing AndAlso Not String.IsNullOrEmpty(folder) AndAlso
                                  File.Exists(Path.Combine(folder, Korytarz.NazwaPliku))
        If obszar Is Nothing Then
            obszar = ObszarPobierania.ZProstokata(siatka.Obszar, uklad)
        End If

        Dim plan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)
        'Starsza sesja nie ma identyfikatora planu, więc bez tego sprawdzenia program pobierał cały prostokąt wokół trasy
        '(PD-03). Identyfikator zgodny z prostokątem oznacza, że plik trasy jest tylko pozostałością.
        If nieczytelnyKorytarz AndAlso
           Not String.Equals(conf.IdentyfikatorPlanu, plan.IdentyfikatorPlanu, StringComparison.OrdinalIgnoreCase) Then
            Return New WynikWeryfikacjiObszaru(
                StatusWeryfikacjiObszaru.UszkodzonaGeometria,
                Nothing,
                Nothing,
                $"Nie można odczytać trasy obszaru z pliku '{Korytarz.NazwaPliku}' w folderze sesji. Wczytaj trasę ponownie lub utwórz nową sesję.")
        End If
        If Not String.IsNullOrEmpty(conf.IdentyfikatorPlanu) AndAlso
           Not String.Equals(conf.IdentyfikatorPlanu, plan.IdentyfikatorPlanu, StringComparison.OrdinalIgnoreCase) Then
            Return New WynikWeryfikacjiObszaru(
                StatusWeryfikacjiObszaru.ZmienionyPlan,
                obszar,
                plan,
                "Zmieniono obszar pobierania względem zapisanego planu sesji. Utwórz nową sesję lub przywróć poprzednią geometrię.")
        End If

        Return New WynikWeryfikacjiObszaru(StatusWeryfikacjiObszaru.Zgodny, obszar, plan, "")
    End Function

    Private Function PierscienNaTablice(p As PierscienPoligonu) As Double()()
        ' Pomijamy powtórzony wierzchołek zamykający (PierscienPoligonu sam zamyka pierścień przy odczycie).
        Dim liczba = p.Wierzcholki.Length
        If liczba > 1 AndAlso
           Math.Abs(p.Wierzcholki(0).Wschod - p.Wierzcholki(liczba - 1).Wschod) < 0.000000001 AndAlso
           Math.Abs(p.Wierzcholki(0).Polnoc - p.Wierzcholki(liczba - 1).Polnoc) < 0.000000001 Then
            liczba -= 1
        End If
        Dim wynik(liczba - 1)() As Double
        For i = 0 To liczba - 1
            wynik(i) = {p.Wierzcholki(i).Wschod, p.Wierzcholki(i).Polnoc}
        Next
        Return wynik
    End Function

    Private Function TablicaNaPierscien(tab As Double()()) As PierscienPoligonu
        If tab Is Nothing OrElse tab.Length < 3 Then
            Throw New InvalidDataException("Pierścień wielokąta musi mieć co najmniej 3 punkty.")
        End If
        Dim punkty(tab.Length - 1) As Punkt2D
        For i = 0 To tab.Length - 1
            Dim w = tab(i)
            If w Is Nothing OrElse w.Length < 2 OrElse Not Double.IsFinite(w(0)) OrElse Not Double.IsFinite(w(1)) Then
                Throw New InvalidDataException("Nieprawidłowe współrzędne wierzchołka w pliku geometrii.")
            End If
            punkty(i) = New Punkt2D(w(0), w(1))
        Next
        Return New PierscienPoligonu(punkty)
    End Function

    Private Function NieznanyUklad(epsg As Integer) As InvalidDataException
        Return New InvalidDataException($"Nieobsługiwany układ współrzędnych w pliku geometrii obszaru (EPSG:{epsg}).")
    End Function

    Private Sub WalidujPunktWgs84(szerokosc As Double, dlugosc As Double)
        If Not Double.IsFinite(szerokosc) OrElse Not Double.IsFinite(dlugosc) OrElse
           szerokosc < -90.0 OrElse szerokosc > 90.0 OrElse dlugosc < -180.0 OrElse dlugosc > 180.0 Then
            Throw New InvalidDataException("Nieprawidłowe współrzędne geograficzne w pliku geometrii.")
        End If
    End Sub

End Module
