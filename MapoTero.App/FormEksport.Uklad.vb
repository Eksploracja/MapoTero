'Copyright (C) <2015-2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports MapoTero.Core

Partial Public Class FormEksport

    'Kontrolki nagłówka sesji i ostrzeżenia
    Private _grpSesja As GroupBox
    Private _lblNazwaSesji As Label
    Private _lblZrodloSesji As Label
    Private _pnlOstrzezenieSesji As Panel
    Private _lblOstrzezenieSesji As Label

    'Lewa kolumna: formaty
    ''' <summary>Opcje eksportu. Na niskim ekranie przewija się tylko ten panel, a pasek przycisków zostaje na dole okna.</summary>
    Private _pnlTresc As Panel
    Private _grpFormat As GroupBox
    Private _wszystkieRadioFormatow As RadioButton() = Array.Empty(Of RadioButton)()

    'Prawa kolumna: trzy grupy w stylu okien dialogowych MapoTero
    Private _grpOpcjeFormatu As GroupBox
    Private _grpInneNarzedzia As GroupBox
    Private _lblWskazowkaFormatu As Label
    Private _pnlOpcjePiramidy As Panel
    Private _pnlKaflePng As Panel
    Private _pnlOpcjeKmzGarmin As Panel
    Private _pnlOpcjeGarminKolejnosc As Panel
    Private _pnlOpcjeArkusza As Panel
    Private _pnlSiatkiMapy As Panel
    Private _pnlOpcjaJakosci As Panel
    Private _pnlDopasujLimit As Panel
    Private _lblHintPoziomy As Label
    Private _lblHintJakosc As Label
    Private _lblOpisSiatkiKm As Label
    Private _lblOpisHeksow As Label

    Private _grpWygladWarstwy As GroupBox
    Private _lblProfilMip As Label
    Private _btnRozwinNakladki As Button
    Private _pnlTrescNakladek As Panel
    Private _btnNakladkaGora As Button
    Private _btnNakladkaDol As Button
    Private _btnNakladkiWektorowe As Button
    Private _lblNakladkiWektorowe As Label

    Private _grpWynik As GroupBox
    Private _btnZamknij As Button
    Private _btnPodgladMbtiles As Button

    Private ReadOnly _czcionkiUkladu As New List(Of Font)()
    Private _fBold As Font
    Private _fMaly As Font
    Private _skalaX As Single = 1.0!
    Private _skalaY As Single = 1.0!

    Private Shared ReadOnly KolorAkcentuEksportu As Color = StylOkien.Akcent
    Private Shared ReadOnly KolorAkcentuHover As Color = StylOkien.AkcentHover
    Private Shared ReadOnly KolorAkcentuDown As Color = StylOkien.AkcentDown
    Private Shared ReadOnly KolorRozmiaru As Color = StylOkien.Akcent
    Private Shared ReadOnly TloOstrzezenia As Color = StylOkien.OstrzezenieTlo
    Private Shared ReadOnly TekstOstrzezenia As Color = StylOkien.OstrzezenieTekst
    Private Shared ReadOnly TloSukcesu As Color = StylOkien.SukcesTlo
    Private Shared ReadOnly TekstSukcesu As Color = StylOkien.SukcesTekst
    Private Shared ReadOnly TloBledu As Color = StylOkien.BladTlo
    Private Shared ReadOnly TekstBledu As Color = StylOkien.BladTekst

    Private Function Sx(wartosc As Integer) As Integer
        Return CInt(Math.Round(wartosc * _skalaX))
    End Function

    Private Function Sy(wartosc As Integer) As Integer
        Return CInt(Math.Round(wartosc * _skalaY))
    End Function

    Private Function UtworzCzcionke(rozmiarDelta As Single, Optional styl As FontStyle = FontStyle.Regular) As Font
        Dim f As New Font(Me.Font.FontFamily, Math.Max(7.0!, Me.Font.Size + rozmiarDelta), styl)
        _czcionkiUkladu.Add(f)
        Return f
    End Function

    Private Sub ZwolnijZasobyUkladu()
        For Each f In _czcionkiUkladu
            f.Dispose()
        Next
        _czcionkiUkladu.Clear()
    End Sub

    Private Sub ZbudujUkladOkna()
        SuspendLayout()

        _fBold = UtworzCzcionke(0.0!, FontStyle.Bold)
        _fMaly = UtworzCzcionke(-0.75!, FontStyle.Regular)

        Me.ClientSize = New Size(ProjektSzerokoscKlienta, ProjektWysokoscKlienta)
        _bazowyRozmiarKlienta = Me.ClientSize
        Me.BackColor = SystemColors.Control
        Me.ForeColor = SystemColors.ControlText

        _pnlTresc = New Panel With {
            .Name = "pnlTresc",
            .Location = Point.Empty,
            .Size = New Size(ProjektSzerokoscKlienta, 548)
        }
        Me.Controls.Add(_pnlTresc)

        ZbudujSekcjeSesji()
        ZbudujSekcjeFormatow()
        ZbudujSekcjeOpcjiFormatu()
        ZbudujSekcjeWygladuIWarstw()
        ZbudujSekcjeInnychNarzedzi()
        ZbudujSekcjeWyniku()
        ZbudujDolnyPasekAkcji()

        ResumeLayout(False)
    End Sub

    Private Sub ZbudujSekcjeSesji()
        _grpSesja = New GroupBox With {
            .Name = "grpSesja",
            .Text = "Sesja źródłowa",
            .Location = New Point(12, 8),
            .Size = New Size(836, 98)
        }

        _lblNazwaSesji = New Label With {
            .Name = "lblNazwaSesji",
            .Location = New Point(10, 18),
            .Size = New Size(708, 18),
            .Font = _fBold,
            .AutoEllipsis = True,
            .Text = "Brak wczytanej sesji"
        }
        btnFolder = New Button With {
            .Name = "btnFolder",
            .Text = "Zmień sesję…",
            .Location = New Point(724, 15),
            .Size = New Size(102, 24),
            .UseVisualStyleBackColor = True
        }
        lblInfo = New Label With {
            .Name = "lblInfo",
            .Location = New Point(10, 38),
            .Size = New Size(708, 17),
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True
        }
        _lblZrodloSesji = New Label With {
            .Location = New Point(10, 56),
            .Size = New Size(816, 17),
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True,
            .UseMnemonic = False
        }
        lblFolder = New Label With {
            .Name = "lblFolder",
            .Text = "Folder:",
            .AutoSize = True,
            .Location = New Point(10, 77),
            .ForeColor = SystemColors.ControlDarkDark
        }
        txtFolder = New PoleSciezki With {
            .Name = "txtFolder",
            .Location = New Point(54, 76),
            .Size = New Size(772, 17),
            .ReadOnly = True,
            .BorderStyle = BorderStyle.None,
            .BackColor = SystemColors.Control,
            .ForeColor = SystemColors.ControlDarkDark,
            .AccessibleName = "Folder sesji źródłowej"
        }

        _grpSesja.Controls.AddRange({_lblNazwaSesji, btnFolder, lblInfo, _lblZrodloSesji, lblFolder, txtFolder})
        _pnlTresc.Controls.Add(_grpSesja)

        _pnlOstrzezenieSesji = New Panel With {
            .Location = New Point(12, 108),
            .Size = New Size(836, 22),
            .Visible = False,
            .BackColor = TloOstrzezenia
        }
        _lblOstrzezenieSesji = New Label With {
            .Location = New Point(8, 3),
            .Size = New Size(820, 16),
            .ForeColor = TekstOstrzezenia,
            .UseMnemonic = False
        }
        _pnlOstrzezenieSesji.Controls.Add(_lblOstrzezenieSesji)
        _pnlTresc.Controls.Add(_pnlOstrzezenieSesji)
    End Sub

    Private Sub ZbudujSekcjeFormatow()
        _grpFormat = New GroupBox With {
            .Name = "grpFormat",
            .Text = "Format mapy",
            .Location = New Point(12, 92),
            .Size = New Size(286, 404)
        }

        rbMBTiles = UtworzRadioFormatu("rbMBTiles")
        rbGeoPackage = UtworzRadioFormatu("rbGeoPackage")
        rbSQLiteDB = UtworzRadioFormatu("rbSQLiteDB")
        rbOruxMaps = UtworzRadioFormatu("rbOruxMaps")
        rbKmz = UtworzRadioFormatu("rbKmz")
        rbTrekBuddy = UtworzRadioFormatu("rbTrekBuddy")
        rbKmzGarmin = UtworzRadioFormatu("rbKmzGarmin")
        rbJnx = UtworzRadioFormatu("rbJnx")
        rbGeoTiff = UtworzRadioFormatu("rbGeoTiff")
        _wszystkieRadioFormatow = {rbMBTiles, rbGeoPackage, rbSQLiteDB, rbOruxMaps, rbKmz, rbTrekBuddy, rbKmzGarmin, rbJnx, rbGeoTiff}

        Dim y As Integer = 18
        Dim poprzedniaKat As KategoriaFormatuEksportu? = Nothing

        For Each opis In OpcjeEksportuUi.OpisyFormatow()
            If Not poprzedniaKat.HasValue OrElse poprzedniaKat.Value <> opis.Kategoria Then
                If poprzedniaKat.HasValue Then y += 4
                poprzedniaKat = opis.Kategoria
                Dim lblKat As New Label With {
                    .AutoSize = True,
                    .Text = NazwaKategoriiCzytelna(opis.Kategoria),
                    .Font = _fBold,
                    .ForeColor = SystemColors.ControlDarkDark,
                    .Location = New Point(10, y)
                }
                _grpFormat.Controls.Add(lblKat)
                y += 18
            End If

            Dim rb = RadioDlaRodzaju(opis.Rodzaj)
            rb.Text = opis.Nazwa
            rb.Location = New Point(12, y)
            ToolTip1.SetToolTip(rb, opis.Tooltip)
            AddHandler rb.CheckedChanged, AddressOf OpcjeZmienione

            Dim podtytul As New Label With {
                .AutoSize = True,
                .Text = opis.Podtytul,
                .Font = _fMaly,
                .ForeColor = SystemColors.ControlDarkDark,
                .Location = New Point(28, y + 16),
                .Cursor = Cursors.Hand
            }
            ToolTip1.SetToolTip(podtytul, opis.Tooltip)
            AddHandler podtytul.Click, Sub() rb.Checked = True

            _grpFormat.Controls.Add(rb)
            _grpFormat.Controls.Add(podtytul)
            y += 35
        Next

        _pnlTresc.Controls.Add(_grpFormat)
    End Sub

    Private Sub ZbudujSekcjeInnychNarzedzi()
        _grpInneNarzedzia = New GroupBox With {.Text = "Inne narzędzia eksportu", .Location = New Point(308, 360), .Size = New Size(540, 52)}

        _btnAtlasZArkusza = New Button With {.Name = "btnAtlasZArkusza", .Text = "Atlas PDF…", .Location = New Point(12, 18),
                                             .Size = New Size(146, 25), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(_btnAtlasZArkusza, "Otwiera Atlas PDF z bieżącą sesją, nakładkami i śladem trasy.")
        AddHandler _btnAtlasZArkusza.Click, AddressOf OtworzAtlasZArkusza

        _btnCadZArkusza = New Button With {.Name = "btnCadZArkusza", .Text = "Eksport do CAD…", .Location = New Point(166, 18),
                                           .Size = New Size(156, 25), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(_btnCadZArkusza, "Otwiera Eksport do CAD dla bieżącej sesji i przekazuje właśnie zapisany arkusz, jeśli istnieje.")
        AddHandler _btnCadZArkusza.Click, AddressOf OtworzCadZArkusza

        btnWielowarstwowyMbtiles = New Button With {
            .Name = "btnWielowarstwowyMbtiles",
            .Text = "Wieloskalowy MBTiles / GPKG…",
            .Location = New Point(330, 18),
            .Size = New Size(198, 25),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnWielowarstwowyMbtiles, "Łączy wcześniej pobrane sesje mapowe w jeden plik MBTiles lub GeoPackage wieloskalowy (różne mapy dla różnych powiększeń).")

        _grpInneNarzedzia.Controls.AddRange({_btnAtlasZArkusza, _btnCadZArkusza, btnWielowarstwowyMbtiles})
        _pnlTresc.Controls.Add(_grpInneNarzedzia)
    End Sub

    Private Shared Function NazwaKategoriiCzytelna(kat As KategoriaFormatuEksportu) As String
        Select Case kat
            Case KategoriaFormatuEksportu.TelefonITablet : Return "Telefon i tablet"
            Case KategoriaFormatuEksportu.Garmin : Return "Odbiornik Garmin"
            Case Else : Return "Arkusz rastrowy"
        End Select
    End Function

    Private Function UtworzRadioFormatu(nazwa As String) As RadioButton
        Return New RadioButton With {
            .Name = nazwa,
            .AutoSize = True,
            .UseVisualStyleBackColor = True
        }
    End Function

    Private Function RadioDlaRodzaju(rodzaj As RodzajEksportu) As RadioButton
        Select Case rodzaj
            Case RodzajEksportu.KmzGarmin : Return rbKmzGarmin
            Case RodzajEksportu.Jnx : Return rbJnx
            Case RodzajEksportu.Kmz : Return rbKmz
            Case RodzajEksportu.MBTiles : Return rbMBTiles
            Case RodzajEksportu.GeoPackage : Return rbGeoPackage
            Case RodzajEksportu.SQLiteDB : Return rbSQLiteDB
            Case RodzajEksportu.OruxMaps : Return rbOruxMaps
            Case RodzajEksportu.GeoTiff : Return rbGeoTiff
            Case Else : Return rbTrekBuddy
        End Select
    End Function

    Private Sub OdswiezStylFormatow()
        For Each rb In _wszystkieRadioFormatow
            Dim f = If(rb.Checked, _fBold, Me.Font)
            If Not Object.ReferenceEquals(rb.Font, f) Then rb.Font = f
        Next
    End Sub

    Private Sub ZbudujSekcjeOpcjiFormatu()
        _grpOpcjeFormatu = New GroupBox With {
            .Name = "grpOpcjeFormatu",
            .Text = "Opcje formatu",
            .Location = New Point(308, 92),
            .Size = New Size(540, 172)
        }

        _lblWskazowkaFormatu = New Label With {
            .Location = New Point(12, 18),
            .Size = New Size(516, 17),
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True
        }
        _grpOpcjeFormatu.Controls.Add(_lblWskazowkaFormatu)

        'Poziomy powiększenia (piramidy)
        _pnlOpcjePiramidy = New Panel With {.Size = New Size(516, 24)}
        nudPoziomMin = New NumericUpDown With {.Name = "nudPoziomMin", .Minimum = 0, .Maximum = 22, .Value = 10, .Location = New Point(156, 1), .Size = New Size(50, 20)}
        nudPoziomMax = New NumericUpDown With {.Name = "nudPoziomMax", .Minimum = 0, .Maximum = 22, .Value = 16, .Location = New Point(234, 1), .Size = New Size(50, 20)}
        _lblHintPoziomy = New Label With {.AutoSize = True, .ForeColor = SystemColors.ControlDarkDark, .Location = New Point(292, 4)}
        _pnlOpcjePiramidy.Controls.AddRange({
            New Label With {.AutoSize = True, .Text = "Poziomy powiększenia:", .Location = New Point(0, 4)},
            New Label With {.AutoSize = True, .Text = "od", .Location = New Point(132, 4)},
            nudPoziomMin,
            New Label With {.AutoSize = True, .Text = "do", .Location = New Point(212, 4)},
            nudPoziomMax,
            _lblHintPoziomy
        })

        'Kafle PNG
        _pnlKaflePng = New Panel With {.Size = New Size(516, 20)}
        chkPng = New CheckBox With {
            .Name = "chkPng",
            .AutoSize = True,
            .Text = "Kafle PNG (bezstratne, przezroczyste brzegi)",
            .Location = New Point(132, 1),
            .UseVisualStyleBackColor = True
        }
        _pnlKaflePng.Controls.Add(chkPng)

        'KMZ Garmin: limit kafli + tomy
        _pnlOpcjeKmzGarmin = New Panel With {.Size = New Size(516, 24)}
        nudMaksKafli = New NumericUpDown With {.Name = "nudMaksKafli", .Minimum = 1, .Maximum = 1000, .Value = 100, .Location = New Point(132, 1), .Size = New Size(62, 20)}
        ToolTip1.SetToolTip(nudMaksKafli, "Większość odbiorników Garmin wyświetla najwyżej 100 kafli mapy (nowsze modele — 500).")
        chkPodzialNaTomy = New CheckBox With {
            .Name = "chkPodzialNaTomy",
            .AutoSize = True,
            .Text = "Podział na tomy",
            .Location = New Point(204, 3),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(chkPodzialNaTomy, "Dzieli dużą mapę na osobne pliki KMZ (paczki do limitu kafli) z zachowaniem pełnej ostrości bez pomniejszania.")
        _pnlOpcjeKmzGarmin.Controls.AddRange({
            New Label With {.AutoSize = True, .Text = "Maks. liczba kafli:", .Location = New Point(0, 4)},
            nudMaksKafli,
            chkPodzialNaTomy
        })

        'Garmin: kolejność warstwy
        _pnlOpcjeGarminKolejnosc = New Panel With {.Size = New Size(516, 24)}
        cboKolejnoscGarmin = New ComboBox With {
            .Name = "cboKolejnoscGarmin",
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .FormattingEnabled = True,
            .Location = New Point(132, 1),
            .Size = New Size(236, 21)
        }
        cboKolejnoscGarmin.Items.AddRange(New Object() {
            "50 — Standardowa (zalecana)",
            "25 — Pod siatką dróg i wektorem",
            "75 — Nad mapą bazową / wektorem"
        })
        ToolTip1.SetToolTip(cboKolejnoscGarmin, "Kolejność wyświetlania mapy w Garminie: 50 — standardowa; 25 — raster pod wektorem; 75 — raster na wierzchu.")
        _pnlOpcjeGarminKolejnosc.Controls.AddRange({
            New Label With {.AutoSize = True, .Text = "Kolejność w Garminie:", .Location = New Point(0, 4)},
            cboKolejnoscGarmin
        })

        'Arkusz (GeoTIFF / JPEG / PNG)
        _pnlOpcjeArkusza = ZbudujPanelArkusza()
        _pnlSiatkiMapy = ZbudujPanelSiatek()

        'Jakość JPEG
        _pnlOpcjaJakosci = New Panel With {.Size = New Size(516, 24)}
        nudJakosc = New NumericUpDown With {.Name = "nudJakosc", .Minimum = 10, .Maximum = 100, .Value = 85, .Location = New Point(132, 1), .Size = New Size(52, 20)}
        _lblHintJakosc = New Label With {
            .AutoSize = True,
            .ForeColor = SystemColors.ControlDarkDark,
            .Text = "(nie dotyczy PNG / bezstratnego GeoTIFF)",
            .Visible = False,
            .Location = New Point(210, 4)
        }
        _pnlOpcjaJakosci.Controls.AddRange({
            New Label With {.AutoSize = True, .Text = "Jakość JPEG:", .Location = New Point(0, 4)},
            nudJakosc,
            New Label With {.AutoSize = True, .Text = "%", .Location = New Point(188, 4)},
            _lblHintJakosc
        })

        'Limit rozmiaru (Dopasuj)
        _pnlDopasujLimit = New Panel With {.Size = New Size(516, 24)}
        nudLimit = New NumericUpDown With {.Name = "nudLimit", .Minimum = 1, .Maximum = 100000, .Increment = 50, .Value = 500, .Location = New Point(132, 1), .Size = New Size(60, 20)}
        btnDopasuj = New Button With {
            .Name = "btnDopasuj",
            .Text = "Dopasuj powiększenie",
            .Location = New Point(226, 0),
            .Size = New Size(144, 24),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnDopasuj, "Wybiera najwyższy poziom powiększenia, przy którym szacowany rozmiar mapy mieści się w limicie.")
        _pnlDopasujLimit.Controls.AddRange({
            New Label With {.AutoSize = True, .Text = "Limit rozmiaru:", .Location = New Point(0, 4)},
            nudLimit,
            New Label With {.AutoSize = True, .Text = "MB", .Location = New Point(196, 4)},
            btnDopasuj
        })

        _grpOpcjeFormatu.Controls.AddRange({
            _pnlOpcjePiramidy, _pnlKaflePng, _pnlOpcjeKmzGarmin, _pnlOpcjeGarminKolejnosc,
            _pnlOpcjeArkusza, _pnlSiatkiMapy, _pnlOpcjaJakosci, _pnlDopasujLimit
        })
        _pnlTresc.Controls.Add(_grpOpcjeFormatu)
    End Sub

    Private Function ZbudujPanelArkusza() As Panel
        Dim panel As New Panel With {.Size = New Size(516, 76)}

        cmbFormatArkusza = New ComboBox With {
            .Name = "cmbFormatArkusza",
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .FormattingEnabled = True,
            .Location = New Point(132, 1),
            .Size = New Size(178, 21)
        }
        cmbFormatArkusza.Items.AddRange(New Object() {"GeoTIFF (bezstratny)", "GeoTIFF (kompresja JPEG)", "JPEG", "PNG", "GeoPDF — georeferencyjny PDF (Avenza Maps, QGIS)"})
        ToolTip1.SetToolTip(cmbFormatArkusza, "Format arkusza: GeoTIFF i GeoPDF mają georeferencję w samym pliku; JPEG i PNG potrzebują pliku georeferencji obok (np. world file).")

        chkGeoTiffPiramidy = New CheckBox With {
            .Name = "chkGeoTiffPiramidy",
            .AutoSize = True,
            .Checked = True,
            .Text = "Piramidy w GeoTIFF",
            .Location = New Point(318, 3),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(chkGeoTiffPiramidy, "Tworzy wewnętrzne piramidy (overviews) w pliku GeoTIFF — natychmiastowe otwieranie dużych map w QGIS i Avenza Maps.")

        chkArkuszWorldFile = New CheckBox With {.Name = "chkArkuszWorldFile", .AutoSize = True, .Text = "World file i .prj", .Location = New Point(132, 27), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(chkArkuszWorldFile, "World file (.tifw i .tfw, .jpgw, .pngw) i .prj — QGIS, ArcGIS, programy CAD.")
        chkArkuszMap = New CheckBox With {.Name = "chkArkuszMap", .AutoSize = True, .Text = ".map", .Location = New Point(244, 27), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(chkArkuszMap, "Plik kalibracji OziExplorer (.map).")
        chkArkuszTab = New CheckBox With {.Name = "chkArkuszTab", .AutoSize = True, .Text = ".tab", .Location = New Point(298, 27), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(chkArkuszTab, "Plik georeferencji MapInfo (.tab).")
        chkArkuszKml = New CheckBox With {.Name = "chkArkuszKml", .AutoSize = True, .Text = ".kml", .Location = New Point(350, 27), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(chkArkuszKml, "Plik nakładki Google Earth (.kml).")

        btnSladWydruku = New Button With {.Name = "btnSladWydruku", .Text = "Wybierz GPX/KML…", .Location = New Point(132, 50), .Size = New Size(124, 24), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(btnSladWydruku, "Wybierz plik śladu GPX, KML lub KMZ do narysowania na arkuszu.")
        lblSladInfo = New Label With {
            .Name = "lblSladInfo",
            .Location = New Point(262, 54),
            .Size = New Size(222, 18),
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True
        }
        btnUsunSlad = New Button With {.Name = "btnUsunSlad", .Text = "✕", .Location = New Point(490, 50), .Size = New Size(26, 24), .Visible = False, .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(btnUsunSlad, "Usuń ślad trasy z arkusza.")

        panel.Controls.AddRange({
            New Label With {.AutoSize = True, .Text = "Format pliku:", .Location = New Point(0, 4)},
            cmbFormatArkusza, chkGeoTiffPiramidy,
            New Label With {.AutoSize = True, .Text = "Georeferencja:", .Location = New Point(0, 28)},
            chkArkuszWorldFile, chkArkuszMap, chkArkuszTab, chkArkuszKml,
            New Label With {.AutoSize = True, .Text = "Ślad trasy:", .Location = New Point(0, 54)},
            btnSladWydruku, lblSladInfo, btnUsunSlad
        })

        Return panel
    End Function

    Private Function ZbudujPanelSiatek() As Panel
        Dim panel As New Panel With {.Size = New Size(516, 54)}

        chkSiatkaKilometrowa = New CheckBox With {.Name = "chkSiatkaKilometrowa", .AutoSize = True, .Text = "Włącz", .Location = New Point(132, 4), .UseVisualStyleBackColor = True}
        ToolTip1.SetToolTip(chkSiatkaKilometrowa, "Rysuje siatkę kilometrową (na arkuszu z opisami współrzędnych, na kafelkach KMZ same linie).")
        _btnSiatkaKm = New Button With {.Name = "btnUstawieniaSiatkiKm", .Text = "Ustawienia siatki…", .AutoSize = True,
                                        .Location = New Point(195, 0), .UseVisualStyleBackColor = True}
        AddHandler _btnSiatkaKm.Click, AddressOf UstawSiatkeKm
        _lblOpisSiatkiKm = New Label With {
            .Location = New Point(324, 5),
            .Size = New Size(192, 17),
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True
        }

        _heksy.Location = New Point(132, 27)
        AddHandler _heksy.UstawieniaKlik, AddressOf UstawHeksy
        AddHandler _heksy.Zmieniono, AddressOf HeksyZmienione
        _lblOpisHeksow = New Label With {
            .Location = New Point(324, 32),
            .Size = New Size(192, 17),
            .ForeColor = SystemColors.ControlDarkDark,
            .AutoEllipsis = True
        }

        panel.Controls.AddRange({
            New Label With {.AutoSize = True, .Text = "Siatka km:", .Location = New Point(0, 5)},
            chkSiatkaKilometrowa, _btnSiatkaKm, _lblOpisSiatkiKm,
            New Label With {.AutoSize = True, .Text = "Siatka heksagonalna:", .Location = New Point(0, 32)},
            _heksy, _lblOpisHeksow
        })

        Return panel
    End Function

    Private Sub ZbudujSekcjeWygladuIWarstw()
        _grpWygladWarstwy = New GroupBox With {
            .Name = "grpWygladWarstwy",
            .Text = "Wygląd, przezroczystość i nakładki",
            .Location = New Point(308, 272),
            .Size = New Size(540, 122)
        }

        chkKorekcjaMip = New CheckBox With {
            .Name = "chkKorekcjaMip",
            .AutoSize = True,
            .Text = "Korekta obrazu",
            .Location = New Point(12, 21),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(chkKorekcjaMip, "Włącza post-processing obrazu (kontrast, nasycenie, korekcja gamma i wyostrzanie krawędzi).")
        _lblProfilMip = New Label With {
            .AutoSize = True,
            .ForeColor = SystemColors.ControlDarkDark,
            .Text = "Wyłączona",
            .Location = New Point(136, 22)
        }
        btnPodgladMip = New Button With {
            .Name = "btnPodgladMip",
            .Text = "Korekta obrazu...",
            .Location = New Point(398, 17),
            .Size = New Size(130, 24),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnPodgladMip, "Otwiera okno wyboru profilu i podglądu na żywo wyostrzania, kontrastu i nasycenia.")

        chkNakladka = New CheckBox With {
            .Name = "chkNakladka",
            .AutoSize = True,
            .Text = "Nakładka: przezroczysta warstwa nad mapą podkładową (kafle PNG)",
            .Location = New Point(12, 46),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(chkNakladka, "Np. granice działek, obszary chronione lub mapa historyczna nad mapą podkładową w Locus Map, OsmAnd lub OruxMaps.")

        chkBialePodstawa = New CheckBox With {
            .Name = "chkBialePodstawa",
            .AutoSize = True,
            .Text = "Białe tło mapy bazowej jako przezroczyste",
            .Location = New Point(12, 68),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(chkBialePodstawa, "Dla serwerów, które nie obsługują przezroczystego tła (TRANSPARENT=TRUE), oraz segmentów JPEG.")

        _btnRozwinNakladki = New Button With {
            .Name = "btnRozwinNakladki",
            .Text = "▸ Nakładki z innych folderów (0)",
            .FlatStyle = FlatStyle.Flat,
            .Font = _fBold,
            .BackColor = SystemColors.Control,
            .TextAlign = ContentAlignment.MiddleLeft,
            .Location = New Point(10, 92),
            .Size = New Size(260, 23),
            .Cursor = Cursors.Hand
        }
        _btnRozwinNakladki.FlatAppearance.BorderSize = 0
        AddHandler _btnRozwinNakladki.Click, AddressOf btnRozwinNakladki_Click

        btnDodajNakladke = New Button With {
            .Name = "btnDodajNakladke",
            .Text = "Dodaj warstwę…",
            .Location = New Point(412, 91),
            .Size = New Size(116, 24),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnDodajNakladke, "Wskaż folder innej sesji pobierania (z plikiem conf.txt), np. granice działek pobrane w PNG z przezroczystym tłem.")

        _pnlTrescNakladek = New Panel With {
            .Location = New Point(12, 118),
            .Size = New Size(516, 86),
            .Visible = False
        }
        lstNakladki = New ListBox With {
            .Name = "lstNakladki",
            .FormattingEnabled = True,
            .HorizontalScrollbar = True,
            .Location = New Point(0, 2),
            .Size = New Size(434, 56)
        }
        btnUsunNakladke = New Button With {
            .Name = "btnUsunNakladke",
            .Text = "Usuń",
            .Enabled = False,
            .Location = New Point(440, 2),
            .Size = New Size(76, 23),
            .UseVisualStyleBackColor = True
        }
        _btnNakladkaGora = New Button With {
            .Name = "btnNakladkaGora",
            .Text = "▲",
            .AccessibleName = "Przesuń warstwę w górę",
            .Enabled = False,
            .Location = New Point(440, 29),
            .Size = New Size(36, 23),
            .UseVisualStyleBackColor = True
        }
        _btnNakladkaDol = New Button With {
            .Name = "btnNakladkaDol",
            .Text = "▼",
            .AccessibleName = "Przesuń warstwę w dół",
            .Enabled = False,
            .Location = New Point(480, 29),
            .Size = New Size(36, 23),
            .UseVisualStyleBackColor = True
        }
        AddHandler _btnNakladkaGora.Click, AddressOf btnNakladkaGora_Click
        AddHandler _btnNakladkaDol.Click, AddressOf btnNakladkaDol_Click

        nudKrycie = New NumericUpDown With {
            .Name = "nudKrycie",
            .Enabled = False,
            .Increment = 10,
            .Minimum = 5,
            .Maximum = 100,
            .Value = 100,
            .Location = New Point(70, 62),
            .Size = New Size(50, 20)
        }
        ToolTip1.SetToolTip(nudKrycie, "Krycie zaznaczonej warstwy: 100% — zakrywa mapę pod spodem, 50% — półprzezroczysta.")
        chkBialeNakladka = New CheckBox With {
            .Name = "chkBialeNakladka",
            .AutoSize = True,
            .Enabled = False,
            .Text = "Białe tło przezroczyste",
            .Location = New Point(130, 64),
            .UseVisualStyleBackColor = True
        }
        _pnlTrescNakladek.Controls.AddRange({
            lstNakladki, btnUsunNakladke, _btnNakladkaGora, _btnNakladkaDol,
            New Label With {.AutoSize = True, .Text = "Krycie [%]:", .Location = New Point(0, 65)},
            nudKrycie, chkBialeNakladka
        })

        _btnNakladkiWektorowe = New Button With {
            .Name = "btnNakladkiWektorowe",
            .Text = "Nakładki wektorowe…",
            .Location = New Point(12, 118),
            .Size = New Size(170, 24),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(_btnNakladkiWektorowe, "Wypala własne pliki GPX, KML, KMZ, GeoJSON, GeoPackage oraz notatki bezpośrednio na eksportowanej mapie.")
        AddHandler _btnNakladkiWektorowe.Click, AddressOf EdytujNakladkiWektorowe
        _lblNakladkiWektorowe = New Label With {
            .Name = "lblNakladkiWektorowe",
            .AutoSize = True,
            .ForeColor = SystemColors.ControlDarkDark,
            .Text = "Brak",
            .Location = New Point(190, 123)
        }

        _grpWygladWarstwy.Controls.AddRange({
            chkKorekcjaMip, _lblProfilMip, btnPodgladMip,
            chkNakladka, chkBialePodstawa,
            _btnRozwinNakladki, btnDodajNakladke, _pnlTrescNakladek,
            _btnNakladkiWektorowe, _lblNakladkiWektorowe
        })
        _pnlTresc.Controls.Add(_grpWygladWarstwy)
    End Sub

    Private Sub ZbudujSekcjeWyniku()
        _grpWynik = New GroupBox With {
            .Name = "grpWynik",
            .Text = "Plik wynikowy i podsumowanie",
            .Location = New Point(308, 402),
            .Size = New Size(540, 146)
        }

        lblPlikWyniku = New Label With {
            .Name = "lblPlikWyniku",
            .AutoSize = True,
            .Text = "Plik:",
            .Location = New Point(12, 22)
        }
        txtPlikWyniku = New PoleSciezki With {
            .Name = "txtPlikWyniku",
            .ReadOnly = True,
            .Location = New Point(46, 19),
            .Size = New Size(398, 20),
            .AccessibleName = "Plik wynikowy"
        }
        btnPlikWyniku = New Button With {
            .Name = "btnPlikWyniku",
            .Text = "Zmień…",
            .Location = New Point(450, 17),
            .Size = New Size(78, 24),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnPlikWyniku, "Nazwa i folder pliku mapy. Domyślnie plik trafia do folderu sesji pod nazwą sesji.")

        lblPlan = New Label With {
            .Name = "lblPlan",
            .Location = New Point(12, 45),
            .Size = New Size(392, 17),
            .AutoEllipsis = True
        }
        btnOszacuj = New Button With {
            .Name = "btnOszacuj",
            .Text = "Oszacuj rozmiar",
            .Location = New Point(412, 43),
            .Size = New Size(116, 24),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnOszacuj, "Renderuje kilka próbnych kafli i na ich podstawie szacuje rozmiar pliku.")

        lblRozmiar = New Label With {
            .Name = "lblRozmiar",
            .Location = New Point(12, 64),
            .Size = New Size(392, 17),
            .Font = _fBold,
            .ForeColor = KolorRozmiaru,
            .AutoEllipsis = True
        }

        txtKomunikaty = New RichTextBox With {
            .Name = "txtKomunikaty",
            .ReadOnly = True,
            .BorderStyle = BorderStyle.FixedSingle,
            .BackColor = SystemColors.Window,
            .ScrollBars = RichTextBoxScrollBars.Vertical,
            .DetectUrls = False,
            .TabStop = False,
            .Location = New Point(12, 83),
            .Size = New Size(516, 36)
        }
        prgEksport = New ProgressBar With {
            .Name = "prgEksport",
            .Location = New Point(12, 123),
            .Size = New Size(516, 10),
            .Visible = False
        }

        _grpWynik.Controls.AddRange({
            lblPlikWyniku, txtPlikWyniku, btnPlikWyniku,
            lblPlan, btnOszacuj, lblRozmiar,
            txtKomunikaty, prgEksport
        })
        _pnlTresc.Controls.Add(_grpWynik)
    End Sub

    Private Sub ZbudujDolnyPasekAkcji()
        btnPokazPlik = New Button With {
            .Name = "btnPokazPlik",
            .Text = "Pokaż w folderze",
            .Enabled = False,
            .Location = New Point(114, 558),
            .Size = New Size(116, 28),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnPokazPlik, "Otwiera folder z wyeksportowanym plikiem mapy w Eksploratorze Windows.")

        btnWyslijNaTelefon = New Button With {
            .Name = "btnWyslijNaTelefon",
            .Text = "Wyślij na telefon…",
            .Enabled = False,
            .Location = New Point(236, 558),
            .Size = New Size(142, 28),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(btnWyslijNaTelefon, "Prześlij wyeksportowaną mapę bezpośrednio na telefon (Wi-Fi / QR) lub skopiuj na urządzenie Garmin.")

        _btnPodgladMbtiles = New Button With {
            .Name = "btnPodgladMbtiles",
            .Text = "Podgląd mapy",
            .Visible = False,
            .Location = New Point(384, 558),
            .Size = New Size(112, 28),
            .UseVisualStyleBackColor = True
        }
        ToolTip1.SetToolTip(_btnPodgladMbtiles, "Pokazuje poziomy zapisane w pliku MBTiles.")
        AddHandler _btnPodgladMbtiles.Click, Sub() FormPodgladMbtiles.Pokaz(Me, _wyeksportowanyPlikSesji)

        btnEksportuj = New Button With {
            .Name = "btnEksportuj",
            .Text = "Eksportuj mapę",
            .Font = _fBold,
            .Location = New Point(618, 558),
            .Size = New Size(136, 28)
        }
        UstawStylPrzyciskuEksportuj(True)

        btnPrzerwij = New Button With {
            .Name = "btnPrzerwij",
            .Text = "Przerwij",
            .Enabled = False,
            .Visible = False,
            .Location = New Point(760, 558),
            .Size = New Size(88, 28),
            .UseVisualStyleBackColor = True
        }

        _btnZamknij = New Button With {
            .Name = "btnZamknij",
            .Text = "Zamknij",
            .Location = New Point(760, 558),
            .Size = New Size(88, 28),
            .UseVisualStyleBackColor = True
        }
        _btnDodajDoKolejki = New Button With {
            .Name = "btnDodajDoKolejki",
            .Text = "Do kolejki…",
            .Location = New Point(450, 558),
            .Size = New Size(96, 28),
            .UseVisualStyleBackColor = True
        }
        AddHandler _btnDodajDoKolejki.Click, AddressOf DodajEksportDoKolejki
        AddHandler _btnZamknij.Click, AddressOf btnZamknij_Click
        Me.CancelButton = _btnZamknij
        StylOkien.StylDialogu(Me, btnEksportuj)

        Me.Controls.AddRange({btnPokazPlik, btnWyslijNaTelefon, _btnPodgladMbtiles, _btnDodajDoKolejki, btnEksportuj, btnPrzerwij, _btnZamknij})
    End Sub

    Private Sub UstawStylPrzyciskuEksportuj(aktywny As Boolean)
        StylOkien.StylGlownegoPrzycisku(btnEksportuj)
    End Sub

    ''' <summary>
    ''' Arytmetycznie układa lewą i prawą kolumnę (bez zagnieżdżonych kontenerów układu),
    ''' zachowując zwarte 4-pikselowe odstępy między widocznymi opcjami i zero pustych stref.
    ''' </summary>
    Private Sub UlozPrawaKolumne()
        Me.SuspendLayout()
        _pnlTresc.SuspendLayout()
        Try
            Dim scrollY As Integer = If(_pnlTresc.AutoScroll, -_pnlTresc.AutoScrollPosition.Y, 0)
            If _pnlOstrzezenieSesji.Visible Then
                Dim rozmiar = TextRenderer.MeasureText(_lblOstrzezenieSesji.Text, _lblOstrzezenieSesji.Font,
                                                      New Size(_lblOstrzezenieSesji.Width, 1000), TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
                _lblOstrzezenieSesji.Height = Math.Max(Sy(16), rozmiar.Height)
                _pnlOstrzezenieSesji.Height = _lblOstrzezenieSesji.Bottom + Sy(3)
            End If
            Dim goraBloku As Integer = If(_pnlOstrzezenieSesji.Visible, _pnlOstrzezenieSesji.Bottom + Sy(6), _grpSesja.Bottom + Sy(6))
            _grpFormat.Top = goraBloku

            '1. Opcje wybranego formatu
            _grpOpcjeFormatu.Top = goraBloku
            Dim y As Integer = Sy(38)
            For Each p In {_pnlOpcjePiramidy, _pnlKaflePng, _pnlOpcjeKmzGarmin, _pnlOpcjeGarminKolejnosc,
                           _pnlOpcjeArkusza, _pnlSiatkiMapy, _pnlOpcjaJakosci, _pnlDopasujLimit}
                If p.Visible Then
                    p.Top = y
                    p.Left = Sx(12)
                    y += p.Height + Sy(4)
                End If
            Next
            If _pnlSiatkiMapy.Visible Then
                Dim xKm = _btnSiatkaKm.Right + Sx(8)
                _lblOpisSiatkiKm.Left = xKm
                _lblOpisSiatkiKm.Width = Math.Max(0, _pnlSiatkiMapy.Width - xKm)
                Dim xHeks = _heksy.Right + Sx(8)
                _lblOpisHeksow.Left = xHeks
                _lblOpisHeksow.Width = Math.Max(0, _pnlSiatkiMapy.Width - xHeks)
            End If
            _grpOpcjeFormatu.Height = y + Sy(6)

            '2. Wygląd, przezroczystość i nakładki
            _grpWygladWarstwy.Top = _grpOpcjeFormatu.Bottom + Sy(8)
            Dim yW As Integer = Sy(46)
            If chkNakladka.Visible Then
                chkNakladka.Top = yW
                yW += Sy(21)
            End If
            chkBialePodstawa.Top = yW
            yW += Sy(23)
            _btnRozwinNakladki.Top = yW
            btnDodajNakladke.Top = yW - Sy(1)
            yW += Sy(26)
            If _pnlTrescNakladek.Visible Then
                _pnlTrescNakladek.Top = yW
                yW += _pnlTrescNakladek.Height + Sy(4)
            End If
            _btnNakladkiWektorowe.Top = yW
            _lblNakladkiWektorowe.Top = yW + Sy(5)
            _lblNakladkiWektorowe.Left = _btnNakladkiWektorowe.Right + Sx(8)
            yW += Sy(28)
            _grpWygladWarstwy.Height = yW + Sy(6)

            '3. Plik wynikowy i podsumowanie (dociągnięte do dolnej krawędzi listy formatów)
            _grpInneNarzedzia.Top = _grpWygladWarstwy.Bottom + Sy(8)
            _grpWynik.Top = _grpInneNarzedzia.Bottom + Sy(8)
            Dim minWynikWys As Integer = Sy(138)
            Dim docelowyDol As Integer = Math.Max(_grpFormat.Bottom, _grpWynik.Top + minWynikWys)
            _grpWynik.Height = docelowyDol - _grpWynik.Top

            Dim goraKomunikatu As Integer = Sy(83)
            If prgEksport.Visible Then
                Dim wysKom = Math.Max(Sy(32), _grpWynik.Height - goraKomunikatu - prgEksport.Height - Sy(12))
                txtKomunikaty.Top = goraKomunikatu
                txtKomunikaty.Height = wysKom
                prgEksport.Top = txtKomunikaty.Bottom + Sy(4)
            Else
                txtKomunikaty.Top = goraKomunikatu
                txtKomunikaty.Height = Math.Max(Sy(36), _grpWynik.Height - goraKomunikatu - Sy(8))
            End If

            '4. Rozmiar okna i obszaru przewijania najpierw, potem dolny pasek akcji
            '(AnchorStyles.Bottom na btnPomoc przesunęłoby go przy zmianie ClientSize, gdyby ustawić Top wcześniej)
            Dim dolY As Integer = DopasujOknoDoTresci(docelowyDol + scrollY + Sy(10))

            For Each b As Control In {btnPokazPlik, btnWyslijNaTelefon, _btnPodgladMbtiles, _btnDodajDoKolejki, btnEksportuj, btnPrzerwij, _btnZamknij}
                b.Top = dolY
            Next
            Dim btnPomoc = TryCast(Me.Controls("btnPomoc"), Button)
            If btnPomoc IsNot Nothing Then
                btnPomoc.Top = dolY + (btnEksportuj.Height - btnPomoc.Height) \ 2
                If btnPokazPlik.Left < btnPomoc.Right + Sx(10) Then
                    btnPokazPlik.Left = btnPomoc.Right + Sx(10)
                    btnWyslijNaTelefon.Left = btnPokazPlik.Right + Sx(6)
                End If
            End If
            _btnPodgladMbtiles.Left = btnWyslijNaTelefon.Right + Sx(6)
            _btnDodajDoKolejki.Left = btnEksportuj.Left - _btnDodajDoKolejki.Width - Sx(6)
        Finally
            'Panel musi przeliczyć układ (True) - inaczej pasek przewijania zostaje z zakresem poprzedniego formatu
            'i na niskim ekranie nie da się dojść do ostatnich opcji.
            _pnlTresc.ResumeLayout(True)
            Me.ResumeLayout(False)
        End Try
        If Me.AutoScroll Then Me.PerformLayout()
    End Sub

    ''' <summary>Największa dozwolona wysokość obszaru roboczego okna, niezależnie od ekranu (dla testów niskiego ekranu).</summary>
    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Friend Property LimitWysokosciKlienta As Integer = Integer.MaxValue

    ''' <summary>
    ''' Ustawia rozmiar okna i panelu opcji dla treści o podanej wysokości. Zwraca położenie dolnego paska przycisków.
    ''' Dawniej przewijało się całe okno, więc na ekranie 1366×768 „Eksportuj mapę” trzeba było najpierw znaleźć
    ''' przewijaniem, a wcześniej trafiał pod pasek zadań (IN-E02).
    ''' </summary>
    Private Function DopasujOknoDoTresci(wysTresci As Integer) As Integer
        Dim wysPaska As Integer = btnEksportuj.Height + Sy(12)
        Dim wymaganaWys As Integer = Math.Max(BazowaWysokoscKlienta, wysTresci + wysPaska)
        Dim maksWys As Integer = LimitWysokosciKlienta
        Dim maksSzer As Integer = Integer.MaxValue
        Dim ekran As Rectangle = Rectangle.Empty
        If Me.IsHandleCreated Then
            ekran = Screen.FromControl(Me).WorkingArea
            maksWys = Math.Min(maksWys, Math.Max(260, Math.Max(320, ekran.Height - 24) - Math.Max(0, Me.Height - Me.ClientSize.Height)))
            maksSzer = Math.Max(360, Math.Max(480, ekran.Width - 24) - Math.Max(0, Me.Width - Me.ClientSize.Width))
        End If

        Dim przewijanie As Boolean = wymaganaWys > maksWys
        Dim pelnaSzer As Integer = BazowaSzerokoscKlienta + If(przewijanie, SystemInformation.VerticalScrollBarWidth, 0)
        Dim zaSzerokie As Boolean = pelnaSzer > maksSzer
        'Okno szersze niż ekran (duże powiększenie w Windows) przewija się w całości, ale tylko w poziomie
        If Not zaSzerokie AndAlso Me.AutoScroll Then Me.AutoScrollPosition = Point.Empty
        Me.AutoScroll = zaSzerokie
        Me.AutoScrollMinSize = If(zaSzerokie, New Size(pelnaSzer, 0), Size.Empty)
        Dim wysKlienta As Integer = If(przewijanie, maksWys, wymaganaWys)
        Dim wysPoziomego As Integer = If(zaSzerokie, SystemInformation.HorizontalScrollBarHeight, 0)
        If zaSzerokie AndAlso Not przewijanie Then wysKlienta = Math.Min(maksWys, wysKlienta + wysPoziomego)
        Dim rozmiar As New Size(Math.Min(pelnaSzer, maksSzer), wysKlienta)
        If Me.ClientSize <> rozmiar Then Me.ClientSize = rozmiar

        If przewijanie Then
            Dim dolY As Integer = maksWys - wysPoziomego - wysPaska
            _pnlTresc.SetBounds(_pnlTresc.Left, 0, pelnaSzer, dolY - Sy(8))
            _pnlTresc.AutoScroll = True
            _pnlTresc.AutoScrollMinSize = New Size(0, wysTresci - Sy(4))
        Else
            If _pnlTresc.AutoScroll Then
                'bez powrotu na początek opcje zostałyby przesunięte w górę po wyłączeniu przewijania
                _pnlTresc.AutoScrollPosition = Point.Empty
                _pnlTresc.AutoScrollMinSize = Size.Empty
                _pnlTresc.AutoScroll = False
            End If
            _pnlTresc.SetBounds(_pnlTresc.Left, 0, pelnaSzer, wysTresci - Sy(2))
        End If
        If Not ekran.IsEmpty AndAlso Me.Bottom > ekran.Bottom Then Me.Top = Math.Max(ekran.Top, ekran.Bottom - Me.Height)
        Return If(przewijanie, maksWys - wysPoziomego - wysPaska, wysTresci)
    End Function

End Class
