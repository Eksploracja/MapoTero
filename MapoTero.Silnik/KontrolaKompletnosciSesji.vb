Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports MapoTero.Core

''' <summary>Stan pojedynczego segmentu względem planu obszaru sesji.</summary>
Public Enum StanSegmentuWPlanie
    Pobrany = 0
    Brakujacy = 1
    Wykluczony = 2
    ProblemWarstwy = 3
End Enum

''' <summary>Wspólny raport kompletności sesji dla okna eksportu, kreatora, CLI, atlasu PDF i kolejki zadań.</summary>
Public NotInheritable Class RaportKompletnosciSesji
    Public Property Plan As PlanSegmentowObszaru
    Public Property PelnaSiatka As Long
    Public Property PozaObrysem As Long
    Public Property Wymagane As Long
    Public Property Pobrane As Long
    Public Property Brakujace As Long
    Public Property ZProblememWarstwy As Long
    Public ReadOnly Property NazwyBrakujacych As New List(Of String)
    Public ReadOnly Property PusteWarstwy As New List(Of PustaWarstwaSegmentu)

    Public ReadOnly Property KompletnoscProcent As Double
        Get
            If Wymagane <= 0 Then Return 0.0
            Return Math.Min(100.0, Math.Max(0.0, Pobrane * 100.0 / Wymagane))
        End Get
    End Property

    Public ReadOnly Property CzyKompletna As Boolean
        Get
            Return Wymagane > 0 AndAlso Brakujace = 0 AndAlso ZProblememWarstwy = 0
        End Get
    End Property
End Class

''' <summary>
''' Jednolita kontrola kompletności segmentów sesji na podstawie PlanSegmentowObszaru oraz StanSegmentowSesji.
''' Rozróżnia segmenty pobrane, brakujące (w planie), wykluczone (poza obrysem) i pobrane z problemem warstwy.
''' </summary>
Public Module KontrolaKompletnosciSesji

    Public Function Sprawdz(folder As String,
                            conf As KonfiguracjaSesji,
                            numeracja As StylNumeracji) As RaportKompletnosciSesji
        If conf Is Nothing Then Throw New ArgumentNullException(NameOf(conf))
        Dim s = conf.SiatkaSesji()
        If Not s.Poprawna Then Return New RaportKompletnosciSesji()
        Dim uklad = UkladWspolrzednych.ZKodu(conf.UkladEpsg)
        Return Sprawdz(folder, s, uklad, conf.Format, conf.Prefiks, numeracja, conf.TrekBuddy)
    End Function

    Public Function Sprawdz(folder As String,
                            siatka As Siatka,
                            uklad As UkladWspolrzednych,
                            format As String,
                            prefiks As String,
                            numeracja As StylNumeracji,
                            Optional trekBuddy As Boolean = False,
                            Optional plan As PlanSegmentowObszaru = Nothing) As RaportKompletnosciSesji
        If String.IsNullOrEmpty(folder) Then Throw New ArgumentNullException(NameOf(folder))
        If siatka Is Nothing Then Throw New ArgumentNullException(NameOf(siatka))
        If uklad Is Nothing Then Throw New ArgumentNullException(NameOf(uklad))

        Dim aktywnyPlan = plan
        If aktywnyPlan Is Nothing Then
            Dim obszar = GeometriaSesji.WczytajZFolderu(folder)
            If obszar Is Nothing Then
                obszar = ObszarPobierania.ZProstokata(siatka.Obszar, uklad)
            End If
            aktywnyPlan = PlanSegmentowObszaru.Utworz(obszar, siatka, uklad)
        End If

        Dim raport As New RaportKompletnosciSesji With {
            .Plan = aktywnyPlan,
            .PelnaSiatka = aktywnyPlan.LiczbaWszystkichSegmentow,
            .PozaObrysem = aktywnyPlan.LiczbaPominietychSegmentow,
            .Wymagane = aktywnyPlan.LiczbaWybranychSegmentow
        }

        If Not siatka.Poprawna OrElse aktywnyPlan.CzyPusty Then Return raport

        Dim ext = Wms.RozszerzeniePliku(format)
        Dim folderSegmentow = If(trekBuddy, FolderSegmentowTrekBuddy(folder, prefiks, ext, siatka), folder)

        For Each poz In aktywnyPlan.WymienSegmentyDoPobrania()
            Dim nazwa = If(trekBuddy,
                           siatka.NazwaSegmentuTrekBuddy(prefiks, poz.Wiersz, poz.Kolumna),
                           siatka.NazwaSegmentu(prefiks, numeracja, poz.Wiersz, poz.Kolumna))
            Dim sciezka = Path.Combine(folderSegmentow, nazwa & "." & ext)
            Dim fi As New FileInfo(sciezka)
            If Not fi.Exists OrElse fi.Length = 0 Then
                raport.Brakujace += 1
                raport.NazwyBrakujacych.Add(nazwa & "." & ext)
            Else
                raport.Pobrane += 1
            End If
        Next

        Dim puste = StanSegmentowSesji.WczytajPusteWarstwy(folder, siatka, aktywnyPlan.IdentyfikatorPlanu)
        Dim pusteWPlanie = puste.Where(Function(p) aktywnyPlan.CzyNalezyDoObszaru(p.Wiersz, p.Kolumna)).ToList()
        raport.PusteWarstwy.AddRange(pusteWPlanie)
        raport.ZProblememWarstwy = pusteWPlanie.Count

        Return raport
    End Function

    ''' <summary>
    ''' Segmenty sesji TrekBuddy leżą w podfolderze mapy (sesja\mapa\set), tak jak szuka ich eksport. Dawniej sprawdzany był
    ''' tylko folder sesja\set, więc każda kompletna sesja TrekBuddy była zgłaszana jako pozbawiona wszystkich segmentów.
    ''' </summary>
    Private Function FolderSegmentowTrekBuddy(folder As String, prefiks As String, rozszerzenie As String, siatka As Siatka) As String
        Dim folderMapy As String = Nothing
        Try
            folderMapy = FolderMapyTrekBuddy.Znajdz(folder, prefiks, rozszerzenie, siatka)
        Catch ex As IOException
            'kilka pasujących folderów - nie wiadomo, który jest właściwy; eksport zgłasza to osobnym komunikatem
        End Try
        Return Path.Combine(If(folderMapy, folder), "set")
    End Function

    Public Function OkreslStanSegmentu(plan As PlanSegmentowObszaru,
                                       wiersz As Integer,
                                       kolumna As Integer,
                                       czyIstniejePlik As Boolean,
                                       czyProblemWarstwy As Boolean) As StanSegmentuWPlanie
        If plan IsNot Nothing AndAlso Not plan.CzyNalezyDoObszaru(wiersz, kolumna) Then
            Return StanSegmentuWPlanie.Wykluczony
        End If
        If Not czyIstniejePlik Then Return StanSegmentuWPlanie.Brakujacy
        If czyProblemWarstwy Then Return StanSegmentuWPlanie.ProblemWarstwy
        Return StanSegmentuWPlanie.Pobrany
    End Function

End Module
