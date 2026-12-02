'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'Licencja GPL-3.0-or-later.

Imports System.Threading.Tasks
Imports MapoTero.Core

Partial Public Class FormKreatorMapy
    Private ReadOnly _btnSiatkaKm As New Button With {.Name = "btnSiatkaKilometrowa", .Text = "Siatka kilometrowa…",
                                                      .UseVisualStyleBackColor = True, .Visible = False}
    Private ReadOnly _btnSiatkaHeks As New Button With {.Name = "btnSiatkaHeksagonalna", .Text = "Siatka heksagonalna…",
                                                        .UseVisualStyleBackColor = True, .Visible = False}
    Private _siatkaKmArkusza As ParametrySiatkiKilometrowej
    Private _siatkaHeksArkusza As NakladkaHeksagonalna
    Private _zasiegHeksowArkusza As Zasieg?
    Private _kmArkuszaWlaczona As Boolean
    Private _heksyArkuszaWlaczone As Boolean

    Private Function CzySiatkiNaArkuszu() As Boolean
        Return (_wybranyCel = CelMapy.WydrukKomputer AndAlso Not CzyTrybAtlasu() AndAlso _formatDocelowy = RodzajEksportu.GeoTiff) OrElse
               (_wybranyCel = CelMapy.ProjektCadGis AndAlso _formatDocelowy = RodzajEksportu.GeoTiff) OrElse
               (_wybranyCel = CelMapy.OdbiornikGarmin AndAlso _formatDocelowy = RodzajEksportu.KmzGarmin)
    End Function

    Private Shared Function TenSamZasieg(a As Zasieg, b As Zasieg) As Boolean
        Return Math.Abs(a.XDol - b.XDol) <= 0.01 AndAlso Math.Abs(a.YLewy - b.YLewy) <= 0.01 AndAlso
               Math.Abs(a.XGora - b.XGora) <= 0.01 AndAlso Math.Abs(a.YPrawy - b.YPrawy) <= 0.01
    End Function

    Private Sub ResetujSiatkiArkusza()
        _siatkaKmArkusza = Nothing
        _siatkaHeksArkusza = Nothing
        _zasiegHeksowArkusza = Nothing
        _kmArkuszaWlaczona = False
        _heksyArkuszaWlaczone = False
        _btnSiatkaKm.Text = "Siatka kilometrowa…"
        _btnSiatkaHeks.Text = "Siatka heksagonalna…"
    End Sub

    Private Sub KonfigurujSiatkeKm(sender As Object, e As EventArgs)
        If Not CzySiatkiNaArkuszu() OrElse Not _wybranyZasieg.Poprawny Then Return
        Dim podklad = KopiaPodkladuSiatkiArkusza()
        Dim tryb = If(OpcjeEksportuUi.CzyObslugujeRamkeArkusza(_formatDocelowy), TrybOknaSiatkiKm.Arkusz, TrybOknaSiatkiKm.KafleKmz)
        Dim wlacz = (_siatkaKmArkusza Is Nothing OrElse _kmArkuszaWlaczona)
        Using obraz = If(podklad.HasValue, podklad.Value.Obraz, Nothing),
              okno As New FormSiatkaKilometrowa(PobierzWybranyUklad(), _wybranyZasieg, _siatkaKmArkusza,
                                                wlacz, podklad, wlaczenieWArkuszu:=wlacz, trybOkna:=tryb)
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            _siatkaKmArkusza = okno.Wynik
            _kmArkuszaWlaczona = okno.Wlaczona
        End Using
        _btnSiatkaKm.Text = If(_kmArkuszaWlaczona, "✓ Siatka kilometrowa…", "Siatka kilometrowa…")
    End Sub

    Private Sub KonfigurujSiatkeHeks(sender As Object, e As EventArgs)
        If Not CzySiatkiNaArkuszu() OrElse Not _wybranyZasieg.Poprawny Then Return
        Dim uklad = PobierzWybranyUklad()
        If _siatkaHeksArkusza IsNot Nothing AndAlso _zasiegHeksowArkusza.HasValue AndAlso
           Not TenSamZasieg(_zasiegHeksowArkusza.Value, _wybranyZasieg) Then
            Dim nowyPoczatek = uklad.PrzeliczDo(_siatkaHeksArkusza.Uklad, _wybranyZasieg.LewyGorny)
            _siatkaHeksArkusza = New NakladkaHeksagonalna(_siatkaHeksArkusza.Uklad,
                New SiatkaHeksagonalna(nowyPoczatek, _siatkaHeksArkusza.Siatka.Rozstaw, _siatkaHeksArkusza.Siatka.WierzcholekUGory),
                _siatkaHeksArkusza.Numeracja, _siatkaHeksArkusza.KolorLinii, _siatkaHeksArkusza.Krycie,
                _siatkaHeksArkusza.Grubosc, _siatkaHeksArkusza.TrybMieszania, _siatkaHeksArkusza.UkladZgodnyZMapa)
        End If
        Dim ustawienia = If(_siatkaHeksArkusza, FormSiatkaHeksagonalna.Domyslna(uklad, _wybranyZasieg))
        Using okno As New FormSiatkaHeksagonalna(uklad, _wybranyZasieg, ustawienia, Nothing,
                                                 Function() Task.FromResult(KopiaPodkladuSiatkiArkusza()),
                                                 _siatkaHeksArkusza Is Nothing OrElse _heksyArkuszaWlaczone)
            If okno.ShowDialog(Me) <> DialogResult.OK Then Return
            _siatkaHeksArkusza = okno.Wynik
            _heksyArkuszaWlaczone = okno.Wlaczona
            _zasiegHeksowArkusza = _wybranyZasieg
        End Using
        _btnSiatkaHeks.Text = If(_heksyArkuszaWlaczone, "✓ Siatka heksagonalna…", "Siatka heksagonalna…")
    End Sub

    Private Function KopiaPodkladuSiatkiArkusza() As (Obraz As Bitmap, Zasieg As Zasieg, Uklad As UkladWspolrzednych)?
        If _bazaPodgladuStylu Is Nothing OrElse Not _zasiegObrazuStylu.HasValue Then Return Nothing
        Return (New Bitmap(_bazaPodgladuStylu), _zasiegObrazuStylu.Value, UkladWspolrzednych.PL1992)
    End Function
End Class
