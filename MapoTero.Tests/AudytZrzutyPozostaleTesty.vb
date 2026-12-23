Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports MapoTero.Core
Imports MapoTero.Silnik

'Druga część zrzutów okien: okna, których menu nie otwiera bez danych (kolejka, biblioteka, siatki).
'Uruchamianie jak AudytZrzutyOkienTesty, ale z MAPOTERO_ZRZUTY=2: każdy przebieg potrzebuje osobnego procesu,
'bo domyślną czcionkę programu można ustawić tylko przed utworzeniem pierwszego okna.
Public NotInheritable Class FaktZrzutowPozostalychAttribute
    Inherits Xunit.FactAttribute
    Public Sub New()
        If Environment.GetEnvironmentVariable("MAPOTERO_ZRZUTY") <> "2" Then Skip = "MAPOTERO_ZRZUTY=2"
    End Sub
End Class

Partial Public Class AudytZrzutyOkienTesty

    <FaktZrzutowPozostalych>
    Public Sub PozostaleOkna()
        _nr = 60
        Dim daneTestu = Directory.CreateTempSubdirectory("mapotero_zrzuty_").FullName
        Try
            'kolejka i biblioteka działają na danych przykładowych, a nie na stanie z folderu testów
            WykonajNaUkrytymPulpicie(Sub(sesja) PrzebiegPozostalych(sesja, daneTestu), "audyt_zrzuty_pozostale", "raport_pozostale.txt", wyczyscFolder:=False)
        Finally
            Try : Directory.Delete(daneTestu, True) : Catch : End Try
        End Try
    End Sub

    Private Sub PokazIOpisz(nazwa As String, utworz As Func(Of Form), Optional poPokazaniu As Action(Of Form) = Nothing, Optional czekajMs As Integer = 1200)
        _akcja = nazwa
        Postep(nazwa)
        Dim f As Form = Nothing
        Try
            f = utworz.Invoke()
            _znane.Add(f)
            f.Show() : Pompuj(czekajMs)
            Opisz(f, nazwa)
            poPokazaniu?.Invoke(f)
        Catch ex As Exception
            _r.AppendLine($"### {nazwa}: NIE UTWORZONO - {ex.GetType().Name}: {ex.Message}")
        Finally
            If f IsNot Nothing AndAlso Not f.IsDisposed Then
                Try : f.Close() : f.Dispose() : Catch : End Try
            End If
        End Try
        Pompuj(200)
    End Sub

    Private Shared Function PrzykladoweZadanie(nazwa As String, stan As StanZadaniaKolejki, komunikat As String, folder As String) As DefinicjaZadaniaKolejki
        Dim z As New DefinicjaZadaniaKolejki With {
            .Nazwa = nazwa, .FolderSesji = folder, .Stan = stan, .KomunikatStanu = komunikat,
            .Obszar = New ParametryObszaruKolejki With {
                .KodEpsg = 2180, .XDol = 487000, .XGora = 489000, .YLewy = 637000, .YPrawy = 639000,
                .PikselMetry = 1.0, .BokSegmentuPiksele = 1000, .NumeracjaTekst = "y_x"}}
        z.Pobieranie.FormatObrazu = "png"
        z.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Ortofotomapa", .Adres = "https://example.invalid/wms"})
        Return z
    End Function

    Private Sub PrzebiegPozostalych(sesja As String, daneTestu As String)
        Global.MapoTero.Program.UstalFolderyProgramu()
        Global.MapoTero.Program.FolderDanych = daneTestu
        Dim sesjaBiblioteki = Path.Combine(daneTestu, "download", "Ortofotomapa_przyklad")
        Directory.CreateDirectory(sesjaBiblioteki)
        For Each plik In Directory.GetFiles(sesja)
            File.Copy(plik, Path.Combine(sesjaBiblioteki, Path.GetFileName(plik)))
        Next
        Dim zasieg As New Zasieg(487000, 637000, 487512, 637512)
        Dim uklad = UkladWspolrzednych.ZKodu(2180)

        Dim kolejka = Global.MapoTero.KolejkaSesjiService.Instancja
        PokazIOpisz("Kolejka pusta", Function() New Global.MapoTero.FormKolejka(kolejka, Function() Nothing))
        kolejka.DodajZadanie(PrzykladoweZadanie("Tatry - ortofotomapa", StanZadaniaKolejki.Gotowe, "", sesjaBiblioteki))
        kolejka.DodajZadanie(PrzykladoweZadanie("Kampinos - topo 1:10 000", StanZadaniaKolejki.Blad, "Serwer nie odpowiedział w ciągu 120 s.", sesjaBiblioteki))
        kolejka.DodajZadanie(PrzykladoweZadanie("Wieliczka - działki i ortofotomapa", StanZadaniaKolejki.Oczekuje, "", sesjaBiblioteki))
        PokazIOpisz("Kolejka z zadaniami", Function() New Global.MapoTero.FormKolejka(kolejka, Function() Nothing))
        Dim zadanie = PrzykladoweZadanie("Tatry - ortofotomapa", StanZadaniaKolejki.Oczekuje, "", sesjaBiblioteki)
        PokazIOpisz("Dodaj zadanie", Function() New Global.MapoTero.FormDodajZadanie(zadanie))
        PokazIOpisz("Seria map", Function() New Global.MapoTero.FormSeriaMap(zadanie, New List(Of ZapisanyObszar)()))
        PokazIOpisz("Raport kolejki", Function() New Global.MapoTero.FormRaportKolejki(
                        GeneratorRaportuKolejki.Zbuduj(kolejka.PobierzZadania(), New Dictionary(Of String, Long)(), TimeSpan.FromMinutes(7))))

        Dim zarzadca As New ZarzadcaLokalizacji()
        Dim lokalizacje As New List(Of LokalizacjaBiblioteki) From {zarzadca.UtworzLokalizacje(Path.Combine(daneTestu, "download"), True)}
        PokazIOpisz("Foldery biblioteki", Function() New Global.MapoTero.FormFolderyBiblioteki(lokalizacje, zarzadca, Global.MapoTero.Program.UtworzIndeksBiblioteki()))
        PokazIOpisz("Zwalnianie miejsca", Function() New Global.MapoTero.FormCzyszczenieBuforow(
                        New RaportSkanowaniaMap(), daneTestu, daneTestu, daneTestu, daneTestu, sesja))
        PokazIOpisz("Diagnostyka warstwy", Function() New Global.MapoTero.FormDiagnostykaWarstwy(
                        Function(wymus) New ParametryDiagnostykiWarstwy With {.NazwaWyswietlana = "Ortofotomapa", .NazwaZbioru = "Orto", .NazwaWarstwy = "orto",
                            .PunktTestowy = New PunktXY(487250, 637250), .OpisMiejsca = "Środek widoku mapy"}, False, True))
        PokazIOpisz("Wybór startu", Function() New Global.MapoTero.FormWyborStartu())
        PokazIOpisz("Nakładki wektorowe", Function() New Global.MapoTero.FormNakladkiWektorowe())
        PokazIOpisz("Siatka heksagonalna", Function() New Global.MapoTero.FormSiatkaHeksagonalna(uklad, zasieg,
                        New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(New PunktXY(487000, 637000), 100, True), True, Color.Black, 80), Nothing, Nothing))
        PokazIOpisz("Pomoc okna eksportu", Function() New Global.MapoTero.FormPomocMbtiles(Global.MapoTero.TematPomocy.Eksport))
        PokazIOpisz("Podgląd poligonu", Function() New Global.MapoTero.FormPodgladPoligonu(
                        New ZestawPoligonow({New Wielokat(New PierscienPoligonu({New Punkt2D(637000, 487000), New Punkt2D(637500, 487000),
                                                                                  New Punkt2D(637400, 487450), New Punkt2D(637000, 487000)}), Nothing)}) With {.WykrytyUklad = RodzinaUkladuPoligonu.Pl1992},
                        Function(rodzina, p) New Punkt2D(21.0 + (p.Wschod - 637000) / 70000, 52.2 + (p.Polnoc - 487000) / 111000)))
        _akcja = "okno tekstowe"
        Global.MapoTero.StylOkien.ZapytajOTekst(Nothing, "Zapisz obszar", "Nazwa obszaru:", "Moja działka")

        Using glowne As New Global.MapoTero.Form1()
            _znane.Add(glowne)
            Postep("utworzono Form1")
            PokazIOpisz("Moje mapy - biblioteka", Function() New Global.MapoTero.FormBibliotekaMap(glowne, 0),
                        Sub(f)
                            Dim zakladki = Wszystkie(f).OfType(Of TabControl)().First()
                            For i = 1 To zakladki.TabPages.Count - 1
                                zakladki.SelectedIndex = i : Pompuj(1500)
                                Opisz(f, "Moje mapy - " & zakladki.TabPages(i).Text)
                            Next
                        End Sub, 3000)
        End Using
    End Sub

End Class
