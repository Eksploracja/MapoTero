Imports System.Globalization
Imports System.Text.RegularExpressions
Imports System.Threading
Imports MapoTero.Core
Imports Xunit

Public Class GeoreferencjaPdfTesty
    <Fact>
    Public Sub ZPikseliStrony_OdwracaOsYIZachowujeProporcjeMarginesow()
        Dim zasieg As New Zasieg(480000, 620000, 481000, 622000)
        Dim obszar = GeoreferencjaPdf.ZeZasiegu(
            "Arkusz 1",
            szerokoscStronyPt:=200.0, wysokoscStronyPt:=100.0,
            stronaSzerPx:=1000.0, stronaWysPx:=500.0,
            poleLewoPx:=100.0, poleGoraPx:=50.0,
            polePrawoPx:=900.0, poleDolPx:=400.0,
            zasieg:=zasieg, uklad:=UkladWspolrzednych.PL1992)

        Assert.Equal(20.0, obszar.LewyPt, 6)
        Assert.Equal(180.0, obszar.PrawyPt, 6)
        ' GDI+ gora=50px (10% od gory) -> PDF y=90pt; GDI+ dol=400px (80% od gory = 20% od dolu) -> PDF y=20pt
        Assert.Equal(20.0, obszar.DolnyPt, 6)
        Assert.Equal(90.0, obszar.GornyPt, 6)

        Dim vp = GeoreferencjaPdf.SlownikViewport(obszar, 5)
        Assert.Contains("/Type /Viewport", vp)
        Assert.Contains("/Name (Arkusz 1)", vp)
        Assert.Contains("/BBox [20 20 180 90]", vp)
        Assert.Contains("/Measure 5 0 R", vp)
    End Sub

    <Fact>
    Public Sub ZArkusza_ProstegoIObroconego45Stopni_PoprawnaKolejnoscGpts()
        Dim uklad = UkladWspolrzednych.PL1992
        Dim zasieg As New Zasieg(480000, 620000, 481000, 621500)

        ' 1. Arkusz prosty (kat = 0)
        Dim prosty = ArkuszAtlasu.DoSkorowidza(zasieg, kat:=0)
        Dim obsProsty = GeoreferencjaPdf.ZArkusza("Prosty", 200, 200, 200, 200, 0, 0, 200, 200, prosty, uklad)
        Dim measureProsty = GeoreferencjaPdf.SlownikMeasure(obsProsty, 10)
        Dim gptsProsty = WyciagnijGpts(measureProsty)
        Assert.Equal(8, gptsProsty.Length)

        Dim narProsty = prosty.Narozniki() ' LG, PG, PD, LD
        Dim ldProsty = uklad.DoWgs84(narProsty(3))
        Dim lgProsty = uklad.DoWgs84(narProsty(0))
        Dim pgProsty = uklad.DoWgs84(narProsty(1))
        Dim pdProsty = uklad.DoWgs84(narProsty(2))

        AssertBlisko(ldProsty.Szerokosc, gptsProsty(0))
        AssertBlisko(ldProsty.Dlugosc, gptsProsty(1))
        AssertBlisko(lgProsty.Szerokosc, gptsProsty(2))
        AssertBlisko(lgProsty.Dlugosc, gptsProsty(3))
        AssertBlisko(pgProsty.Szerokosc, gptsProsty(4))
        AssertBlisko(pgProsty.Dlugosc, gptsProsty(5))
        AssertBlisko(pdProsty.Szerokosc, gptsProsty(6))
        AssertBlisko(pdProsty.Dlugosc, gptsProsty(7))

        ' 2. Arkusz obrocony o 45 stopni
        Dim obrocony = ArkuszAtlasu.DoSkorowidza(zasieg, kat:=Math.PI / 4)
        Dim obsObr = GeoreferencjaPdf.ZArkusza("Obrocony", 200, 200, 200, 200, 0, 0, 200, 200, obrocony, uklad)
        Dim measureObr = GeoreferencjaPdf.SlownikMeasure(obsObr, 10)
        Dim gptsObr = WyciagnijGpts(measureObr)
        Assert.Equal(8, gptsObr.Length)

        Dim narObr = obrocony.Narozniki()
        Dim ldObr = uklad.DoWgs84(narObr(3))
        Dim lgObr = uklad.DoWgs84(narObr(0))
        Dim pgObr = uklad.DoWgs84(narObr(1))
        Dim pdObr = uklad.DoWgs84(narObr(2))

        AssertBlisko(ldObr.Szerokosc, gptsObr(0))
        AssertBlisko(ldObr.Dlugosc, gptsObr(1))
        AssertBlisko(lgObr.Szerokosc, gptsObr(2))
        AssertBlisko(lgObr.Dlugosc, gptsObr(3))
        AssertBlisko(pgObr.Szerokosc, gptsObr(4))
        AssertBlisko(pgObr.Dlugosc, gptsObr(5))
        AssertBlisko(pdObr.Szerokosc, gptsObr(6))
        AssertBlisko(pdObr.Dlugosc, gptsObr(7))
        Assert.NotEqual(ldProsty.Szerokosc, ldObr.Szerokosc, 4)
    End Sub

    <Theory>
    <InlineData(2180, "/Type /PROJCS")>
    <InlineData(2177, "/Type /PROJCS")>
    <InlineData(32634, "/Type /PROJCS")>
    <InlineData(4326, "/Type /GEOGCS")>
    Public Sub SlownikGcs_GenerujePoprawnyTypIEpsg(epsg As Integer, oczekiwanyTyp As String)
        Dim uklad = UkladWspolrzednych.ZKodu(epsg)
        Dim gcs = GeoreferencjaPdf.SlownikGcs(uklad)
        Assert.Contains(oczekiwanyTyp, gcs)
        Assert.Contains($"/EPSG {epsg}", gcs)
        Assert.Contains("/WKT (", gcs)
    End Sub

    <Fact>
    Public Sub EscapujTekstPdf_IKulturaPlPl_UzywaKropkiDziesietnejIEscapujeZnaki()
        Dim poprzednia = Thread.CurrentThread.CurrentCulture
        Try
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("pl-PL")

            Assert.Equal("a\(b\)c\\d", GeoreferencjaPdf.EscapujTekstPdf("a(b)c\d"))
            Assert.Equal("Zrodlo Lodz", GeoreferencjaPdf.EscapujTekstPdf("Źródło Łódź"))

            Dim zasieg As New Zasieg(480000.123, 620000.456, 481000.789, 621000.321)
            Dim obszar = GeoreferencjaPdf.ZeZasiegu("Arkusz (1)\test", 210.5, 297.25, 1000, 1400, 50.5, 40.25, 950.5, 1300.25, zasieg, UkladWspolrzednych.PL1992)
            Dim vp = GeoreferencjaPdf.SlownikViewport(obszar, 4)
            Dim measure = GeoreferencjaPdf.SlownikMeasure(obszar, 5)

            Assert.Contains("/Name (Arkusz \(1\)\\test)", vp)
            Assert.DoesNotContain(",", vp)
            Assert.DoesNotContain(",", measure)
            Assert.Contains(".", measure)
        Finally
            Thread.CurrentThread.CurrentCulture = poprzednia
        End Try
    End Sub

    Private Shared Sub AssertBlisko(oczekiwana As Double, rzeczywista As Double)
        Assert.True(Math.Abs(oczekiwana - rzeczywista) <= 0.00000001,
                    $"Oczekiwano {oczekiwana.ToString(CultureInfo.InvariantCulture)}, otrzymano {rzeczywista.ToString(CultureInfo.InvariantCulture)}")
    End Sub

    Private Shared Function WyciagnijGpts(slownikMeasure As String) As Double()
        Dim m = Regex.Match(slownikMeasure, "/GPTS \[([^\]]+)\]")
        Assert.True(m.Success, "Brak tablicy /GPTS w słowniku Measure.")
        Return m.Groups(1).Value.Split(" "c, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(s) Double.Parse(s, CultureInfo.InvariantCulture)).ToArray()
    End Function
End Class
