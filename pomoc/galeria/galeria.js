(function (global) {
  "use strict";

  const MAKS_WARSTW_KANAPKI = 12;
  const MIN_KRYCIE = 5;
  const PELNE_KRYCIE = 100;
  const MAKS_PIKSEL_PODGLADU = 25;
  const MAKS_PIKSEL_DOPASOWANIA_BBOX = 15;
  const STOPNIE_SKALI_PODGLADU = [0.5, 1, 2, 4, 10, 25];
  const KLUCZ_LOCAL_STORAGE = "mapotero_galeria_kanapka_v1";

  const TRYBY_MIESZANIA = [
    { kod: "Zwykly", numer: 0, nazwa: "1 Zwykły", css: "source-over" },
    { kod: "Mnozenie", numer: 1, nazwa: "2 Mnożenie", css: "multiply" },
    { kod: "Ciemniej", numer: 2, nazwa: "3 Ciemniej", css: "darken" },
    { kod: "Jasniej", numer: 3, nazwa: "4 Jaśniej", css: "lighten" },
    { kod: "Ekran", numer: 4, nazwa: "5 Ekran", css: "screen" },
    { kod: "Nakladka", numer: 5, nazwa: "6 Nakładka", css: "overlay" },
    { kod: "RzezbaTerenu", numer: 6, nazwa: "7 Rzeźba terenu", css: null }
  ];

  const SKROTY_MIEJSC = [
    { nazwa: "Warszawa", lat: 52.2297, lon: 21.0122 },
    { nazwa: "Tatry", lat: 49.275, lon: 19.975 },
    { nazwa: "Kraków", lat: 50.0614, lon: 19.9366 },
    { nazwa: "Gdańsk", lat: 54.352, lon: 18.6466 },
    { nazwa: "Wrocław", lat: 51.1079, lon: 17.0385 }
  ];

  function poprawneKrycie(k) {
    const num = Math.round(Number(k));
    if (!Number.isFinite(num)) return PELNE_KRYCIE;
    return Math.max(MIN_KRYCIE, Math.min(PELNE_KRYCIE, num));
  }

  function znajdzTryb(kodLubNumer) {
    if (kodLubNumer === undefined || kodLubNumer === null) return TRYBY_MIESZANIA[0];
    const s = String(kodLubNumer).trim().toLowerCase();
    for (let i = 0; i < TRYBY_MIESZANIA.length; i++) {
      const t = TRYBY_MIESZANIA[i];
      if (String(t.numer) === s || t.kod.toLowerCase() === s || t.nazwa.toLowerCase() === s) {
        return t;
      }
    }
    return TRYBY_MIESZANIA[0];
  }

  const ZBIORY_NAKLADEK = new Set([
    "waymarked_trails",
    "dzialki_ewid_egib",
    "uzbrojenie_terenu_kiut",
    "rejestr_granic_jednostki_teryt",
    "rejestr_granic_punkty_adresowe",
    "rejestr_nazw_geograficznych",
    "osnowy_geodezyjne",
    "szczyty",
    "obszary_chronione_gdos",
    "zabytki_nid",
    "zabytki_archeo_nid",
    "zabytki_pomniki_historii_nid",
    "zabytki_unesco_nid",
    "zabytki_groby_wojenne_nid",
    "zabytki_ewidencja_nieruchomych_nid",
    "zabytki_ewidencja_archeo_nid",
    "zabytki_zasiegi_nid",
    "lasy_panstwowe_turystyka",
    "lasy_panstwowe_dojazdy_ppoz",
    "lasy_panstwowe_ochronnosc",
    "lasy_panstwowe_lowiectwo",
    "litwa_inspire_wms"
  ]);

  function rozpoznajRoleWarstwy(w) {
    if (!w) return "podklad";
    const z = String(w.zbior || "").trim().toLowerCase();
    const n = String(w.warstwa || "").trim().toLowerCase();

    if (
      z === "numer_mod_terenu_cieniowanie_wmts" ||
      z === "slowacja_dmr_wms" ||
      z === "niemcy_brandenburgia_dgm_wms" ||
      (z === "niemcy_saksonia_hoehe_wms" && n === "relief_standard") ||
      n === "isok_cien" ||
      n === "dgmshade" ||
      n === "relief_standard"
    ) {
      return "cieniowanie";
    }

    if (z === "numer_mod_terenu_hipsometria_wmts" || n === "hipsometria") {
      return "hipsometria";
    }

    if (Boolean(w.nakladka) || ZBIORY_NAKLADEK.has(z)) {
      return "nakladka";
    }

    if (z === "baltyk_batymetria_wms" && (n === "emodnet:contours" || n === "coastlines")) {
      return "nakladka";
    }

    const tekst = (z + " " + n + " " + String(w.nazwa || "")).toLowerCase();
    const maZlozonaMape =
      tekst.includes("topo") ||
      tekst.includes("bdoo") ||
      tekst.includes("hipso") ||
      tekst.includes("hypso") ||
      tekst.includes("ogolnogeograf") ||
      tekst.includes("ogólnogeograf");
    if (!maZlozonaMape && (tekst.includes("cieniow") || tekst.includes("hillshade") || tekst.includes("shaded") || tekst.includes("relief"))) {
      return "cieniowanie";
    }
    if (!maZlozonaMape && (tekst.includes("hipsometr") || tekst.includes("hypsometr"))) {
      return "hipsometria";
    }

    return "podklad";
  }

  function czyWarstwaCieniowania(w) {
    return rozpoznajRoleWarstwy(w) === "cieniowanie";
  }

  function utworzPozycjeKanapki(w, krycie, tryb) {
    return {
      id: w.id || (w.zbior + "__" + w.warstwa),
      zbior: w.zbior,
      warstwa: w.warstwa,
      nazwa: w.nazwa || w.warstwa,
      typ: w.typ || "WMS",
      nakladka: Boolean(w.nakladka),
      zalecany_piksel: Number(w.zalecany_piksel) || 0,
      zasieg: w.zasieg || { typ: "kraj", kod: "PL", etykieta: "Cała Polska" },
      probka_miksu: w.probka_miksu || null,
      obrazek: w.obrazek || null,
      krycie: poprawneKrycie(krycie === undefined ? PELNE_KRYCIE : krycie),
      tryb: znajdzTryb(tryb).kod
    };
  }

  function znajdzPrzykrytaNakladke(kanapka) {
    for (let i = 0; i < kanapka.length - 1; i++) {
      if (!kanapka[i].nakladka) continue;
      for (let j = i + 1; j < kanapka.length; j++) {
        if (!kanapka[j].nakladka && kanapka[j].krycie >= PELNE_KRYCIE && kanapka[j].tryb === "Zwykly") {
          return kanapka[i];
        }
      }
    }
    return null;
  }

  function najdokladniejszyPikselKanapki(kanapka) {
    let minPx = 0;
    for (let i = 0; i < kanapka.length; i++) {
      const px = Number(kanapka[i].zalecany_piksel) || 0;
      if (px > 0 && (minPx === 0 || px < minPx)) minPx = px;
    }
    return minPx;
  }

  function pikselNaZoomOrientacyjny(pikselMetry) {
    const px = Number(pikselMetry);
    if (!Number.isFinite(px) || px <= 0) return 0;
    const cosPolska = Math.cos((52 * Math.PI) / 180);
    const z = Math.round(Math.log2((156543.034 * cosPolska) / px));
    return Math.max(5, Math.min(20, z));
  }

  function formatujSkaleWarstwy(pikselMetry) {
    const px = Number(pikselMetry);
    if (!Number.isFinite(px) || px <= 0) return "";
    const z = pikselNaZoomOrientacyjny(px);
    return String(px).replace(".", ",") + " m/px" + (z > 0 ? " · ~z" + z : "");
  }

  function czyWarstwaReferencyjnaGranice(w) {
    if (!w) return false;
    const zbior = (w.zbior || "").toLowerCase();
    return (
      zbior.indexOf("rejestr_granic") >= 0 ||
      zbior.indexOf("regiony_") >= 0 ||
      zbior === "lasy_panstwowe_bdl" ||
      zbior === "administracyjna"
    );
  }

  function wykryjRozpietoscSkal(kanapka) {
    if (!Array.isArray(kanapka) || kanapka.length < 2) return null;

    let minKryjacy = 0;
    let maxKryjacy = 0;
    let ileKryjacych = 0;

    let minRastrowy = 0;
    let maxRastrowy = 0;
    let ileRastrowych = 0;

    for (let i = 0; i < kanapka.length; i++) {
      const item = kanapka[i];
      const px = Number(item && item.zalecany_piksel) || 0;
      if (px <= 0 || item.nakladka || czyWarstwaCieniowania(item)) continue;

      const jestKryjaca =
        i === 0 ||
        (poprawneKrycie(item.krycie) >= PELNE_KRYCIE && znajdzTryb(item.tryb).kod === "Zwykly");

      if (jestKryjaca) {
        ileKryjacych++;
        if (minKryjacy === 0 || px < minKryjacy) minKryjacy = px;
        if (px > maxKryjacy) maxKryjacy = px;
      }

      if (!czyWarstwaReferencyjnaGranice(item)) {
        ileRastrowych++;
        if (minRastrowy === 0 || px < minRastrowy) minRastrowy = px;
        if (px > maxRastrowy) maxRastrowy = px;
      }
    }

    if (ileKryjacych >= 2 && minKryjacy > 0 && maxKryjacy / minKryjacy >= 6) {
      return { minPx: minKryjacy, maxPx: maxKryjacy };
    }
    if (ileRastrowych >= 2 && minRastrowy > 0 && maxRastrowy >= 15 && minRastrowy <= 2) {
      return { minPx: minRastrowy, maxPx: maxRastrowy };
    }
    return null;
  }

  function ostrzezeniaKanapki(kanapka, polaczono) {
    const lista = [];
    if (!kanapka || kanapka.length === 0) return lista;

    const przykryta = znajdzPrzykrytaNakladke(kanapka);
    if (przykryta) {
      lista.push("Uwaga: nakładka „" + przykryta.nazwa + "” leży pod pełnokryjącą warstwą i może zostać zasłonięta.");
    } else {
      let wykrytoZasloniecie = false;
      for (let i = 0; i < kanapka.length - 1 && !wykrytoZasloniecie; i++) {
        const rolaI = rozpoznajRoleWarstwy(kanapka[i]);
        if (rolaI === "podklad") continue;
        for (let j = i + 1; j < kanapka.length; j++) {
          if (rozpoznajRoleWarstwy(kanapka[j]) === "podklad" && kanapka[j].krycie >= PELNE_KRYCIE && kanapka[j].tryb === "Zwykly") {
            if (rolaI === "nakladka") {
              lista.push("Uwaga: nakładka „" + kanapka[i].nazwa + "” leży pod pełnokryjącym podkładem i może zostać zasłonięta (użyj „⚡ Ułóż automatycznie”).");
            } else {
              lista.push("Uwaga: warstwa „" + kanapka[i].nazwa + "” leży pod pełnokryjącym podkładem i może zostać zasłonięta (użyj „⚡ Ułóż automatycznie”).");
            }
            wykrytoZasloniecie = true;
            break;
          }
        }
      }
      if (!wykrytoZasloniecie) {
        for (let j = 1; j < kanapka.length; j++) {
          if (rozpoznajRoleWarstwy(kanapka[j]) === "podklad" && kanapka[j].krycie >= PELNE_KRYCIE && kanapka[j].tryb === "Zwykly") {
            lista.push("Uwaga: podkład „" + kanapka[j].nazwa + "” (100%, Zwykły) całkowicie zasłania warstwy leżące poniżej.");
            break;
          }
        }
      }
    }

    if (kanapka.every(function (x) { return rozpoznajRoleWarstwy(x) === "nakladka"; })) {
      lista.push("Wybrano same przezroczyste nakładki — warto dodać podkład na dół kanapki (np. topo lub ortofoto).");
    }

    const kodyZagraniczne = new Set();
    let maPl = false;
    kanapka.forEach(function (x) {
      const z = x.zasieg || {};
      if (z.typ === "zagranica" && z.kod) kodyZagraniczne.add(z.kod);
      else if (z.typ === "kraj" || z.typ === "regionalny") maPl = true;
    });
    if (kodyZagraniczne.size > 1 || (kodyZagraniczne.size > 0 && maPl)) {
      lista.push("Warstwy w kanapce mają różne zasięgi geograficzne (np. Polska i zagranica) — upewnij się, że pokrywają Twój obszar.");
    }

    const rozpietosc = wykryjRozpietoscSkal(kanapka);
    if (rozpietosc) {
      lista.push(
        "Duża rozpiętość skal w miksie (od " +
          String(rozpietosc.minPx).replace(".", ",") +
          " m/px do " +
          String(rozpietosc.maxPx).replace(".", ",") +
          " m/px) — w jednej płaskiej mapie stracisz szczegóły albo pobierzesz zbędnie duży plik. " +
          (polaczono
            ? "Kliknij „✨ Otwórz w Szybkim Kreatorze” — program zaproponuje automatyczny podział na osobne skale (tryb wieloskalowy)."
            : "Po wczytaniu do Szybkiego Kreatora w MapoTero program zaproponuje automatyczny podział na osobne skale (tryb wieloskalowy).")
      );
    }

    return lista;
  }

  function ulozKanapkeAutomatycznie(kanapka) {
    if (!kanapka || kanapka.length <= 1) {
      return (kanapka || []).map(function (item) { return Object.assign({}, item); });
    }
    const podklady = [];
    const cieniowanie = [];
    const hipsometria = [];
    const nakladki = [];
    kanapka.forEach(function (item) {
      const kopia = Object.assign({}, item);
      const rola = rozpoznajRoleWarstwy(kopia);
      if (rola === "cieniowanie") {
        cieniowanie.push(kopia);
      } else if (rola === "hipsometria") {
        hipsometria.push(kopia);
      } else if (rola === "nakladka") {
        nakladki.push(kopia);
      } else {
        podklady.push(kopia);
      }
    });
    const wynik = podklady.concat(cieniowanie, hipsometria, nakladki);
    for (let i = 1; i < wynik.length; i++) {
      const rola = rozpoznajRoleWarstwy(wynik[i]);
      if (rola === "cieniowanie") {
        if (wynik[i].tryb === "Zwykly") wynik[i].tryb = "RzezbaTerenu";
        if (wynik[i].krycie === PELNE_KRYCIE) wynik[i].krycie = 70;
      } else if (rola === "hipsometria") {
        if (wynik[i].tryb === "Zwykly") wynik[i].tryb = "Mnozenie";
        if (wynik[i].krycie === PELNE_KRYCIE) wynik[i].krycie = 50;
      }
    }
    return wynik;
  }

  function kodujKanapkeUrl(kanapka) {
    if (!kanapka || kanapka.length === 0) return "";
    return kanapka.map(function (item) {
      const t = znajdzTryb(item.tryb).numer;
      return item.id + ":" + poprawneKrycie(item.krycie) + ":" + t;
    }).join(";");
  }

  function dekodujKanapkeUrl(tekst, wszystkieWarstwy) {
    if (!tekst || !Array.isArray(wszystkieWarstwy)) return [];
    const poId = new Map();
    const poKluczu = new Map();
    wszystkieWarstwy.forEach(function (w) {
      if (w.id) poId.set(w.id.toLowerCase(), w);
      poKluczu.set((w.zbior + "~" + w.warstwa).toLowerCase(), w);
    });

    const wynik = [];
    const uzyte = new Set();
    tekst.split(";").forEach(function (czesc) {
      if (wynik.length >= MAKS_WARSTW_KANAPKI) return;
      const seg = czesc.trim();
      if (!seg) return;
      const pola = seg.split(":");
      const klucz = (pola[0] || "").trim().toLowerCase();
      const warstwa = poId.get(klucz) || poKluczu.get(klucz);
      if (!warstwa) return;
      const kluczUnikalny = (warstwa.zbior + "|" + warstwa.warstwa).toLowerCase();
      if (uzyte.has(kluczUnikalny)) return;
      uzyte.add(kluczUnikalny);
      const krycie = pola.length > 1 ? parseInt(pola[1], 10) : PELNE_KRYCIE;
      const tryb = pola.length > 2 ? pola[2] : "0";
      wynik.push(utworzPozycjeKanapki(warstwa, krycie, tryb));
    });
    return wynik;
  }

  function budujPrzepisJson(kanapka, opcje) {
    const o = opcje || {};
    const wynik = {
      format: "mapotero-zestaw",
      wersja: 1,
      nazwa: (o.nazwa || "").trim(),
      cel: o.cel || "okno_glowne",
      zapiszStyl: Boolean(o.zapiszStyl),
      warstwy: (kanapka || []).map(function (item) {
        return {
          zbior: item.zbior,
          warstwa: item.warstwa,
          krycie: poprawneKrycie(item.krycie),
          tryb: znajdzTryb(item.tryb).kod
        };
      })
    };
    if (Array.isArray(o.obszarWgs84) && o.obszarWgs84.length === 4) {
      wynik.obszarWgs84 = o.obszarWgs84;
    }
    return wynik;
  }

  function wspolczynnikRzezby(szarosc01) {
    const neutralna = 180.0 / 255.0;
    return Math.max(0.0, Math.min(1.2, szarosc01 / neutralna));
  }

  function nalozRzezbeTerenuNaPiksele(bazaData, warstwaData, krycieProcent) {
    const alphaWsp = poprawneKrycie(krycieProcent) / 100.0;
    const len = bazaData.length;
    for (let i = 0; i < len; i += 4) {
      const wa = warstwaData[i + 3] / 255.0;
      const eff = wa * alphaWsp;
      if (eff <= 0) continue;

      const szarosc = (0.299 * warstwaData[i] + 0.587 * warstwaData[i + 1] + 0.114 * warstwaData[i + 2]) / 255.0;
      const wsp = wspolczynnikRzezby(szarosc);

      const br = bazaData[i];
      const bg = bazaData[i + 1];
      const bb = bazaData[i + 2];
      const ba = bazaData[i + 3];

      const docR = Math.min(255, Math.round(br * wsp));
      const docG = Math.min(255, Math.round(bg * wsp));
      const docB = Math.min(255, Math.round(bb * wsp));

      if (ba === 0) {
        bazaData[i] = warstwaData[i];
        bazaData[i + 1] = warstwaData[i + 1];
        bazaData[i + 2] = warstwaData[i + 2];
        bazaData[i + 3] = Math.round(255 * eff);
      } else {
        bazaData[i] = Math.round(br * (1 - eff) + docR * eff);
        bazaData[i + 1] = Math.round(bg * (1 - eff) + docG * eff);
        bazaData[i + 2] = Math.round(bb * (1 - eff) + docB * eff);
      }
    }
  }

  // Konwersja kafelków Web Mercator dla lekkiej mini-mapy wyboru miejsca próbki
  function latLonDoKafelka(lat, lon, zoom) {
    const n = Math.pow(2, zoom);
    const x = ((lon + 180) / 360) * n;
    const latRad = (lat * Math.PI) / 180;
    const y = ((1 - Math.log(Math.tan(latRad) + 1 / Math.cos(latRad)) / Math.PI) / 2) * n;
    return { x: x, y: y };
  }

  function kafelekDoLatLon(x, y, zoom) {
    const n = Math.pow(2, zoom);
    const lon = (x / n) * 360 - 180;
    const latRad = Math.atan(Math.sinh(Math.PI * (1 - (2 * y) / n)));
    const lat = (latRad * 180) / Math.PI;
    return { lat: lat, lon: lon };
  }

  function obliczPikselDlaBbox(bbox, bokPx) {
    if (!Array.isArray(bbox) || bbox.length !== 4) return 2.0;
    const minLon = Math.min(bbox[0], bbox[2]);
    const maxLon = Math.max(bbox[0], bbox[2]);
    const minLat = Math.min(bbox[1], bbox[3]);
    const maxLat = Math.max(bbox[1], bbox[3]);
    const srLat = (minLat + maxLat) / 2;
    const szerM = Math.abs(maxLon - minLon) * 111320 * Math.cos((srLat * Math.PI) / 180);
    const wysM = Math.abs(maxLat - minLat) * 111320;
    const maksM = Math.max(szerM, wysM, 180);
    return Math.max(0.5, Math.round((maksM / (bokPx || 360)) * 100) / 100);
  }

  function bboxZCentrumIPiksela(lat, lon, pikselMetry, bokPx) {
    const polM = ((bokPx || 360) * Math.max(0.25, pikselMetry || 2.0)) / 2;
    const dLat = polM / 111320;
    const cosLat = Math.max(0.2, Math.cos((lat * Math.PI) / 180));
    const dLon = polM / (111320 * cosLat);
    return [lon - dLon, lat - dLat, lon + dLon, lat + dLat];
  }

  function dopasujZoomDoBbox(bbox, szerPx, wysPx) {
    if (!Array.isArray(bbox) || bbox.length !== 4) return 11;
    const minLon = Math.min(bbox[0], bbox[2]);
    const maxLon = Math.max(bbox[0], bbox[2]);
    const minLat = Math.min(bbox[1], bbox[3]);
    const maxLat = Math.max(bbox[1], bbox[3]);
    for (let z = 15; z >= 5; z--) {
      const p1 = latLonDoKafelka(maxLat, minLon, z);
      const p2 = latLonDoKafelka(minLat, maxLon, z);
      const dx = Math.abs(p2.x - p1.x) * 256;
      const dy = Math.abs(p2.y - p1.y) * 256;
      if (dx <= szerPx * 0.8 && dy <= wysPx * 0.8) return z;
    }
    return 5;
  }

  // Dla dużego zaznaczonego obszaru nie rozciągamy próbki 360x360 na setki metrów/piksel
  // (serwery WMTS/WMS blokują zbyt grube skale) — zostajemy przy skali roboczej ze środka obszaru.
  function wybierzPikselPoZaznaczeniuBbox(bbox, aktualnyPiksel) {
    const obszarPiksel = obliczPikselDlaBbox(bbox, 360);
    if (obszarPiksel <= MAKS_PIKSEL_DOPASOWANIA_BBOX) {
      return {
        piksel: obszarPiksel,
        obszarPiksel: obszarPiksel,
        rozdzielony: false
      };
    }
    const bezpieczny = Number(aktualnyPiksel) > 0 && Number(aktualnyPiksel) <= MAKS_PIKSEL_PODGLADU
      ? Number(aktualnyPiksel)
      : 0;
    return {
      piksel: bezpieczny,
      obszarPiksel: obszarPiksel,
      rozdzielony: true
    };
  }

  // Zwraca kolejny stopień rozdzielczości podglądu: kierunek > 0 przybliża (mniejszy m/px), < 0 oddala (większy m/px).
  function wybierzNastepnyStopienSkali(aktualnyPiksel, ostatniPikselRenderu, kierunek) {
    const baza = Number(aktualnyPiksel) > 0
      ? Number(aktualnyPiksel)
      : (Number(ostatniPikselRenderu) > 0 ? Number(ostatniPikselRenderu) : 2.0);
    if (kierunek > 0) {
      for (let i = STOPNIE_SKALI_PODGLADU.length - 1; i >= 0; i--) {
        if (STOPNIE_SKALI_PODGLADU[i] < baza * 0.95) return STOPNIE_SKALI_PODGLADU[i];
      }
      return STOPNIE_SKALI_PODGLADU[0];
    }
    for (let i = 0; i < STOPNIE_SKALI_PODGLADU.length; i++) {
      if (STOPNIE_SKALI_PODGLADU[i] > baza * 1.05) return STOPNIE_SKALI_PODGLADU[i];
    }
    return STOPNIE_SKALI_PODGLADU[STOPNIE_SKALI_PODGLADU.length - 1];
  }

  // Grupuje sąsiednie elementy o tej samej podgrupie w kolejności z katalogu (bez wypychania pustej podgrupy na początek).
  function zgrupujPodgrupyWKolejnosci(elementy) {
    const bloki = [];
    if (!Array.isArray(elementy)) return bloki;
    elementy.forEach(function (pozycja) {
      const warstwa = pozycja && pozycja.warstwa && typeof pozycja.warstwa === "object" ? pozycja.warstwa : pozycja;
      const nazwaPod = (warstwa && warstwa.podgrupa) || "";
      const ostatni = bloki.length > 0 ? bloki[bloki.length - 1] : null;
      if (ostatni && ostatni.nazwa === nazwaPod) {
        ostatni.elementy.push(pozycja);
      } else {
        bloki.push({ nazwa: nazwaPod, elementy: [pozycja] });
      }
    });
    return bloki;
  }

  function utworzDaneOdznakiZasiegu(zasieg) {
    if (!zasieg || !zasieg.typ || zasieg.typ === "kraj") return null;
    let tekst = "";
    let klasa = "gw-odznaka gw-odznaka-zasieg";
    if (zasieg.typ === "regionalny") {
      tekst = zasieg.procent_pl ? "Region " + zasieg.procent_pl + "%" : "Region";
      klasa += " gw-zasieg-region";
    } else if (zasieg.typ === "czesciowy") {
      tekst = zasieg.procent_pl ? zasieg.procent_pl + "%" : "Część";
      klasa += " gw-zasieg-czesciowy";
    } else if (zasieg.typ === "zagranica") {
      const k = zasieg.kod;
      tekst = k === "DE-BB" ? "Brandenburgia" : (k === "DE-SN" ? "Saksonia" : (k === "DE" ? "Niemcy" : (k === "CZ" ? "Czechy" : (k === "SK" ? "Słowacja" : (k === "LT" ? "Litwa" : "Zagranica")))));
      klasa += " gw-zasieg-kraj";
    } else if (zasieg.typ === "morski") {
      tekst = "Bałtyk";
      klasa += " gw-zasieg-morze";
    } else if (zasieg.typ === "globalny") {
      tekst = "Świat";
      klasa += " gw-zasieg-swiat";
    }
    if (!tekst) return null;
    return {
      tekst: tekst,
      klasa: klasa,
      tytul: "Zasięg: " + (zasieg.etykieta || tekst)
    };
  }

  function czySynchronizowacKanapkeWUrl(kanapkaUrlStart, dlugoscKanapki, polaczono) {
    if (dlugoscKanapki <= 0) return false;
    if (!polaczono) return true;
    return Boolean(kanapkaUrlStart);
  }

  function wykryjKierunekSwipe(dx, dy, czasMs) {
    if (czasMs > 650) return null;
    if (Math.abs(dx) < 55) return null;
    if (Math.abs(dy) > Math.abs(dx) * 0.7) return null;
    return dx < 0 ? "nastepna" : "poprzednia";
  }

  function obliczKrokPinch(dystansStart, dystansTeraz, zoomAktualny) {
    const z = Math.max(5, Math.min(16, Number(zoomAktualny) || 11));
    if (!Number.isFinite(dystansStart) || !Number.isFinite(dystansTeraz) || dystansStart <= 10 || dystansTeraz <= 10) {
      return { nowyZoom: z, zmieniono: false };
    }
    const ratio = dystansTeraz / dystansStart;
    if (ratio >= 1.32 && z < 16) {
      return { nowyZoom: z + 1, zmieniono: true };
    }
    if (ratio <= 0.75 && z > 5) {
      return { nowyZoom: z - 1, zmieniono: true };
    }
    return { nowyZoom: z, zmieniono: false };
  }

  function obliczNoweCentrumPoPinch(lat, lon, zoomStart, zoomNow, midStartPx, midNowPx, szer, wys) {
    const cStart = latLonDoKafelka(lat, lon, zoomStart);
    const ptGeo = kafelekDoLatLon(
      cStart.x + (midStartPx.x - szer / 2) / 256,
      cStart.y + (midStartPx.y - wys / 2) / 256,
      zoomStart
    );
    const tilePo = latLonDoKafelka(ptGeo.lat, ptGeo.lon, zoomNow);
    const noweC = kafelekDoLatLon(
      tilePo.x - (midNowPx.x - szer / 2) / 256,
      tilePo.y - (midNowPx.y - wys / 2) / 256,
      zoomNow
    );
    return {
      lat: Math.max(-80, Math.min(80, noweC.lat)),
      lon: Math.max(-179, Math.min(179, noweC.lon))
    };
  }

  function budujBboxZDwochPunktow(lon1, lat1, lon2, lat2, minRozmiarStopnie) {
    const minSpan = Number(minRozmiarStopnie) > 0 ? Number(minRozmiarStopnie) : 0.0002;
    let minLon = Math.min(lon1, lon2);
    let maxLon = Math.max(lon1, lon2);
    let minLat = Math.min(lat1, lat2);
    let maxLat = Math.max(lat1, lat2);
    if (maxLon - minLon < minSpan) {
      if (lon2 >= lon1) maxLon = minLon + minSpan;
      else minLon = maxLon - minSpan;
    }
    if (maxLat - minLat < minSpan) {
      if (lat2 >= lat1) maxLat = minLat + minSpan;
      else minLat = maxLat - minSpan;
    }
    return [
      Math.round(minLon * 100000) / 100000,
      Math.round(minLat * 100000) / 100000,
      Math.round(maxLon * 100000) / 100000,
      Math.round(maxLat * 100000) / 100000
    ];
  }

  function obliczNaroznikiBbox(bbox) {
    if (!Array.isArray(bbox) || bbox.length !== 4) return [];
    const minLon = Math.min(bbox[0], bbox[2]);
    const maxLon = Math.max(bbox[0], bbox[2]);
    const minLat = Math.min(bbox[1], bbox[3]);
    const maxLat = Math.max(bbox[1], bbox[3]);
    return [
      { id: "nw", lon: minLon, lat: maxLat, kotwicaLon: maxLon, kotwicaLat: minLat },
      { id: "ne", lon: maxLon, lat: maxLat, kotwicaLon: minLon, kotwicaLat: minLat },
      { id: "se", lon: maxLon, lat: minLat, kotwicaLon: minLon, kotwicaLat: maxLat },
      { id: "sw", lon: minLon, lat: minLat, kotwicaLon: maxLon, kotwicaLat: maxLat }
    ];
  }

  function znajdzNaroznikPodKursorem(pxX, pxY, bbox, cX, cY, z, szer, wys, progPx) {
    const narozniki = obliczNaroznikiBbox(bbox);
    if (narozniki.length === 0) return null;
    const limit = Number(progPx) > 0 ? Number(progPx) : 18;
    let najlepszy = null;
    let minDyst = limit + 0.001;
    narozniki.forEach(function (n) {
      const pt = latLonDoKafelka(n.lat, n.lon, z);
      const x = szer / 2 + (pt.x - cX) * 256;
      const y = wys / 2 + (pt.y - cY) * 256;
      const d = Math.hypot(pxX - x, pxY - y);
      if (d <= minDyst) {
        minDyst = d;
        najlepszy = {
          id: n.id,
          x: x,
          y: y,
          lon: n.lon,
          lat: n.lat,
          kotwicaLon: n.kotwicaLon,
          kotwicaLat: n.kotwicaLat,
          dystans: d
        };
      }
    });
    return najlepszy;
  }

  function formatujLicznikPozycjiModala(indeks, suma) {
    if (!Number.isFinite(indeks) || !Number.isFinite(suma) || suma <= 0 || indeks < 0) return "";
    return (indeks + 1) + " / " + suma;
  }

  function bezpiecznyAdresHttp(adres) {
    if (typeof adres !== "string") return "";
    const czysty = adres.trim();
    if (!/^https?:\/\/\S+$/i.test(czysty)) return "";
    return czysty;
  }

  function etykietaAdresuUslugi(typ) {
    const t = String(typ || "").trim().toUpperCase();
    if (t === "XYZ" || t === "TMS") return "Szablon kafelków XYZ";
    if (t === "WMTS") return "Adres usługi WMTS";
    if (t === "WMS") return "Adres usługi WMS";
    return "Adres usługi";
  }

  function zbudujAdresCapabilities(w) {
    if (!w) return "";
    const jawny = bezpiecznyAdresHttp(w.adres_capabilities);
    if (jawny) return jawny;

    const adres = bezpiecznyAdresHttp(w.adres_uslugi);
    if (!adres) return "";

    const t = String(w.typ || "WMS").trim().toUpperCase();
    if (t === "XYZ" || t === "TMS") return "";

    if (t === "WMTS") {
      if (/[?&]request=getcapabilities/i.test(adres) || /\.xml(\?|$)/i.test(adres)) {
        return adres;
      }
      const sep = adres.indexOf("?") >= 0 ? (/[?&]$/.test(adres) ? "" : "&") : "?";
      return adres + sep + "SERVICE=WMTS&REQUEST=GetCapabilities";
    }

    if (/[?&]request=getcapabilities/i.test(adres)) return adres;
    const oczyszczony = adres
      .replace(/([?&])(service|request)=[^&]*&?/gi, "$1")
      .replace(/[?&]+$/, "");
    const sep = oczyszczony.indexOf("?") >= 0 ? "&" : "?";
    return oczyszczony + sep + "SERVICE=WMS&REQUEST=GetCapabilities";
  }

  // --- Matematyka odwzorowań i budowanie adresów kafli dla interaktywnej mapy na żywo ---

  const MIN_ZOOM_MAPY_ZYWEJ = 5;
  const DOMYSLNY_MAKS_ZOOM_ZYWEJ = 19;

  // Szereg Krügera 6. rzędu dla elipsoidy GRS80 i układu PL-1992 (EPSG:2180; X = północ, Y = wschód)
  const GRS80_A = 6378137.0;
  const GRS80_F = 1 / 298.257222101;
  const GRS80_N = GRS80_F / (2 - GRS80_F);
  const GRS80_E = Math.sqrt(GRS80_F * (2 - GRS80_F));
  const GRS80_PROMIEN_A =
    (GRS80_A / (1 + GRS80_N)) *
    (1 + Math.pow(GRS80_N, 2) / 4 + Math.pow(GRS80_N, 4) / 64 + Math.pow(GRS80_N, 6) / 256);

  const KRUGER_ALFA = [
    GRS80_N / 2 - (2 / 3) * Math.pow(GRS80_N, 2) + (5 / 16) * Math.pow(GRS80_N, 3) + (41 / 180) * Math.pow(GRS80_N, 4) - (127 / 288) * Math.pow(GRS80_N, 5) + (7891 / 37800) * Math.pow(GRS80_N, 6),
    (13 / 48) * Math.pow(GRS80_N, 2) - (3 / 5) * Math.pow(GRS80_N, 3) + (557 / 1440) * Math.pow(GRS80_N, 4) + (281 / 630) * Math.pow(GRS80_N, 5) - (1983433 / 1935360) * Math.pow(GRS80_N, 6),
    (61 / 240) * Math.pow(GRS80_N, 3) - (103 / 140) * Math.pow(GRS80_N, 4) + (15061 / 26880) * Math.pow(GRS80_N, 5) + (167603 / 181440) * Math.pow(GRS80_N, 6),
    (49561 / 161280) * Math.pow(GRS80_N, 4) - (179 / 168) * Math.pow(GRS80_N, 5) + (6601661 / 7257600) * Math.pow(GRS80_N, 6),
    (34729 / 80640) * Math.pow(GRS80_N, 5) - (3418889 / 1995840) * Math.pow(GRS80_N, 6),
    (212378941 / 319334400) * Math.pow(GRS80_N, 6)
  ];

  const KRUGER_BETA = [
    GRS80_N / 2 - (2 / 3) * Math.pow(GRS80_N, 2) + (37 / 96) * Math.pow(GRS80_N, 3) - (1 / 360) * Math.pow(GRS80_N, 4) - (81 / 512) * Math.pow(GRS80_N, 5) + (96199 / 604800) * Math.pow(GRS80_N, 6),
    (1 / 48) * Math.pow(GRS80_N, 2) + (1 / 15) * Math.pow(GRS80_N, 3) - (437 / 1440) * Math.pow(GRS80_N, 4) + (46 / 105) * Math.pow(GRS80_N, 5) - (1118711 / 3870720) * Math.pow(GRS80_N, 6),
    (17 / 480) * Math.pow(GRS80_N, 3) - (37 / 840) * Math.pow(GRS80_N, 4) - (209 / 4480) * Math.pow(GRS80_N, 5) + (5569 / 90720) * Math.pow(GRS80_N, 6),
    (4397 / 161280) * Math.pow(GRS80_N, 4) - (11 / 504) * Math.pow(GRS80_N, 5) - (830251 / 7257600) * Math.pow(GRS80_N, 6),
    (4583 / 161280) * Math.pow(GRS80_N, 5) - (108847 / 3991680) * Math.pow(GRS80_N, 6),
    (20648693 / 638668800) * Math.pow(GRS80_N, 6)
  ];

  function tanKonforemnaGrs80(tanFi) {
    const sinFi = tanFi / Math.sqrt(1 + tanFi * tanFi);
    return Math.sinh(Math.asinh(tanFi) - GRS80_E * Math.atanh(GRS80_E * sinFi));
  }

  function tanGeodezyjnaGrs80(tanChi) {
    let tanFi = tanChi;
    for (let i = 0; i < 10; i++) {
      const tc = tanKonforemnaGrs80(tanFi);
      const pochodna =
        ((1 - GRS80_E * GRS80_E) * Math.sqrt(1 + tc * tc) * Math.sqrt(1 + tanFi * tanFi)) /
        (1 + (1 - GRS80_E * GRS80_E) * tanFi * tanFi);
      const krok = (tanChi - tc) / pochodna;
      tanFi += krok;
      if (Math.abs(krok) < 1e-12 * Math.max(1, Math.abs(tanFi))) break;
    }
    return tanFi;
  }

  function wgs84DoPl1992(lat, lon) {
    const fi = (lat * Math.PI) / 180;
    const dl = ((lon - 19.0) * Math.PI) / 180;
    const tanChi = tanKonforemnaGrs80(Math.tan(fi));
    const cosDl = Math.cos(dl);
    const ksiP = Math.atan2(tanChi, cosDl);
    const etaP = Math.asinh(Math.sin(dl) / Math.sqrt(tanChi * tanChi + cosDl * cosDl));
    let ksi = ksiP;
    let eta = etaP;
    for (let j = 1; j <= 6; j++) {
      ksi += KRUGER_ALFA[j - 1] * Math.sin(2 * j * ksiP) * Math.cosh(2 * j * etaP);
      eta += KRUGER_ALFA[j - 1] * Math.cos(2 * j * ksiP) * Math.sinh(2 * j * etaP);
    }
    return {
      x: -5300000.0 + 0.9993 * GRS80_PROMIEN_A * ksi,
      y: 500000.0 + 0.9993 * GRS80_PROMIEN_A * eta
    };
  }

  function pl1992DoWgs84(xPolnoc, yWschod) {
    const ksi = (xPolnoc + 5300000.0) / (0.9993 * GRS80_PROMIEN_A);
    const eta = (yWschod - 500000.0) / (0.9993 * GRS80_PROMIEN_A);
    let ksiP = ksi;
    let etaP = eta;
    for (let j = 1; j <= 6; j++) {
      ksiP -= KRUGER_BETA[j - 1] * Math.sin(2 * j * ksi) * Math.cosh(2 * j * eta);
      etaP -= KRUGER_BETA[j - 1] * Math.cos(2 * j * ksi) * Math.sinh(2 * j * eta);
    }
    const sinhEta = Math.sinh(etaP);
    const cosKsi = Math.cos(ksiP);
    const tanChi = Math.sin(ksiP) / Math.sqrt(sinhEta * sinhEta + cosKsi * cosKsi);
    const dl = Math.atan2(sinhEta, cosKsi);
    const fi = Math.atan(tanGeodezyjnaGrs80(tanChi));
    return {
      lat: (fi * 180) / Math.PI,
      lon: 19.0 + (dl * 180) / Math.PI
    };
  }

  function latLonDoMercatorMetry(lat, lon) {
    const clampedLat = Math.max(-85.05112878, Math.min(85.05112878, Number(lat) || 0));
    const x = ((Number(lon) || 0) * Math.PI * GRS80_A) / 180;
    const y = Math.log(Math.tan(((90 + clampedLat) * Math.PI) / 360)) * GRS80_A;
    return { x: x, y: y };
  }

  function normalizujAdresHttpsGalerii(adres) {
    const czysty = bezpiecznyAdresHttp(adres);
    if (!czysty) return "";
    if (/^http:\/\/([^/]*\.)?(tiles\.ump\.waw\.pl|mapy\.geoportal\.gov\.pl)(\/|$)/i.test(czysty)) {
      return czysty.replace(/^http:\/\//i, "https://");
    }
    return czysty;
  }

  function parsujMiejsceProbki(tekst) {
    if (typeof tekst === "string" && tekst.trim() !== "") {
      const m = tekst.match(/\(\s*(-?\d+(?:[.,]\d+)?)\s*,\s*(-?\d+(?:[.,]\d+)?)\s*\)/);
      if (m) {
        const lat = parseFloat(m[1].replace(",", "."));
        const lon = parseFloat(m[2].replace(",", "."));
        if (Number.isFinite(lat) && Number.isFinite(lon) && Math.abs(lat) <= 85.05 && Math.abs(lon) <= 180) {
          const nazwa = tekst.slice(0, m.index).trim() || tekst.trim();
          return { lat: lat, lon: lon, nazwa: nazwa };
        }
      }
    }
    return null;
  }

  function maksZoomWarstwy(w) {
    if (!w) return DOMYSLNY_MAKS_ZOOM_ZYWEJ;
    const zL = String(w.zbior || "").toLowerCase();
    const typ = String(w.typ || "WMS").toUpperCase();
    if (zL === "opentopomap") return 17;
    if (typ === "XYZ" || typ === "TMS") {
      if (zL === "ump_pcpl") return 19;
      return 18;
    }
    if (typ === "WMTS") {
      if (zL.indexOf("ortofotomapa") >= 0) return 20;
      return 19;
    }
    return 19;
  }

  function dekodujKomorkiGeoMaski(maskaHex) {
    if (!maskaHex || typeof maskaHex !== "string" || maskaHex.length !== 140) return null;
    const komorki = [];
    const cols = 28;
    const rows = 20;
    const dLon = 10.2 / cols;
    const dLat = 6.0 / rows;
    for (let b = 0; b < 70; b++) {
      const bajt = parseInt(maskaHex.substr(b * 2, 2), 16);
      if (isNaN(bajt)) continue;
      for (let bit = 0; bit < 8; bit++) {
        if ((bajt & (1 << (7 - bit))) !== 0) {
          const idx = b * 8 + bit;
          const r = Math.floor(idx / cols);
          const c = idx % cols;
          const lon1 = 14.0 + c * dLon;
          const lon2 = lon1 + dLon;
          const latTop = 55.0 - r * dLat;
          const latBottom = latTop - dLat;
          komorki.push({
            r: r,
            c: c,
            lon1: lon1,
            lon2: lon2,
            latBot: latBottom,
            latTop: latTop,
            lat: (latBottom + latTop) / 2,
            lon: (lon1 + lon2) / 2
          });
        }
      }
    }
    return komorki;
  }

  function czyPunktWMasceZasiegu(maskaHex, lat, lon, marginesStopnie) {
    const komorki = dekodujKomorkiGeoMaski(maskaHex);
    if (!komorki || komorki.length === 0) return true;
    const m = marginesStopnie || 0;
    for (let i = 0; i < komorki.length; i++) {
      const k = komorki[i];
      if (lon >= k.lon1 - m && lon <= k.lon2 + m && lat >= k.latBot - m && lat <= k.latTop + m) {
        return true;
      }
    }
    return false;
  }

  function znajdzNajlepszyPunktWMasce(maskaHex, prefLat, prefLon) {
    const komorki = dekodujKomorkiGeoMaski(maskaHex);
    if (!komorki || komorki.length === 0) return null;
    const zajete = new Set();
    for (let i = 0; i < komorki.length; i++) {
      zajete.add(komorki[i].r + "," + komorki[i].c);
    }
    let najlepsza = null;
    let najlepszyWynik = -1;
    let najlepszyDyst = Infinity;
    for (let i = 0; i < komorki.length; i++) {
      const k = komorki[i];
      let sasiedzi = 0;
      for (let dr = -1; dr <= 1; dr++) {
        for (let dc = -1; dc <= 1; dc++) {
          if (dr === 0 && dc === 0) continue;
          if (zajete.has((k.r + dr) + "," + (k.c + dc))) sasiedzi++;
        }
      }
      const dyst = Math.hypot(k.lat - prefLat, (k.lon - prefLon) * 0.62);
      if (sasiedzi > najlepszyWynik || (sasiedzi === najlepszyWynik && dyst < najlepszyDyst)) {
        najlepszyWynik = sasiedzi;
        najlepszyDyst = dyst;
        najlepsza = k;
      }
    }
    return najlepsza ? { lat: najlepsza.lat, lon: najlepsza.lon } : null;
  }

  function obliczBboxMaski(maskaHex) {
    const komorki = dekodujKomorkiGeoMaski(maskaHex);
    if (!komorki || komorki.length === 0) return null;
    let minLon = Infinity;
    let maxLon = -Infinity;
    let minLat = Infinity;
    let maxLat = -Infinity;
    for (let i = 0; i < komorki.length; i++) {
      const k = komorki[i];
      if (k.lon1 < minLon) minLon = k.lon1;
      if (k.lon2 > maxLon) maxLon = k.lon2;
      if (k.latBot < minLat) minLat = k.latBot;
      if (k.latTop > maxLat) maxLat = k.latTop;
    }
    return [minLon, minLat, maxLon, maxLat];
  }

  function wybierzStartMapyZywej(w) {
    let lat = 52.2297;
    let lon = 21.0122;
    const zProbki = w ? parsujMiejsceProbki(w.miejsce_probki) : null;
    if (zProbki) {
      lat = zProbki.lat;
      lon = zProbki.lon;
    } else if (w && w.zasieg && Array.isArray(w.zasieg.bbox) && w.zasieg.bbox.length === 4) {
      lon = (Number(w.zasieg.bbox[0]) + Number(w.zasieg.bbox[2])) / 2;
      lat = (Number(w.zasieg.bbox[1]) + Number(w.zasieg.bbox[3])) / 2;
    } else if (w && w.zasieg && w.zasieg.kod) {
      const k = w.zasieg.kod;
      if (k === "CZ") { lat = 50.087; lon = 14.421; }
      else if (k === "SK") { lat = 49.059; lon = 20.298; }
      else if (k === "LT") { lat = 54.687; lon = 25.279; }
      else if (k === "DE-SN") { lat = 51.050; lon = 13.737; }
      else if (k === "DE-BB") { lat = 52.398; lon = 13.065; }
      else if (k === "DE") { lat = 52.520; lon = 13.405; }
    }

    // Jeśli wstępnie oszacowany zasięg warstwy (maska_hex) nie pokrywa punktu startowego,
    // kierujemy mapę w głąb najbliższej komórki z danymi (otoczonej sąsiednimi komórkami).
    if (w && w.zasieg && w.zasieg.maska_hex && !czyPunktWMasceZasiegu(w.zasieg.maska_hex, lat, lon, 0)) {
      const lepszy = znajdzNajlepszyPunktWMasce(w.zasieg.maska_hex, lat, lon);
      if (lepszy) {
        lat = lepszy.lat;
        lon = lepszy.lon;
      }
    }

    const px = Math.max(0.2, Number(w && w.zalecany_piksel) || 2.0);
    const cosLat = Math.max(0.25, Math.cos((lat * Math.PI) / 180));
    const pxWidoku = px * 1.8;
    const zSurowy = Math.round(Math.log2((156543.033928 * cosLat) / pxWidoku));
    const zMax = maksZoomWarstwy(w);
    const zoom = Math.max(MIN_ZOOM_MAPY_ZYWEJ, Math.min(zMax, zSurowy));
    return { lat: lat, lon: lon, zoom: zoom };
  }

  function czyPunktPasujeDoZasieguWarstwy(w, lat, lon) {
    if (!w || !w.zasieg) return true;
    const z = w.zasieg;
    if (z.maska_hex && !czyPunktWMasceZasiegu(z.maska_hex, lat, lon, 0.05)) {
      return false;
    }
    if (Array.isArray(z.bbox) && z.bbox.length === 4) {
      const minLon = Math.min(z.bbox[0], z.bbox[2]) - 0.5;
      const maxLon = Math.max(z.bbox[0], z.bbox[2]) + 0.5;
      const minLat = Math.min(z.bbox[1], z.bbox[3]) - 0.5;
      const maxLat = Math.max(z.bbox[1], z.bbox[3]) + 0.5;
      return lon >= minLon && lon <= maxLon && lat >= minLat && lat <= maxLat;
    }
    const kod = z.kod || "PL";
    if (kod === "SWIAT") return true;
    if (kod === "PL") return lon >= 13.8 && lon <= 24.5 && lat >= 48.8 && lat <= 55.1;
    if (kod === "BALTYK") return lon >= 13.5 && lon <= 21.8 && lat >= 53.7 && lat <= 56.5;
    if (kod === "CZ") return lon >= 12.0 && lon <= 19.0 && lat >= 48.5 && lat <= 51.2;
    if (kod === "SK") return lon >= 16.8 && lon <= 22.7 && lat >= 47.7 && lat <= 49.7;
    if (kod === "LT") return lon >= 20.9 && lon <= 26.9 && lat >= 53.8 && lat <= 56.5;
    if (kod === "DE-SN") return lon >= 11.8 && lon <= 15.1 && lat >= 50.1 && lat <= 51.7;
    if (kod === "DE-BB") return lon >= 11.2 && lon <= 14.8 && lat >= 51.3 && lat <= 53.6;
    if (kod === "DE") return lon >= 5.8 && lon <= 15.1 && lat >= 47.2 && lat <= 55.1;
    return true;
  }

  const WMS_SCIEZKI_BEZ_3857 = [
    "/topo_seria/mapserver/wmsserver",
    "/pzgik/orto/wms/highresolution",
    "/krajobrazowa/mapserver/wmsserver",
    "/sozo/mapserver/wmsserver",
    "/administracyjna/mapserver/wmsserver",
    "/hydro/mapserver/wmsserver",
    "/kartografia/mgp500k/mapserver/wmsserver",
    "/kartografia/mlp50k/mapserver/wmsserver",
    "/regiony_geograf/mapserver/wmsserver",
    "/wms_bdl_kategorie_ochronnosci/mapserver/wmsserver"
  ];

  function czyWmsWymaga4326(adres) {
    if (!adres) return false;
    const maly = String(adres).toLowerCase();
    for (let i = 0; i < WMS_SCIEZKI_BEZ_3857.length; i++) {
      if (maly.indexOf(WMS_SCIEZKI_BEZ_3857[i]) >= 0) return true;
    }
    return false;
  }

  function zbudujAdresKafelkaXyz(w, z, x, y) {
    if (!w) return "";
    let szablon = normalizujAdresHttpsGalerii(w.adres_uslugi);
    if (!szablon) return "";
    const n = Math.pow(2, z);
    if (y < 0 || y >= n) return "";
    const xWrap = ((x % n) + n) % n;
    const tmsY = n - 1 - y;
    const subdomeny = Array.isArray(w.subdomeny) && w.subdomeny.length > 0 ? w.subdomeny : ["a", "b", "c"];
    const sub = subdomeny[Math.abs(xWrap + y) % subdomeny.length];
    return szablon
      .replace(/\{s\}/gi, sub)
      .replace(/\{layer\}/gi, encodeURIComponent(w.warstwa || ""))
      .replace(/\{z\}/gi, String(z))
      .replace(/\{x\}/gi, String(xWrap))
      .replace(/\{-y\}/gi, String(tmsY))
      .replace(/\{y\}/gi, String(y));
  }

  function czyWarstwaWymagaPrzezroczystosciWms(w) {
    if (!w) return false;
    return Boolean(w.nakladka) || rozpoznajRoleWarstwy(w) === "nakladka";
  }

  function wyodrebnijListeWarstwWms(w) {
    if (!w) return "";
    if (typeof w.warstwy_wms === "string" && w.warstwy_wms.trim() !== "") {
      return w.warstwy_wms
        .split(",")
        .map(function (s) { return s.trim(); })
        .filter(Boolean)
        .map(encodeURIComponent)
        .join(",");
    }
    return encodeURIComponent(w.warstwa || "");
  }

  function oczyscBazeAdresuWms(bazaSurowa) {
    return bazaSurowa
      .replace(/([?&])(service|request|version|layers|styles|crs|srs|bbox|width|height|format|transparent)=[^&]*&?/gi, "$1")
      .replace(/[?&]+$/, "");
  }

  function zbudujAdresObrazuWms(w, bboxGeo, szerPx, wysPx, opcje) {
    if (!w || !bboxGeo) return "";
    const bazaSurowa = normalizujAdresHttpsGalerii(w.adres_uslugi);
    if (!bazaSurowa) return "";

    const minLon = Math.max(-180, Math.min(180, Number(bboxGeo.minLon)));
    const maxLon = Math.max(-180, Math.min(180, Number(bboxGeo.maxLon)));
    const minLat = Math.max(-85.051128, Math.min(85.051128, Number(bboxGeo.minLat)));
    const maxLat = Math.max(-85.051128, Math.min(85.051128, Number(bboxGeo.maxLat)));
    if (!(maxLon > minLon && maxLat > minLat)) return "";

    const maksBok = 1440;
    let wPx = Math.max(64, Math.round(Number(szerPx) || 800));
    let hPx = Math.max(64, Math.round(Number(wysPx) || 600));
    if (wPx > maksBok || hPx > maksBok) {
      const skala = maksBok / Math.max(wPx, hPx);
      wPx = Math.max(64, Math.round(wPx * skala));
      hPx = Math.max(64, Math.round(hPx * skala));
    }

    const wymus4326 = Boolean(opcje && opcje.wymus4326) || czyWmsWymaga4326(bazaSurowa);
    let crs = "EPSG:3857";
    let bbox = "";
    if (wymus4326) {
      crs = "EPSG:4326";
      bbox = [
        minLat.toFixed(7),
        minLon.toFixed(7),
        maxLat.toFixed(7),
        maxLon.toFixed(7)
      ].join(",");
    } else {
      const m1 = latLonDoMercatorMetry(minLat, minLon);
      const m2 = latLonDoMercatorMetry(maxLat, maxLon);
      bbox = [
        m1.x.toFixed(2),
        m1.y.toFixed(2),
        m2.x.toFixed(2),
        m2.y.toFixed(2)
      ].join(",");
    }

    const czyPrzezroczysta = opcje && opcje.przezroczysta !== undefined
      ? Boolean(opcje.przezroczysta)
      : czyWarstwaWymagaPrzezroczystosciWms(w);
    const wymusPng = Boolean(opcje && opcje.wymusPng);

    let parametryFormatu = "";
    if (czyPrzezroczysta) {
      parametryFormatu = "&FORMAT=image/png&TRANSPARENT=TRUE";
    } else if (wymusPng) {
      parametryFormatu = "&FORMAT=image/png&TRANSPARENT=FALSE";
    } else {
      // Pełne podkłady pobieramy jako JPEG bez kanału alfa: brak artefaktów wycinania białego tła i 4-10x szybszy transfer
      parametryFormatu = "&FORMAT=image/jpeg";
    }

    const oczyszczony = oczyscBazeAdresuWms(bazaSurowa);
    const sep = oczyszczony.indexOf("?") >= 0 ? "&" : "?";

    return (
      oczyszczony +
      sep +
      "SERVICE=WMS&REQUEST=GetMap&VERSION=1.3.0" +
      "&LAYERS=" + wyodrebnijListeWarstwWms(w) +
      "&STYLES=" +
      "&CRS=" + crs +
      "&BBOX=" + bbox +
      "&WIDTH=" + wPx +
      "&HEIGHT=" + hPx +
      parametryFormatu
    );
  }

  function zbudujAdresKafelkaWms(w, z, gx, gy, wymus4326) {
    if (!w || z < 1) return "";
    const nSuper = Math.pow(2, z - 1);
    if (gy < 0 || gy >= nSuper) return "";
    const gxWrap = ((gx % nSuper) + nSuper) % nSuper;
    const pNW = kafelekDoLatLon(gxWrap * 2, gy * 2, z);
    const pSE = kafelekDoLatLon((gxWrap + 1) * 2, (gy + 1) * 2, z);
    return zbudujAdresObrazuWms(
      w,
      { minLon: pNW.lon, minLat: pSE.lat, maxLon: pSE.lon, maxLat: pNW.lat },
      512,
      512,
      { wymus4326: Boolean(wymus4326) }
    );
  }

  const SKALE_GEOPORTAL_2180_ORTO = [
    30238155.714285716,
    15119077.857142858,
    7559538.928571429,
    3779769.4642857146,
    1889884.7321428573,
    944942.3660714286,
    472471.1830357143,
    236235.59151785716,
    94494.23660714286,
    47247.11830357143,
    23623.559151785714,
    9449.423660714287,
    4724.711830357143,
    1889.8847321428573,
    944.9423660714286,
    472.4711830357143,
    236.23559151785716
  ];
  const SKALE_GEOPORTAL_2180_STD = SKALE_GEOPORTAL_2180_ORTO.slice(2, 15);

  function konfiguracjaWmtsWarstwy(w) {
    if (!w) return null;
    const adres = normalizujAdresHttpsGalerii(w.adres_uslugi);
    if (!adres) return null;
    const maly = adres.toLowerCase();

    if (maly.indexOf("ags.cuzk.gov.cz/") >= 0) {
      const bazaRest = adres.replace(/\/1\.0\.0\/WMTSCapabilities\.xml.*$/i, "").split("?")[0];
      const warstwaEnc = encodeURIComponent(w.warstwa || "");
      return {
        tryb: "mercator",
        tileSize: 256,
        zMin: 0,
        zMax: 19,
        budujUrl: function (z, x, y) {
          const n = Math.pow(2, z);
          if (y < 0 || y >= n) return "";
          const xWrap = ((x % n) + n) % n;
          return bazaRest + "/tile/1.0.0/" + warstwaEnc + "/default/GoogleMapsCompatible/" + z + "/" + y + "/" + xWrap;
        }
      };
    }

    if (maly.indexOf("sgx.geodatenzentrum.de/wmts_basemapde") >= 0) {
      const warstwaEnc = encodeURIComponent(w.warstwa || "");
      return {
        tryb: "mercator",
        tileSize: 256,
        zMin: 0,
        zMax: 19,
        budujUrl: function (z, x, y) {
          const n = Math.pow(2, z);
          if (y < 0 || y >= n) return "";
          const xWrap = ((x % n) + n) % n;
          const zz = z < 10 ? "0" + z : String(z);
          return "https://sgx.geodatenzentrum.de/wmts_basemapde/tile/1.0.0/" + warstwaEnc + "/default/GLOBAL_WEBMERCATOR/" + zz + "/" + y + "/" + xWrap + ".png";
        }
      };
    }

    const bazaKvp = adres.split("?")[0];
    const zbiorL = String(w.zbior || "").toLowerCase();
    const czyOrto = /\/orto\/wmts\//i.test(bazaKvp) || zbiorL.indexOf("ortofotomapa") >= 0;
    const skale = czyOrto ? SKALE_GEOPORTAL_2180_ORTO : SKALE_GEOPORTAL_2180_STD;
    const format = zbiorL === "bdot10k_wmts"
      ? "image/png"
      : (zbiorL === "bdoo_wmts" ? "image/png8" : "image/jpeg");
    const warstwaEnc = encodeURIComponent(w.warstwa || "");
    const formatEnc = encodeURIComponent(format);

    return {
      tryb: "2180",
      topX: 850000.0,
      leftY: 100000.0,
      tileSize: 512,
      skale: skale,
      format: format,
      budujUrl: function (level, row, col) {
        if (level < 0 || level >= skale.length || row < 0 || col < 0) return "";
        return (
          bazaKvp +
          "?SERVICE=WMTS&REQUEST=GetTile&VERSION=1.0.0" +
          "&LAYER=" + warstwaEnc +
          "&STYLE=default" +
          "&FORMAT=" + formatEnc +
          "&TILEMATRIXSET=EPSG%3A2180" +
          "&TILEMATRIX=" + encodeURIComponent("EPSG:2180:" + level) +
          "&TILEROW=" + row +
          "&TILECOL=" + col
        );
      }
    };
  }

  function wybierzPoziomWmts2180(skale, docelowyPikselMetry) {
    if (!Array.isArray(skale) || skale.length === 0) return 0;
    const cel = Math.max(0.05, Number(docelowyPikselMetry) || 2.0);
    let najlepszy = 0;
    let minLogRoznica = Infinity;
    for (let i = 0; i < skale.length; i++) {
      const px = skale[i] * 0.00028;
      // Lekka preferencja ostrzejszego kafla (cel * 0.88), aby uniknąć rozmytych napisów
      const roznica = Math.abs(Math.log(px / (cel * 0.88)));
      if (roznica < minLogRoznica) {
        minLogRoznica = roznica;
        najlepszy = i;
      }
    }
    return najlepszy;
  }

  function obliczPodzialkeLiniowa(metryNaPiksel, maksSzerPx) {
    const px = Math.max(0.01, Number(metryNaPiksel) || 1.0);
    const limitPx = Math.max(50, Number(maksSzerPx) || 120);
    const maksMetrow = px * limitPx;
    const wykladnik = Math.floor(Math.log10(maksMetrow));
    const baza = Math.pow(10, wykladnik);
    const kroki = [5, 2, 1];
    let wybraneM = baza;
    for (let i = 0; i < kroki.length; i++) {
      if (kroki[i] * baza <= maksMetrow) {
        wybraneM = kroki[i] * baza;
        break;
      }
    }
    const szerPx = Math.max(24, Math.round(wybraneM / px));
    const etykieta = wybraneM >= 1000
      ? String(wybraneM / 1000).replace(".", ",") + " km"
      : Math.round(wybraneM) + " m";
    return { metry: wybraneM, szerPx: szerPx, etykieta: etykieta };
  }

  if (typeof module !== "undefined" && module.exports) {
    module.exports = {
      MAKS_WARSTW_KANAPKI,
      MAKS_PIKSEL_PODGLADU,
      MAKS_PIKSEL_DOPASOWANIA_BBOX,
      STOPNIE_SKALI_PODGLADU,
      TRYBY_MIESZANIA,
      poprawneKrycie,
      znajdzTryb,
      utworzPozycjeKanapki,
      znajdzPrzykrytaNakladke,
      najdokladniejszyPikselKanapki,
      pikselNaZoomOrientacyjny,
      formatujSkaleWarstwy,
      wykryjRozpietoscSkal,
      ostrzezeniaKanapki,
      ulozKanapkeAutomatycznie,
      kodujKanapkeUrl,
      dekodujKanapkeUrl,
      budujPrzepisJson,
      wspolczynnikRzezby,
      nalozRzezbeTerenuNaPiksele,
      latLonDoKafelka,
      kafelekDoLatLon,
      obliczPikselDlaBbox,
      bboxZCentrumIPiksela,
      dopasujZoomDoBbox,
      wybierzPikselPoZaznaczeniuBbox,
      wybierzNastepnyStopienSkali,
      zgrupujPodgrupyWKolejnosci,
      utworzDaneOdznakiZasiegu,
      czySynchronizowacKanapkeWUrl,
      wykryjKierunekSwipe,
      obliczKrokPinch,
      obliczNoweCentrumPoPinch,
      budujBboxZDwochPunktow,
      obliczNaroznikiBbox,
      znajdzNaroznikPodKursorem,
      formatujLicznikPozycjiModala,
      bezpiecznyAdresHttp,
      etykietaAdresuUslugi,
      zbudujAdresCapabilities,
      wgs84DoPl1992,
      pl1992DoWgs84,
      latLonDoMercatorMetry,
      normalizujAdresHttpsGalerii,
      parsujMiejsceProbki,
      maksZoomWarstwy,
      wybierzStartMapyZywej,
      czyPunktPasujeDoZasieguWarstwy,
      czyWmsWymaga4326,
      czyWarstwaWymagaPrzezroczystosciWms,
      zbudujAdresKafelkaXyz,
      zbudujAdresObrazuWms,
      zbudujAdresKafelkaWms,
      konfiguracjaWmtsWarstwy,
      wybierzPoziomWmts2180,
      obliczPodzialkeLiniowa
    };
  }

  if (typeof document === "undefined") return;

  const kontener = document.getElementById("galeria-warstw-app");
  if (!kontener) return;

  const jsonUrl = kontener.getAttribute("data-json-url") || "galeria/warstwy.json";
  const imgBase = kontener.getAttribute("data-img-base") || "";
  const zbioryUrl = kontener.getAttribute("data-zbiory-url") || "../zbiory-map/";

  const stan = {
    dane: null,
    warstwy: [],
    warstwaPoId: new Map(),
    widoczne: [],
    szukaj: "",
    grupa: "WSZYSTKIE",
    typ: "WSZYSTKIE",
    rola: "WSZYSTKIE",
    rozmiar: "STANDARD",
    filtryMobileOtwarte: false,
    indeksModala: -1,
    widokModala: "probka",
    warstwaUrlStart: "",
    port: 0,
    token: "",
    funkcjeProgramu: [],
    wersjaProgramu: "",
    kanapka: [],
    kanapkaUrlStart: "",
    nazwaKanapki: "",
    zapiszJakoStyl: false,
    mikserOtwarty: false,
    podgladMikseraZwiniety: false,
    ostatnioUsunieta: null,
    bokPodgladu: 360,
    timerCofnij: null,
    timerKopiujUsluge: 0,
    obszarProgramu: null,
    podgladLat: 52.2297,
    podgladLon: 21.0122,
    podgladPiksel: 0,
    ostatniPikselRenderu: 2.0,
    zaznaczonyBbox: null,
    punktStartuZaznaczania: null,
    aktywnyNaroznikId: null,
    przekazObszarDoMapoTero: true,
    dokZwiniety: false,
    zakladkaMiksera: "podglad",
    mapaZoom: 11,
    mapaCenterLat: 52.2297,
    mapaCenterLon: 21.0122,
    mapaTryb: "przesun",
    cacheKafelkowOsm: new Map(),
    abortPodglad: null,
    timerPodgladu: null,
    timerSzukania: null,
    rafPodgladu: 0,
    rafMinimapy: 0,
    tempCanvasOffline: null,
    tempCtxOffline: null,
    tokenPodgladuOffline: 0,
    cacheObrazow: new Map(),
    cacheKartDom: new Map(),
    ostatniFocusPrzedModalem: null,
    indeksMapyZywej: -1,
    ostatniFocusPrzedMapaZywa: null,
    mapaZywaPelnyEkran: false,
    mapaZywaLat: 52.2297,
    mapaZywaLon: 21.0122,
    mapaZywaZoom: 14,
    mapaZywaKrycie: 100,
    mapaZywaPodkladOsm: false,
    mapaZywaPodkladReczny: null,
    mapaZywaKursorLat: null,
    mapaZywaKursorLon: null,
    cacheKafelkowZywej: new Map(),
    wmsWymus4326: new Set(),
    wmsWymusPng: new Set(),
    wmsKadry: [],
    wmsAktywneZadanie: null,
    wmsTimerDebounce: 0,
    wmsOstatniRuchMs: 0,
    wmsTrwaPrzeciaganie: false,
    rozgrzaneOriginy: new Set(),
    rafMapyZywej: 0,
    mapaZywaBledyWidoku: 0,
    mapaZywaLadowaneWidoku: 0,
    mapaZywaWersjaPonowienia: 0,
    mapaZywaTrybMiksu: false,
    mapaZywaMiksUkryte: new Set(),
    mapaZywaMiksTylkoSpod: false,
    mapaZywaMiksWmsZadania: new Map(),
    mapaZywaMiksBufory: new Map(),
    mapaZywaMiksBledy: new Map(),
    mapaZywaMiksRzezbaFallback: false,
    mapaZywaMiksKurtyna: false,
    mapaZywaMiksKurtynaPoz: 0.5,
    mapaZywaMiksPanelWidoczny: true,
    mapaZywaMiksKadr: null,
    mapaZywaMiksZmieniono: false
  };

  let ref = {};

  function escapeHtml(tekst) {
    if (!tekst) return "";
    return String(tekst)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  function normalizuj(tekst) {
    if (!tekst) return "";
    return String(tekst)
      .toLowerCase()
      .replace(/ł/g, "l")
      .normalize("NFD")
      .replace(/[\u0300-\u036f]/g, "");
  }

  function el(tag, klasa, tekst) {
    const node = document.createElement(tag);
    if (klasa) node.className = klasa;
    if (tekst !== undefined && tekst !== null) node.textContent = tekst;
    return node;
  }

  function utworzIkoneMapySvg() {
    const ns = "http://www.w3.org/2000/svg";
    const svg = document.createElementNS(ns, "svg");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("fill", "none");
    svg.setAttribute("stroke", "currentColor");
    svg.setAttribute("stroke-width", "1.6");
    svg.setAttribute("stroke-linecap", "round");
    svg.setAttribute("stroke-linejoin", "round");
    svg.setAttribute("class", "gw-placeholder-ikona");
    svg.setAttribute("aria-hidden", "true");

    const poly = document.createElementNS(ns, "polygon");
    poly.setAttribute("points", "1 6 1 22 8 18 16 22 23 18 23 2 16 6 8 2 1 6");
    const l1 = document.createElementNS(ns, "line");
    l1.setAttribute("x1", "8");
    l1.setAttribute("y1", "2");
    l1.setAttribute("x2", "8");
    l1.setAttribute("y2", "18");
    const l2 = document.createElementNS(ns, "line");
    l2.setAttribute("x1", "16");
    l2.setAttribute("y1", "6");
    l2.setAttribute("x2", "16");
    l2.setAttribute("y2", "22");

    svg.appendChild(poly);
    svg.appendChild(l1);
    svg.appendChild(l2);
    return svg;
  }

  function utworzPlaceholder(zbior) {
    const box = el("div", "gw-placeholder");
    box.appendChild(utworzIkoneMapySvg());
    box.appendChild(el("span", null, "Miniatura oczekuje na wygenerowanie (" + zbior + ")"));
    return box;
  }

  function formatujPiksel(wartosc) {
    if (wartosc === null || wartosc === undefined || wartosc === "" || Number(wartosc) <= 0) return "—";
    return String(wartosc).replace(".", ",") + " m/px";
  }

  function sciezkaObrazka(sciezka) {
    if (!sciezka) return "";
    if (/^https?:\/\//i.test(sciezka) || sciezka.startsWith("/")) return sciezka;
    return imgBase + sciezka;
  }

  function klasaTypu(typ) {
    const t = (typ || "").toUpperCase();
    if (t === "WMTS") return "gw-odznaka gw-odznaka-wmts";
    if (t === "WMS") return "gw-odznaka gw-odznaka-wms";
    if (t === "XYZ" || t === "TMS") return "gw-odznaka gw-odznaka-xyz";
    return "gw-odznaka";
  }

  function czyPolaczonoZProgramem() {
    return stan.port > 0 && stan.token !== "";
  }

  function jestDotykowy() {
    if (typeof window === "undefined") return false;
    if (window.matchMedia && window.matchMedia("(pointer: coarse)").matches) return true;
    return Number(navigator.maxTouchPoints || 0) > 0;
  }

  function aktualizujBlokadeScrollaTla() {
    const czyOtwarte = stan.mikserOtwarty || stan.indeksModala >= 0 || stan.indeksMapyZywej >= 0;
    document.documentElement.classList.toggle("gw-bez-scrolla", czyOtwarte);
    document.body.classList.toggle("gw-bez-scrolla", czyOtwarte);
  }

  function oznaczHistorieNakladki(typ) {
    try {
      const biezacy = window.history.state;
      if (biezacy && biezacy.gwOverlay) {
        if (biezacy.gwOverlay !== typ) {
          window.history.replaceState(Object.assign({}, biezacy, { gwOverlay: typ }), "");
        }
        return;
      }
      window.history.pushState(Object.assign({}, biezacy || {}, { gwOverlay: typ }), "");
    } catch (e) {
      // Ignorujemy ograniczenia history w trybie file://
    }
  }

  function cofnijHistorieNakladki() {
    try {
      if (window.history.state && window.history.state.gwOverlay) {
        window.history.back();
      }
    } catch (e) {
      // Ignorujemy ograniczenia history
    }
  }

  function maFunkcjeProgramu(nazwa) {
    return Array.isArray(stan.funkcjeProgramu) && stan.funkcjeProgramu.indexOf(nazwa) >= 0;
  }

  function odmienWarstwy(n) {
    const abs = Math.abs(Math.floor(n));
    if (abs === 1) return abs + " warstwa";
    const mod100 = abs % 100;
    const mod10 = abs % 10;
    if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return abs + " warstwy";
    return abs + " warstw";
  }

  function kopiujTekstDoSchowka(tekst) {
    if (navigator.clipboard && typeof navigator.clipboard.writeText === "function") {
      return navigator.clipboard.writeText(tekst).catch(function () {
        return kopiujPrzezTextarea(tekst);
      });
    }
    return kopiujPrzezTextarea(tekst);
  }

  function kopiujPrzezTextarea(tekst) {
    try {
      const ta = document.createElement("textarea");
      ta.value = tekst;
      ta.setAttribute("readonly", "");
      ta.style.position = "fixed";
      ta.style.left = "-9999px";
      document.body.appendChild(ta);
      ta.select();
      const ok = document.execCommand("copy");
      document.body.removeChild(ta);
      return ok ? Promise.resolve() : Promise.reject(new Error("Brak dostępu do schowka"));
    } catch (e) {
      return Promise.reject(e);
    }
  }

  function wczytajParametryUrl() {
    const params = new URLSearchParams(window.location.search);
    if (params.has("q")) stan.szukaj = params.get("q") || "";
    if (params.has("grupa")) stan.grupa = params.get("grupa") || "WSZYSTKIE";
    if (params.has("typ")) stan.typ = (params.get("typ") || "WSZYSTKIE").toUpperCase();
    if (params.has("rola")) stan.rola = (params.get("rola") || "WSZYSTKIE").toUpperCase();
    if (params.has("kanapka")) stan.kanapkaUrlStart = (params.get("kanapka") || "").trim();
    if (params.has("warstwa")) stan.warstwaUrlStart = (params.get("warstwa") || "").trim();
    const p = parseInt(params.get("port") || "0", 10);
    const t = (params.get("token") || "").trim();
    if (p > 0 && p <= 65535 && t) {
      stan.port = p;
      stan.token = t;
    }
  }

  function zapiszParametryUrl() {
    const params = new URLSearchParams();
    if (stan.szukaj.trim()) params.set("q", stan.szukaj.trim());
    if (stan.grupa !== "WSZYSTKIE") params.set("grupa", stan.grupa);
    if (stan.typ !== "WSZYSTKIE") params.set("typ", stan.typ);
    if (stan.rola !== "WSZYSTKIE") params.set("rola", stan.rola);
    if (czySynchronizowacKanapkeWUrl(stan.kanapkaUrlStart, stan.kanapka.length, czyPolaczonoZProgramem())) {
      params.set("kanapka", kodujKanapkeUrl(stan.kanapka));
    }
    if (czyPolaczonoZProgramem()) {
      params.set("port", String(stan.port));
      params.set("token", stan.token);
    }
    const ciag = params.toString();
    const nowyUrl = window.location.pathname + (ciag ? "?" + ciag : "") + window.location.hash;
    window.history.replaceState(window.history.state, "", nowyUrl);
  }

  function zbudujLinkUdostepniania() {
    const params = new URLSearchParams();
    const kod = kodujKanapkeUrl(stan.kanapka);
    if (kod) params.set("kanapka", kod);
    return window.location.origin + window.location.pathname + (params.toString() ? "?" + params.toString() : "");
  }

  function zbudujLinkWarstwy(w) {
    const params = new URLSearchParams();
    if (w) {
      params.set("warstwa", w.id || (w.zbior + "__" + w.warstwa));
    }
    return window.location.origin + window.location.pathname + (params.toString() ? "?" + params.toString() : "");
  }

  function zapiszKanapkeLocalStorage() {
    try {
      if (stan.kanapka.length === 0 && !stan.nazwaKanapki.trim()) {
        global.localStorage.removeItem(KLUCZ_LOCAL_STORAGE);
        return;
      }
      const payload = stan.kanapka.map(function (item) {
        return { zbior: item.zbior, warstwa: item.warstwa, krycie: item.krycie, tryb: item.tryb };
      });
      global.localStorage.setItem(KLUCZ_LOCAL_STORAGE, JSON.stringify({
        nazwa: stan.nazwaKanapki,
        warstwy: payload
      }));
    } catch (e) {
      // Brak dostępu do localStorage ignorujemy po cichu
    }
  }

  function wczytajKanapkePoczatkowa() {
    if (stan.kanapkaUrlStart) {
      const zUrl = dekodujKanapkeUrl(stan.kanapkaUrlStart, stan.warstwy);
      if (zUrl.length > 0) {
        stan.kanapka = zUrl;
        stan.mikserOtwarty = true;
        return;
      }
    }
    try {
      const raw = global.localStorage.getItem(KLUCZ_LOCAL_STORAGE);
      if (!raw) return;
      const parsed = JSON.parse(raw);
      if (!parsed || !Array.isArray(parsed.warstwy)) return;
      if (parsed.nazwa) stan.nazwaKanapki = parsed.nazwa;
      stan.kanapka = zmapujWarstwyZPrzepisu(parsed.warstwy);
    } catch (e) {
      // Ignorujemy uszkodzony zapis roboczy
    }
  }

  function zmapujWarstwyZPrzepisu(pozycje) {
    const mapa = new Map();
    stan.warstwy.forEach(function (w) {
      mapa.set((w.zbior + "|" + w.warstwa).toLowerCase(), w);
    });
    const wynik = [];
    const uzyte = new Set();
    (pozycje || []).forEach(function (p) {
      if (wynik.length >= MAKS_WARSTW_KANAPKI) return;
      const klucz = ((p.zbior || "") + "|" + (p.warstwa || "")).toLowerCase();
      if (uzyte.has(klucz)) return;
      const def = mapa.get(klucz);
      if (!def) return;
      uzyte.add(klucz);
      wynik.push(utworzPozycjeKanapki(def, p.krycie, p.tryb));
    });
    return wynik;
  }

  function indeksWKanapce(w) {
    for (let i = 0; i < stan.kanapka.length; i++) {
      if (
        stan.kanapka[i].zbior.toLowerCase() === (w.zbior || "").toLowerCase() &&
        stan.kanapka[i].warstwa === w.warstwa
      ) {
        return i;
      }
    }
    return -1;
  }

  function przelaczWarstweWKanapce(w) {
    const idx = indeksWKanapce(w);
    if (idx >= 0) {
      stan.kanapka.splice(idx, 1);
    } else {
      if (stan.kanapka.length >= MAKS_WARSTW_KANAPKI) {
        pokazStatusMiksera("Kanapka może mieć najwyżej " + MAKS_WARSTW_KANAPKI + " warstw. Usuń jedną przed dodaniem kolejnej.", true);
        return;
      }
      const poz = utworzPozycjeKanapki(w, PELNE_KRYCIE, "Zwykly");
      const rola = rozpoznajRoleWarstwy(poz);
      if (stan.kanapka.length > 0) {
        if (rola === "cieniowanie") {
          poz.tryb = "RzezbaTerenu";
          poz.krycie = 70;
        } else if (rola === "hipsometria") {
          poz.tryb = "Mnozenie";
          poz.krycie = 50;
        }
      }
      if (rola === "podklad" && stan.kanapka.length > 0) {
        // Nowy podkład wsuwamy pod końcowe nakładki, hipsometrię i warstwy cieniowania, tak jak w MapoTero
        let wstaw = stan.kanapka.length;
        while (wstaw > 0 && rozpoznajRoleWarstwy(stan.kanapka[wstaw - 1]) !== "podklad") wstaw--;
        stan.kanapka.splice(wstaw, 0, poz);
      } else {
        stan.kanapka.push(poz);
      }
    }
    poZmianieKanapki();
  }

  function poZmianieKanapki(bezPodgladu) {
    zapiszKanapkeLocalStorage();
    if (czySynchronizowacKanapkeWUrl(stan.kanapkaUrlStart, stan.kanapka.length, czyPolaczonoZProgramem())) {
      zapiszParametryUrl();
    } else if (!czyPolaczonoZProgramem() && stan.kanapka.length === 0) {
      zapiszParametryUrl();
    }
    odswiezZnacznikiKart();
    odswiezPrzyciskModalaKanapki();
    if (ref.odswiezPrzyciskMapyZywejKanapki) ref.odswiezPrzyciskMapyZywejKanapki();
    odswiezDokKanapki();
    if (stan.mikserOtwarty) {
      renderujListeMiksera();
      if (!bezPodgladu) zglosOdswiezeniePodgladuMiksera();
    }
  }

  function wyslijDoMapoTero(w, przycisk) {
    if (!czyPolaczonoZProgramem()) return;
    const poprzedniTekst = przycisk.textContent;
    przycisk.disabled = true;
    przycisk.textContent = "Wysyłanie…";

    const url =
      "http://127.0.0.1:" +
      stan.port +
      "/dodaj?zbior=" +
      encodeURIComponent(w.zbior) +
      "&warstwa=" +
      encodeURIComponent(w.warstwa) +
      "&token=" +
      encodeURIComponent(stan.token);

    fetch(url)
      .then(function (resp) {
        return resp.json().catch(function () {
          return { ok: resp.ok, status: resp.ok ? "dodano" : "blad", komunikat: "" };
        });
      })
      .then(function (wynik) {
        if (wynik.ok) {
          przycisk.classList.add("gw-dodano");
          przycisk.textContent = wynik.status === "juz_wybrana" ? "Już wybrana ✓" : "Dodano ✓";
          if (ref.pasekMapoTero) {
            ref.pasekMapoTero.classList.remove("gw-pasek-blad");
            ref.pasekMapoTero.textContent = wynik.komunikat || "Dodano warstwę do MapoTero.";
          }
        } else {
          przycisk.textContent = "Nie udało się";
          if (ref.pasekMapoTero) {
            ref.pasekMapoTero.classList.add("gw-pasek-blad");
            ref.pasekMapoTero.textContent = wynik.komunikat || "Program MapoTero nie mógł dodać warstwy.";
          }
        }
        setTimeout(function () {
          przycisk.disabled = false;
          przycisk.classList.remove("gw-dodano");
          przycisk.textContent = poprzedniTekst;
        }, 2000);
      })
      .catch(function () {
        przycisk.disabled = false;
        przycisk.textContent = poprzedniTekst;
        if (ref.pasekMapoTero) {
          ref.pasekMapoTero.classList.add("gw-pasek-blad");
          ref.pasekMapoTero.textContent =
            "Brak połączenia z MapoTero — sprawdź, czy program nadal jest otwarty.";
        }
      });
  }

  function pobierzStanZMapoTero(nadpiszKanapkeJesliPusta, wymusNadpisanieKanapki) {
    if (!czyPolaczonoZProgramem() || !maFunkcjeProgramu("stan")) return Promise.resolve(null);
    return fetch("http://127.0.0.1:" + stan.port + "/stan?token=" + encodeURIComponent(stan.token))
      .then(function (r) { return r.json(); })
      .then(function (dane) {
        if (!dane || !dane.ok) return null;
        if (dane.obszar) {
          stan.obszarProgramu = dane.obszar;
          if (Number.isFinite(dane.obszar.lat) && Number.isFinite(dane.obszar.lon) && (dane.obszar.lat !== 0 || dane.obszar.lon !== 0)) {
            stan.podgladLat = dane.obszar.lat;
            stan.podgladLon = dane.obszar.lon;
            stan.mapaCenterLat = dane.obszar.lat;
            stan.mapaCenterLon = dane.obszar.lon;
          }
          if (Array.isArray(dane.obszar.bboxWgs84) && dane.obszar.bboxWgs84.length === 4) {
            stan.mapaZoom = dopasujZoomDoBbox(dane.obszar.bboxWgs84, 356, 258);
          } else if (!dane.obszar.maSiatke) {
            stan.mapaZoom = 6;
          } else if (dane.obszar.piksel > 0) {
            stan.mapaZoom = dane.obszar.piksel <= 1 ? 14 : (dane.obszar.piksel <= 5 ? 12 : 10);
          }
        }
        if (dane.zestaw && Array.isArray(dane.zestaw.warstwy) && dane.zestaw.warstwy.length > 0) {
          if (wymusNadpisanieKanapki || (nadpiszKanapkeJesliPusta && stan.kanapka.length === 0)) {
            stan.kanapka = zmapujWarstwyZPrzepisu(dane.zestaw.warstwy);
            if (dane.zestaw.nazwa) stan.nazwaKanapki = dane.zestaw.nazwa;
            poZmianieKanapki(true);
          }
        }
        if (stan.mikserOtwarty) {
          rysujMinimape();
          zglosOdswiezeniePodgladuMiksera(true);
        }
        return dane;
      })
      .catch(function () { return null; });
  }

  function wyslijKanapkeDoMapoTero(cel, zapiszStyl) {
    if (!czyPolaczonoZProgramem()) return;
    if (stan.kanapka.length === 0) {
      pokazStatusMiksera("Kanapka jest pusta — dodaj przynajmniej jedną warstwę.", true);
      return;
    }

    if (!maFunkcjeProgramu("zestaw")) {
      pokazStatusMiksera("Ta wersja MapoTero nie obsługuje jeszcze wysyłania całej kanapki. Zaktualizuj program lub pobierz plik .mapotero.", true);
      return;
    }

    const przepis = budujPrzepisJson(stan.kanapka, {
      nazwa: stan.nazwaKanapki,
      cel: cel || "okno_glowne",
      zapiszStyl: Boolean(zapiszStyl),
      obszarWgs84: stan.przekazObszarDoMapoTero && stan.zaznaczonyBbox ? stan.zaznaczonyBbox : null
    });

    pokazStatusMiksera("Wysyłanie kanapki do programu MapoTero…", false);
    fetch("http://127.0.0.1:" + stan.port + "/zestaw?token=" + encodeURIComponent(stan.token), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(przepis)
    })
      .then(function (r) {
        return r.json().catch(function () { return { ok: r.ok, komunikat: "" }; });
      })
      .then(function (wynik) {
        if (wynik && wynik.ok) {
          pokazStatusMiksera(wynik.komunikat || "Przekazano kanapkę do MapoTero!", false);
          if (ref.pasekMapoTero) {
            ref.pasekMapoTero.classList.remove("gw-pasek-blad");
            ref.pasekMapoTero.textContent = wynik.komunikat || "Przekazano kanapkę do MapoTero.";
          }
        } else {
          pokazStatusMiksera((wynik && wynik.komunikat) || "Program nie mógł ustawić kanapki.", true);
        }
      })
      .catch(function () {
        pokazStatusMiksera("Brak połączenia z MapoTero — sprawdź, czy program nadal jest otwarty.", true);
      });
  }

  function utworzObrazLubPlaceholder(w, opis, priorytet) {
    const ramka = el("div", "gw-miniatura-ramka" + (w.nakladka ? " gw-nakladka-tlo" : ""));
    const odznaki = el("div", "gw-odznaki");
    odznaki.appendChild(el("span", klasaTypu(w.typ), w.typ || "WMS"));
    if (w.nakladka) {
      odznaki.appendChild(el("span", "gw-odznaka gw-odznaka-nakladka", "Nakładka"));
    }
    const daneZasiegu = utworzDaneOdznakiZasiegu(w.zasieg);
    if (daneZasiegu) {
      const odznakaZasieg = el("span", daneZasiegu.klasa, daneZasiegu.tekst);
      odznakaZasieg.title = daneZasiegu.tytul;
      odznaki.appendChild(odznakaZasieg);
    }
    ramka.appendChild(odznaki);

    const brak = utworzPlaceholder(w.zbior);
    brak.hidden = true;

    if (w.obrazek) {
      const img = document.createElement("img");
      img.src = sciezkaObrazka(w.obrazek);
      img.alt = opis;
      img.decoding = "async";
      img.loading = priorytet ? "eager" : "lazy";
      if (priorytet && "fetchPriority" in img) img.fetchPriority = "high";
      img.addEventListener("error", function () {
        img.hidden = true;
        brak.hidden = false;
      });
      ramka.appendChild(img);
    } else {
      brak.hidden = false;
    }
    ramka.appendChild(brak);
    return ramka;
  }

  function filtrujWarstwy() {
    const fraza = normalizuj(stan.szukaj.trim());
    stan.widoczne = stan.warstwy.filter(function (w) {
      if (stan.grupa !== "WSZYSTKIE" && w.grupa !== stan.grupa) return false;
      if (stan.typ !== "WSZYSTKIE" && (w.typ || "").toUpperCase() !== stan.typ) return false;
      if (stan.rola === "PODKLAD" && w.nakladka) return false;
      if (stan.rola === "NAKLADKA" && !w.nakladka) return false;
      if (fraza) {
        const czesci = [w.nazwa, w.zbior, w.warstwa, w.identyfikator, w.grupa, w.podgrupa, w.zrodlo];
        if (w.zasieg) {
          if (w.zasieg.etykieta) czesci.push(w.zasieg.etykieta);
          if (w.zasieg.kod) czesci.push(w.zasieg.kod);
          if (w.zasieg.typ) czesci.push(w.zasieg.typ);
        }
        const tekst = normalizuj(czesci.join(" "));
        if (!tekst.includes(fraza)) return false;
      }
      return true;
    });
  }

  function policzAktywneFiltry() {
    let n = 0;
    if (stan.grupa !== "WSZYSTKIE") n++;
    if (stan.typ !== "WSZYSTKIE") n++;
    if (stan.rola !== "WSZYSTKIE") n++;
    return n;
  }

  function czyAktywneFiltry() {
    return stan.szukaj.trim() !== "" || policzAktywneFiltry() > 0;
  }

  function odswiezPrzyciskFiltrowMobile() {
    if (!ref.btnFiltryMobile) return;
    const ile = policzAktywneFiltry();
    ref.btnFiltryMobile.textContent = ile > 0 ? "Filtry (" + ile + ")" : "Filtry";
    ref.btnFiltryMobile.classList.toggle("ma-aktywne", ile > 0);
    ref.btnFiltryMobile.classList.toggle("otwarte", stan.filtryMobileOtwarte);
    ref.btnFiltryMobile.setAttribute("aria-expanded", stan.filtryMobileOtwarte ? "true" : "false");
    if (ref.filtryRozwijane) {
      ref.filtryRozwijane.classList.toggle("otwarte", stan.filtryMobileOtwarte);
    }
  }

  function odswiezZnacznikiKarty(karta) {
    const zbior = karta.getAttribute("data-zbior") || "";
    const warstwa = karta.getAttribute("data-warstwa") || "";
    const idx = indeksWKanapce({ zbior: zbior, warstwa: warstwa });
    const btn = karta.querySelector(".gw-btn-kanapka");
    const btnWyslij = karta.querySelector(".gw-btn-dodaj");
    if (idx >= 0) {
      karta.classList.add("gw-karta-w-kanapce");
      if (btn) {
        btn.classList.add("aktywny");
        btn.textContent = "✓ W miksie (#" + (idx + 1) + ")";
        btn.title = "Usuń tę warstwę z kompozycji w Mikserze warstw";
      }
      if (btnWyslij) btnWyslij.hidden = true;
    } else {
      karta.classList.remove("gw-karta-w-kanapce");
      if (btn) {
        btn.classList.remove("aktywny");
        btn.textContent = "☐ Dodaj do miksu";
        btn.title = "Dodaj warstwę do kompozycji w Mikserze warstw (ułożysz tam kolejność, krycie i tryb nakładania)";
      }
      if (btnWyslij) btnWyslij.hidden = false;
    }
  }

  function odswiezZnacznikiKart() {
    if (stan.cacheKartDom.size > 0) {
      stan.cacheKartDom.forEach(function (karta) {
        odswiezZnacznikiKarty(karta);
      });
      return;
    }
    if (!ref.wyniki) return;
    ref.wyniki.querySelectorAll(".gw-karta").forEach(odswiezZnacznikiKarty);
  }

  function pobierzLubUtworzKarteDom(w, indeksPoczatkowy) {
    const idKlucz = w.id || (w.zbior + "__" + w.warstwa);
    let karta = stan.cacheKartDom.get(idKlucz);
    if (!karta) {
      const idxWKanapce = indeksWKanapce(w);
      karta = el("div", "gw-karta" + (idxWKanapce >= 0 ? " gw-karta-w-kanapce" : ""));
      karta.setAttribute("role", "button");
      karta.setAttribute("data-id", idKlucz);
      karta.setAttribute("data-zbior", w.zbior);
      karta.setAttribute("data-warstwa", w.warstwa);
      karta.tabIndex = 0;

      karta.appendChild(utworzObrazLubPlaceholder(w, "Podgląd warstwy: " + w.nazwa, indeksPoczatkowy < 4));

      const tresc = el("div", "gw-tresc-karty");
      tresc.appendChild(el("div", "gw-nazwa-warstwy", w.nazwa));
      const podtytul = [w.zbior, formatujPiksel(w.zalecany_piksel)].join(" · ");
      tresc.appendChild(el("div", "gw-meta-karty", podtytul));

      const akcje = el("div", "gw-akcje-karty");
      const btnKanapka = el(
        "button",
        "gw-btn-kanapka" + (idxWKanapce >= 0 ? " aktywny" : ""),
        idxWKanapce >= 0 ? "✓ W miksie (#" + (idxWKanapce + 1) + ")" : "☐ Dodaj do miksu"
      );
      btnKanapka.type = "button";
      btnKanapka.title = idxWKanapce >= 0
        ? "Usuń tę warstwę z kompozycji w Mikserze warstw"
        : "Dodaj warstwę do kompozycji w Mikserze warstw (ułożysz tam kolejność, krycie i tryb nakładania)";
      akcje.appendChild(btnKanapka);

      const btnMapaZywa = el("button", "gw-btn-mapa-zywa");
      btnMapaZywa.type = "button";
      btnMapaZywa.title = "Przeglądaj pełną warstwę na żywo — przesuwaj i przybliżaj myszką";
      btnMapaZywa.setAttribute("aria-label", "Przeglądaj pełną warstwę na mapie: " + w.nazwa);
      btnMapaZywa.innerHTML =
        '<svg class="gw-ikona-mapa-svg" viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' +
        '<polygon points="2.5 4.5 7.5 2.5 12.5 4.5 17.5 2.5 17.5 15.5 12.5 17.5 7.5 15.5 2.5 17.5 2.5 4.5"></polygon>' +
        '<line x1="7.5" y1="2.5" x2="7.5" y2="15.5"></line>' +
        '<line x1="12.5" y1="4.5" x2="12.5" y2="17.5"></line>' +
        '</svg><span class="gw-btn-mapa-zywa-tekst">Mapa</span>';
      akcje.appendChild(btnMapaZywa);

      if (czyPolaczonoZProgramem()) {
        karta.classList.add("gw-karta-ma-wyslij");
        const btnDodaj = el("button", "gw-btn-dodaj", "Wyślij");
        btnDodaj.type = "button";
        btnDodaj.hidden = idxWKanapce >= 0;
        btnDodaj.title = "Pomiń mikser i dodaj od razu tylko tę pojedynczą warstwę do MapoTero";
        akcje.appendChild(btnDodaj);
      }

      tresc.appendChild(akcje);
      karta.appendChild(tresc);
      stan.cacheKartDom.set(idKlucz, karta);
    }
    karta.setAttribute("data-indeks", String(indeksPoczatkowy));
    return karta;
  }

  function utworzKartySiatki(elementy) {
    const siatka = el("div", "gw-siatka" + (stan.rozmiar === "DUZE" ? " gw-siatka-duza" : ""));
    elementy.forEach(function (pozycja) {
      siatka.appendChild(pobierzLubUtworzKarteDom(pozycja.warstwa, pozycja.indeks));
    });
    return siatka;
  }

  function odswiezChipyGrup() {
    if (!ref.pasekGrup) return;
    const przyciski = ref.pasekGrup.querySelectorAll("button[data-grupa]");
    przyciski.forEach(function (btn) {
      const g = btn.getAttribute("data-grupa");
      const aktywny = g === stan.grupa;
      btn.classList.toggle("aktywny", aktywny);
      btn.setAttribute("aria-pressed", aktywny ? "true" : "false");
    });
  }

  function renderujSiatke() {
    filtrujWarstwy();
    zapiszParametryUrl();

    ref.licznik.textContent =
      "Pokazano " + stan.widoczne.length + " z " + stan.warstwy.length + " warstw";
    ref.btnReset.hidden = !czyAktywneFiltry();
    odswiezPrzyciskFiltrowMobile();
    odswiezChipyGrup();

    ref.wyniki.innerHTML = "";
    if (stan.widoczne.length === 0) {
      ref.wyniki.appendChild(
        el("div", "gw-brak-wynikow", "Brak warstw pasujących do wybranych filtrów.")
      );
      return;
    }

    const grupy = new Map();
    stan.widoczne.forEach(function (w, idx) {
      const klucz = w.grupa || "Pozostałe";
      if (!grupy.has(klucz)) grupy.set(klucz, []);
      grupy.get(klucz).push({ warstwa: w, indeks: idx });
    });

    const frag = document.createDocumentFragment();
    grupy.forEach(function (elementy, nazwaGrupy) {
      const sekcja = el("section", "gw-sekcja-grupy");
      const naglowek = el("div", "gw-naglowek-grupy");
      naglowek.appendChild(el("h2", null, nazwaGrupy));
      naglowek.appendChild(el("span", "gw-liczba-w-grupie", odmienWarstwy(elementy.length)));
      sekcja.appendChild(naglowek);

      const bloki = zgrupujPodgrupyWKolejnosci(elementy);
      bloki.forEach(function (blok) {
        if (blok.nazwa) {
          sekcja.appendChild(el("h3", "gw-podgrupa-tytul", blok.nazwa));
        }
        sekcja.appendChild(utworzKartySiatki(blok.elementy));
      });

      frag.appendChild(sekcja);
    });
    ref.wyniki.appendChild(frag);
  }

  const MAPA_GEOM = {"scale":30.9524,"offX":42.46,"offY":10,"cosLat0":0.61291,"lonMin":11,"latMax":56.4,"paths":{"PL":"M 281.6,161.1 L 283.0,164.9 L 282.7,167.5 L 286.5,173.2 L 288.8,179.0 L 290.9,181.1 L 291.1,181.9 L 288.7,183.8 L 290.0,185.7 L 290.9,189.0 L 290.8,191.7 L 288.6,195.4 L 283.6,196.4 L 270.8,211.2 L 264.5,220.3 L 263.5,222.4 L 265.0,229.9 L 264.5,233.7 L 267.2,236.5 L 266.5,238.4 L 262.1,236.7 L 260.1,236.5 L 251.5,232.6 L 250.5,229.8 L 249.1,228.4 L 244.3,226.3 L 238.8,225.8 L 233.7,226.1 L 232.2,228.5 L 229.7,229.3 L 224.9,226.9 L 220.1,227.1 L 216.3,229.3 L 214.3,233.4 L 211.6,232.2 L 209.4,233.1 L 208.6,232.7 L 209.2,230.7 L 208.9,227.5 L 206.2,226.5 L 202.6,220.5 L 199.0,223.2 L 197.1,226.7 L 193.6,226.8 L 193.1,223.6 L 191.0,223.2 L 190.6,220.1 L 186.5,215.6 L 185.9,211.8 L 181.9,210.3 L 181.0,210.8 L 175.8,207.0 L 174.9,208.1 L 172.9,209.0 L 172.1,208.6 L 169.2,205.0 L 168.2,204.5 L 167.5,203.2 L 169.7,202.1 L 170.2,201.0 L 169.6,198.6 L 166.8,199.9 L 164.2,200.2 L 159.2,196.4 L 154.0,194.9 L 156.1,200.8 L 153.3,202.3 L 150.2,205.1 L 149.4,204.9 L 143.7,196.7 L 141.7,195.9 L 141.3,195.0 L 142.7,193.1 L 144.1,192.6 L 145.3,190.3 L 142.7,187.8 L 137.5,189.2 L 136.3,187.3 L 132.2,185.2 L 125.1,183.0 L 123.6,180.8 L 123.2,178.4 L 118.2,176.7 L 118.0,180.7 L 114.7,181.5 L 117.7,174.2 L 118.7,169.3 L 116.6,162.8 L 113.1,160.9 L 113.1,156.7 L 110.8,151.4 L 112.2,149.1 L 113.6,143.7 L 112.7,142.8 L 112.3,138.5 L 111.1,137.6 L 109.9,135.1 L 111.1,129.8 L 109.1,126.2 L 104.2,122.0 L 101.8,119.0 L 102.0,117.3 L 104.9,114.4 L 106.4,112.0 L 107.2,109.1 L 107.2,106.5 L 104.3,92.7 L 110.4,95.4 L 109.8,93.3 L 110.0,89.8 L 103.4,88.3 L 103.4,85.8 L 106.7,86.6 L 113.0,83.7 L 123.8,80.0 L 140.9,75.3 L 147.9,67.1 L 154.1,65.8 L 161.3,61.7 L 176.9,58.4 L 181.4,58.3 L 189.7,63.1 L 190.4,64.7 L 184.8,61.3 L 183.5,61.2 L 188.0,70.9 L 191.1,72.8 L 193.8,73.5 L 202.0,72.3 L 205.7,70.1 L 217.1,71.3 L 254.3,73.1 L 265.0,73.4 L 266.8,72.0 L 268.1,72.2 L 270.4,73.5 L 270.9,74.9 L 275.5,76.8 L 278.7,79.8 L 279.2,85.6 L 281.5,96.7 L 285.1,106.9 L 286.9,114.4 L 287.2,124.4 L 286.1,125.6 L 277.9,130.2 L 273.4,137.3 L 273.8,138.2 L 281.5,143.0 L 282.5,144.9 L 281.6,149.9 L 282.0,152.1 L 280.4,155.2 L 280.4,158.0 L 281.6,161.1 Z","BALTYK":"M 25.0,0.0 L 340.0,0.0 L 340.0,102.0 L 25.0,102.0 Z","CZ":"M 191.0,223.2 L 186.6,223.8 L 183.1,226.9 L 182.2,228.6 L 178.3,231.1 L 176.9,237.0 L 173.6,239.1 L 170.7,242.5 L 168.2,243.9 L 165.4,244.4 L 159.9,243.4 L 158.9,244.0 L 157.5,245.8 L 155.4,251.5 L 154.1,248.2 L 150.8,247.3 L 147.6,245.4 L 146.4,245.2 L 144.3,247.1 L 138.4,246.6 L 134.0,243.2 L 131.6,243.4 L 124.2,239.9 L 121.4,240.7 L 119.6,239.1 L 118.2,239.0 L 116.9,246.1 L 115.0,246.0 L 114.3,246.9 L 112.8,249.2 L 112.5,251.5 L 108.6,250.6 L 106.3,252.2 L 103.0,252.1 L 100.3,251.4 L 99.2,248.6 L 95.9,246.3 L 90.8,240.3 L 88.8,240.4 L 85.9,236.0 L 83.1,234.1 L 78.8,228.8 L 76.9,228.9 L 74.4,226.2 L 68.8,216.2 L 71.1,211.3 L 70.1,209.5 L 65.4,205.1 L 63.1,198.8 L 64.0,198.5 L 64.7,199.2 L 66.7,202.5 L 70.0,197.3 L 71.8,195.9 L 76.0,194.8 L 79.3,195.5 L 80.7,192.9 L 83.8,192.3 L 84.9,190.2 L 87.5,188.9 L 88.7,189.5 L 91.0,186.3 L 97.4,184.5 L 106.4,180.3 L 104.2,177.1 L 104.7,176.2 L 105.4,176.0 L 109.7,177.3 L 110.7,179.7 L 111.2,179.8 L 111.0,181.6 L 113.1,182.9 L 113.9,182.8 L 114.7,181.5 L 118.0,180.7 L 118.2,176.7 L 123.2,178.4 L 123.6,180.8 L 125.1,183.0 L 132.2,185.2 L 136.3,187.3 L 137.5,189.2 L 142.7,187.8 L 144.1,188.9 L 145.3,190.3 L 144.5,192.1 L 142.7,193.1 L 141.3,195.0 L 141.7,195.9 L 143.7,196.7 L 149.4,204.9 L 150.2,205.1 L 153.3,202.3 L 156.1,200.8 L 154.0,194.9 L 159.2,196.4 L 164.2,200.2 L 166.8,199.9 L 169.6,198.6 L 170.2,201.0 L 169.7,202.1 L 167.5,203.2 L 168.2,204.5 L 169.2,205.0 L 172.1,208.6 L 172.9,209.0 L 174.9,208.1 L 175.8,207.0 L 181.0,210.8 L 181.9,210.3 L 185.9,211.8 L 186.5,215.6 L 190.6,220.1 L 191.0,223.2 Z","SK":"M 261.4,236.8 L 258.5,243.0 L 256.7,248.8 L 253.9,252.4 L 253.3,257.8 L 246.7,259.5 L 245.9,259.3 L 242.9,254.7 L 240.7,252.9 L 233.4,254.3 L 229.6,253.1 L 225.4,253.0 L 222.5,253.7 L 219.5,260.9 L 211.3,265.9 L 206.1,263.1 L 204.9,263.4 L 203.1,266.6 L 199.3,267.7 L 192.6,268.4 L 190.3,270.0 L 189.5,271.9 L 189.8,275.0 L 167.3,275.0 L 162.3,270.3 L 159.1,269.8 L 157.9,268.8 L 153.7,258.0 L 153.7,256.3 L 155.2,252.9 L 156.0,249.0 L 158.9,244.0 L 159.9,243.4 L 165.4,244.4 L 168.2,243.9 L 170.7,242.5 L 173.6,239.1 L 176.9,237.0 L 178.3,231.1 L 182.2,228.6 L 183.1,226.9 L 186.6,223.8 L 191.0,223.2 L 193.1,223.6 L 193.6,226.8 L 197.1,226.7 L 199.0,223.2 L 202.6,220.5 L 206.2,226.5 L 208.9,227.5 L 209.2,230.7 L 208.6,232.7 L 209.4,233.1 L 211.6,232.2 L 214.3,233.4 L 216.3,229.3 L 220.1,227.1 L 224.9,226.9 L 227.0,227.6 L 228.4,228.9 L 231.2,229.2 L 233.7,226.1 L 238.8,225.8 L 244.3,226.3 L 249.1,228.4 L 250.5,229.8 L 251.5,232.6 L 261.4,236.8 Z","DE_REST":"M 25.0,275.0 L 25.0,69.3 L 26.2,69.2 L 27.5,71.6 L 30.3,70.7 L 37.4,74.5 L 42.7,72.6 L 43.7,75.6 L 42.6,78.7 L 38.9,82.0 L 39.7,84.0 L 40.9,84.4 L 44.4,84.0 L 50.0,86.0 L 57.6,79.8 L 63.5,79.1 L 64.6,77.3 L 72.3,69.8 L 80.9,71.6 L 83.2,75.5 L 88.9,79.9 L 94.1,79.5 L 96.0,83.7 L 96.8,88.8 L 99.8,91.5 L 104.3,92.7 L 107.2,106.5 L 107.2,109.1 L 106.4,112.0 L 104.9,114.4 L 102.0,117.3 L 101.8,119.0 L 104.2,122.0 L 109.1,126.2 L 111.1,129.8 L 109.9,135.1 L 111.1,137.6 L 112.3,138.5 L 112.7,142.8 L 113.6,143.7 L 112.2,149.1 L 110.8,151.4 L 113.1,156.7 L 113.1,160.9 L 116.6,162.8 L 118.7,169.3 L 116.8,176.9 L 114.5,182.0 L 113.1,182.9 L 111.0,181.6 L 111.2,179.8 L 110.7,179.7 L 109.7,177.3 L 105.4,176.0 L 104.7,176.2 L 104.2,177.1 L 106.4,180.3 L 97.4,184.5 L 91.0,186.3 L 88.7,189.5 L 87.5,188.9 L 84.9,190.2 L 83.8,192.3 L 80.7,192.9 L 79.3,195.5 L 76.0,194.8 L 71.8,195.9 L 70.0,197.3 L 66.7,202.5 L 64.7,199.2 L 64.0,198.5 L 63.1,198.8 L 65.4,205.1 L 70.1,209.5 L 71.1,211.3 L 68.8,216.2 L 74.4,226.2 L 76.9,228.9 L 78.8,228.8 L 83.1,234.1 L 85.9,236.0 L 88.0,239.7 L 88.8,240.4 L 90.8,240.3 L 95.9,246.3 L 95.3,251.8 L 94.1,253.2 L 93.2,253.8 L 89.6,252.0 L 87.5,258.8 L 78.5,263.7 L 75.9,266.7 L 75.9,267.6 L 79.5,273.4 L 79.5,275.0 Z M 93.9,72.4 L 94.3,74.5 L 93.8,75.6 L 91.7,73.8 L 89.5,73.8 L 88.3,76.6 L 87.3,76.7 L 84.0,74.2 L 83.4,72.0 L 83.8,67.4 L 84.8,66.2 L 85.0,64.5 L 86.8,62.7 L 88.4,62.6 L 89.7,65.2 L 92.9,67.0 L 93.1,67.7 L 91.4,69.9 L 91.8,71.1 L 93.9,72.4 Z M 103.4,85.8 L 103.4,88.3 L 98.0,88.0 L 97.5,86.2 L 97.9,84.4 L 96.1,82.4 L 96.1,80.3 L 103.4,85.8 Z M 47.8,71.3 L 44.9,71.4 L 42.7,69.9 L 43.3,68.3 L 44.1,67.8 L 46.9,68.8 L 47.8,71.3 Z","DE_BB":"M 97.1,99.7 L 97.8,102.2 L 99.4,101.8 L 100.4,102.5 L 101.7,101.6 L 103.9,102.0 L 103.8,103.8 L 101.3,107.1 L 104.3,107.2 L 105.4,105.6 L 107.0,104.9 L 107.8,106.7 L 106.3,109.7 L 106.7,111.0 L 106.2,113.2 L 102.1,116.4 L 102.3,119.0 L 101.7,120.2 L 105.8,122.7 L 108.2,125.8 L 111.5,128.2 L 110.8,129.7 L 111.3,130.7 L 109.7,132.6 L 109.4,133.9 L 110.5,136.6 L 110.2,137.2 L 112.6,138.7 L 112.1,142.4 L 113.4,143.9 L 112.3,149.1 L 110.5,151.2 L 110.7,152.2 L 111.7,152.5 L 111.8,154.5 L 113.1,155.8 L 113.5,157.9 L 112.9,159.0 L 112.4,158.6 L 112.0,160.1 L 111.0,160.3 L 110.2,159.4 L 109.4,160.2 L 106.9,160.5 L 105.9,161.6 L 104.8,160.7 L 102.3,160.3 L 102.4,160.9 L 101.1,161.8 L 101.4,162.3 L 100.3,162.3 L 100.9,163.3 L 99.7,165.6 L 98.8,164.8 L 95.2,165.9 L 92.2,165.7 L 92.0,165.1 L 91.0,165.7 L 90.6,164.6 L 88.4,163.1 L 87.9,164.0 L 86.8,163.5 L 86.2,164.8 L 85.6,164.7 L 85.8,165.2 L 84.8,164.8 L 84.6,163.8 L 84.1,163.9 L 84.7,160.9 L 84.3,159.9 L 83.5,159.8 L 83.6,158.6 L 83.0,158.0 L 82.3,158.4 L 81.6,157.1 L 84.2,155.0 L 83.0,150.9 L 83.5,150.1 L 81.3,150.2 L 81.5,149.3 L 80.1,149.3 L 79.9,148.2 L 77.8,148.3 L 77.7,147.3 L 76.6,147.5 L 74.4,145.9 L 73.4,146.8 L 71.9,146.8 L 70.5,145.2 L 69.7,145.7 L 66.8,143.0 L 65.6,141.1 L 67.2,139.4 L 66.2,138.4 L 67.5,135.6 L 67.0,135.1 L 67.4,133.8 L 66.8,133.4 L 67.9,131.5 L 66.7,131.2 L 66.0,130.1 L 65.3,131.0 L 64.8,130.6 L 65.1,129.8 L 64.3,130.0 L 65.0,128.6 L 64.8,127.0 L 66.1,126.9 L 66.0,125.0 L 65.3,124.2 L 65.6,122.4 L 66.4,121.7 L 66.0,119.7 L 65.2,119.2 L 63.9,119.9 L 63.9,118.8 L 63.6,119.2 L 62.0,118.8 L 61.1,119.2 L 58.5,118.2 L 58.7,116.9 L 56.7,115.7 L 55.6,116.0 L 55.5,115.1 L 54.5,115.0 L 54.6,114.0 L 52.4,113.9 L 51.2,112.8 L 49.1,113.6 L 47.6,111.5 L 50.0,111.9 L 50.0,111.0 L 52.7,111.5 L 53.4,110.2 L 53.2,108.7 L 54.5,107.8 L 55.8,107.8 L 56.4,108.6 L 58.3,108.3 L 57.7,107.5 L 59.0,107.7 L 59.5,106.7 L 60.5,107.0 L 62.0,106.0 L 62.5,103.9 L 63.6,104.7 L 64.5,104.2 L 64.7,104.9 L 65.9,104.3 L 66.5,105.4 L 69.0,106.0 L 69.9,107.6 L 74.2,107.5 L 74.3,108.3 L 75.9,108.4 L 75.5,109.2 L 76.0,109.6 L 77.6,109.2 L 78.2,109.9 L 80.0,109.2 L 79.4,110.0 L 80.1,110.4 L 82.4,108.7 L 82.7,107.9 L 83.9,107.6 L 84.8,108.6 L 85.2,107.4 L 86.1,106.7 L 87.3,106.7 L 88.1,107.7 L 88.7,106.1 L 89.5,106.4 L 89.9,105.2 L 90.4,105.5 L 90.8,102.9 L 92.2,102.6 L 92.5,101.5 L 93.9,100.4 L 95.1,100.7 L 96.1,99.9 L 95.2,99.4 L 95.4,98.0 L 95.9,99.3 L 97.1,99.7 Z","DE_SN":"M 78.1,156.3 L 78.2,156.9 L 78.7,156.6 L 78.6,157.1 L 79.5,157.4 L 80.7,156.5 L 82.3,158.4 L 83.0,158.0 L 83.6,158.6 L 83.5,159.8 L 84.3,159.9 L 84.7,160.9 L 84.1,163.9 L 84.6,163.8 L 84.8,164.8 L 85.8,165.2 L 85.6,164.7 L 86.2,164.8 L 86.8,163.5 L 87.9,164.0 L 88.4,163.1 L 90.6,164.6 L 91.0,165.7 L 92.0,165.1 L 92.2,165.7 L 95.2,165.9 L 98.8,164.8 L 99.7,165.6 L 100.9,163.3 L 100.3,162.3 L 101.4,162.3 L 101.1,161.8 L 102.4,160.9 L 102.3,160.3 L 104.8,160.7 L 105.9,161.6 L 106.9,160.5 L 109.4,160.2 L 110.2,159.4 L 111.0,160.3 L 112.0,160.1 L 112.5,158.6 L 113.4,160.9 L 116.6,161.9 L 117.7,163.1 L 117.7,166.2 L 118.9,167.6 L 119.1,169.7 L 118.4,170.6 L 117.9,174.7 L 116.5,178.6 L 114.9,180.5 L 114.6,182.4 L 112.9,182.5 L 112.9,182.1 L 111.0,181.6 L 111.7,179.2 L 110.0,179.5 L 110.7,177.5 L 108.9,176.6 L 108.9,175.5 L 108.7,176.5 L 107.9,176.2 L 106.9,176.9 L 106.1,176.1 L 105.4,176.4 L 105.0,175.5 L 104.1,178.0 L 107.0,178.9 L 106.4,180.6 L 104.2,180.7 L 103.4,181.9 L 100.5,183.3 L 98.5,183.2 L 98.4,183.8 L 97.4,183.8 L 97.5,185.1 L 96.5,185.9 L 93.5,185.9 L 93.1,185.4 L 90.8,186.0 L 90.4,188.4 L 89.2,189.6 L 87.5,188.2 L 86.6,190.1 L 85.1,189.8 L 84.1,192.6 L 81.0,192.4 L 80.9,194.2 L 80.0,195.3 L 79.2,195.5 L 77.2,193.9 L 76.8,194.7 L 75.9,194.5 L 74.8,195.8 L 73.1,195.1 L 71.2,195.7 L 70.8,197.3 L 69.1,198.2 L 69.2,198.9 L 68.3,199.5 L 67.6,202.5 L 66.8,202.4 L 66.8,201.1 L 65.9,200.3 L 66.2,199.6 L 65.1,199.5 L 65.1,198.1 L 63.7,198.4 L 61.0,197.1 L 61.1,195.9 L 59.4,194.3 L 60.2,193.6 L 60.6,194.0 L 60.9,192.9 L 60.1,191.7 L 59.3,192.0 L 59.1,191.2 L 60.2,190.7 L 60.2,189.8 L 61.8,188.3 L 62.2,190.8 L 63.0,190.7 L 63.1,190.0 L 64.6,190.1 L 64.4,188.5 L 65.3,188.9 L 65.4,188.1 L 66.8,188.3 L 67.8,186.8 L 66.9,186.6 L 66.5,185.7 L 66.9,185.3 L 66.0,185.0 L 66.3,184.1 L 67.2,183.9 L 66.4,182.6 L 68.3,182.4 L 68.8,181.5 L 70.0,181.9 L 70.8,180.3 L 73.8,180.1 L 74.1,179.4 L 73.2,177.1 L 72.7,177.5 L 71.6,177.0 L 71.9,176.3 L 71.3,176.5 L 71.2,175.1 L 70.6,175.1 L 70.3,174.4 L 69.4,174.8 L 68.1,173.9 L 67.1,174.2 L 65.8,173.6 L 66.2,173.1 L 65.4,172.7 L 65.6,171.5 L 65.0,171.4 L 65.5,170.4 L 64.4,167.2 L 65.2,166.9 L 65.3,164.0 L 64.4,162.8 L 65.4,162.1 L 65.2,161.0 L 66.1,159.6 L 69.7,159.1 L 70.0,158.3 L 70.8,158.8 L 72.7,157.8 L 73.7,158.1 L 74.7,156.7 L 76.4,157.2 L 77.4,156.1 L 78.1,156.3 Z","LT":"M 231.4,44.7 L 230.3,44.5 L 232.4,40.9 L 234.3,34.3 L 234.1,38.2 L 232.8,42.5 L 231.4,44.7 Z M 265.7,73.2 L 264.0,69.0 L 264.1,66.9 L 266.8,57.3 L 263.0,54.2 L 261.9,51.5 L 252.5,51.4 L 242.7,47.3 L 239.6,44.8 L 236.6,45.2 L 236.0,42.7 L 236.7,39.2 L 233.3,28.2 L 233.0,20.2 L 244.6,12.6 L 252.7,9.8 L 262.3,10.8 L 267.8,10.1 L 269.5,10.6 L 270.9,12.4 L 272.4,12.1 L 273.8,11.0 L 285.5,12.2 L 291.4,14.2 L 298.1,13.6 L 302.4,10.6 L 305.0,9.7 L 306.2,10.1 L 309.4,16.2 L 320.6,19.1 L 328.6,25.6 L 332.4,30.1 L 334.6,31.5 L 338.3,32.7 L 337.8,36.4 L 335.7,42.7 L 336.4,43.5 L 340.0,43.9 L 340.0,46.3 L 338.4,49.3 L 332.6,49.0 L 331.8,49.5 L 330.3,53.2 L 328.8,54.5 L 324.4,55.8 L 322.9,58.5 L 321.8,62.1 L 321.8,66.8 L 319.8,70.0 L 318.4,74.0 L 318.6,74.7 L 321.4,75.2 L 322.2,76.2 L 322.3,79.4 L 318.9,80.0 L 317.7,79.3 L 318.1,77.6 L 316.8,75.2 L 315.1,76.5 L 313.4,76.5 L 311.5,77.7 L 308.9,80.2 L 305.6,79.8 L 304.7,80.6 L 303.7,85.1 L 300.9,84.9 L 295.1,87.6 L 292.7,85.8 L 284.0,87.0 L 280.7,86.8 L 279.3,86.1 L 278.7,79.8 L 277.1,78.1 L 273.3,75.6 L 270.9,74.9 L 270.4,73.5 L 268.1,72.2 L 266.8,72.0 L 265.7,73.2 Z","BY":"M 340.0,152.9 L 335.6,152.0 L 334.5,151.0 L 323.0,148.5 L 313.1,148.1 L 298.5,149.8 L 295.9,150.3 L 294.4,153.2 L 288.7,158.8 L 285.1,157.4 L 282.4,157.7 L 281.7,158.2 L 281.6,161.1 L 280.4,158.0 L 280.4,155.2 L 282.0,152.1 L 281.6,149.9 L 282.5,144.9 L 281.5,143.0 L 273.8,138.2 L 273.4,137.3 L 277.9,130.2 L 286.1,125.6 L 287.2,124.4 L 287.5,122.3 L 286.4,111.8 L 281.5,96.7 L 279.3,86.1 L 284.0,87.0 L 292.7,85.8 L 295.1,87.6 L 300.9,84.9 L 303.7,85.1 L 304.7,80.6 L 305.6,79.8 L 308.9,80.2 L 311.5,77.7 L 313.4,76.5 L 315.1,76.5 L 316.8,75.2 L 318.1,77.6 L 317.7,79.3 L 318.9,80.0 L 322.3,79.4 L 322.2,76.2 L 321.4,75.2 L 318.6,74.7 L 318.4,74.0 L 319.8,70.0 L 321.8,66.8 L 321.8,62.1 L 322.9,58.5 L 324.4,55.8 L 328.8,54.5 L 330.3,53.2 L 331.8,49.5 L 332.6,49.0 L 338.4,49.3 L 340.0,46.3 L 340.0,43.9 L 336.4,43.5 L 335.7,42.7 L 337.8,36.4 L 338.3,32.7 L 340.0,32.1 Z","UA":"M 340.0,260.3 L 338.8,262.0 L 332.8,263.7 L 332.3,266.5 L 330.1,270.2 L 316.9,272.8 L 312.3,275.0 L 302.6,275.0 L 300.1,272.1 L 298.3,271.6 L 292.5,272.9 L 290.2,271.7 L 289.1,272.0 L 282.8,270.2 L 277.9,270.3 L 274.0,267.4 L 272.8,267.3 L 271.2,269.8 L 267.8,271.6 L 267.4,269.1 L 265.7,266.6 L 264.0,266.8 L 262.2,265.9 L 261.0,263.6 L 257.8,262.1 L 256.0,257.4 L 253.6,257.5 L 253.9,252.4 L 256.7,248.8 L 258.5,243.0 L 261.4,236.8 L 266.5,238.4 L 267.3,237.1 L 264.5,233.7 L 265.0,229.9 L 263.5,222.4 L 264.5,220.3 L 270.8,211.2 L 283.6,196.4 L 288.6,195.4 L 290.8,191.7 L 290.9,189.0 L 290.0,185.7 L 288.7,183.8 L 291.1,181.9 L 290.9,181.1 L 288.8,179.0 L 286.5,173.2 L 282.7,167.5 L 283.0,164.9 L 281.6,161.1 L 281.7,158.2 L 283.5,157.3 L 285.1,157.4 L 288.2,159.0 L 291.5,156.6 L 295.9,150.3 L 305.5,149.3 L 309.3,148.3 L 325.6,148.9 L 340.0,152.9 Z","RU":"M 231.4,44.7 L 224.5,53.9 L 230.0,56.1 L 232.1,56.3 L 235.8,55.3 L 236.6,45.2 L 239.6,44.8 L 242.7,47.3 L 252.5,51.4 L 261.9,51.5 L 263.0,54.2 L 266.8,57.3 L 264.1,66.9 L 264.0,69.0 L 265.7,73.2 L 217.1,71.3 L 205.7,70.1 L 208.6,67.4 L 210.5,64.7 L 212.1,61.1 L 212.7,55.8 L 215.2,54.7 L 220.7,54.8 L 223.1,53.5 L 230.3,44.5 L 231.4,44.7 Z","SE":"M 147.3,13.4 L 146.4,14.9 L 145.5,14.8 L 144.9,12.8 L 145.1,4.8 L 147.2,0.0 L 151.3,0.0 L 147.3,13.4 Z M 144.1,0.0 L 141.4,4.1 L 137.3,15.5 L 135.8,17.2 L 134.0,18.5 L 130.2,16.6 L 124.5,17.7 L 119.3,17.1 L 114.2,17.4 L 112.9,18.2 L 113.7,21.4 L 111.8,21.8 L 110.0,20.9 L 107.0,23.1 L 103.5,27.6 L 103.2,30.8 L 105.9,37.0 L 102.7,41.1 L 95.7,40.1 L 86.5,42.6 L 78.2,40.6 L 79.3,38.4 L 79.9,30.2 L 70.4,13.4 L 74.8,15.1 L 76.6,14.2 L 73.9,8.7 L 77.7,8.4 L 78.9,6.4 L 78.2,3.3 L 75.0,1.9 L 74.0,0.0 Z","DK":"M 72.2,29.0 L 71.8,33.0 L 67.5,35.1 L 66.0,36.7 L 65.5,38.9 L 66.7,40.5 L 68.7,41.4 L 69.3,44.5 L 67.5,46.0 L 63.1,47.5 L 62.4,59.0 L 58.8,60.4 L 56.5,56.0 L 54.9,47.5 L 51.5,46.8 L 47.9,47.0 L 45.7,43.2 L 46.1,38.9 L 44.9,36.8 L 44.8,34.7 L 42.6,33.4 L 42.1,31.0 L 48.6,30.0 L 51.3,26.1 L 51.5,24.1 L 54.4,23.7 L 55.7,25.2 L 55.6,30.8 L 58.0,31.7 L 60.0,27.7 L 60.2,25.6 L 58.9,23.4 L 65.6,18.7 L 67.6,18.6 L 72.4,20.4 L 73.0,21.4 L 71.4,24.9 L 72.2,29.0 Z M 25.0,0.0 L 29.0,0.0 L 28.9,3.2 L 30.8,5.2 L 32.8,6.3 L 39.5,6.2 L 41.1,8.7 L 39.7,13.2 L 37.8,14.9 L 35.3,16.1 L 33.7,16.2 L 31.6,13.8 L 30.6,14.6 L 29.5,15.8 L 27.0,26.6 L 26.5,26.9 L 25.0,26.3 Z M 35.7,34.5 L 39.0,43.4 L 38.4,45.0 L 38.8,47.0 L 38.4,49.2 L 35.3,51.7 L 31.9,51.8 L 25.0,49.1 L 25.0,36.1 L 28.9,34.4 L 31.5,36.0 L 33.1,36.1 L 35.7,34.5 Z M 49.3,56.7 L 52.7,58.6 L 54.9,58.5 L 56.5,59.3 L 57.0,63.3 L 51.1,64.8 L 43.1,60.4 L 43.6,55.2 L 47.4,54.8 L 49.3,56.7 Z M 37.4,61.0 L 36.6,61.2 L 35.3,57.9 L 39.7,51.7 L 41.0,48.4 L 41.5,48.5 L 37.4,61.0 Z M 71.9,54.4 L 71.1,54.9 L 68.2,54.5 L 64.9,56.7 L 63.7,56.0 L 64.5,54.1 L 66.3,52.7 L 66.6,51.3 L 67.3,52.1 L 70.3,52.8 L 71.9,54.4 Z M 74.1,34.9 L 71.9,36.1 L 71.3,34.3 L 72.8,32.3 L 74.1,34.9 Z M 32.7,58.1 L 31.4,58.4 L 29.9,57.7 L 27.3,54.5 L 33.1,57.6 L 32.7,58.1 Z M 35.0,29.1 L 34.7,29.7 L 33.5,29.1 L 33.8,25.3 L 33.3,23.7 L 33.9,22.6 L 36.0,26.2 L 35.0,29.1 Z M 120.0,52.7 L 119.3,53.2 L 116.2,52.3 L 112.4,50.2 L 112.9,46.0 L 113.9,44.1 L 120.9,48.9 L 120.9,50.6 L 120.0,52.7 Z","WISLA":"M 190.6,210.4 L 193.0,210.2 M 191.9,219.1 L 190.2,213.7 L 189.9,211.6 L 190.6,210.4 M 193.0,210.2 L 195.5,209.6 L 198.0,206.8 L 200.8,206.7 L 205.4,208.1 L 210.4,207.9 L 223.1,203.8 L 225.4,202.3 L 227.2,200.0 L 230.0,198.6 L 233.7,198.0 L 237.7,196.2 L 241.8,193.1 L 244.9,190.0 L 247.0,186.8 L 247.8,181.9 L 247.0,171.3 L 247.4,169.7 L 249.9,166.8 L 250.4,165.2 L 249.9,163.4 L 247.9,161.6 L 247.8,160.4 L 246.1,158.9 L 242.7,157.1 L 240.7,155.3 L 240.3,153.5 L 236.7,148.7 L 237.2,147.9 L 237.1,146.4 L 236.4,144.1 L 231.7,136.8 L 229.2,134.3 L 227.1,133.3 L 223.1,133.2 L 217.4,134.1 L 212.5,133.2 L 206.4,129.2 L 198.1,126.3 L 193.5,122.7 L 189.8,117.5 L 185.5,114.1 L 180.5,112.5 L 179.0,109.9 L 181.2,106.2 L 184.0,103.4 L 187.5,101.5 L 189.3,99.2 L 190.0,94.4 L 191.1,93.1 L 191.8,91.2 L 191.8,85.9 L 191.2,83.0 L 191.4,80.3 L 192.6,78.0 L 193.8,73.5","ODRA":"M 168.0,216.2 L 172.4,218.8 L 174.2,219.3 L 177.9,216.5 L 181.1,211.6 L 181.3,208.9 L 180.0,206.4 L 179.6,203.8 L 180.0,201.3 L 178.8,198.2 L 175.9,194.4 L 174.5,191.6 L 174.1,187.8 L 173.0,185.8 L 170.7,183.9 L 164.8,180.8 L 163.1,179.4 L 161.4,176.4 L 160.0,175.0 L 156.6,173.1 L 153.8,170.1 L 151.3,169.3 L 148.2,169.8 L 146.3,169.6 L 145.7,167.4 L 146.2,166.2 L 146.1,161.1 L 145.0,158.7 L 143.2,156.9 L 141.5,156.2 L 140.1,156.4 L 134.4,154.1 L 132.9,152.0 L 133.3,149.5 L 132.7,147.4 L 131.3,145.9 L 126.4,144.8 L 113.8,143.8 L 112.7,142.8 L 112.8,139.8 L 112.3,138.5 L 110.3,136.5 L 109.9,135.1 L 111.1,129.8 L 109.1,126.2 L 104.2,122.0 L 101.8,119.0 L 102.0,117.3 L 103.0,115.8 L 104.9,114.4 L 106.4,112.0 L 107.8,106.7 L 110.4,101.5 L 111.1,99.0 L 110.4,95.4"},"miasta":[{"n":"Warszawa","x":232.4,"y":139.1},{"n":"Kraków","x":212,"y":206.2},{"n":"Gdańsk","x":187.5,"y":73.4},{"n":"Wrocław","x":157,"y":173.8},{"n":"Poznań","x":154.9,"y":133.6}],"miastaTrueOrtho":[{"n":"Warszawa","x":232.4,"y":139.1},{"n":"Kraków","x":212,"y":206.2},{"n":"Trójmiasto","x":187.5,"y":73.4},{"n":"Wrocław","x":157,"y":173.8},{"n":"Poznań","x":154.9,"y":133.6},{"n":"Łódź","x":202.9,"y":153.6},{"n":"GOP / Katowice","x":194.7,"y":199.9}]};

  function geoDoSvg(lon, lat) {
    return {
      x: MAPA_GEOM.offX + (lon - MAPA_GEOM.lonMin) * MAPA_GEOM.cosLat0 * MAPA_GEOM.scale,
      y: MAPA_GEOM.offY + (MAPA_GEOM.latMax - lat) * MAPA_GEOM.scale
    };
  }

  function dekodujMaskeHex(maskaHex) {
    const geoKomorki = dekodujKomorkiGeoMaski(maskaHex);
    if (!geoKomorki) return null;
    const komorki = [];
    for (let i = 0; i < geoKomorki.length; i++) {
      const k = geoKomorki[i];
      const p1 = geoDoSvg(k.lon1, k.latTop);
      const p2 = geoDoSvg(k.lon2, k.latBot);
      komorki.push({
        x: Math.min(p1.x, p2.x),
        y: Math.min(p1.y, p2.y),
        w: Math.abs(p2.x - p1.x) + 0.35,
        h: Math.abs(p2.y - p1.y) + 0.35
      });
    }
    return komorki;
  }

  function opisZasieguDlaTabeli(w) {
    const z = w.zasieg || { typ: "kraj", etykieta: "Cała Polska" };
    if (z.typ === "kraj") return "Cała Polska (zasięg ogólnokrajowy 100%)";
    if (z.typ === "zagranica") return z.etykieta || "Zasięg zagraniczny";
    if (z.typ === "morski") return z.etykieta || "Morze Bałtyckie";
    if (z.typ === "globalny") return "Globalny (cały świat)";
    if (z.typ === "czesciowy") {
      let tekst = z.etykieta || "Zasięg częściowy";
      if (z.procent_pl) tekst += " · Pokrycie Polski: ok. " + z.procent_pl + "%";
      return tekst;
    }
    if (z.typ === "regionalny") {
      let tekst = z.etykieta || "Zasięg regionalny";
      if (z.procent_pl) tekst += " · Obszar w Polsce: ok. " + z.procent_pl + "%";
      if (z.bbox && Array.isArray(z.bbox) && z.bbox.length === 4) {
        tekst += " · BBOX: [" + z.bbox.join(", ") + "]";
      }
      return tekst;
    }
    return z.etykieta || "Cała Polska";
  }

  function utworzWidokZasieguSvg(w) {
    const z = w.zasieg || { typ: "kraj", etykieta: "Cała Polska" };
    const typ = z.typ || "kraj";
    const kod = z.kod || "";
    const komorki = z.maska_hex ? dekodujMaskeHex(z.maska_hex) : null;
    const maKomorki = komorki && komorki.length > 0;

    const wrap = el("div", "gw-widok-zasiegu-kontener");

    let klasaPL = "gw-mapa-kraj gw-mapa-polska";
    if (typ === "kraj" && !maKomorki) klasaPL += " gw-mapa-aktywny";
    else if (typ === "regionalny" || typ === "czesciowy" || maKomorki) klasaPL += " gw-mapa-baza-regionalna";

    let klasaBaltyk = "gw-mapa-akwen gw-mapa-baltyk";
    if (typ === "morski") klasaBaltyk += " gw-mapa-aktywny-morze";

    let klasaCZ = "gw-mapa-kraj gw-mapa-sasiad";
    if (typ === "zagranica" && kod === "CZ") klasaCZ += " gw-mapa-aktywny-zagranica";

    let klasaSK = "gw-mapa-kraj gw-mapa-sasiad";
    if (typ === "zagranica" && kod === "SK") klasaSK += " gw-mapa-aktywny-zagranica";

    let klasaLT = "gw-mapa-kraj gw-mapa-sasiad";
    if (typ === "zagranica" && kod === "LT") klasaLT += " gw-mapa-aktywny-zagranica";

    let klasaDE_BB = "gw-mapa-kraj gw-mapa-sasiad";
    let klasaDE_SN = "gw-mapa-kraj gw-mapa-sasiad";
    let klasaDE_REST = "gw-mapa-kraj gw-mapa-sasiad";
    if (typ === "zagranica") {
      if (kod === "DE-BB") klasaDE_BB += " gw-mapa-aktywny-zagranica";
      else if (kod === "DE-SN") klasaDE_SN += " gw-mapa-aktywny-zagranica";
      else if (kod === "DE") {
        klasaDE_BB += " gw-mapa-aktywny-zagranica";
        klasaDE_SN += " gw-mapa-aktywny-zagranica";
        klasaDE_REST += " gw-mapa-aktywny-zagranica";
      }
    }

    let svgHtml = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="25 0 315 275" class="gw-zasieg-svg" role="img" aria-label="Mapa zasięgu warstwy">';
    svgHtml += '<defs>';
    svgHtml += '<clipPath id="gw-clip-polska">';
    svgHtml += '<path d="' + MAPA_GEOM.paths.PL + '" />';
    svgHtml += '</clipPath>';
    svgHtml += '</defs>';

    svgHtml += '<path d="' + MAPA_GEOM.paths.BALTYK + '" class="' + klasaBaltyk + '" />';
    if (MAPA_GEOM.paths.SE) svgHtml += '<path d="' + MAPA_GEOM.paths.SE + '" class="gw-mapa-kraj gw-mapa-sasiad" />';
    if (MAPA_GEOM.paths.DK) svgHtml += '<path d="' + MAPA_GEOM.paths.DK + '" class="gw-mapa-kraj gw-mapa-sasiad" />';
    if (MAPA_GEOM.paths.DE_REST) svgHtml += '<path d="' + MAPA_GEOM.paths.DE_REST + '" class="' + klasaDE_REST + '" />';
    if (MAPA_GEOM.paths.DE_BB) svgHtml += '<path d="' + MAPA_GEOM.paths.DE_BB + '" class="' + klasaDE_BB + '" />';
    if (MAPA_GEOM.paths.DE_SN) svgHtml += '<path d="' + MAPA_GEOM.paths.DE_SN + '" class="' + klasaDE_SN + '" />';
    svgHtml += '<path d="' + MAPA_GEOM.paths.CZ + '" class="' + klasaCZ + '" />';
    svgHtml += '<path d="' + MAPA_GEOM.paths.SK + '" class="' + klasaSK + '" />';
    svgHtml += '<path d="' + MAPA_GEOM.paths.LT + '" class="' + klasaLT + '" />';
    if (MAPA_GEOM.paths.BY) svgHtml += '<path d="' + MAPA_GEOM.paths.BY + '" class="gw-mapa-kraj gw-mapa-sasiad" />';
    if (MAPA_GEOM.paths.UA) svgHtml += '<path d="' + MAPA_GEOM.paths.UA + '" class="gw-mapa-kraj gw-mapa-sasiad" />';
    if (MAPA_GEOM.paths.RU) svgHtml += '<path d="' + MAPA_GEOM.paths.RU + '" class="gw-mapa-kraj gw-mapa-sasiad" />';
    svgHtml += '<path d="' + MAPA_GEOM.paths.PL + '" class="' + klasaPL + '" />';

    if (maKomorki) {
      const uzyjClip = z.clip_polska !== false;
      svgHtml += '<g class="gw-mapa-komorki-grupa"' + (uzyjClip ? ' clip-path="url(#gw-clip-polska)"' : '') + '>';
      komorki.forEach(function (k) {
        svgHtml += '<rect x="' + k.x.toFixed(1) + '" y="' + k.y.toFixed(1) + '" width="' + k.w.toFixed(1) + '" height="' + k.h.toFixed(1) + '" class="gw-mapa-komorka" />';
      });
      svgHtml += '</g>';
      svgHtml += '<path d="' + MAPA_GEOM.paths.PL + '" fill="none" stroke="#475569" stroke-width="1.2" />';
    }

    svgHtml += '<path d="' + MAPA_GEOM.paths.WISLA + '" class="gw-mapa-rzeka" fill="none" />';
    svgHtml += '<path d="' + MAPA_GEOM.paths.ODRA + '" class="gw-mapa-rzeka" fill="none" />';
    svgHtml += '<text x="180" y="45" class="gw-etykieta-kraju gw-etykieta-baltyk" text-anchor="middle">BA\u0141TYK</text>';
    svgHtml += '<text x="48" y="142" class="gw-etykieta-kraju" text-anchor="middle">NIEMCY</text>';
    svgHtml += '<text x="125" y="220" class="gw-etykieta-kraju" text-anchor="middle">CZECHY</text>';
    svgHtml += '<text x="210" y="250" class="gw-etykieta-kraju" text-anchor="middle">S\u0141OWACJA</text>';
    svgHtml += '<text x="285" y="42" class="gw-etykieta-kraju" text-anchor="middle">LITWA</text>';
    svgHtml += '<text x="198" y="158" class="gw-etykieta-kraju gw-etykieta-polska" text-anchor="middle">POLSKA</text>';

    if (typ !== "globalny") {
      MAPA_GEOM.miasta.forEach(function (m) {
        svgHtml += '<g class="gw-mapa-miasto" transform="translate(' + m.x.toFixed(1) + ',' + m.y.toFixed(1) + ')">';
        svgHtml += '<circle r="2.2" class="gw-miasto-kropka" />';
        svgHtml += '<text dx="4" dy="3" class="gw-miasto-nazwa">' + m.n + '</text>';
        svgHtml += '</g>';
      });
    }

    if ((typ === "regionalny" || typ === "morski") && !maKomorki) {
      if (z.bbox && Array.isArray(z.bbox) && z.bbox.length === 4) {
        const p1 = geoDoSvg(z.bbox[0], z.bbox[3]);
        const p2 = geoDoSvg(z.bbox[2], z.bbox[1]);
        const x = Math.min(p1.x, p2.x);
        const y = Math.min(p1.y, p2.y);
        const wRect = Math.max(Math.abs(p2.x - p1.x), 6);
        const hRect = Math.max(Math.abs(p2.y - p1.y), 6);
        svgHtml += '<rect x="' + x.toFixed(1) + '" y="' + y.toFixed(1) + '" width="' + wRect.toFixed(1) + '" height="' + hRect.toFixed(1) + '" class="gw-mapa-bbox" rx="3" ry="3">';
        svgHtml += '<title>' + escapeHtml(z.etykieta || "Obszar warstwy") + '</title>';
        svgHtml += '</rect>';
      } else if (typ === "regionalny" && ((w.zbior && w.zbior.indexOf("TrueOrtho") >= 0) || (w.warstwa && w.warstwa.indexOf("PrawdziwaOrtofotomapa") >= 0))) {
        MAPA_GEOM.miastaTrueOrtho.forEach(function (m) {
          svgHtml += '<g class="gw-mapa-punkt-trueortho" transform="translate(' + m.x.toFixed(1) + ',' + m.y.toFixed(1) + ')">';
          svgHtml += '<circle r="6" class="gw-punkt-pierscien" />';
          svgHtml += '<circle r="3" class="gw-punkt-kropka" />';
          svgHtml += '<text y="-8" text-anchor="middle" class="gw-punkt-etykieta">' + m.n + '</text>';
          svgHtml += '</g>';
        });
      }
    }

    if (typ === "globalny") {
      svgHtml += '<rect x="25" y="0" width="315" height="275" class="gw-mapa-nakladka-globalna" />';
      svgHtml += '<g class="gw-mapa-globus" transform="translate(182, 137)">';
      svgHtml += '<circle r="46" class="gw-globus-tlo" />';
      svgHtml += '<ellipse rx="46" ry="23" class="gw-globus-siatka" fill="none" />';
      svgHtml += '<ellipse rx="23" ry="46" class="gw-globus-siatka" fill="none" />';
      svgHtml += '<line x1="-46" y1="0" x2="46" y2="0" class="gw-globus-siatka" />';
      svgHtml += '<line x1="0" y1="-46" x2="0" y2="46" class="gw-globus-siatka" />';
      svgHtml += '<text y="4" text-anchor="middle" class="gw-globus-napis">CAŁY ŚWIAT</text>';
      svgHtml += '</g>';
    }

    svgHtml += '</svg>';
    wrap.innerHTML = svgHtml;

    const info = el("div", "gw-zasieg-info-karta");
    const ikona = typ === "morski" ? "🌊" : (typ === "zagranica" ? "🌐" : (typ === "czesciowy" ? "📊" : (typ === "regionalny" ? "📍" : (typ === "globalny" ? "🌍" : "🇵🇱"))));

    const infoTytul = el("div", "gw-zasieg-info-tytul");
    infoTytul.appendChild(el("span", "gw-zasieg-info-ikona", ikona));
    infoTytul.appendChild(el("strong", null, z.etykieta || "Cała Polska"));
    info.appendChild(infoTytul);

    if (z.procent_pl !== undefined) {
      const badgePkt = el("div", "gw-zasieg-procent-wiersz");
      const klasaBadge = z.procent_pl >= 85 ? "gw-zasieg-procent-pelne" : (z.procent_pl >= 30 ? "gw-zasieg-procent-czesciowe" : "gw-zasieg-procent-regionalne");
      const badge = el("span", "gw-zasieg-procent-odznaka " + klasaBadge, "Rzeczywiste pokrycie Polski: ok. " + z.procent_pl + "%");
      badgePkt.appendChild(badge);
      info.appendChild(badgePkt);
    }

    let opisSzczegolowy = z.opis || "";
    if (!opisSzczegolowy) {
      if (typ === "kraj") {
        opisSzczegolowy = "Warstwa obejmuje obszar całej Polski (pokrycie ogólnokrajowe 100%).";
      } else if (typ === "zagranica") {
        opisSzczegolowy = "Urzędowa warstwa zagraniczna (" + (z.kod || "sąsiedzi") + "). Przydatna przy planowaniu tras i pobieraniu map pogranicza.";
      } else if (typ === "morski") {
        opisSzczegolowy = "Polskie obszary morskie, wyłączna strefa ekonomiczna (WZE) lub międzynarodowe dane batymetryczne Bałtyku.";
      } else if (typ === "czesciowy") {
        opisSzczegolowy = "Pokrycie częściowe — mapa dostępna dla wydanych arkuszy.";
      } else if (typ === "regionalny") {
        opisSzczegolowy = z.bbox
          ? "Zasięg regionalny ograniczony do wybranego obszaru historycznego lub geograficznego."
          : "Zasięg regionalny obejmujący wybrane duże miasta i aglomeracje.";
      } else if (typ === "globalny") {
        opisSzczegolowy = "Warstwa o zasięgu globalnym (pokrycie całego świata z serwerów otwartych / międzynarodowych).";
      }
    }
    info.appendChild(el("div", "gw-zasieg-info-opis", opisSzczegolowy));
    wrap.appendChild(info);
    return wrap;
  }

  function odswiezPrzyciskModalaKanapki() {
    if (!ref.modalKanapka || stan.indeksModala < 0 || stan.indeksModala >= stan.widoczne.length) return;
    const w = stan.widoczne[stan.indeksModala];
    const idx = indeksWKanapce(w);
    const wMiksie = idx >= 0;
    const tekstBtn = wMiksie ? "✓ W miksie (#" + (idx + 1) + ")" : "☐ Dodaj do miksu";
    const tytulBtn = wMiksie
      ? "Usuń tę warstwę z kompozycji w Mikserze warstw"
      : "Dodaj warstwę do kompozycji w Mikserze warstw";

    [ref.modalKanapka, ref.modalMobileKanapka].forEach(function (btn) {
      if (!btn) return;
      btn.classList.toggle("aktywny", wMiksie);
      btn.textContent = tekstBtn;
      btn.title = tytulBtn;
    });
    if (ref.modalDodaj) ref.modalDodaj.hidden = wMiksie;
    if (ref.modalMobileDodaj) ref.modalMobileDodaj.hidden = wMiksie;
    if (ref.modalOtworzMikser) {
      ref.modalOtworzMikser.hidden = stan.kanapka.length === 0;
      ref.modalOtworzMikser.textContent = "🧩 Mikser (" + stan.kanapka.length + ")";
    }
  }

  function otworzModal(indeks, bezHistorii) {
    if (indeks < 0 || indeks >= stan.widoczne.length) return;
    const bylZamkniety = stan.indeksModala < 0;
    if (bylZamkniety && document.activeElement && document.activeElement !== document.body) {
      stan.ostatniFocusPrzedModalem = document.activeElement;
    }
    stan.indeksModala = indeks;
    const w = stan.widoczne[indeks];

    if (ref.modalCialo) ref.modalCialo.scrollTop = 0;
    if (ref.modalObrazKol) ref.modalObrazKol.scrollTop = 0;
    if (ref.modalInfoKol) ref.modalInfoKol.scrollTop = 0;
    if (stan.timerKopiujUsluge) {
      clearTimeout(stan.timerKopiujUsluge);
      stan.timerKopiujUsluge = 0;
    }

    ref.modalPanelProbka.innerHTML = "";
    if (w.nakladka) {
      ref.modalPanelProbka.classList.add("gw-nakladka-tlo");
    } else {
      ref.modalPanelProbka.classList.remove("gw-nakladka-tlo");
    }

    const brak = utworzPlaceholder(w.zbior);
    brak.hidden = true;
    if (w.obrazek) {
      const srcObrazka = sciezkaObrazka(w.obrazek);
      const img = document.createElement("img");
      img.src = srcObrazka;
      img.alt = "Powiększony podgląd warstwy: " + w.nazwa;
      img.decoding = "async";
      img.title = "Kliknij, aby powiększyć próbkę na cały ekran";

      const btnPowieksz = el("button", "gw-btn-powieksz-probke", "🔍 Powiększ próbkę");
      btnPowieksz.type = "button";
      const otworzZoomProbki = function () {
        if (ref.otworzZoomProbki) ref.otworzZoomProbki(srcObrazka, w.nazwa);
      };
      img.addEventListener("click", otworzZoomProbki);
      btnPowieksz.addEventListener("click", otworzZoomProbki);

      img.addEventListener("error", function () {
        img.hidden = true;
        btnPowieksz.hidden = true;
        brak.hidden = false;
      });
      ref.modalPanelProbka.appendChild(img);
      ref.modalPanelProbka.appendChild(btnPowieksz);
    } else {
      brak.hidden = false;
    }
    ref.modalPanelProbka.appendChild(brak);

    ref.modalPanelZasieg.innerHTML = "";
    ref.modalPanelZasieg.appendChild(utworzWidokZasieguSvg(w));

    if (ref.przelaczWidokModala) {
      ref.przelaczWidokModala(stan.widokModala || "probka");
    }

    ref.modalTytul.textContent = w.nazwa;
    if (ref.modalMobileTytul) ref.modalMobileTytul.textContent = w.nazwa;
    if (ref.modalMobileLicznik) {
      ref.modalMobileLicznik.textContent = formatujLicznikPozycjiModala(indeks, stan.widoczne.length);
    }
    const sciezkaCzesci = ["Wybierz mapy", w.grupa];
    if (w.podgrupa) sciezkaCzesci.push(w.podgrupa);
    sciezkaCzesci.push(w.nazwa);
    ref.modalSciezka.textContent = sciezkaCzesci.join(" › ");

    ref.modalTabela.innerHTML = "";
    const wiersze = [
      ["Plik zbioru", w.zbior + ".txt"],
      ["Nazwa warstwy", w.warstwa],
      ["Identyfikator", w.identyfikator || "—"],
      ["Typ usługi", (w.typ || "WMS") + (w.nakladka ? " (nakładka przezroczysta)" : " (podkład)")],
      ["Zalecany piksel", formatujPiksel(w.zalecany_piksel)],
      ["Zasięg przestrzenny", opisZasieguDlaTabeli(w), true],
      ["Źródło", w.zrodlo || "—"],
      ["Miejsce próbki", w.miejsce_probki || "—"]
    ];

    wiersze.forEach(function (para) {
      const tr = document.createElement("tr");
      tr.appendChild(el("th", null, para[0]));
      const td = el("td");
      if (para[2]) {
        const spanTekst = el("span", null, para[1]);
        const btnPokaz = el("button", "gw-link-pokaz-zasieg", "Pokaż na mapie ↗");
        btnPokaz.type = "button";
        btnPokaz.title = "Przełącz widok na mapę zasięgu przestrzennego";
        btnPokaz.addEventListener("click", function () {
          if (ref.przelaczWidokModala) ref.przelaczWidokModala("zasieg");
        });
        td.appendChild(spanTekst);
        td.appendChild(document.createTextNode(" "));
        td.appendChild(btnPokaz);
      } else {
        td.textContent = para[1] || "—";
      }
      tr.appendChild(td);
      ref.modalTabela.appendChild(tr);
    });

    if (ref.modalUsluga) {
      ref.modalUsluga.open = false;
      const adresUslugi = bezpiecznyAdresHttp(w.adres_uslugi);
      if (!adresUslugi) {
        ref.modalUsluga.hidden = true;
      } else {
        ref.modalUsluga.hidden = false;
        const typUslugi = (w.typ || "WMS").toUpperCase();
        ref.modalUslugaSummary.textContent = "Adres usługi źródłowej (" + typUslugi + ")";
        ref.modalUslugaEtykieta.textContent = etykietaAdresuUslugi(typUslugi) + ":";
        ref.modalUslugaUrl.textContent = adresUslugi;
        ref.modalKopiujUsluge.textContent = "📋 Kopiuj adres usługi";

        const capUrl = zbudujAdresCapabilities(w);
        if (capUrl) {
          ref.modalLinkCapabilities.href = capUrl;
          ref.modalLinkCapabilities.hidden = false;
        } else {
          ref.modalLinkCapabilities.removeAttribute("href");
          ref.modalLinkCapabilities.hidden = true;
        }

        ref.modalUslugaMeta.innerHTML = "";
        if (Array.isArray(w.subdomeny) && w.subdomeny.length > 0) {
          ref.modalUslugaMeta.appendChild(
            el("div", null, "Subdomeny {s}: " + w.subdomeny.join(", "))
          );
        }
        if (w.warstwy_wms) {
          ref.modalUslugaMeta.appendChild(
            el("div", null, "Warstwy WMS: " + w.warstwy_wms)
          );
        }
        const wskazowka = (typUslugi === "XYZ" || typUslugi === "TMS")
          ? "Szablon kafelków można wkleić w QGIS (XYZ Tiles), Locus Map lub OsmAnd."
          : "Adres usługi można wkleić np. w QGIS lub ArcGIS (połączenie " + typUslugi + ").";
        ref.modalUslugaMeta.appendChild(el("div", "gw-modal-usluga-wskazowka", wskazowka));
      }
    }

    odswiezPrzyciskModalaKanapki();
    ref.modalKopiuj.textContent = "Kopiuj nazwę";
    if (ref.modalKopiujLink) ref.modalKopiujLink.textContent = "🔗 Link";
    const czyPierwszy = indeks <= 0;
    const czyOstatni = indeks >= stan.widoczne.length - 1;
    ref.modalPoprz.disabled = czyPierwszy;
    ref.modalNast.disabled = czyOstatni;
    if (ref.modalMobilePoprz) ref.modalMobilePoprz.disabled = czyPierwszy;
    if (ref.modalMobileNast) ref.modalMobileNast.disabled = czyOstatni;

    ref.modalTlo.hidden = false;
    aktualizujBlokadeScrollaTla();
    if (bylZamkniety && !bezHistorii) {
      oznaczHistorieNakladki("modal");
    }
    if (window.innerWidth <= 768 && ref.modalZamknijMobile) {
      ref.modalZamknijMobile.focus({ preventScroll: true });
    } else {
      ref.modalZamknij.focus({ preventScroll: true });
    }
  }

  function zamknijModal(bezHistorii) {
    if (ref.zamknijZoomProbki) ref.zamknijZoomProbki();
    if (ref.modalTlo.hidden && stan.indeksModala < 0) return;
    ref.modalTlo.hidden = true;
    stan.indeksModala = -1;
    aktualizujBlokadeScrollaTla();
    if (!bezHistorii) {
      cofnijHistorieNakladki();
    }
    if (stan.ostatniFocusPrzedModalem && document.contains(stan.ostatniFocusPrzedModalem)) {
      try {
        stan.ostatniFocusPrzedModalem.focus({ preventScroll: true });
      } catch (e) {
        // Ignorujemy błąd fokusu
      }
    }
    stan.ostatniFocusPrzedModalem = null;
  }

  // --- Mikser kanapki (UI, podgląd na żywo i eksport) ---

  function czyJestCoResetowac() {
    return stan.kanapka.length > 0 || stan.nazwaKanapki.trim() !== "" || Array.isArray(stan.zaznaczonyBbox);
  }

  function resetujMikser() {
    stan.kanapka = [];
    stan.kanapkaUrlStart = "";
    stan.nazwaKanapki = "";
    stan.zaznaczonyBbox = null;
    stan.punktStartuZaznaczania = null;
    stan.aktywnyNaroznikId = null;
    stan.podgladPiksel = 0;
    stan.zapiszJakoStyl = false;
    if (ref.mikserInputNazwa) ref.mikserInputNazwa.value = "";
    if (ref.mikserSelSkala) ref.mikserSelSkala.value = "0";
    if (ref.mikserChkStyl) ref.mikserChkStyl.checked = false;
    pokazStatusMiksera("", false);
    poZmianieKanapki();
    rysujMinimape();
  }

  function odswiezDokKanapki() {
    if (!ref.mikserDok) return;
    const n = stan.kanapka.length;
    ref.mikserDokLicznik.textContent = n + " / " + MAKS_WARSTW_KANAPKI + " warstw";
    ref.mikserDok.classList.toggle("zwiniety", stan.dokZwiniety);
    ref.mikserDok.classList.toggle("pusty", n === 0);
    if (ref.mikserDokZwin) {
      ref.mikserDokZwin.textContent = stan.dokZwiniety ? "▴ Rozwiń" : "▾ Zwiń";
      ref.mikserDokZwin.title = stan.dokZwiniety
        ? "Rozwiń dolny pasek Miksera warstw"
        : "Zwiń pasek do małej pigułki w rogu ekranu, aby nie zasłaniał kart";
    }
    if (ref.mikserDokReset) {
      ref.mikserDokReset.hidden = !czyJestCoResetowac();
    }
    if (n === 0) {
      ref.mikserDokOpis.textContent = "Wybierz warstwy przyciskiem „☐ Dodaj do miksu”, aby ułożyć własny miks.";
      ref.mikserDokOtworz.disabled = false;
      if (ref.mikserDokWyslij) ref.mikserDokWyslij.disabled = true;
    } else {
      const minPx = najdokladniejszyPikselKanapki(stan.kanapka);
      const minZoom = minPx > 0 ? pikselNaZoomOrientacyjny(minPx) : 0;
      const podglad = stan.kanapka.map(function (x) { return x.nazwa; }).slice(0, 3).join(" + ");
      ref.mikserDokOpis.textContent =
        podglad + (n > 3 ? " (+" + (n - 3) + ")" : "") +
        (minPx > 0 ? " · zalecany piksel: " + formatujPiksel(minPx) + (minZoom > 0 ? " (~z" + minZoom + ")" : "") : "");
      ref.mikserDokOtworz.disabled = false;
      if (ref.mikserDokWyslij) ref.mikserDokWyslij.disabled = false;
    }
  }

  function otworzMikser(bezHistorii) {
    if (!stan.mikserOtwarty && document.activeElement && document.activeElement !== document.body) {
      stan.ostatniFocusPrzedModalem = document.activeElement;
    }
    stan.mikserOtwarty = true;
    ref.mikserTlo.hidden = false;
    aktualizujBlokadeScrollaTla();
    if (!bezHistorii) {
      oznaczHistorieNakladki("mikser");
    }
    if (ref.przelaczZakladkeMiksera) ref.przelaczZakladkeMiksera(stan.zakladkaMiksera || "podglad");
    renderujListeMiksera();
    rysujMinimape();
    zglosOdswiezeniePodgladuMiksera(true);
    ref.mikserZamknij.focus({ preventScroll: true });
  }

  function zamknijMikser(bezHistorii) {
    if (!stan.mikserOtwarty && ref.mikserTlo.hidden) return;
    stan.mikserOtwarty = false;
    ref.mikserTlo.hidden = true;
    aktualizujBlokadeScrollaTla();
    if (!bezHistorii) {
      cofnijHistorieNakladki();
    }
    if (stan.abortPodglad) {
      stan.abortPodglad.abort();
      stan.abortPodglad = null;
    }
    if (stan.ostatniFocusPrzedModalem && document.contains(stan.ostatniFocusPrzedModalem)) {
      try {
        stan.ostatniFocusPrzedModalem.focus({ preventScroll: true });
      } catch (e) {
        // Ignorujemy błąd fokusu
      }
    }
    stan.ostatniFocusPrzedModalem = null;
  }

  function pokazStatusMiksera(komunikat, czyBlad) {
    if (!ref.mikserStatusWysylki) return;
    if (!komunikat) {
      ref.mikserStatusWysylki.hidden = true;
      return;
    }
    ref.mikserStatusWysylki.hidden = false;
    ref.mikserStatusWysylki.textContent = komunikat;
    if (czyBlad) ref.mikserStatusWysylki.classList.add("blad");
    else ref.mikserStatusWysylki.classList.remove("blad");
  }

  function pokazBanerCofnijUsuniecie() {
    if (!ref.mikserStatusWysylki || !stan.ostatnioUsunieta) return;
    if (stan.timerCofnij) clearTimeout(stan.timerCofnij);
    const wpis = stan.ostatnioUsunieta;
    ref.mikserStatusWysylki.hidden = false;
    ref.mikserStatusWysylki.classList.remove("blad");
    ref.mikserStatusWysylki.innerHTML = "";
    ref.mikserStatusWysylki.appendChild(
      document.createTextNode("Usunięto warstwę „" + wpis.pozycja.nazwa + "”. ")
    );
    const btnCofnij = el("button", "gw-btn-prosty gw-btn-cofnij", "↺ Cofnij");
    btnCofnij.type = "button";
    btnCofnij.addEventListener("click", function () {
      if (!stan.ostatnioUsunieta) return;
      const doPrzywrocenia = stan.ostatnioUsunieta;
      stan.ostatnioUsunieta = null;
      if (stan.timerCofnij) {
        clearTimeout(stan.timerCofnij);
        stan.timerCofnij = null;
      }
      const celIdx = Math.max(0, Math.min(stan.kanapka.length, doPrzywrocenia.indeks));
      stan.kanapka.splice(celIdx, 0, doPrzywrocenia.pozycja);
      pokazStatusMiksera("", false);
      poZmianieKanapki();
    });
    ref.mikserStatusWysylki.appendChild(btnCofnij);
    stan.timerCofnij = setTimeout(function () {
      stan.ostatnioUsunieta = null;
      stan.timerCofnij = null;
      pokazStatusMiksera("", false);
    }, 6000);
  }

  function czyJestWybranyObszar() {
    return Array.isArray(stan.zaznaczonyBbox) ||
      Boolean(stan.obszarProgramu && stan.obszarProgramu.maSiatke && Array.isArray(stan.obszarProgramu.bboxWgs84));
  }

  function odswiezOstrzezeniaMiksera() {
    if (!ref.mikserOstrzezenia) return;
    const ostrz = ostrzezeniaKanapki(stan.kanapka, czyPolaczonoZProgramem());
    if (!czyJestWybranyObszar()) {
      const dotyk = jestDotykowy();
      if (czyPolaczonoZProgramem()) {
        ostrz.push(
          dotyk
            ? "⚠️ Nie zaznaczono jeszcze obszaru na mapie. Przejdź do „📍 Miejsce i obszar”, kliknij „⬜ Zaznacz obszar” i wskaż 2 narożniki (albo przeciągnij palcem)."
            : "⚠️ Nie zaznaczono jeszcze obszaru na mapie (ani w MapoTero, ani tutaj w mikserze). Przejdź do „📍 Miejsce i obszar” i kliknij „⬜ Zaznacz obszar” (2 kliknięcia lub przeciągnięcie) albo użyj PPM."
        );
      } else {
        ostrz.push(
          dotyk
            ? "⚠️ Nie zaznaczono jeszcze obszaru dla pliku .mapotero — możesz wskazać 2 narożniki w zakładce „📍 Miejsce i obszar” przyciskiem „⬜ Zaznacz obszar”."
            : "⚠️ Nie zaznaczono jeszcze obszaru dla pliku .mapotero — przejdź do „📍 Miejsce i obszar” i kliknij „⬜ Zaznacz obszar” (2 kliknięcia lub przeciągnięcie)."
        );
      }
    }
    ref.mikserOstrzezenia.innerHTML = "";
    if (ostrz.length > 0) {
      ref.mikserOstrzezenia.hidden = false;
      ostrz.forEach(function (t) {
        ref.mikserOstrzezenia.appendChild(el("div", "gw-mikser-ostrzezenie-wiersz", t));
      });
    } else {
      ref.mikserOstrzezenia.hidden = true;
    }
  }

  function renderujListeMiksera() {
    if (!ref.mikserWarstwy) return;
    ref.mikserWarstwy.innerHTML = "";

    odswiezOstrzezeniaMiksera();

    if (ref.mikserBtnAuto) ref.mikserBtnAuto.disabled = stan.kanapka.length < 2;
    if (ref.mikserBtnWyczysc) ref.mikserBtnWyczysc.disabled = !czyJestCoResetowac();
    if (ref.mikserBtnWyslijGlowne) ref.mikserBtnWyslijGlowne.disabled = stan.kanapka.length === 0;
    if (ref.mikserBtnWyslijKreator) ref.mikserBtnWyslijKreator.disabled = stan.kanapka.length === 0;
    if (ref.mikserBtnPobierzPlik) ref.mikserBtnPobierzPlik.disabled = stan.kanapka.length === 0;
    if (ref.mikserBtnUdostepnij) ref.mikserBtnUdostepnij.disabled = stan.kanapka.length === 0;
    if (ref.mikserBtnKopiujLink) ref.mikserBtnKopiujLink.disabled = stan.kanapka.length === 0;
    if (ref.mikserBtnKopiujJson) ref.mikserBtnKopiujJson.disabled = stan.kanapka.length === 0;

    if (stan.kanapka.length === 0) {
      ref.mikserWarstwy.appendChild(
        el("div", "gw-brak-wynikow", "Mikser warstw jest pusty. Wybierz warstwy z galerii przyciskiem „☐ Dodaj do miksu”.")
      );
      return;
    }

    // Wyświetlamy od wierzchu (indeks n-1) do podkładu na dole (indeks 0), jak w FormWarstwyZaawansowane
    for (let idx = stan.kanapka.length - 1; idx >= 0; idx--) {
      (function (pozycjaIndeks) {
        const poz = stan.kanapka[pozycjaIndeks];
        const wiersz = el("div", "gw-mikser-wiersz");

        const gora = el("div", "gw-mikser-wiersz-gora");
        const nazwaWrap = el("div", "gw-mikser-poz-nazwa");
        const nr = el("span", "gw-mikser-numer", String(pozycjaIndeks + 1));
        nr.title = pozycjaIndeks === 0 ? "Podkład (na spodzie kanapki)" : "Warstwa #" + (pozycjaIndeks + 1);
        nazwaWrap.appendChild(nr);

        const tytul = el("span", "gw-mikser-tytul-warstwy", poz.nazwa);
        tytul.title = poz.nazwa + " (" + poz.zbior + " / " + poz.warstwa + ")";
        nazwaWrap.appendChild(tytul);

        nazwaWrap.appendChild(
          el("span", "gw-mikser-zbior-etykieta", pozycjaIndeks === 0 ? "Podkład" : (poz.nakladka ? "Nakładka" : poz.zbior))
        );

        const przyciski = el("div", "gw-mikser-przyciski-kolejnosci");
        const btnWyzej = el("button", null, "▲");
        btnWyzej.type = "button";
        btnWyzej.title = "Przesuń warstwę wyżej (bliżej wierzchu)";
        btnWyzej.disabled = pozycjaIndeks >= stan.kanapka.length - 1;
        btnWyzej.addEventListener("click", function () {
          const tmp = stan.kanapka[pozycjaIndeks + 1];
          stan.kanapka[pozycjaIndeks + 1] = stan.kanapka[pozycjaIndeks];
          stan.kanapka[pozycjaIndeks] = tmp;
          poZmianieKanapki();
        });

        const btnNizej = el("button", null, "▼");
        btnNizej.type = "button";
        btnNizej.title = "Przesuń warstwę niżej (bliżej podkładu)";
        btnNizej.disabled = pozycjaIndeks <= 0;
        btnNizej.addEventListener("click", function () {
          const tmp = stan.kanapka[pozycjaIndeks - 1];
          stan.kanapka[pozycjaIndeks - 1] = stan.kanapka[pozycjaIndeks];
          stan.kanapka[pozycjaIndeks] = tmp;
          poZmianieKanapki();
        });

        const btnUsun = el("button", "gw-mikser-btn-usun", "✕");
        btnUsun.type = "button";
        btnUsun.title = "Usuń warstwę z kanapki";
        btnUsun.setAttribute("aria-label", "Usuń warstwę " + poz.nazwa);
        btnUsun.addEventListener("click", function () {
          const usunieta = stan.kanapka.splice(pozycjaIndeks, 1)[0];
          if (usunieta) {
            stan.ostatnioUsunieta = { pozycja: usunieta, indeks: pozycjaIndeks };
          }
          poZmianieKanapki();
          pokazBanerCofnijUsuniecie();
        });

        przyciski.appendChild(btnWyzej);
        przyciski.appendChild(btnNizej);
        przyciski.appendChild(btnUsun);
        gora.appendChild(nazwaWrap);
        gora.appendChild(przyciski);

        const dol = el("div", "gw-mikser-wiersz-dol");

        const suwakGrupa = el("div", "gw-mikser-suwak-grupa");
        suwakGrupa.appendChild(el("span", "gw-mikser-suwak-etykieta", "Krycie:"));

        const btnKrycieMinus = el("button", "gw-mikser-btn-krok", "−");
        btnKrycieMinus.type = "button";
        btnKrycieMinus.title = "Zmniejsz krycie o 5%";
        btnKrycieMinus.setAttribute("aria-label", "Zmniejsz krycie warstwy " + poz.nazwa);

        const suwak = document.createElement("input");
        suwak.type = "range";
        suwak.min = String(MIN_KRYCIE);
        suwak.max = String(PELNE_KRYCIE);
        suwak.step = "5";
        suwak.value = String(poz.krycie);
        suwak.setAttribute("aria-label", "Krycie warstwy " + poz.nazwa);

        const btnKryciePlus = el("button", "gw-mikser-btn-krok", "+");
        btnKryciePlus.type = "button";
        btnKryciePlus.title = "Zwiększ krycie o 5%";
        btnKryciePlus.setAttribute("aria-label", "Zwiększ krycie warstwy " + poz.nazwa);

        const wartoscSpan = el("span", "gw-mikser-krycie-wartosc", poz.krycie + "%");

        function ustawKrycieWiersza(nowe, natychmiastZapisz) {
          poz.krycie = poprawneKrycie(nowe);
          suwak.value = String(poz.krycie);
          wartoscSpan.textContent = poz.krycie + "%";
          if (natychmiastZapisz) {
            zapiszKanapkeLocalStorage();
            if (czySynchronizowacKanapkeWUrl(stan.kanapkaUrlStart, stan.kanapka.length, czyPolaczonoZProgramem())) {
              zapiszParametryUrl();
            }
            odswiezOstrzezeniaMiksera();
          }
          zglosOdswiezeniePodgladuMiksera();
        }

        suwak.addEventListener("input", function () {
          ustawKrycieWiersza(suwak.value, false);
        });
        suwak.addEventListener("change", function () {
          ustawKrycieWiersza(suwak.value, true);
        });
        btnKrycieMinus.addEventListener("click", function () {
          ustawKrycieWiersza(poz.krycie - 5, true);
        });
        btnKryciePlus.addEventListener("click", function () {
          ustawKrycieWiersza(poz.krycie + 5, true);
        });

        suwakGrupa.appendChild(btnKrycieMinus);
        suwakGrupa.appendChild(suwak);
        suwakGrupa.appendChild(btnKryciePlus);
        suwakGrupa.appendChild(wartoscSpan);

        dol.appendChild(suwakGrupa);
        if (pozycjaIndeks === 0) {
          const bazaOpis = el("span", "gw-mikser-baza-etykieta", "Podkład bazowy (spód)");
          bazaOpis.title = "Warstwa leży na samym spodzie kanapki — jej tryb mieszania nie ma warstwy poniżej";
          dol.appendChild(bazaOpis);
        } else {
          const selectTryb = document.createElement("select");
          selectTryb.className = "gw-mikser-tryb-select";
          selectTryb.setAttribute("aria-label", "Tryb mieszania warstwy " + poz.nazwa);
          TRYBY_MIESZANIA.forEach(function (t) {
            const opt = document.createElement("option");
            opt.value = t.kod;
            opt.textContent = t.nazwa;
            if (t.kod === poz.tryb) opt.selected = true;
            selectTryb.appendChild(opt);
          });
          selectTryb.addEventListener("change", function () {
            poz.tryb = selectTryb.value;
            poZmianieKanapki();
          });
          dol.appendChild(selectTryb);
        }

        const skalaTekst = formatujSkaleWarstwy(poz.zalecany_piksel);
        if (skalaTekst) {
          const skalaEtykieta = el("span", "gw-mikser-skala-etykieta", skalaTekst);
          skalaEtykieta.title =
            "Zalecana rozdzielczość warstwy i przybliżony poziom zoom w Web Mercator (środek Polski)";
          dol.appendChild(skalaEtykieta);
        }

        wiersz.appendChild(gora);
        wiersz.appendChild(dol);
        ref.mikserWarstwy.appendChild(wiersz);
      })(idx);
    }
  }

  function zglosOdswiezeniePodgladuMiksera(natychmiast) {
    if (!stan.mikserOtwarty) return;
    if (stan.timerPodgladu) {
      clearTimeout(stan.timerPodgladu);
      stan.timerPodgladu = null;
    }
    if (stan.rafPodgladu && typeof cancelAnimationFrame === "function") {
      cancelAnimationFrame(stan.rafPodgladu);
      stan.rafPodgladu = 0;
    }
    if (natychmiast) {
      odswiezPodgladMiksera();
      return;
    }
    if (czyPolaczonoZProgramem() && maFunkcjeProgramu("podglad")) {
      stan.timerPodgladu = setTimeout(odswiezPodgladMiksera, 180);
    } else if (typeof requestAnimationFrame === "function") {
      stan.rafPodgladu = requestAnimationFrame(function () {
        stan.rafPodgladu = 0;
        odswiezPodgladMiksera();
      });
    } else {
      stan.timerPodgladu = setTimeout(odswiezPodgladMiksera, 30);
    }
  }

  // Pułapka fokusu dla okien modalnych: Tab i Shift+Tab krążą tylko po elementach okna.
  function obsluzPulapkeFokusu(e, kontener) {
    if (e.key !== "Tab" || !kontener) return;
    const lista = Array.prototype.filter.call(
      kontener.querySelectorAll("button, [href], input, select, textarea, canvas[tabindex], [tabindex]"),
      function (n) {
        return !n.disabled && !n.hidden && n.tabIndex >= 0 && n.getClientRects().length > 0;
      }
    );
    if (lista.length === 0) return;
    const pierwszy = lista[0];
    const ostatni = lista[lista.length - 1];
    const aktywny = document.activeElement;
    const poza = !kontener.contains(aktywny);
    if (e.shiftKey && (aktywny === pierwszy || poza)) {
      e.preventDefault();
      ostatni.focus();
    } else if (!e.shiftKey && (aktywny === ostatni || poza)) {
      e.preventDefault();
      pierwszy.focus();
    }
  }

  // Ustawia komunikat pod podglądem miksera; opcjonalnie dopisuje link do pomocy.
  function ustawStanPodgladu(tekst, ostrzezenie, link) {
    const poleStanu = ref.mikserStanPodgladu;
    if (!poleStanu) return;
    poleStanu.classList.toggle("ostrzezenie", Boolean(ostrzezenie));
    poleStanu.textContent = tekst;
    if (link) {
      poleStanu.appendChild(document.createTextNode(" "));
      const a = document.createElement("a");
      a.href = link.href;
      a.target = "_blank";
      a.rel = "noopener";
      a.textContent = link.tekst;
      poleStanu.appendChild(a);
    }
  }

  const LINK_GALERIA_Z_PROGRAMU = { href: "../galeria-i-mikser/", tekst: "Jak otworzyć galerię z programu?" };

  function przyciskOdswiezPodgladu() {
    return ref.mikserRamkaPodgladu && ref.mikserRamkaPodgladu.parentNode
      ? ref.mikserRamkaPodgladu.parentNode.querySelector(".gw-mikser-btn-odswiez")
      : null;
  }

  // Nazwy warstw miksu, których szacowany zasięg nie obejmuje danego punktu.
  function listaPozaZasiegiem(lat, lon) {
    const wynik = [];
    stan.kanapka.forEach(function (item) {
      const pelna = znajdzPelnaWarstweMiksu(item);
      if (pelna && pelna.zasieg && pelna.zasieg.maska_hex && !czyPunktWMasceZasiegu(pelna.zasieg.maska_hex, lat, lon, 0.05)) {
        wynik.push(item.nazwa || item.warstwa);
      }
    });
    return wynik;
  }

  // Zapamiętany widok okna miksu na żywo (ukryte warstwy, podkład OSM, panel, kadr).
  const KLUCZ_WIDOK_MIKSU = "gw-miks-widok";
  function zapiszWidokMiksu() {
    try {
      global.localStorage.setItem(KLUCZ_WIDOK_MIKSU, JSON.stringify({
        ukryte: Array.from(stan.mapaZywaMiksUkryte),
        osm: Boolean(stan.mapaZywaPodkladOsm),
        panel: Boolean(stan.mapaZywaMiksPanelWidoczny),
        kadr: stan.mapaZywaMiksKadr || null
      }));
    } catch (e) {
      // Brak dostępu do localStorage ignorujemy po cichu
    }
  }
  function wczytajWidokMiksu() {
    try {
      const raw = global.localStorage.getItem(KLUCZ_WIDOK_MIKSU);
      const dane = raw ? JSON.parse(raw) : null;
      return dane && typeof dane === "object" ? dane : null;
    } catch (e) {
      return null;
    }
  }

  function ladujObrazekZCache(url) {
    if (stan.cacheObrazow.has(url)) {
      return Promise.resolve(stan.cacheObrazow.get(url));
    }
    return new Promise(function (resolve) {
      const img = new Image();
      img.onload = function () {
        stan.cacheObrazow.set(url, img);
        resolve(img);
      };
      img.onerror = function () {
        resolve(null);
      };
      img.src = url;
    });
  }

  function odswiezPodgladMiksera() {
    if (!stan.mikserOtwarty || !ref.mikserCanvas) return;
    if (stan.kanapka.length === 0) {
      const ctxPusty = ref.mikserCanvas.getContext("2d");
      ctxPusty.clearRect(0, 0, ref.mikserCanvas.width, ref.mikserCanvas.height);
      ref.mikserCanvas.hidden = false;
      ref.mikserImgLive.hidden = true;
      ref.mikserLadowanie.hidden = true;
      ref.mikserStanPodgladu.classList.remove("ostrzezenie");
      ref.mikserStanPodgladu.textContent = "Dodaj warstwy do kanapki, aby zobaczyć złożony podgląd.";
      return;
    }

    if (czyPolaczonoZProgramem() && maFunkcjeProgramu("podglad")) {
      odswiezPodgladZMapoTero();
    } else {
      odswiezPodgladCanvasOffline();
    }
  }

  function odswiezPodgladZMapoTero() {
    if (stan.abortPodglad) stan.abortPodglad.abort();
    const ctrl = new AbortController();
    stan.abortPodglad = ctrl;

    ref.mikserLadowanie.textContent = "Pobieranie podglądu z MapoTero…";
    ref.mikserLadowanie.hidden = false;
    // Stary obraz zostaje widoczny, ale przyciemniony — wiadomo, że jest nieaktualny.
    if (ref.mikserRamkaPodgladu) ref.mikserRamkaPodgladu.classList.add("nieaktualny");
    ref.mikserStanPodgladu.classList.remove("ostrzezenie");
    ref.mikserStanPodgladu.textContent = "Pobieranie podglądu z MapoTero dla wybranego miejsca…";
    const pikselDoWyslania = stan.podgladPiksel > 0
      ? Math.min(MAKS_PIKSEL_PODGLADU, stan.podgladPiksel)
      : null;
    // Rozmiar obrazu dopasowany do ramki (wielokrotność 60 px, 360–720); starsze wersje programu go ignorują.
    const szerRamki = ref.mikserRamkaPodgladu ? ref.mikserRamkaPodgladu.clientWidth : 0;
    const rozmiarDoWyslania = Math.max(360, Math.min(720, Math.round((szerRamki * (global.devicePixelRatio || 1)) / 60) * 60));
    const limitCzasuMs = 40000;
    const timerLimitu = setTimeout(function () {
      ctrl.przekroczonoCzas = true;
      ctrl.abort();
    }, limitCzasuMs);
    if (przyciskOdswiezPodgladu()) przyciskOdswiezPodgladu().classList.remove("wymaga-akcji");
    const payload = {
      warstwy: stan.kanapka.map(function (x) {
        return { zbior: x.zbior, warstwa: x.warstwa, krycie: x.krycie, tryb: x.tryb };
      }),
      lat: stan.podgladLat,
      lon: stan.podgladLon,
      piksel: pikselDoWyslania,
      rozmiar: rozmiarDoWyslania
    };

    fetch("http://127.0.0.1:" + stan.port + "/podglad?token=" + encodeURIComponent(stan.token), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
      signal: ctrl.signal
    })
      .then(function (resp) {
        if (!resp.ok) {
          return resp.json().catch(function () { return { komunikat: "Błąd podglądu" }; }).then(function (j) {
            throw new Error(j.komunikat || "Błąd podglądu");
          });
        }
        const latH = resp.headers.get("X-MapoTero-Lat");
        const lonH = resp.headers.get("X-MapoTero-Lon");
        const pxH = resp.headers.get("X-MapoTero-Piksel");
        const bokH = resp.headers.get("X-MapoTero-Bok");
        const brakH = resp.headers.get("X-MapoTero-Brakujace");
        return resp.blob().then(function (blob) {
          return { blob: blob, latH: latH, lonH: lonH, pxH: pxH, brakH: brakH, bokH: bokH };
        });
      })
      .then(function (wynik) {
        if (ctrl.signal.aborted) return;
        clearTimeout(timerLimitu);
        const bokOdp = parseInt(wynik.bokH, 10);
        stan.bokPodgladu = Number.isFinite(bokOdp) && bokOdp >= 360 ? bokOdp : 360;
        if (ref.mikserRamkaPodgladu) ref.mikserRamkaPodgladu.classList.remove("nieaktualny");
        ref.mikserImgLive.style.transform = "";
        const staryUrl = ref.mikserImgLive.getAttribute("data-blob-url");
        if (staryUrl) URL.revokeObjectURL(staryUrl);
        const nowyUrl = URL.createObjectURL(wynik.blob);
        ref.mikserImgLive.setAttribute("data-blob-url", nowyUrl);
        ref.mikserImgLive.src = nowyUrl;
        ref.mikserImgLive.hidden = false;
        ref.mikserCanvas.hidden = true;
        ref.mikserLadowanie.hidden = true;

        const opisPunktu = (wynik.latH || stan.podgladLat.toFixed(4)) + ", " + (wynik.lonH || stan.podgladLon.toFixed(4));
        const pxLiczba = parseFloat(wynik.pxH);
        if (Number.isFinite(pxLiczba) && pxLiczba > 0) {
          stan.ostatniPikselRenderu = pxLiczba;
          rysujMinimape();
        }
        const opisPx = wynik.pxH ? " · " + wynik.pxH.replace(".", ",") + " m/px (" + Math.round((pxLiczba || 2) * stan.bokPodgladu) + " m)" : "";
        let info = czyJestWybranyObszar()
          ? "Podgląd z MapoTero (" + opisPunktu + opisPx + ")"
          : "Podgląd środka widoku mapy (" + opisPunktu + opisPx + ") — brak zaznaczonego obszaru";
        if (stan.zaznaczonyBbox) {
          const pxObszar = obliczPikselDlaBbox(stan.zaznaczonyBbox, 360);
          const bokObszaruKm = ((pxObszar * 360) / 1000).toFixed(1).replace(".", ",");
          info += " · Obszar eksportu ~" + bokObszaruKm + " km";
        }
        info += ".";
        if (wynik.brakH) {
          const brakujace = decodeURIComponent(wynik.brakH).split("|").join(", ");
          info += " Brak obrazu dla: " + brakujace;
          if (pxLiczba >= 10) {
            info += " (część szczegółowych warstw nie wyświetla się przy tej skali — zmień na 1–4 m/px)";
          }
          info += ".";
          ref.mikserStanPodgladu.classList.add("ostrzezenie");
        } else if (!czyJestWybranyObszar()) {
          ref.mikserStanPodgladu.classList.add("ostrzezenie");
        } else {
          ref.mikserStanPodgladu.classList.remove("ostrzezenie");
        }
        const poza = listaPozaZasiegiem(stan.podgladLat, stan.podgladLon);
        if (poza.length > 0) {
          info += " Poza zasięgiem warstw: " + poza.join(", ") + ".";
          ref.mikserStanPodgladu.classList.add("ostrzezenie");
        }
        ref.mikserStanPodgladu.textContent = info;
      })
      .catch(function (err) {
        clearTimeout(timerLimitu);
        if (ctrl.signal.aborted && !ctrl.przekroczonoCzas) return;
        if (ref.mikserRamkaPodgladu) ref.mikserRamkaPodgladu.classList.remove("nieaktualny");
        ref.mikserImgLive.style.transform = "";
        ref.mikserLadowanie.hidden = true;
        ref.mikserStanPodgladu.classList.add("ostrzezenie");
        if (przyciskOdswiezPodgladu()) przyciskOdswiezPodgladu().classList.add("wymaga-akcji");
        ref.mikserStanPodgladu.textContent = ctrl.przekroczonoCzas
          ? "Serwer map nie odpowiedział w ciągu " + (limitCzasuMs / 1000) + " s. Kliknij „↻ Odśwież”, aby spróbować ponownie."
          : "Podgląd z MapoTero: " + (err && err.message && !(err instanceof TypeError) ? err.message : "brak połączenia z programem (sprawdź, czy MapoTero jest otwarte).") + " Kliknij „↻ Odśwież”, aby spróbować ponownie.";
      });
  }

  function odswiezPodgladCanvasOffline() {
    const mojToken = ++stan.tokenPodgladuOffline;
    ref.mikserCanvas.hidden = false;
    ref.mikserImgLive.hidden = true;
    ref.mikserLadowanie.hidden = false;

    const zProbka = [];
    const bezProbki = [];
    stan.kanapka.forEach(function (item, idx) {
      if (item.probka_miksu) zProbka.push({ item: item, jestSpodem: idx === 0 });
      else bezProbki.push(item);
    });

    const ctx = ref.mikserCanvas.getContext("2d", { willReadFrequently: true });
    const szer = ref.mikserCanvas.width;
    const wys = ref.mikserCanvas.height;

    if (zProbka.length === 0) {
      const zMiniatura = stan.kanapka.find(function (x) { return Boolean(x.obrazek); });
      if (!zMiniatura) {
        ctx.clearRect(0, 0, szer, wys);
        ref.mikserLadowanie.hidden = true;
        ustawStanPodgladu("Brak podglądu offline dla tych warstw. Pełny podgląd działa po otwarciu galerii z MapoTero.", true, LINK_GALERIA_Z_PROGRAMU);
        return;
      }
      ladujObrazekZCache(sciezkaObrazka(zMiniatura.obrazek)).then(function (img) {
        if (mojToken !== stan.tokenPodgladuOffline || !stan.mikserOtwarty) return;
        ctx.clearRect(0, 0, szer, wys);
        if (img) ctx.drawImage(img, 0, 0, szer, wys);
        ref.mikserLadowanie.hidden = true;
        ustawStanPodgladu("Pokazuję tylko miniaturę „" + zMiniatura.nazwa + "”. Pełny miks wymaga galerii otwartej z MapoTero.", true, LINK_GALERIA_Z_PROGRAMU);
      });
      return;
    }

    const obietnice = zProbka.map(function (wpis) {
      return ladujObrazekZCache(sciezkaObrazka(wpis.item.probka_miksu)).then(function (img) {
        return { item: wpis.item, jestSpodem: wpis.jestSpodem, img: img };
      });
    });

    Promise.all(obietnice).then(function (zaladowane) {
      if (mojToken !== stan.tokenPodgladuOffline || !stan.mikserOtwarty) return;
      ctx.clearRect(0, 0, szer, wys);

      if (!stan.tempCanvasOffline || stan.tempCanvasOffline.width !== szer || stan.tempCanvasOffline.height !== wys) {
        stan.tempCanvasOffline = document.createElement("canvas");
        stan.tempCanvasOffline.width = szer;
        stan.tempCanvasOffline.height = wys;
        stan.tempCtxOffline = stan.tempCanvasOffline.getContext("2d", { willReadFrequently: true });
      }
      const tempCtx = stan.tempCtxOffline;

      const bledne = [];
      let czyCosNarysowano = false;
      zaladowane.forEach(function (para) {
        if (!para.img) {
          bledne.push(para.item.nazwa);
          return;
        }
        const trybInfo = (para.jestSpodem || !czyCosNarysowano)
          ? TRYBY_MIESZANIA[0]
          : znajdzTryb(para.item.tryb);
        if (trybInfo.kod === "RzezbaTerenu") {
          tempCtx.clearRect(0, 0, szer, wys);
          tempCtx.drawImage(para.img, 0, 0, szer, wys);
          const bazaImgData = ctx.getImageData(0, 0, szer, wys);
          const warstwaImgData = tempCtx.getImageData(0, 0, szer, wys);
          nalozRzezbeTerenuNaPiksele(bazaImgData.data, warstwaImgData.data, para.item.krycie);
          ctx.putImageData(bazaImgData, 0, 0);
        } else {
          ctx.save();
          ctx.globalAlpha = poprawneKrycie(para.item.krycie) / 100.0;
          ctx.globalCompositeOperation = trybInfo.css || "source-over";
          ctx.drawImage(para.img, 0, 0, szer, wys);
          ctx.restore();
        }
        czyCosNarysowano = true;
      });

      ref.mikserLadowanie.hidden = true;
      const miejsce = (stan.dane && stan.dane.mikser_miejsce) || "wspólny kadr testowy";
      const dopisekObszaru = stan.zaznaczonyBbox
        ? " Zaznaczony obszar zapisze się w pliku .mapotero (podgląd na żywo tego miejsca wymaga otwarcia galerii z MapoTero)."
        : "";
      if (bezProbki.length > 0 || bledne.length > 0) {
        const pomin = bezProbki.map(function (x) { return x.nazwa; }).concat(bledne);
        ustawStanPodgladu("Tryb przeglądarki — stała próbka (" + miejsce + "). Pominięto: " + pomin.join(", ") + "." + dopisekObszaru, true, LINK_GALERIA_Z_PROGRAMU);
      } else {
        ustawStanPodgladu("Tryb przeglądarki — stała próbka: " + miejsce + "." + dopisekObszaru, false, LINK_GALERIA_Z_PROGRAMU);
      }
    });
  }

  function pobierzKafelekOsm(z, tx, ty) {
    const n = Math.pow(2, z);
    if (ty < 0 || ty >= n) return null;
    const xWrap = ((tx % n) + n) % n;
    const klucz = z + "/" + xWrap + "/" + ty;
    if (stan.cacheKafelkowOsm.has(klucz)) {
      return stan.cacheKafelkowOsm.get(klucz);
    }
    const wpis = { status: "loading", img: new Image() };
    stan.cacheKafelkowOsm.set(klucz, wpis);
    wpis.img.onload = function () {
      wpis.status = "ok";
      if (stan.mikserOtwarty && stan.zakladkaMiksera === "mapa") rysujMinimape();
    };
    wpis.img.onerror = function () {
      wpis.status = "err";
    };
    wpis.img.src = "https://tile.openstreetmap.org/" + z + "/" + xWrap + "/" + ty + ".png";
    return wpis;
  }

  function rysujBboxNaMapie(ctx, bbox, cX, cY, z, szer, wys, kolorObrysu, kolorWypelnienia, przerywana) {
    if (!Array.isArray(bbox) || bbox.length !== 4) return;
    const minLon = Math.min(bbox[0], bbox[2]);
    const maxLon = Math.max(bbox[0], bbox[2]);
    const minLat = Math.min(bbox[1], bbox[3]);
    const maxLat = Math.max(bbox[1], bbox[3]);
    const p1 = latLonDoKafelka(maxLat, minLon, z);
    const p2 = latLonDoKafelka(minLat, maxLon, z);
    const x1 = szer / 2 + (p1.x - cX) * 256;
    const y1 = wys / 2 + (p1.y - cY) * 256;
    const x2 = szer / 2 + (p2.x - cX) * 256;
    const y2 = wys / 2 + (p2.y - cY) * 256;
    const rw = Math.max(4, x2 - x1);
    const rh = Math.max(4, y2 - y1);
    ctx.save();
    if (kolorWypelnienia) {
      ctx.fillStyle = kolorWypelnienia;
      ctx.fillRect(x1, y1, rw, rh);
    }
    ctx.strokeStyle = kolorObrysu;
    ctx.lineWidth = 2;
    if (przerywana) ctx.setLineDash([5, 4]);
    ctx.strokeRect(x1, y1, rw, rh);
    ctx.restore();
  }

  const MINIMAPA_SZER = 360;
  const MINIMAPA_WYS = 290;

  function rysujMinimape(tymczasowyProstokat) {
    if (ref.minimapaBtnWyczyscZazn) {
      ref.minimapaBtnWyczyscZazn.hidden = !stan.zaznaczonyBbox;
    }
    if (ref.mikserBtnWyczysc) {
      ref.mikserBtnWyczysc.disabled = !czyJestCoResetowac();
    }
    if (ref.mikserDokReset) {
      ref.mikserDokReset.hidden = !czyJestCoResetowac();
    }
    if (ref.mikserChkObszarWrap) {
      ref.mikserChkObszarWrap.hidden = !stan.zaznaczonyBbox;
    }
    if (ref.minimapaBtnDopasujPodglad) {
      const malyObszar = Array.isArray(stan.zaznaczonyBbox) &&
        obliczPikselDlaBbox(stan.zaznaczonyBbox, 360) <= MAKS_PIKSEL_PODGLADU;
      ref.minimapaBtnDopasujPodglad.hidden = !malyObszar;
    }
    if (ref.mikserZakladkaMapa) {
      ref.mikserZakladkaMapa.textContent = czyJestWybranyObszar()
        ? "📍 Miejsce i obszar ✓"
        : "📍 Miejsce i obszar ⚠️";
    }
    odswiezOstrzezeniaMiksera();
    if (ref.minimapaInfo) {
      const dotyk = jestDotykowy();
      let txt = czyPolaczonoZProgramem()
        ? (czyJestWybranyObszar()
            ? "Próbka (czerwona): " + stan.podgladLat.toFixed(4) + ", " + stan.podgladLon.toFixed(4)
            : "⚠️ Brak zaznaczonego obszaru · Środek: " + stan.podgladLat.toFixed(4) + ", " + stan.podgladLon.toFixed(4))
        : "Obszar do pliku .mapotero";
      if (stan.punktStartuZaznaczania) {
        txt = "📍 Wybrano 1. narożnik — kliknij lub tapnij 2. narożnik prostokąta (tapnięcie w to samo miejsce anuluje)";
      } else if (stan.mapaTryb === "zaznacz") {
        txt = "⬜ Stuknij/kliknij 1. narożnik (potem 2.) albo przeciągnij, aby narysować prostokąt";
      } else if (stan.zaznaczonyBbox) {
        const pxAuto = obliczPikselDlaBbox(stan.zaznaczonyBbox, 360);
        const bokKm = ((pxAuto * 360) / 1000).toFixed(1).replace(".", ",");
        txt += (czyPolaczonoZProgramem() ? " · Obszar dla MapoTero: ~" : ": ~") + bokKm + " km";
        txt += " · Przeciągnij białe narożniki, aby zmienić zasięg";
        if (!czyPolaczonoZProgramem()) {
          txt += " (zapisze się w linku i pliku .mapotero)";
        } else if (pxAuto > MAKS_PIKSEL_DOPASOWANIA_BBOX) {
          txt += " (duży obszar — podgląd pokazuje detal w skali roboczej)";
        }
      } else if (stan.obszarProgramu && stan.obszarProgramu.maSiatke) {
        txt += " · Niebieska ramka: obszar z MapoTero";
      } else if (dotyk) {
        txt += " · Przesuwaj i przybliżaj dwoma palcami; kliknij „⬜ Zaznacz obszar”, aby wskazać 2 narożniki";
      } else {
        txt += czyPolaczonoZProgramem()
          ? " · Kliknij „⬜ Zaznacz obszar” (2 kliknięcia lub przeciągnięcie) albo użyj PPM"
          : " · Kliknij „⬜ Zaznacz obszar” (2 kliknięcia lub przeciągnięcie) albo użyj PPM";
      }
      ref.minimapaInfo.textContent = txt;
    }

    if (!ref.minimapaCanvas || stan.zakladkaMiksera !== "mapa") return;
    const canvas = ref.minimapaCanvas;
    const dpr = typeof window !== "undefined" ? Math.min(2, window.devicePixelRatio || 1) : 1;
    const szer = MINIMAPA_SZER;
    const wys = MINIMAPA_WYS;
    if (canvas.width !== Math.round(szer * dpr) || canvas.height !== Math.round(wys * dpr)) {
      canvas.width = Math.round(szer * dpr);
      canvas.height = Math.round(wys * dpr);
    }
    const ctx = canvas.getContext("2d");
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    const z = Math.max(5, Math.min(16, stan.mapaZoom));

    const centerTile = latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, z);
    const cX = centerTile.x;
    const cY = centerTile.y;

    // Tło + siatka + miasta orientacyjne w rzucie Web Mercator (zawsze widoczne nawet przed wczytaniem kafli)
    ctx.fillStyle = "#eef2f6";
    ctx.fillRect(0, 0, szer, wys);

    const txStart = Math.floor(cX - szer / 512) - 1;
    const txEnd = Math.ceil(cX + szer / 512) + 1;
    const tyStart = Math.floor(cY - wys / 512) - 1;
    const tyEnd = Math.ceil(cY + wys / 512) + 1;

    let brakujaceKafle = false;
    for (let ty = tyStart; ty <= tyEnd; ty++) {
      for (let tx = txStart; tx <= txEnd; tx++) {
        const px = Math.round(szer / 2 + (tx - cX) * 256);
        const py = Math.round(wys / 2 + (ty - cY) * 256);
        const wpis = pobierzKafelekOsm(z, tx, ty);
        if (wpis && wpis.status === "ok") {
          ctx.drawImage(wpis.img, px, py, 256, 256);
        } else {
          brakujaceKafle = true;
        }
      }
    }

    if (brakujaceKafle) {
      ctx.save();
      ctx.fillStyle = "#475569";
      ctx.font = "11px sans-serif";
      SKROTY_MIEJSC.forEach(function (m) {
        const pt = latLonDoKafelka(m.lat, m.lon, z);
        const mx = szer / 2 + (pt.x - cX) * 256;
        const my = wys / 2 + (pt.y - cY) * 256;
        if (mx >= -30 && mx <= szer + 30 && my >= -20 && my <= wys + 20) {
          ctx.beginPath();
          ctx.arc(mx, my, 3, 0, Math.PI * 2);
          ctx.fill();
          ctx.fillText(m.nazwa, mx + 5, my + 4);
        }
      });
      ctx.restore();
    }

    // 1. Obszar zaznaczony w programie MapoTero (niebieska przerywana ramka)
    if (stan.obszarProgramu && Array.isArray(stan.obszarProgramu.bboxWgs84)) {
      rysujBboxNaMapie(ctx, stan.obszarProgramu.bboxWgs84, cX, cY, z, szer, wys, "#0284c7", "rgba(2, 132, 199, 0.12)", true);
    }

    // 2. Obszar zaznaczony na mapce w galerii (fioletowa ramka + przesuwalne węzły w narożnikach)
    if (Array.isArray(stan.zaznaczonyBbox)) {
      rysujBboxNaMapie(ctx, stan.zaznaczonyBbox, cX, cY, z, szer, wys, "#7253ed", "rgba(114, 83, 237, 0.18)", false);
      const narozniki = obliczNaroznikiBbox(stan.zaznaczonyBbox);
      narozniki.forEach(function (n) {
        const ptN = latLonDoKafelka(n.lat, n.lon, z);
        const nx = szer / 2 + (ptN.x - cX) * 256;
        const ny = wys / 2 + (ptN.y - cY) * 256;
        const czyAktywny = stan.aktywnyNaroznikId === n.id;
        ctx.save();
        ctx.beginPath();
        ctx.arc(nx, ny, czyAktywny ? 7.5 : 5.8, 0, Math.PI * 2);
        ctx.fillStyle = czyAktywny ? "#7253ed" : "#ffffff";
        ctx.fill();
        ctx.lineWidth = 2.2;
        ctx.strokeStyle = czyAktywny ? "#ffffff" : "#5b3fd4";
        ctx.stroke();
        ctx.restore();
      });
    }

    // 2b. Pierwszy narożnik zaznaczania (w trybie 2 kliknięć/tapnięć)
    if (stan.punktStartuZaznaczania) {
      const ptStart = latLonDoKafelka(stan.punktStartuZaznaczania.lat, stan.punktStartuZaznaczania.lon, z);
      const pxStart = szer / 2 + (ptStart.x - cX) * 256;
      const pyStart = wys / 2 + (ptStart.y - cY) * 256;
      ctx.save();
      ctx.beginPath();
      ctx.arc(pxStart, pyStart, 6.5, 0, Math.PI * 2);
      ctx.fillStyle = "#7253ed";
      ctx.fill();
      ctx.lineWidth = 2.2;
      ctx.strokeStyle = "#ffffff";
      ctx.stroke();
      ctx.restore();
    }

    // 3. Aktualny obszar próbki podglądu 360x360 px (czerwona ramka + celownik)
    const bboxProbki = bboxZCentrumIPiksela(stan.podgladLat, stan.podgladLon, stan.podgladPiksel > 0 ? stan.podgladPiksel : stan.ostatniPikselRenderu, stan.bokPodgladu || 360);
    rysujBboxNaMapie(ctx, bboxProbki, cX, cY, z, szer, wys, "#dc2626", "rgba(220, 38, 38, 0.08)", false);

    const ptSrodek = latLonDoKafelka(stan.podgladLat, stan.podgladLon, z);
    const sx = szer / 2 + (ptSrodek.x - cX) * 256;
    const sy = wys / 2 + (ptSrodek.y - cY) * 256;
    ctx.save();
    ctx.strokeStyle = "#dc2626";
    ctx.lineWidth = 1.6;
    ctx.beginPath();
    ctx.moveTo(sx - 8, sy);
    ctx.lineTo(sx + 8, sy);
    ctx.moveTo(sx, sy - 8);
    ctx.lineTo(sx, sy + 8);
    ctx.stroke();
    ctx.restore();

    // 4. Prostokąt w trakcie zaznaczania myszą
    if (tymczasowyProstokat) {
      const rx = Math.min(tymczasowyProstokat.x1, tymczasowyProstokat.x2);
      const ry = Math.min(tymczasowyProstokat.y1, tymczasowyProstokat.y2);
      const rw = Math.abs(tymczasowyProstokat.x2 - tymczasowyProstokat.x1);
      const rh = Math.abs(tymczasowyProstokat.y2 - tymczasowyProstokat.y1);
      ctx.save();
      ctx.fillStyle = "rgba(114, 83, 237, 0.22)";
      ctx.strokeStyle = "#5b3fd4";
      ctx.lineWidth = 2;
      ctx.setLineDash([4, 3]);
      ctx.fillRect(rx, ry, rw, rh);
      ctx.strokeRect(rx, ry, rw, rh);
      ctx.restore();
    }

    if (ref.minimapaZoomTekst) {
      ref.minimapaZoomTekst.textContent = "Zoom: " + z;
    }
  }

  function utworzGrupePigulek(etykieta, opcje, pobierzAktualna, onZmiana) {
    const grupa = el("div", "gw-pigulki");
    grupa.appendChild(el("span", "gw-etykieta-filtru", etykieta));
    const przyciski = [];

    function odswiez() {
      const akt = pobierzAktualna();
      przyciski.forEach(function (para) {
        if (para.wartosc === akt) para.btn.classList.add("aktywny");
        else para.btn.classList.remove("aktywny");
      });
    }

    opcje.forEach(function (opcja) {
      const btn = el("button", "gw-btn-filtr", opcja.tekst);
      btn.type = "button";
      btn.addEventListener("click", function () {
        onZmiana(opcja.wartosc);
        odswiez();
        renderujSiatke();
      });
      przyciski.push({ btn: btn, wartosc: opcja.wartosc });
      grupa.appendChild(btn);
    });

    odswiez();
    return { element: grupa, odswiez: odswiez };
  }

  function zbudujMikserUi() {
    // Dok u dołu ekranu
    const mikserDok = el("div", "gw-mikser-dok");
    const dokInfo = el("div", "gw-mikser-dok-info");
    const dokLicznik = el("span", "gw-mikser-badge", "0 / " + MAKS_WARSTW_KANAPKI + " warstw");
    const dokOpis = el("span", "gw-mikser-dok-opis", "");
    dokInfo.appendChild(el("strong", null, "🧩 Mikser warstw:"));
    dokInfo.appendChild(dokLicznik);
    dokInfo.appendChild(dokOpis);

    const dokAkcje = el("div", "gw-mikser-dok-akcje");
    const dokOtworz = el("button", "gw-btn-glowny", "Otwórz mikser");
    dokOtworz.type = "button";
    dokOtworz.title = "Otwórz okno Miksera warstw z podglądem i ustawieniami krycia";
    dokOtworz.addEventListener("click", otworzMikser);
    dokAkcje.appendChild(dokOtworz);

    const dokAkcjePelne = el("div", "gw-mikser-dok-akcje-pelne");
    let dokWyslij = null;
    if (czyPolaczonoZProgramem()) {
      dokWyslij = el("button", "gw-btn-zielony", "Wyślij do MapoTero");
      dokWyslij.type = "button";
      dokWyslij.addEventListener("click", function () {
        wyslijKanapkeDoMapoTero("okno_glowne", false);
      });
      dokAkcjePelne.appendChild(dokWyslij);
    }

    const dokReset = el("button", "gw-btn-prosty", "↺ Resetuj");
    dokReset.type = "button";
    dokReset.hidden = true;
    dokReset.title = "Usuwa wszystkie warstwy z miksu i czyści zapamiętane ustawienia";
    dokReset.addEventListener("click", resetujMikser);
    dokAkcjePelne.appendChild(dokReset);
    dokAkcje.appendChild(dokAkcjePelne);

    const dokZwin = el("button", "gw-btn-prosty", "▾ Zwiń");
    dokZwin.type = "button";
    dokZwin.addEventListener("click", function () {
      stan.dokZwiniety = !stan.dokZwiniety;
      odswiezDokKanapki();
    });
    dokAkcje.appendChild(dokZwin);

    mikserDok.appendChild(dokInfo);
    mikserDok.appendChild(dokAkcje);

    // Okno modalne miksera
    const mikserTlo = el("div", "gw-mikser-modal-tlo");
    mikserTlo.hidden = true;
    mikserTlo.setAttribute("role", "dialog");
    mikserTlo.setAttribute("aria-modal", "true");
    mikserTlo.addEventListener("click", function (e) {
      if (e.target === mikserTlo) zamknijMikser();
    });
    mikserTlo.addEventListener("keydown", function (e) {
      obsluzPulapkeFokusu(e, mikserTlo.querySelector(".gw-mikser-modal"));
    });

    const mikserModal = el("div", "gw-mikser-modal");
    const mikserNaglowek = el("div", "gw-mikser-naglowek");
    const mikserNaglowekTekst = el("div", "gw-mikser-naglowek-tekst");
    mikserNaglowekTekst.appendChild(el("h3", null, "🧩 Mikser warstw"));
    mikserNaglowekTekst.appendChild(
      el("span", "gw-mikser-podtytul", "Ułóż kolejność, przeźroczystość i tryb mieszania warstw, a potem wyślij zestaw do MapoTero")
    );
    mikserNaglowek.appendChild(mikserNaglowekTekst);
    const mikserZamknij = el("button", "gw-modal-zamknij gw-btn-zamknij-tekst", "Zamknij ×");
    mikserZamknij.type = "button";
    mikserZamknij.setAttribute("aria-label", "Zamknij mikser");
    mikserZamknij.title = "Zamknij okno miksera (Esc)";
    mikserZamknij.addEventListener("click", zamknijMikser);
    mikserNaglowek.appendChild(mikserZamknij);

    const mikserCialo = el("div", "gw-mikser-cialo");

    // Lewa kolumna: przełączane zakładki [Podgląd | Miejsce i obszar]
    const kolPodglad = el("div", "gw-mikser-kol-podglad");

    const mikserTabs = el("div", "gw-mikser-tabs");
    mikserTabs.setAttribute("role", "tablist");
    const tabPodglad = el("button", "gw-mikser-tab aktywny", "👁 Podgląd wyniku");
    tabPodglad.type = "button";
    tabPodglad.setAttribute("role", "tab");
    tabPodglad.setAttribute("aria-selected", "true");

    const tabMapa = el("button", "gw-mikser-tab", "📍 Miejsce i obszar");
    tabMapa.type = "button";
    tabMapa.setAttribute("role", "tab");
    tabMapa.setAttribute("aria-selected", "false");

    const btnTabZywa = el("button", "gw-mikser-tab gw-mikser-tab-zywa", "🧭 Mapa na żywo ↗");
    btnTabZywa.type = "button";
    btnTabZywa.title = "Otwiera pełnoekranową mapę z nałożonymi warstwami miksera, ich kryciem i trybem mieszania";
    btnTabZywa.addEventListener("click", function () {
      otworzMiksNaZywo();
    });

    mikserTabs.appendChild(tabPodglad);
    mikserTabs.appendChild(tabMapa);
    mikserTabs.appendChild(btnTabZywa);

    const panelPodglad = el("div", "gw-mikser-panel");
    const ramkaPodgladu = el("div", "gw-mikser-ramka-podgladu");
    const mikserCanvas = document.createElement("canvas");
    mikserCanvas.width = 512;
    mikserCanvas.height = 512;
    const mikserImgLive = document.createElement("img");
    mikserImgLive.alt = "Podgląd złożonej kanapki z MapoTero";
    mikserImgLive.hidden = true;
    const mikserLadowanie = el("div", "gw-mikser-ladowanie", "Składanie podglądu…");
    mikserLadowanie.hidden = true;
    mikserLadowanie.setAttribute("role", "status");
    mikserLadowanie.setAttribute("aria-live", "polite");
    ramkaPodgladu.appendChild(mikserCanvas);
    ramkaPodgladu.appendChild(mikserImgLive);
    ramkaPodgladu.appendChild(mikserLadowanie);

    const sterowaniePodgladu = el("div", "gw-mikser-sterowanie-podgladu");
    const selSkala = document.createElement("select");
    selSkala.setAttribute("aria-label", "Rozdzielczość podglądu");
    [
      { val: "0", txt: "Skala: Auto" },
      { val: "0.5", txt: "0,5 m/px" },
      { val: "1", txt: "1 m/px" },
      { val: "2", txt: "2 m/px" },
      { val: "4", txt: "4 m/px" },
      { val: "10", txt: "10 m/px" },
      { val: "25", txt: "25 m/px" }
    ].forEach(function (op) {
      const opt = document.createElement("option");
      opt.value = op.val;
      opt.textContent = op.txt;
      selSkala.appendChild(opt);
    });

    function zsynchronizujSelectSkali(piksel) {
      const staraCustom = selSkala.querySelector("option[data-custom='1']");
      if (staraCustom) staraCustom.remove();
      const val = Number(piksel) > 0 ? Math.min(MAKS_PIKSEL_PODGLADU, Number(piksel)) : 0;
      if (val <= 0) {
        selSkala.value = "0";
        return;
      }
      const kandydat = String(val);
      const maOpcje = Array.prototype.some.call(selSkala.options, function (o) { return o.value === kandydat; });
      if (maOpcje) {
        selSkala.value = kandydat;
      } else {
        const opt = document.createElement("option");
        opt.value = kandydat;
        opt.textContent = (Math.round(val * 10) / 10).toString().replace(".", ",") + " m/px (obszar)";
        opt.setAttribute("data-custom", "1");
        selSkala.appendChild(opt);
        selSkala.value = kandydat;
      }
    }

    function ustawSkalePodgladu(nowyPiksel) {
      const wartosc = Number(nowyPiksel) > 0 ? Math.min(MAKS_PIKSEL_PODGLADU, Number(nowyPiksel)) : 0;
      stan.podgladPiksel = wartosc;
      zsynchronizujSelectSkali(wartosc);
      rysujMinimape();
      zglosOdswiezeniePodgladuMiksera(true);
    }

    selSkala.addEventListener("change", function () {
      ustawSkalePodgladu(parseFloat(selSkala.value) || 0);
    });

    if (czyPolaczonoZProgramem()) {
      const skalaGrupa = el("div", "gw-mikser-skala-grupa");
      const btnPodgladOddal = el("button", "gw-mikser-btn-zoom", "−");
      btnPodgladOddal.type = "button";
      btnPodgladOddal.title = "Oddal podgląd (większy obszar w m/px)";
      btnPodgladOddal.addEventListener("click", function () {
        ustawSkalePodgladu(wybierzNastepnyStopienSkali(stan.podgladPiksel, stan.ostatniPikselRenderu, -1));
      });

      const btnPodgladPrzybliz = el("button", "gw-mikser-btn-zoom", "+");
      btnPodgladPrzybliz.type = "button";
      btnPodgladPrzybliz.title = "Przybliż podgląd (dokładniejsza skala w m/px)";
      btnPodgladPrzybliz.addEventListener("click", function () {
        ustawSkalePodgladu(wybierzNastepnyStopienSkali(stan.podgladPiksel, stan.ostatniPikselRenderu, 1));
      });

      skalaGrupa.appendChild(btnPodgladOddal);
      skalaGrupa.appendChild(selSkala);
      skalaGrupa.appendChild(btnPodgladPrzybliz);
      sterowaniePodgladu.appendChild(skalaGrupa);

      ramkaPodgladu.title = "Przeciągnij, aby przesunąć miejsce podglądu; Ctrl + kółko myszy, − / + albo uszczypnięcie dwoma palcami zmieniają skalę";
      ramkaPodgladu.classList.add("przesuwalny");

      // Przeciąganie podglądu (jeden wskaźnik) i uszczypnięcie dwoma palcami (zmiana skali).
      // Przeciąganie przesuwa punkt próbki o odpowiednią liczbę metrów i pobiera nowy kadr.
      let dragPodgladu = null;
      let pinchPodgladu = null;
      const wskaznikiPodgladu = new Map();
      function odlegloscWskaznikow() {
        const p = Array.from(wskaznikiPodgladu.values());
        return p.length < 2 ? 0 : Math.hypot(p[0].x - p[1].x, p[0].y - p[1].y);
      }
      ramkaPodgladu.addEventListener("pointerdown", function (e) {
        if (stan.kanapka.length === 0 || (e.pointerType === "mouse" && e.button !== 0)) return;
        wskaznikiPodgladu.set(e.pointerId, { x: e.clientX, y: e.clientY });
        try { ramkaPodgladu.setPointerCapture(e.pointerId); } catch (err) { /* brak przechwycenia */ }
        if (wskaznikiPodgladu.size >= 2) {
          dragPodgladu = null;
          mikserImgLive.style.transform = "";
          ramkaPodgladu.classList.remove("przeciaga");
          const d0 = odlegloscWskaznikow();
          pinchPodgladu = { d0: d0, d: d0 };
          return;
        }
        dragPodgladu = { x: e.clientX, y: e.clientY, dx: 0, dy: 0 };
        ramkaPodgladu.classList.add("przeciaga");
      });
      ramkaPodgladu.addEventListener("pointermove", function (e) {
        if (wskaznikiPodgladu.has(e.pointerId)) wskaznikiPodgladu.set(e.pointerId, { x: e.clientX, y: e.clientY });
        if (pinchPodgladu) {
          pinchPodgladu.d = odlegloscWskaznikow();
          return;
        }
        if (!dragPodgladu) return;
        // Ograniczenie przesunięcia, żeby przy krawędzi nie odsłaniać dużego pustego pola.
        const maks = ramkaPodgladu.clientWidth * 0.4;
        dragPodgladu.dx = Math.max(-maks, Math.min(maks, e.clientX - dragPodgladu.x));
        dragPodgladu.dy = Math.max(-maks, Math.min(maks, e.clientY - dragPodgladu.y));
        mikserImgLive.style.transform = "translate(" + dragPodgladu.dx + "px, " + dragPodgladu.dy + "px)";
      });
      function zakonczPrzeciaganiePodgladu(e) {
        wskaznikiPodgladu.delete(e.pointerId);
        try { ramkaPodgladu.releasePointerCapture(e.pointerId); } catch (err) { /* już zwolnione */ }
        if (pinchPodgladu) {
          if (wskaznikiPodgladu.size < 2) {
            const p = pinchPodgladu;
            pinchPodgladu = null;
            wskaznikiPodgladu.clear();
            if (p.d0 > 0) {
              const stosunek = p.d / p.d0;
              if (stosunek > 1.3) ustawSkalePodgladu(wybierzNastepnyStopienSkali(stan.podgladPiksel, stan.ostatniPikselRenderu, 1));
              else if (stosunek < 0.77) ustawSkalePodgladu(wybierzNastepnyStopienSkali(stan.podgladPiksel, stan.ostatniPikselRenderu, -1));
            }
          }
          return;
        }
        if (!dragPodgladu) return;
        const d = dragPodgladu;
        dragPodgladu = null;
        ramkaPodgladu.classList.remove("przeciaga");
        if (Math.abs(d.dx) < 4 && Math.abs(d.dy) < 4) {
          mikserImgLive.style.transform = "";
          return;
        }
        const szerPx = Math.max(1, ramkaPodgladu.clientWidth);
        const piksel = stan.ostatniPikselRenderu > 0 ? stan.ostatniPikselRenderu : (stan.podgladPiksel > 0 ? stan.podgladPiksel : 2);
        const metryNaEkranPx = ((stan.bokPodgladu || 360) * piksel) / szerPx;
        const przesW = -d.dx * metryNaEkranPx;
        const przesN = d.dy * metryNaEkranPx;
        const cosLat = Math.max(0.2, Math.cos(stan.podgladLat * Math.PI / 180));
        stan.podgladLat = Math.max(-85, Math.min(85, Math.round((stan.podgladLat + przesN / 111320) * 100000) / 100000));
        stan.podgladLon = Math.round((stan.podgladLon + przesW / (111320 * cosLat)) * 100000) / 100000;
        rysujMinimape();
        zglosOdswiezeniePodgladuMiksera(true);
      }
      ramkaPodgladu.addEventListener("pointerup", zakonczPrzeciaganiePodgladu);
      ramkaPodgladu.addEventListener("pointercancel", zakonczPrzeciaganiePodgladu);
      ramkaPodgladu.addEventListener("wheel", function (e) {
        if (stan.kanapka.length === 0 || !e.ctrlKey) return;
        e.preventDefault();
        const kierunek = e.deltaY < 0 ? 1 : -1;
        ustawSkalePodgladu(wybierzNastepnyStopienSkali(stan.podgladPiksel, stan.ostatniPikselRenderu, kierunek));
      }, { passive: false });

      const btnOdswiezPodglad = el("button", "gw-btn-prosty gw-mikser-btn-odswiez", "↻ Odśwież");
      btnOdswiezPodglad.type = "button";
      btnOdswiezPodglad.title = "Pobierz ponownie podgląd z MapoTero";
      btnOdswiezPodglad.addEventListener("click", function () {
        zglosOdswiezeniePodgladuMiksera(true);
      });
      sterowaniePodgladu.appendChild(btnOdswiezPodglad);
    }

    const btnZmienMiejsce = el("button", "gw-btn-prosty", "📍 Zmień miejsce");
    btnZmienMiejsce.type = "button";
    btnZmienMiejsce.title = "Otwórz mapę wyboru miejsca próbki oraz obszaru dla MapoTero";
    btnZmienMiejsce.addEventListener("click", function () {
      przelaczZakladkeMiksera("mapa");
    });
    sterowaniePodgladu.appendChild(btnZmienMiejsce);

    function zapiszPodgladJakoPng(blob) {
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = "mikser-podglad.png";
      document.body.appendChild(a);
      a.click();
      a.remove();
      setTimeout(function () { URL.revokeObjectURL(url); }, 2000);
    }
    const btnPng = el("button", "gw-btn-prosty", "💾 PNG");
    btnPng.type = "button";
    btnPng.title = "Zapisz bieżący podgląd jako plik PNG";
    btnPng.addEventListener("click", function () {
      if (stan.kanapka.length === 0) {
        ustawStanPodgladu("Dodaj warstwy do kanapki, aby zapisać podgląd.", true);
        return;
      }
      try {
        if (!mikserImgLive.hidden && mikserImgLive.src) {
          fetch(mikserImgLive.src).then(function (r) { return r.blob(); }).then(zapiszPodgladJakoPng);
        } else {
          mikserCanvas.toBlob(function (b) { if (b) zapiszPodgladJakoPng(b); }, "image/png");
        }
      } catch (err) {
        ustawStanPodgladu("Nie udało się zapisać obrazu podglądu.", true);
      }
    });
    sterowaniePodgladu.appendChild(btnPng);

    const btnKopiujWsp = el("button", "gw-btn-prosty", "📋 Współrzędne");
    btnKopiujWsp.type = "button";
    btnKopiujWsp.title = "Kopiuje współrzędne środka podglądu (szerokość, długość geograficzna)";
    btnKopiujWsp.addEventListener("click", function () {
      const tekst = stan.podgladLat.toFixed(5) + ", " + stan.podgladLon.toFixed(5);
      const gotowe = function () {
        btnKopiujWsp.textContent = "✓ Skopiowano";
        setTimeout(function () { btnKopiujWsp.textContent = "📋 Współrzędne"; }, 1500);
      };
      if (global.navigator && global.navigator.clipboard && global.navigator.clipboard.writeText) {
        global.navigator.clipboard.writeText(tekst).then(gotowe, function () {
          ustawStanPodgladu("Nie udało się skopiować. Współrzędne: " + tekst, true);
        });
      } else {
        ustawStanPodgladu("Współrzędne środka podglądu: " + tekst, false);
      }
    });
    sterowaniePodgladu.appendChild(btnKopiujWsp);

    const btnPodgladZwin = el("button", "gw-btn-prosty gw-mikser-btn-zwin-podglad", "▴ Ukryj podgląd");
    btnPodgladZwin.type = "button";
    btnPodgladZwin.setAttribute("aria-expanded", "true");
    function ustawPodgladMikseraZwiniety(zwiniety) {
      stan.podgladMikseraZwiniety = Boolean(zwiniety);
      mikserModal.classList.toggle("gw-mikser-podglad-zwiniety", stan.podgladMikseraZwiniety);
      btnPodgladZwin.textContent = stan.podgladMikseraZwiniety ? "▾ Pokaż podgląd" : "▴ Ukryj podgląd";
      btnPodgladZwin.setAttribute("aria-expanded", stan.podgladMikseraZwiniety ? "false" : "true");
    }
    btnPodgladZwin.addEventListener("click", function () {
      ustawPodgladMikseraZwiniety(!stan.podgladMikseraZwiniety);
    });
    sterowaniePodgladu.appendChild(btnPodgladZwin);

    const mikserStanPodgladu = el("div", "gw-mikser-stan-podgladu", "");

    panelPodglad.appendChild(ramkaPodgladu);
    panelPodglad.appendChild(sterowaniePodgladu);
    panelPodglad.appendChild(mikserStanPodgladu);

    const minimapaBox = el("div", "gw-mikser-panel gw-mikser-minimapa-box");
    minimapaBox.hidden = true;

    const minimapaNarzedzia = el("div", "gw-minimapa-narzedzia");
    const grupaTryby = el("div", "gw-minimapa-grupa-btn");
    const btnTrybPrzesun = el("button", "aktywny", "🖐 Przesuń / Punkt");
    btnTrybPrzesun.type = "button";
    btnTrybPrzesun.title = jestDotykowy()
      ? "Przesuwaj mapę palcem lub stuknij punkt próbki (białe narożniki prostokąta można przesuwać)"
      : "Lewy: przesuwaj mapę lub kliknij punkt próbki. Prawy przycisk (PPM): od razu zaznacz obszar";
    const btnTrybZaznacz = el("button", null, "⬜ Zaznacz obszar");
    btnTrybZaznacz.type = "button";
    btnTrybZaznacz.title = "Stuknij/kliknij 1. narożnik, a potem 2. narożnik prostokąta — albo przeciągnij";
    const btnWyczyscZazn = el("button", null, "✕ Wyczyść");
    btnWyczyscZazn.type = "button";
    btnWyczyscZazn.title = "Usuń zaznaczony obszar";
    btnWyczyscZazn.hidden = true;

    function ustawTrybMapy(tryb) {
      stan.mapaTryb = tryb;
      if (tryb === "zaznacz") {
        btnTrybZaznacz.classList.add("aktywny");
        btnTrybPrzesun.classList.remove("aktywny");
        minimapaCanvas.classList.remove("tryb-przesun");
        minimapaCanvas.classList.add("tryb-zaznacz");
      } else {
        stan.punktStartuZaznaczania = null;
        btnTrybPrzesun.classList.add("aktywny");
        btnTrybZaznacz.classList.remove("aktywny");
        minimapaCanvas.classList.remove("tryb-zaznacz");
        minimapaCanvas.classList.add("tryb-przesun");
      }
      minimapaCanvas.style.cursor = "";
      rysujMinimape();
    }

    btnTrybPrzesun.addEventListener("click", function () { ustawTrybMapy("przesun"); });
    btnTrybZaznacz.addEventListener("click", function () { ustawTrybMapy("zaznacz"); });
    btnWyczyscZazn.addEventListener("click", function () {
      stan.zaznaczonyBbox = null;
      stan.punktStartuZaznaczania = null;
      stan.aktywnyNaroznikId = null;
      stan.podgladPiksel = 0;
      zsynchronizujSelectSkali(0);
      rysujMinimape();
      zglosOdswiezeniePodgladuMiksera(true);
    });

    grupaTryby.appendChild(btnTrybPrzesun);
    grupaTryby.appendChild(btnTrybZaznacz);
    grupaTryby.appendChild(btnWyczyscZazn);

    const grupaZoom = el("div", "gw-minimapa-grupa-btn");
    const btnZoomMinus = el("button", null, "−");
    btnZoomMinus.type = "button";
    btnZoomMinus.title = "Oddal mapę";
    btnZoomMinus.addEventListener("click", function () {
      stan.mapaZoom = Math.max(5, stan.mapaZoom - 1);
      rysujMinimape();
    });
    const zoomTekst = el("span", "gw-minimapa-zoom-tekst", "Zoom: " + stan.mapaZoom);
    const btnZoomPlus = el("button", null, "+");
    btnZoomPlus.type = "button";
    btnZoomPlus.title = "Przybliż mapę";
    btnZoomPlus.addEventListener("click", function () {
      stan.mapaZoom = Math.min(16, stan.mapaZoom + 1);
      rysujMinimape();
    });
    grupaZoom.appendChild(btnZoomMinus);
    grupaZoom.appendChild(zoomTekst);
    grupaZoom.appendChild(btnZoomPlus);

    minimapaNarzedzia.appendChild(grupaTryby);
    minimapaNarzedzia.appendChild(grupaZoom);

    const minimapaWrap = el("div", "gw-minimapa-canvas-wrap");
    const minimapaCanvas = document.createElement("canvas");
    minimapaCanvas.width = MINIMAPA_SZER;
    minimapaCanvas.height = MINIMAPA_WYS;
    minimapaCanvas.className = "gw-minimapa-canvas tryb-przesun";
    minimapaWrap.appendChild(minimapaCanvas);

    const minimapaInfo = el("div", "gw-minimapa-info", "");

    function wspolrzedneCanvasaMapy(e) {
      const rect = minimapaCanvas.getBoundingClientRect();
      return {
        x: ((e.clientX - rect.left) / rect.width) * MINIMAPA_SZER,
        y: ((e.clientY - rect.top) / rect.height) * MINIMAPA_WYS
      };
    }

    function pikselCanvasaNaGeo(pxX, pxY) {
      const c = latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, stan.mapaZoom);
      const tx = c.x + (pxX - MINIMAPA_SZER / 2) / 256;
      const ty = c.y + (pxY - MINIMAPA_WYS / 2) / 256;
      return kafelekDoLatLon(tx, ty, stan.mapaZoom);
    }

    function zglosRysowanieMinimapy(tymczasowyProstokat) {
      if (tymczasowyProstokat) {
        rysujMinimape(tymczasowyProstokat);
        return;
      }
      if (stan.rafMinimapy || typeof requestAnimationFrame !== "function") {
        if (typeof requestAnimationFrame !== "function") rysujMinimape();
        return;
      }
      stan.rafMinimapy = requestAnimationFrame(function () {
        stan.rafMinimapy = 0;
        rysujMinimape();
      });
    }

    const aktywneWskazniki = new Map();
    let gest = null;
    let pinchStan = null;
    let bylMultiTouchWGescie = false;

    function odczytajParePinch() {
      const iter = aktywneWskazniki.values();
      const a = iter.next().value;
      const b = iter.next().value;
      if (!a || !b) return null;
      return {
        a: a,
        b: b,
        dystans: Math.hypot(b.x - a.x, b.y - a.y),
        srodek: { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 }
      };
    }

    function zaktualizujSkalePoZmianieBbox() {
      const wyborPx = wybierzPikselPoZaznaczeniuBbox(stan.zaznaczonyBbox, parseFloat(selSkala.value) || 0);
      if (czyPolaczonoZProgramem()) {
        if (!wyborPx.rozdzielony) {
          stan.podgladPiksel = wyborPx.piksel;
          stan.ostatniPikselRenderu = wyborPx.piksel;
          zsynchronizujSelectSkali(wyborPx.piksel);
        } else {
          stan.podgladPiksel = wyborPx.piksel;
          zsynchronizujSelectSkali(wyborPx.piksel);
        }
      }
    }

    function zastosujZaznaczonyBbox(nowyBbox, zTrybuZaznaczania) {
      stan.zaznaczonyBbox = nowyBbox;
      stan.punktStartuZaznaczania = null;
      stan.podgladLat = Math.round(((nowyBbox[1] + nowyBbox[3]) / 2) * 100000) / 100000;
      stan.podgladLon = Math.round(((nowyBbox[0] + nowyBbox[2]) / 2) * 100000) / 100000;
      zaktualizujSkalePoZmianieBbox();
      if (zTrybuZaznaczania && stan.mapaTryb === "zaznacz") {
        ustawTrybMapy("przesun");
      } else {
        rysujMinimape();
      }
      zglosOdswiezeniePodgladuMiksera(true);
    }

    minimapaCanvas.addEventListener("contextmenu", function (e) {
      e.preventDefault();
    });
    minimapaCanvas.addEventListener("pointerdown", function (e) {
      if (e.pointerType === "mouse" && e.button !== 0 && e.button !== 2) return;
      e.preventDefault();
      try {
        minimapaCanvas.setPointerCapture(e.pointerId);
      } catch (err) {
        // Ignorujemy jeśli pointerCapture niedostępny
      }
      const pt = wspolrzedneCanvasaMapy(e);
      aktywneWskazniki.set(e.pointerId, pt);

      if (aktywneWskazniki.size >= 2) {
        bylMultiTouchWGescie = true;
        gest = null;
        stan.aktywnyNaroznikId = null;
        minimapaCanvas.classList.remove("przeciaga");
        const para = odczytajParePinch();
        if (para) {
          pinchStan = {
            startDist: para.dystans,
            prevMid: para.srodek
          };
        }
        return;
      }

      bylMultiTouchWGescie = false;
      pinchStan = null;

      // Chwytanie przesuwalnego węzła w narożniku istniejącego prostokąta (lewy klik lub dotyk)
      if (e.button !== 2 && !e.shiftKey && Array.isArray(stan.zaznaczonyBbox) && !stan.punktStartuZaznaczania) {
        const z = Math.max(5, Math.min(16, stan.mapaZoom));
        const cTile = latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, z);
        const prog = e.pointerType === "touch" || jestDotykowy() ? 22 : 14;
        const trafiony = znajdzNaroznikPodKursorem(
          pt.x,
          pt.y,
          stan.zaznaczonyBbox,
          cTile.x,
          cTile.y,
          z,
          MINIMAPA_SZER,
          MINIMAPA_WYS,
          prog
        );
        if (trafiony) {
          stan.aktywnyNaroznikId = trafiony.id;
          gest = {
            id: e.pointerId,
            przycisk: e.button,
            tryb: "naroznik",
            naroznikId: trafiony.id,
            kotwicaLon: trafiony.kotwicaLon,
            kotwicaLat: trafiony.kotwicaLat,
            startX: pt.x,
            startY: pt.y,
            przeciagano: false
          };
          rysujMinimape();
          return;
        }
      }

      const czyZaznaczanie = e.button === 2 || stan.mapaTryb === "zaznacz" || e.shiftKey;
      gest = {
        id: e.pointerId,
        przycisk: e.button,
        tryb: czyZaznaczanie ? "zaznacz" : "przesun",
        startX: pt.x,
        startY: pt.y,
        aktX: pt.x,
        aktY: pt.y,
        przeciagano: false,
        startCenterTile: latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, stan.mapaZoom)
      };
      if (gest.tryb === "przesun") minimapaCanvas.classList.add("przeciaga");
    });

    minimapaCanvas.addEventListener("pointermove", function (e) {
      const pt = wspolrzedneCanvasaMapy(e);

      // Podgląd prostokąta po 1. kliknięciu oraz kursor zmiany rozmiaru nad narożnikami (dla myszy/gładzika)
      if (!aktywneWskazniki.has(e.pointerId)) {
        if (e.pointerType === "mouse" && aktywneWskazniki.size === 0) {
          if (stan.punktStartuZaznaczania) {
            const z = Math.max(5, Math.min(16, stan.mapaZoom));
            const cTile = latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, z);
            const ptS = latLonDoKafelka(stan.punktStartuZaznaczania.lat, stan.punktStartuZaznaczania.lon, z);
            zglosRysowanieMinimapy({
              x1: MINIMAPA_SZER / 2 + (ptS.x - cTile.x) * 256,
              y1: MINIMAPA_WYS / 2 + (ptS.y - cTile.y) * 256,
              x2: pt.x,
              y2: pt.y
            });
          } else if (Array.isArray(stan.zaznaczonyBbox)) {
            const z = Math.max(5, Math.min(16, stan.mapaZoom));
            const cTile = latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, z);
            const trafiony = znajdzNaroznikPodKursorem(
              pt.x,
              pt.y,
              stan.zaznaczonyBbox,
              cTile.x,
              cTile.y,
              z,
              MINIMAPA_SZER,
              MINIMAPA_WYS,
              14
            );
            minimapaCanvas.style.cursor = trafiony
              ? (trafiony.id === "nw" || trafiony.id === "se" ? "nwse-resize" : "nesw-resize")
              : "";
          } else if (minimapaCanvas.style.cursor) {
            minimapaCanvas.style.cursor = "";
          }
        }
        return;
      }

      aktywneWskazniki.set(e.pointerId, pt);

      if (aktywneWskazniki.size >= 2 && pinchStan) {
        const para = odczytajParePinch();
        if (!para) return;
        const zoomPrzed = stan.mapaZoom;
        const krok = obliczKrokPinch(pinchStan.startDist, para.dystans, zoomPrzed);
        const nowyCenter = obliczNoweCentrumPoPinch(
          stan.mapaCenterLat,
          stan.mapaCenterLon,
          zoomPrzed,
          krok.nowyZoom,
          pinchStan.prevMid,
          para.srodek,
          MINIMAPA_SZER,
          MINIMAPA_WYS
        );
        stan.mapaZoom = krok.nowyZoom;
        stan.mapaCenterLat = nowyCenter.lat;
        stan.mapaCenterLon = nowyCenter.lon;
        if (krok.zmieniono) {
          pinchStan.startDist = para.dystans;
        }
        pinchStan.prevMid = para.srodek;
        zglosRysowanieMinimapy();
        return;
      }

      if (!gest || gest.id !== e.pointerId) return;
      const dx = pt.x - gest.startX;
      const dy = pt.y - gest.startY;
      if (Math.hypot(dx, dy) > 4) gest.przeciagano = true;

      if (gest.tryb === "naroznik") {
        const geo = pikselCanvasaNaGeo(pt.x, pt.y);
        stan.zaznaczonyBbox = budujBboxZDwochPunktow(gest.kotwicaLon, gest.kotwicaLat, geo.lon, geo.lat);
        stan.podgladLat = Math.round(((stan.zaznaczonyBbox[1] + stan.zaznaczonyBbox[3]) / 2) * 100000) / 100000;
        stan.podgladLon = Math.round(((stan.zaznaczonyBbox[0] + stan.zaznaczonyBbox[2]) / 2) * 100000) / 100000;
        zglosRysowanieMinimapy();
      } else if (gest.tryb === "przesun") {
        if (gest.przeciagano) {
          const nowyCenter = kafelekDoLatLon(
            gest.startCenterTile.x - dx / 256,
            gest.startCenterTile.y - dy / 256,
            stan.mapaZoom
          );
          stan.mapaCenterLat = Math.max(-80, Math.min(80, nowyCenter.lat));
          stan.mapaCenterLon = Math.max(-179, Math.min(179, nowyCenter.lon));
          zglosRysowanieMinimapy();
        }
      } else {
        if (gest.przeciagano && stan.punktStartuZaznaczania) {
          stan.punktStartuZaznaczania = null;
        }
        gest.aktX = pt.x;
        gest.aktY = pt.y;
        zglosRysowanieMinimapy({ x1: gest.startX, y1: gest.startY, x2: gest.aktX, y2: gest.aktY });
      }
    });

    function zakonczGestMapy(e) {
      const istnial = aktywneWskazniki.has(e.pointerId);
      aktywneWskazniki.delete(e.pointerId);

      if (pinchStan && aktywneWskazniki.size === 1) {
        pinchStan = null;
        const pozostalyWpis = aktywneWskazniki.entries().next().value;
        if (pozostalyWpis) {
          gest = {
            id: pozostalyWpis[0],
            przycisk: 0,
            tryb: "przesun",
            startX: pozostalyWpis[1].x,
            startY: pozostalyWpis[1].y,
            aktX: pozostalyWpis[1].x,
            aktY: pozostalyWpis[1].y,
            przeciagano: true,
            startCenterTile: latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, stan.mapaZoom)
          };
          minimapaCanvas.classList.add("przeciaga");
        }
        rysujMinimape();
        return;
      }

      if (aktywneWskazniki.size === 0) {
        pinchStan = null;
      }

      if (!gest || gest.id !== e.pointerId) {
        if (istnial && aktywneWskazniki.size === 0) {
          bylMultiTouchWGescie = false;
        }
        return;
      }
      const aktGest = gest;
      const bylMulti = bylMultiTouchWGescie;
      gest = null;
      if (aktywneWskazniki.size === 0) bylMultiTouchWGescie = false;
      minimapaCanvas.classList.remove("przeciaga");

      const pt = wspolrzedneCanvasaMapy(e);
      if (aktGest.tryb === "naroznik") {
        stan.aktywnyNaroznikId = null;
        if (Array.isArray(stan.zaznaczonyBbox)) {
          zastosujZaznaczonyBbox(stan.zaznaczonyBbox, false);
        } else {
          rysujMinimape();
        }
        return;
      }

      if (aktGest.tryb === "zaznacz" && aktGest.przeciagano) {
        const x1 = Math.min(aktGest.startX, pt.x);
        const x2 = Math.max(aktGest.startX, pt.x);
        const y1 = Math.min(aktGest.startY, pt.y);
        const y2 = Math.max(aktGest.startY, pt.y);
        if (x2 - x1 >= 8 && y2 - y1 >= 8) {
          const nw = pikselCanvasaNaGeo(x1, y1);
          const se = pikselCanvasaNaGeo(x2, y2);
          zastosujZaznaczonyBbox(
            budujBboxZDwochPunktow(nw.lon, nw.lat, se.lon, se.lat),
            aktGest.przycisk !== 2
          );
          return;
        }
      }

      // Zaznaczanie dwoma kliknięciami / tapnięciami (bez przeciągania i bez PPM) w trybie „⬜ Zaznacz obszar”
      if (aktGest.tryb === "zaznacz" && !aktGest.przeciagano && !bylMulti && aktGest.przycisk !== 2) {
        if (!stan.punktStartuZaznaczania) {
          stan.punktStartuZaznaczania = pikselCanvasaNaGeo(pt.x, pt.y);
          rysujMinimape();
          return;
        }
        const z = Math.max(5, Math.min(16, stan.mapaZoom));
        const cTile = latLonDoKafelka(stan.mapaCenterLat, stan.mapaCenterLon, z);
        const ptS = latLonDoKafelka(stan.punktStartuZaznaczania.lat, stan.punktStartuZaznaczania.lon, z);
        const sx = MINIMAPA_SZER / 2 + (ptS.x - cTile.x) * 256;
        const sy = MINIMAPA_WYS / 2 + (ptS.y - cTile.y) * 256;
        if (Math.hypot(pt.x - sx, pt.y - sy) < 6) {
          stan.punktStartuZaznaczania = null;
          rysujMinimape();
          return;
        }
        const geo2 = pikselCanvasaNaGeo(pt.x, pt.y);
        zastosujZaznaczonyBbox(
          budujBboxZDwochPunktow(
            stan.punktStartuZaznaczania.lon,
            stan.punktStartuZaznaczania.lat,
            geo2.lon,
            geo2.lat
          ),
          true
        );
        return;
      }

      if (!aktGest.przeciagano && !bylMulti) {
        const geo = pikselCanvasaNaGeo(pt.x, pt.y);
        stan.podgladLat = Math.round(geo.lat * 10000) / 10000;
        stan.podgladLon = Math.round(geo.lon * 10000) / 10000;
        rysujMinimape();
        zglosOdswiezeniePodgladuMiksera(true);
      } else {
        rysujMinimape();
      }
    }

    minimapaCanvas.addEventListener("pointerup", zakonczGestMapy);
    minimapaCanvas.addEventListener("pointercancel", zakonczGestMapy);
    minimapaCanvas.addEventListener("wheel", function (e) {
      e.preventDefault();
      const delta = e.deltaY < 0 ? 1 : -1;
      const nowyZoom = Math.max(5, Math.min(16, stan.mapaZoom + delta));
      if (nowyZoom === stan.mapaZoom) return;
      const pt = wspolrzedneCanvasaMapy(e);
      const podKursorem = pikselCanvasaNaGeo(pt.x, pt.y);
      stan.mapaZoom = nowyZoom;
      const poZoom = latLonDoKafelka(podKursorem.lat, podKursorem.lon, nowyZoom);
      const nowySrodek = kafelekDoLatLon(
        poZoom.x - (pt.x - MINIMAPA_SZER / 2) / 256,
        poZoom.y - (pt.y - MINIMAPA_WYS / 2) / 256,
        nowyZoom
      );
      stan.mapaCenterLat = Math.max(-80, Math.min(80, nowySrodek.lat));
      stan.mapaCenterLon = Math.max(-179, Math.min(179, nowySrodek.lon));
      rysujMinimape();
    }, { passive: false });

    const skrotyBox = el("div", "gw-minimapa-skroty");
    if (czyPolaczonoZProgramem()) {
      const btnZMapoTero = el("button", null, "↺ Obszar z MapoTero");
      btnZMapoTero.type = "button";
      btnZMapoTero.title = "Pobierz ponownie środek i obszar zaznaczenia z okna MapoTero";
      btnZMapoTero.addEventListener("click", function () {
        stan.zaznaczonyBbox = null;
        stan.podgladPiksel = 0;
        zsynchronizujSelectSkali(0);
        pobierzStanZMapoTero(false, false);
      });
      skrotyBox.appendChild(btnZMapoTero);
    }

    const btnPolska = el("button", null, "Polska");
    btnPolska.type = "button";
    btnPolska.addEventListener("click", function () {
      stan.mapaCenterLat = 52.0;
      stan.mapaCenterLon = 19.2;
      stan.mapaZoom = 6;
      rysujMinimape();
    });
    skrotyBox.appendChild(btnPolska);

    SKROTY_MIEJSC.forEach(function (m) {
      const b = el("button", null, m.nazwa);
      b.type = "button";
      b.addEventListener("click", function () {
        stan.podgladLat = m.lat;
        stan.podgladLon = m.lon;
        stan.mapaCenterLat = m.lat;
        stan.mapaCenterLon = m.lon;
        if (stan.mapaZoom < 11) stan.mapaZoom = 12;
        rysujMinimape();
        zglosOdswiezeniePodgladuMiksera(true);
      });
      skrotyBox.appendChild(b);
    });

    const akcjeMapyDol = el("div", "gw-mikser-sterowanie-podgladu");
    const btnGotoweMapa = el("button", "gw-btn-glowny", "✓ Gotowe — pokaż podgląd");
    btnGotoweMapa.type = "button";
    btnGotoweMapa.addEventListener("click", function () {
      przelaczZakladkeMiksera("podglad");
    });
    akcjeMapyDol.appendChild(btnGotoweMapa);

    let btnDopasujPodglad = null;
    if (czyPolaczonoZProgramem()) {
      btnDopasujPodglad = el("button", "gw-btn-prosty", "🔍 Dopasuj podgląd do obszaru");
      btnDopasujPodglad.type = "button";
      btnDopasujPodglad.hidden = true;
      btnDopasujPodglad.title = "Ustawia skalę próbki tak, aby cały mały zaznaczony obszar zmieścił się w podglądzie";
      btnDopasujPodglad.addEventListener("click", function () {
        if (!Array.isArray(stan.zaznaczonyBbox)) return;
        const px = Math.min(MAKS_PIKSEL_PODGLADU, obliczPikselDlaBbox(stan.zaznaczonyBbox, 360));
        stan.podgladPiksel = px;
        stan.ostatniPikselRenderu = px;
        zsynchronizujSelectSkali(px);
        przelaczZakladkeMiksera("podglad");
        zglosOdswiezeniePodgladuMiksera(true);
      });
      akcjeMapyDol.appendChild(btnDopasujPodglad);
    }

    minimapaBox.appendChild(minimapaNarzedzia);
    minimapaBox.appendChild(minimapaWrap);
    minimapaBox.appendChild(minimapaInfo);
    minimapaBox.appendChild(skrotyBox);
    minimapaBox.appendChild(akcjeMapyDol);

    function przelaczZakladkeMiksera(nowa) {
      stan.zakladkaMiksera = nowa === "mapa" ? "mapa" : "podglad";
      const czyMapa = stan.zakladkaMiksera === "mapa";
      tabPodglad.classList.toggle("aktywny", !czyMapa);
      tabPodglad.setAttribute("aria-selected", czyMapa ? "false" : "true");
      tabMapa.classList.toggle("aktywny", czyMapa);
      tabMapa.setAttribute("aria-selected", czyMapa ? "true" : "false");
      panelPodglad.hidden = czyMapa;
      minimapaBox.hidden = !czyMapa;
      mikserModal.classList.toggle("gw-mikser-tryb-mapa", czyMapa);
      if (czyMapa) rysujMinimape();
    }

    tabPodglad.addEventListener("click", function () { przelaczZakladkeMiksera("podglad"); });
    tabMapa.addEventListener("click", function () { przelaczZakladkeMiksera("mapa"); });

    kolPodglad.appendChild(mikserTabs);
    kolPodglad.appendChild(panelPodglad);
    kolPodglad.appendChild(minimapaBox);

    // Prawa kolumna: warstwy, suwaki i eksport
    const kolLista = el("div", "gw-mikser-kol-lista");
    const pasekListy = el("div", "gw-mikser-pasek-listy");
    pasekListy.appendChild(el("span", null, "Kolejność warstw (góra zasłania dół, spód = podkład 1.):"));

    const przyciskiListy = el("div", "gw-modal-linki");
    const btnAuto = el("button", "gw-btn-prosty", "⚡ Ułóż automatycznie");
    btnAuto.type = "button";
    btnAuto.title = "Przesuwa podkłady na spód, nakładki na górę i włącza tryb Rzeźba terenu dla cieniowania";
    btnAuto.addEventListener("click", function () {
      stan.kanapka = ulozKanapkeAutomatycznie(stan.kanapka);
      poZmianieKanapki();
    });

    const btnWyczysc = el("button", "gw-btn-prosty", "↺ Resetuj miks");
    btnWyczysc.type = "button";
    btnWyczysc.title = "Usuwa warstwy, nazwę stylu, zaznaczony obszar i wybraną skalę";
    btnWyczysc.addEventListener("click", resetujMikser);

    przyciskiListy.appendChild(btnAuto);
    if (czyPolaczonoZProgramem()) {
      const btnWczytajZProg = el("button", "gw-btn-prosty", "↺ Z programu");
      btnWczytajZProg.type = "button";
      btnWczytajZProg.title = "Zastępuje listę aktualną kanapką z okna MapoTero";
      btnWczytajZProg.addEventListener("click", function () {
        pobierzStanZMapoTero(false, true).then(function (dane) {
          if (!dane || !dane.zestaw || !dane.zestaw.warstwy || dane.zestaw.warstwy.length === 0) {
            pokazStatusMiksera("W oknie MapoTero nie ma obecnie wybranych warstw.", true);
          } else {
            pokazStatusMiksera("Wczytano bieżące warstwy z MapoTero.", false);
          }
        });
      });
      przyciskiListy.appendChild(btnWczytajZProg);
    }
    przyciskiListy.appendChild(btnWyczysc);
    pasekListy.appendChild(przyciskiListy);

    const mikserWarstwy = el("div", "gw-mikser-warstwy");
    const mikserOstrzezenia = el("div", "gw-mikser-ostrzezenia");
    mikserOstrzezenia.hidden = true;

    const sekcjaEksport = el("div", "gw-mikser-eksport");
    const nazwaWiersz = el("div", "gw-mikser-nazwa-wiersz");
    nazwaWiersz.appendChild(el("label", null, "Nazwa stylu / pliku:"));
    const inputNazwa = document.createElement("input");
    inputNazwa.type = "text";
    inputNazwa.className = "gw-mikser-nazwa-input";
    inputNazwa.placeholder = "np. Orto + rzeźba + szlaki (opcjonalnie)";
    inputNazwa.value = stan.nazwaKanapki;
    inputNazwa.addEventListener("input", function () {
      stan.nazwaKanapki = inputNazwa.value;
      zapiszKanapkeLocalStorage();
      odswiezDokKanapki();
    });
    inputNazwa.addEventListener("focus", function () {
      if (typeof window !== "undefined" && window.innerWidth <= 860 && !stan.podgladMikseraZwiniety) {
        ustawPodgladMikseraZwiniety(true);
      }
    });
    nazwaWiersz.appendChild(inputNazwa);

    const akcjeGlowne = el("div", "gw-mikser-akcje-glowne");
    const opcjeWysylki = el("div", "gw-mikser-opcje-wiersz");
    let btnWyslijGlowne = null;
    let btnWyslijKreator = null;
    let chkStyl = null;
    if (czyPolaczonoZProgramem()) {
      btnWyslijGlowne = el("button", "gw-btn-zielony", "▶ Wyślij do MapoTero");
      btnWyslijGlowne.type = "button";
      btnWyslijGlowne.title = "Ustawia ten miks warstw w głównym oknie programu MapoTero";
      btnWyslijGlowne.addEventListener("click", function () {
        wyslijKanapkeDoMapoTero("okno_glowne", stan.zapiszJakoStyl);
      });

      btnWyslijKreator = el("button", "gw-btn-glowny", "✨ Otwórz w Szybkim Kreatorze");
      btnWyslijKreator.type = "button";
      btnWyslijKreator.title = "Przekazuje miks jako własny styl do Szybkiego Kreatora Mapy";
      btnWyslijKreator.addEventListener("click", function () {
        wyslijKanapkeDoMapoTero("kreator", true);
      });

      akcjeGlowne.appendChild(btnWyslijGlowne);
      akcjeGlowne.appendChild(btnWyslijKreator);

      chkStyl = document.createElement("input");
      chkStyl.type = "checkbox";
      chkStyl.checked = stan.zapiszJakoStyl;
      chkStyl.addEventListener("change", function () {
        stan.zapiszJakoStyl = chkStyl.checked;
      });
      const lblChk = el("label", "gw-mikser-opcja-chk", " zapisz też jako własny styl kreatora");
      lblChk.prepend(chkStyl);
      opcjeWysylki.appendChild(lblChk);
    }

    const chkObszar = document.createElement("input");
    chkObszar.type = "checkbox";
    chkObszar.checked = stan.przekazObszarDoMapoTero;
    chkObszar.addEventListener("change", function () {
      stan.przekazObszarDoMapoTero = chkObszar.checked;
    });
    const chkObszarWrap = el("label", "gw-mikser-opcja-chk", " ustaw zaznaczony obszar w MapoTero");
    chkObszarWrap.hidden = !stan.zaznaczonyBbox;
    chkObszarWrap.prepend(chkObszar);
    if (czyPolaczonoZProgramem()) {
      opcjeWysylki.appendChild(chkObszarWrap);
    }

    const akcjeZapasowe = el("div", "gw-mikser-akcje-zapasowe");
    const btnPobierzPlik = el("button", czyPolaczonoZProgramem() ? "gw-btn-prosty" : "gw-btn-zielony", "💾 Pobierz plik (.mapotero)");
    btnPobierzPlik.type = "button";
    btnPobierzPlik.title = "Plik możesz przeciągnąć bezpośrednio na okno MapoTero";
    btnPobierzPlik.addEventListener("click", function () {
      const przepis = budujPrzepisJson(stan.kanapka, {
        nazwa: stan.nazwaKanapki,
        cel: "okno_glowne",
        zapiszStyl: stan.zapiszJakoStyl,
        obszarWgs84: stan.zaznaczonyBbox
      });
      const blob = new Blob([JSON.stringify(przepis, null, 2)], { type: "application/json;charset=utf-8" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      const nazwaPliku = (stan.nazwaKanapki || "kanapka_mapotero")
        .trim()
        .toLowerCase()
        .replace(/[^a-z0-9_-]+/g, "_")
        .replace(/^_+|_+$/g, "") || "kanapka_mapotero";
      a.href = url;
      a.download = nazwaPliku + ".mapotero";
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
      pokazStatusMiksera("Zapisano plik " + a.download + " — przeciągnij go na okno MapoTero lub wczytaj z menu listy warstw.", false);
    });

    const btnKopiujLink = el("button", "gw-btn-prosty", "🔗 Kopiuj link");
    btnKopiujLink.type = "button";
    btnKopiujLink.addEventListener("click", function () {
      const link = zbudujLinkUdostepniania();
      kopiujTekstDoSchowka(link)
        .then(function () {
          pokazStatusMiksera("Skopiowano link do udostępnienia tego miksu.", false);
        })
        .catch(function () {
          pokazStatusMiksera("Nie udało się automatycznie skopiować linku do schowka.", true);
        });
    });

    const btnKopiujJson = el("button", "gw-btn-prosty", "📋 Kopiuj JSON");
    btnKopiujJson.type = "button";
    btnKopiujJson.addEventListener("click", function () {
      const przepis = budujPrzepisJson(stan.kanapka, {
        nazwa: stan.nazwaKanapki,
        cel: "okno_glowne",
        zapiszStyl: stan.zapiszJakoStyl,
        obszarWgs84: stan.przekazObszarDoMapoTero && stan.zaznaczonyBbox ? stan.zaznaczonyBbox : null
      });
      kopiujTekstDoSchowka(JSON.stringify(przepis, null, 2))
        .then(function () {
          pokazStatusMiksera("Skopiowano przepis JSON do schowka — kliknij prawym na liście warstw w MapoTero i wybierz „Wklej kanapkę ze schowka”.", false);
        })
        .catch(function () {
          pokazStatusMiksera("Nie udało się automatycznie skopiować przepisu JSON — użyj przycisku „Pobierz plik (.mapotero)”.", true);
        });
    });

    let btnUdostepnij = null;
    if (typeof navigator !== "undefined" && typeof navigator.share === "function") {
      btnUdostepnij = el("button", czyPolaczonoZProgramem() ? "gw-btn-prosty" : "gw-btn-glowny", "📤 Udostępnij");
      btnUdostepnij.type = "button";
      btnUdostepnij.title = "Wyślij link do tego miksu przez aplikację w telefonie (np. na komputer)";
      btnUdostepnij.addEventListener("click", function () {
        const link = zbudujLinkUdostepniania();
        navigator.share({
          title: (stan.nazwaKanapki || "Kompozycja map MapoTero").trim(),
          text: "Zestaw warstw MapoTero (" + odmienWarstwy(stan.kanapka.length) + "):",
          url: link
        }).catch(function (err) {
          if (err && err.name === "AbortError") return;
          kopiujTekstDoSchowka(link).then(function () {
            pokazStatusMiksera("Skopiowano link do udostępnienia tego miksu.", false);
          }).catch(function () {});
        });
      });
      akcjeZapasowe.appendChild(btnUdostepnij);
    }

    akcjeZapasowe.appendChild(btnPobierzPlik);
    akcjeZapasowe.appendChild(btnKopiujLink);
    akcjeZapasowe.appendChild(btnKopiujJson);

    const statusWysylki = el("div", "gw-mikser-status-wysylki", "");
    statusWysylki.hidden = true;

    sekcjaEksport.appendChild(nazwaWiersz);
    if (akcjeGlowne.childNodes.length > 0) sekcjaEksport.appendChild(akcjeGlowne);
    if (opcjeWysylki.childNodes.length > 0) sekcjaEksport.appendChild(opcjeWysylki);
    if (czyPolaczonoZProgramem()) {
      const wiecejEksport = document.createElement("details");
      wiecejEksport.className = "gw-mikser-wiecej";
      const sumEksport = document.createElement("summary");
      sumEksport.textContent = "Plik .mapotero, link i udostępnianie";
      wiecejEksport.appendChild(sumEksport);
      wiecejEksport.appendChild(akcjeZapasowe);
      sekcjaEksport.appendChild(wiecejEksport);
    } else {
      sekcjaEksport.appendChild(akcjeZapasowe);
      sekcjaEksport.appendChild(
        el(
          "p",
          "gw-mikser-podpowiedz-offline",
          jestDotykowy()
            ? "Wyślij link na komputer („Udostępnij” lub „Kopiuj link”) albo zapisz plik .mapotero i otwórz go w MapoTero."
            : "Przeciągnij pobrany plik .mapotero bezpośrednio na okno programu MapoTero."
        )
      );
    }
    sekcjaEksport.appendChild(statusWysylki);

    kolLista.appendChild(pasekListy);
    kolLista.appendChild(mikserWarstwy);
    kolLista.appendChild(mikserOstrzezenia);
    kolLista.appendChild(sekcjaEksport);

    mikserCialo.appendChild(kolPodglad);
    mikserCialo.appendChild(kolLista);
    mikserModal.appendChild(mikserNaglowek);
    if (!czyPolaczonoZProgramem()) {
      const wskazowkaPolaczenia = el("div", "gw-mikser-wskazowka-polaczenie");
      wskazowkaPolaczenia.innerHTML =
        "💡 <strong>Wskazówka:</strong> uruchom <strong>MapoTero</strong> i otwórz Galerię warstw z okna programu (ikona siatki obok wyszukiwarki warstw) — odblokujesz wtedy <strong>podgląd na żywo dla dowolnego zaznaczonego obszaru</strong> oraz <strong>wysyłanie zestawu 1 klikiem</strong> prosto do programu.";
      mikserModal.appendChild(wskazowkaPolaczenia);
    }
    mikserModal.appendChild(mikserCialo);
    mikserTlo.appendChild(mikserModal);

    return {
      mikserDok: mikserDok,
      mikserDokLicznik: dokLicznik,
      mikserDokOpis: dokOpis,
      mikserDokOtworz: dokOtworz,
      mikserDokWyslij: dokWyslij,
      mikserDokReset: dokReset,
      mikserDokZwin: dokZwin,
      mikserTlo: mikserTlo,
      mikserZamknij: mikserZamknij,
      mikserInputNazwa: inputNazwa,
      mikserSelSkala: selSkala,
      mikserChkStyl: chkStyl,
      mikserCanvas: mikserCanvas,
      mikserRamkaPodgladu: ramkaPodgladu,
      mikserImgLive: mikserImgLive,
      mikserLadowanie: mikserLadowanie,
      mikserStanPodgladu: mikserStanPodgladu,
      mikserZakladkaMapa: tabMapa,
      przelaczZakladkeMiksera: przelaczZakladkeMiksera,
      minimapaCanvas: minimapaCanvas,
      minimapaZoomTekst: zoomTekst,
      minimapaInfo: minimapaInfo,
      minimapaBtnWyczyscZazn: btnWyczyscZazn,
      minimapaBtnDopasujPodglad: btnDopasujPodglad,
      mikserChkObszarWrap: chkObszarWrap,
      mikserWarstwy: mikserWarstwy,
      mikserOstrzezenia: mikserOstrzezenia,
      mikserBtnAuto: btnAuto,
      mikserBtnWyczysc: btnWyczysc,
      mikserBtnWyslijGlowne: btnWyslijGlowne,
      mikserBtnWyslijKreator: btnWyslijKreator,
      mikserBtnPobierzPlik: btnPobierzPlik,
      mikserBtnUdostepnij: btnUdostepnij,
      mikserBtnKopiujLink: btnKopiujLink,
      mikserBtnKopiujJson: btnKopiujJson,
      mikserStatusWysylki: statusWysylki
    };
  }

  // --- Interaktywna mapa pojedynczej warstwy na żywo (przesuwanie myszką i zoom kółkiem) ---

  const LIMIT_CACHE_KAFLI_ZYWEJ = 320;
  const SKROTY_MIEJSC_MAPY_ZYWEJ = [
    { nazwa: "Warszawa", lat: 52.2297, lon: 21.0122, zoom: 14 },
    { nazwa: "Tatry / Zakopane", lat: 49.275, lon: 19.975, zoom: 13 },
    { nazwa: "Kraków", lat: 50.0614, lon: 19.9366, zoom: 14 },
    { nazwa: "Gdańsk / Zatoka", lat: 54.352, lon: 18.6466, zoom: 13 },
    { nazwa: "Wrocław", lat: 51.1079, lon: 17.0385, zoom: 14 },
    { nazwa: "Poznań", lat: 52.4064, lon: 16.9252, zoom: 14 },
    { nazwa: "Łódź", lat: 51.7592, lon: 19.456, zoom: 14 },
    { nazwa: "Łabędzie (pow. drawski)", lat: 53.6536, lon: 15.8058, zoom: 15 }
  ];

  function rozgrzejPolaczenieUslugi(adres) {
    if (typeof document === "undefined" || !document.head) return;
    const czysty = normalizujAdresHttpsGalerii(adres);
    if (!czysty) return;
    try {
      const origin = new URL(czysty).origin;
      if (!origin || stan.rozgrzaneOriginy.has(origin)) return;
      stan.rozgrzaneOriginy.add(origin);
      const link = document.createElement("link");
      link.rel = "preconnect";
      link.href = origin;
      document.head.appendChild(link);
    } catch (e) {
      // Ignorujemy niepoprawny URL
    }
  }

  function zglosRysowanieMapyZywej() {
    if (stan.indeksMapyZywej < 0 || !ref.mapaZywaRysuj) return;
    if (stan.rafMapyZywej) return;
    stan.rafMapyZywej = requestAnimationFrame(function () {
      stan.rafMapyZywej = 0;
      if (stan.indeksMapyZywej >= 0 && ref.mapaZywaRysuj) {
        ref.mapaZywaRysuj();
      }
    });
  }

  function anulujKafelZywej(klucz, wpis) {
    if (!wpis) return;
    if (wpis.img) {
      wpis.img.onload = null;
      wpis.img.onerror = null;
      try {
        wpis.img.src = "";
      } catch (e) {
        // Ignorujemy
      }
    }
    stan.cacheKafelkowZywej.delete(klucz);
  }

  function anulujPorzuconeKafleZywej(aktywneKlucze) {
    const doAnulowania = [];
    stan.cacheKafelkowZywej.forEach(function (wpis, klucz) {
      if (wpis.status === "loading" && (!aktywneKlucze || !aktywneKlucze.has(klucz))) {
        doAnulowania.push([klucz, wpis]);
      }
    });
    for (let i = 0; i < doAnulowania.length; i++) {
      anulujKafelZywej(doAnulowania[i][0], doAnulowania[i][1]);
    }
  }

  function anulujAktywneZadanieWms() {
    if (stan.wmsTimerDebounce) {
      clearTimeout(stan.wmsTimerDebounce);
      stan.wmsTimerDebounce = 0;
    }
    const zad = stan.wmsAktywneZadanie;
    if (zad) {
      stan.wmsAktywneZadanie = null;
      if (zad.img) {
        zad.img.onload = null;
        zad.img.onerror = null;
        try {
          zad.img.src = "";
        } catch (e) {
          // Ignorujemy
        }
      }
    }
    if (stan.mapaZywaMiksWmsZadania && stan.mapaZywaMiksWmsZadania.size > 0) {
      stan.mapaZywaMiksWmsZadania.forEach(function (zMiks) {
        if (zMiks && zMiks.img) {
          zMiks.img.onload = null;
          zMiks.img.onerror = null;
          try {
            zMiks.img.src = "";
          } catch (e) {
            // Ignorujemy
          }
        }
      });
      stan.mapaZywaMiksWmsZadania.clear();
    }
  }

  function anulujZadanieWmsMiksu(idWarstwy) {
    const zMiks = stan.mapaZywaMiksWmsZadania.get(idWarstwy);
    if (!zMiks) return;
    stan.mapaZywaMiksWmsZadania.delete(idWarstwy);
    if (zMiks.img) {
      zMiks.img.onload = null;
      zMiks.img.onerror = null;
      try {
        zMiks.img.src = "";
      } catch (e) {
        // Ignorujemy
      }
    }
  }

  function znajdzPelnaWarstweMiksu(item) {
    if (!item) return null;
    const id = item.id || (item.zbior + "__" + item.warstwa);
    if (Array.isArray(stan.warstwy)) {
      for (let i = 0; i < stan.warstwy.length; i++) {
        const w = stan.warstwy[i];
        const wId = w.id || (w.zbior + "__" + w.warstwa);
        if (wId === id) return w;
      }
    }
    return item;
  }

  function pobierzBuforWarstwyMiksu(idWarstwy, celW, celH) {
    let wpis = stan.mapaZywaMiksBufory.get(idWarstwy);
    if (!wpis) {
      const c = document.createElement("canvas");
      const ctx = c.getContext("2d");
      wpis = { canvas: c, ctx: ctx };
      stan.mapaZywaMiksBufory.set(idWarstwy, wpis);
    }
    if (wpis.canvas.width !== celW || wpis.canvas.height !== celH) {
      wpis.canvas.width = celW;
      wpis.canvas.height = celH;
    }
    return wpis;
  }

  function wybierzStartMiksuNaZywo(listaPelnych) {
    if (!listaPelnych || listaPelnych.length === 0) {
      return { lat: 52.2297, lon: 21.0122, zoom: 13 };
    }
    const startBazowy = wybierzStartMapyZywej(listaPelnych[0]);
    let lat = startBazowy.lat;
    let lon = startBazowy.lon;
    let zoom = startBazowy.zoom;

    // Jeśli warstwy mają maski zasięgu, szukamy punktu leżącego we wspólnym obszarze pokrycia
    const zMaska = [];
    for (let i = 0; i < listaPelnych.length; i++) {
      const w = listaPelnych[i];
      if (w && w.zasieg && w.zasieg.maska_hex) {
        const kom = dekodujKomorkiGeoMaski(w.zasieg.maska_hex);
        if (kom && kom.length > 0) {
          const mapa = new Set();
          kom.forEach(function (k) { mapa.add(k.r + "," + k.c); });
          zMaska.push({ kom: kom, mapa: mapa });
        }
      }
    }
    if (zMaska.length > 0) {
      let najlepsza = null;
      let maksWarstw = -1;
      let maksSasiadow = -1;
      let minDyst = Infinity;
      const kandydaci = zMaska[0].kom;
      for (let i = 0; i < kandydaci.length; i++) {
        const k = kandydaci[i];
        const klucz = k.r + "," + k.c;
        let ileWarstw = 0;
        for (let j = 0; j < zMaska.length; j++) {
          if (zMaska[j].mapa.has(klucz)) ileWarstw++;
        }
        let sasiedzi = 0;
        for (let dr = -1; dr <= 1; dr++) {
          for (let dc = -1; dc <= 1; dc++) {
            if (dr === 0 && dc === 0) continue;
            if (zMaska[0].mapa.has((k.r + dr) + "," + (k.c + dc))) sasiedzi++;
          }
        }
        const dyst = Math.hypot(k.lat - startBazowy.lat, (k.lon - startBazowy.lon) * 0.62);
        if (
          ileWarstw > maksWarstw ||
          (ileWarstw === maksWarstw && sasiedzi > maksSasiadow) ||
          (ileWarstw === maksWarstw && sasiedzi === maksSasiadow && dyst < minDyst)
        ) {
          maksWarstw = ileWarstw;
          maksSasiadow = sasiedzi;
          minDyst = dyst;
          najlepsza = k;
        }
      }
      if (najlepsza && maksWarstw > 1) {
        lat = najlepsza.lat;
        lon = najlepsza.lon;
      }
    }

    let zMaxWspolny = 19;
    listaPelnych.forEach(function (w) {
      const zm = maksZoomWarstwy(w);
      if (zm < zMaxWspolny) zMaxWspolny = zm;
    });
    zoom = Math.max(MIN_ZOOM_MAPY_ZYWEJ, Math.min(zMaxWspolny, zoom));
    return { lat: lat, lon: lon, zoom: zoom };
  }

  function kluczWidokuWms(z, bbox) {
    if (!bbox) return String(z);
    return z + "|" + bbox.minLon.toFixed(3) + "," + bbox.minLat.toFixed(3) + "," + bbox.maxLon.toFixed(3) + "," + bbox.maxLat.toFixed(3);
  }

  function rozpocznijPobranieKadruWmsMiksu(w, idWarstwy, z, zadanyBbox, szerZadana, wysZadana) {
    anulujZadanieWmsMiksu(idWarstwy);
    const bazaAdresu = normalizujAdresHttpsGalerii(w.adres_uslugi);
    if (!bazaAdresu) return;
    const kluczUslugi = bazaAdresu.split("?")[0].toLowerCase();
    const czyPrzezroczysta = czyWarstwaWymagaPrzezroczystosciWms(w);
    const uzyj4326 = stan.wmsWymus4326.has(kluczUslugi) || czyWmsWymaga4326(bazaAdresu);
    const uzyjPng = stan.wmsWymusPng.has(kluczUslugi);

    const url = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
      wymus4326: uzyj4326,
      wymusPng: uzyjPng,
      przezroczysta: czyPrzezroczysta
    });
    if (!url) return;

    const zadanie = {
      idWarstwy: idWarstwy,
      zoom: z,
      bbox: zadanyBbox,
      crs: uzyj4326 ? "EPSG:4326" : "EPSG:3857",
      uzyjPng: uzyjPng,
      czyPrzezroczysta: czyPrzezroczysta,
      kluczUslugi: kluczUslugi,
      warstwa: w,
      szerZadana: szerZadana,
      wysZadana: wysZadana,
      status: "loading",
      img: new Image()
    };
    stan.mapaZywaMiksWmsZadania.set(idWarstwy, zadanie);

    function przypiszObsluge(imgObj) {
      imgObj.onload = function () {
        if (stan.mapaZywaMiksWmsZadania.get(idWarstwy) !== zadanie) return;
        stan.mapaZywaMiksWmsZadania.delete(idWarstwy);
        stan.mapaZywaMiksBledy.delete(idWarstwy);

        stan.wmsKadry = stan.wmsKadry.filter(function (stary) {
          if (stary.idWarstwy !== idWarstwy || stary.zoom !== z) return true;
          return !czyBboxPokrywaWidok(zadanie.bbox, stary.bbox);
        });
        stan.wmsKadry.push({
          idWarstwy: idWarstwy,
          zoom: z,
          bbox: zadanie.bbox,
          crs: zadanie.crs,
          img: imgObj,
          czas: Date.now()
        });
        if (stan.wmsKadry.length > Math.max(28, (stan.kanapka ? stan.kanapka.length : 1) * 10)) {
          const limitKadr = Math.max(28, (stan.kanapka ? stan.kanapka.length : 1) * 10);
          stan.wmsKadry.splice(0, stan.wmsKadry.length - limitKadr);
        }
        zglosRysowanieMapyZywej();
      };

      imgObj.onerror = function () {
        if (stan.mapaZywaMiksWmsZadania.get(idWarstwy) !== zadanie) return;
        if (zadanie.crs === "EPSG:3857" && !stan.wmsWymus4326.has(kluczUslugi)) {
          stan.wmsWymus4326.add(kluczUslugi);
          zadanie.crs = "EPSG:4326";
          const url4326 = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
            wymus4326: true,
            wymusPng: zadanie.uzyjPng,
            przezroczysta: czyPrzezroczysta
          });
          if (url4326) {
            zadanie.img = new Image();
            przypiszObsluge(zadanie.img);
            zadanie.img.src = url4326;
            return;
          }
        }
        if (!czyPrzezroczysta && !zadanie.uzyjPng && !stan.wmsWymusPng.has(kluczUslugi)) {
          stan.wmsWymusPng.add(kluczUslugi);
          zadanie.uzyjPng = true;
          const urlPng = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
            wymus4326: zadanie.crs === "EPSG:4326",
            wymusPng: true,
            przezroczysta: false
          });
          if (urlPng) {
            zadanie.img = new Image();
            przypiszObsluge(zadanie.img);
            zadanie.img.src = urlPng;
            return;
          }
        }
        if (!zadanie.ponowiono) {
          zadanie.ponowiono = true;
          const urlRetry = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
            wymus4326: zadanie.crs === "EPSG:4326",
            wymusPng: zadanie.uzyjPng,
            przezroczysta: czyPrzezroczysta
          });
          if (urlRetry) {
            setTimeout(function () {
              if (stan.mapaZywaMiksWmsZadania.get(idWarstwy) !== zadanie) return;
              zadanie.img = new Image();
              przypiszObsluge(zadanie.img);
              zadanie.img.src = urlRetry + (urlRetry.indexOf("?") >= 0 ? "&" : "?") + "_mt_r=" + Date.now();
            }, 800);
            return;
          }
        }
        stan.mapaZywaMiksWmsZadania.delete(idWarstwy);
        stan.mapaZywaMiksBledy.set(idWarstwy, kluczWidokuWms(z, zadanyBbox));
        zglosRysowanieMapyZywej();
      };
    }

    przypiszObsluge(zadanie.img);
    zadanie.img.src = url;
  }

  function pobierzKafelZCacheZywej(klucz, url, aktywneKlucze) {
    if (!url) return null;
    if (aktywneKlucze) aktywneKlucze.add(klucz);
    if (stan.cacheKafelkowZywej.has(klucz)) {
      const istniejacy = stan.cacheKafelkowZywej.get(klucz);
      stan.cacheKafelkowZywej.delete(klucz);
      stan.cacheKafelkowZywej.set(klucz, istniejacy);
      return istniejacy;
    }

    if (stan.cacheKafelkowZywej.size >= LIMIT_CACHE_KAFLI_ZYWEJ) {
      for (const para of stan.cacheKafelkowZywej) {
        if (para[1].status !== "loading") {
          stan.cacheKafelkowZywej.delete(para[0]);
          if (stan.cacheKafelkowZywej.size < LIMIT_CACHE_KAFLI_ZYWEJ) break;
        }
      }
    }

    const wpis = {
      status: "loading",
      img: new Image(),
      url: url
    };
    stan.cacheKafelkowZywej.set(klucz, wpis);

    wpis.img.onload = function () {
      wpis.status = "ok";
      zglosRysowanieMapyZywej();
    };
    wpis.img.onerror = function () {
      wpis.status = "err";
      zglosRysowanieMapyZywej();
    };
    wpis.img.src = url;
    return wpis;
  }

  function pobierzKafelekOsmZywej(z, tx, ty, aktywneKlucze) {
    const n = Math.pow(2, z);
    if (ty < 0 || ty >= n) return null;
    const xWrap = ((tx % n) + n) % n;
    const klucz = "osm|" + z + "/" + xWrap + "/" + ty;
    const url = "https://tile.openstreetmap.org/" + z + "/" + xWrap + "/" + ty + ".png";
    return pobierzKafelZCacheZywej(klucz, url, aktywneKlucze);
  }

  function znajdzGotowyKafelRodzica256(prefiksKlucza, z, tx, ty) {
    for (let dz = 1; dz <= 3 && z - dz >= 0; dz++) {
      const pz = z - dz;
      const skala = 1 << dz;
      const pTx = Math.floor(tx / skala);
      const pTy = Math.floor(ty / skala);
      const nP = Math.pow(2, pz);
      const pTxWrap = ((pTx % nP) + nP) % nP;
      const kluczP = prefiksKlucza + pz + "/" + pTxWrap + "/" + pTy;
      const wpis = stan.cacheKafelkowZywej.get(kluczP);
      if (wpis && wpis.status === "ok" && wpis.img.naturalWidth > 0) {
        const subX = ((tx % skala) + skala) % skala;
        const subY = ((ty % skala) + skala) % skala;
        const sW = wpis.img.naturalWidth / skala;
        const sH = wpis.img.naturalHeight / skala;
        return {
          img: wpis.img,
          sx: subX * sW,
          sy: subY * sH,
          sw: sW,
          sh: sH
        };
      }
    }
    return null;
  }

  function rysujGotowychPotomkow256(ctx, prefiksKlucza, z, tx, ty, rx, ry, rw, rh) {
    const cz = z + 1;
    if (cz > 20) return false;
    const nC = Math.pow(2, cz);
    const polW = rw / 2;
    const polH = rh / 2;
    let narysowano = false;
    for (let dy = 0; dy < 2; dy++) {
      const cy = ty * 2 + dy;
      if (cy < 0 || cy >= nC) continue;
      for (let dx = 0; dx < 2; dx++) {
        const cx = (((tx * 2 + dx) % nC) + nC) % nC;
        const wpis = stan.cacheKafelkowZywej.get(prefiksKlucza + cz + "/" + cx + "/" + cy);
        if (wpis && wpis.status === "ok" && wpis.img.naturalWidth > 0) {
          ctx.drawImage(
            wpis.img,
            Math.round(rx + dx * polW),
            Math.round(ry + dy * polH),
            Math.ceil(polW),
            Math.ceil(polH)
          );
          narysowano = true;
        }
      }
    }
    return narysowano;
  }

  function czyBboxPokrywaWidok(outer, inner) {
    if (!outer || !inner) return false;
    const eps = 1e-6;
    return (
      outer.minLon <= inner.minLon + eps &&
      outer.maxLon >= inner.maxLon - eps &&
      outer.minLat <= inner.minLat + eps &&
      outer.maxLat >= inner.maxLat - eps
    );
  }

  function obliczEkranowyProstokatKadruWms(bbox, c, z, szer, wys) {
    const pNW = latLonDoKafelka(bbox.maxLat, bbox.minLon, z);
    const pSE = latLonDoKafelka(bbox.minLat, bbox.maxLon, z);
    const x1 = szer / 2 + (pNW.x - c.x) * 256;
    const y1 = wys / 2 + (pNW.y - c.y) * 256;
    const x2 = szer / 2 + (pSE.x - c.x) * 256;
    const y2 = wys / 2 + (pSE.y - c.y) * 256;
    return { x1: x1, y1: y1, x2: x2, y2: y2, w: x2 - x1, h: y2 - y1 };
  }

  function rysujKadrWmsNaCanvasie(ctx, kadr, c, z, szer, wys) {
    const r = obliczEkranowyProstokatKadruWms(kadr.bbox, c, z, szer, wys);
    if (r.x2 <= 0 || r.x1 >= szer || r.y2 <= 0 || r.y1 >= wys || r.w < 1 || r.h < 1) return null;

    const img = kadr.img;
    const imgW = img.naturalWidth;
    const imgH = img.naturalHeight;
    if (imgW <= 0 || imgH <= 0) return null;

    const dLat = kadr.bbox.maxLat - kadr.bbox.minLat;
    if (kadr.crs === "EPSG:4326" && dLat > 0.35) {
      // Korekcja nieliniowości szerokości geograficznej między EPSG:4326 a Web Mercator przy małych zoomach
      const pasy = 16;
      const dx = Math.round(r.x1);
      const dw = Math.round(r.x2) - dx;
      for (let i = 0; i < pasy; i++) {
        const latTop = kadr.bbox.maxLat - (i / pasy) * dLat;
        const latBot = kadr.bbox.maxLat - ((i + 1) / pasy) * dLat;
        const yTop = wys / 2 + (latLonDoKafelka(latTop, kadr.bbox.minLon, z).y - c.y) * 256;
        const yBot = wys / 2 + (latLonDoKafelka(latBot, kadr.bbox.minLon, z).y - c.y) * 256;
        const sy = (i / pasy) * imgH;
        const sh = imgH / pasy;
        ctx.drawImage(img, 0, sy, imgW, sh, dx, yTop, dw, Math.max(1, yBot - yTop + 0.45));
      }
    } else {
      const rx = Math.round(r.x1);
      const ry = Math.round(r.y1);
      ctx.drawImage(img, rx, ry, Math.round(r.x2) - rx, Math.round(r.y2) - ry);
    }
    return r;
  }

  function rozpocznijPobranieKadruWms(w, idWarstwy, z, zadanyBbox, szerZadana, wysZadana) {
    anulujAktywneZadanieWms();
    const bazaAdresu = normalizujAdresHttpsGalerii(w.adres_uslugi);
    if (!bazaAdresu) return;
    const kluczUslugi = bazaAdresu.split("?")[0].toLowerCase();
    const czyPrzezroczysta = czyWarstwaWymagaPrzezroczystosciWms(w);
    const uzyj4326 = stan.wmsWymus4326.has(kluczUslugi) || czyWmsWymaga4326(bazaAdresu);
    const uzyjPng = stan.wmsWymusPng.has(kluczUslugi);

    const url = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
      wymus4326: uzyj4326,
      wymusPng: uzyjPng,
      przezroczysta: czyPrzezroczysta
    });
    if (!url) return;

    const zadanie = {
      idWarstwy: idWarstwy,
      zoom: z,
      bbox: zadanyBbox,
      crs: uzyj4326 ? "EPSG:4326" : "EPSG:3857",
      uzyjPng: uzyjPng,
      czyPrzezroczysta: czyPrzezroczysta,
      kluczUslugi: kluczUslugi,
      warstwa: w,
      szerZadana: szerZadana,
      wysZadana: wysZadana,
      status: "loading",
      img: new Image()
    };
    stan.wmsAktywneZadanie = zadanie;

    function przypiszObsluge(imgObj) {
      imgObj.onload = function () {
        if (stan.wmsAktywneZadanie !== zadanie) return;
        stan.wmsAktywneZadanie = null;
        stan.mapaZywaBledyWidoku = 0;

        // Usuwamy starsze kadry tej samej warstwy całkowicie zawarte w nowym kadrze tego samego zoomu
        stan.wmsKadry = stan.wmsKadry.filter(function (stary) {
          if (stary.idWarstwy !== idWarstwy || stary.zoom !== z) return true;
          return !czyBboxPokrywaWidok(zadanie.bbox, stary.bbox);
        });
        stan.wmsKadry.push({
          idWarstwy: idWarstwy,
          zoom: z,
          bbox: zadanie.bbox,
          crs: zadanie.crs,
          img: imgObj,
          czas: Date.now()
        });
        if (stan.wmsKadry.length > 14) {
          stan.wmsKadry.splice(0, stan.wmsKadry.length - 14);
        }
        zglosRysowanieMapyZywej();
      };

      imgObj.onerror = function () {
        if (stan.wmsAktywneZadanie !== zadanie) return;
        // 1. Automatyczny fallback z EPSG:3857 na EPSG:4326
        if (zadanie.crs === "EPSG:3857" && !stan.wmsWymus4326.has(kluczUslugi)) {
          stan.wmsWymus4326.add(kluczUslugi);
          zadanie.crs = "EPSG:4326";
          const url4326 = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
            wymus4326: true,
            wymusPng: zadanie.uzyjPng,
            przezroczysta: czyPrzezroczysta
          });
          if (url4326) {
            zadanie.img = new Image();
            przypiszObsluge(zadanie.img);
            zadanie.img.src = url4326;
            return;
          }
        }
        // 2. Automatyczny fallback z FORMAT=image/jpeg na nieprzezroczysty FORMAT=image/png
        if (!czyPrzezroczysta && !zadanie.uzyjPng && !stan.wmsWymusPng.has(kluczUslugi)) {
          stan.wmsWymusPng.add(kluczUslugi);
          zadanie.uzyjPng = true;
          const urlPng = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
            wymus4326: zadanie.crs === "EPSG:4326",
            wymusPng: true,
            przezroczysta: false
          });
          if (urlPng) {
            zadanie.img = new Image();
            przypiszObsluge(zadanie.img);
            zadanie.img.src = urlPng;
            return;
          }
        }
        if (!zadanie.ponowiono) {
          zadanie.ponowiono = true;
          const urlRetry = zbudujAdresObrazuWms(w, zadanyBbox, szerZadana, wysZadana, {
            wymus4326: zadanie.crs === "EPSG:4326",
            wymusPng: zadanie.uzyjPng,
            przezroczysta: czyPrzezroczysta
          });
          if (urlRetry) {
            setTimeout(function () {
              if (stan.wmsAktywneZadanie !== zadanie) return;
              zadanie.img = new Image();
              przypiszObsluge(zadanie.img);
              zadanie.img.src = urlRetry + (urlRetry.indexOf("?") >= 0 ? "&" : "?") + "_mt_r=" + Date.now();
            }, 800);
            return;
          }
        }
        stan.wmsAktywneZadanie = null;
        stan.mapaZywaBledyWidoku = 1;
        zglosRysowanieMapyZywej();
      };
    }

    przypiszObsluge(zadanie.img);
    zadanie.img.src = url;
  }

  function otworzMiksNaZywo(opcje) {
    if (!stan.kanapka || stan.kanapka.length === 0) return;
    const bezHistorii = Boolean(opcje && opcje.bezHistorii);
    const bylaZamknieta = stan.indeksMapyZywej < 0;

    if (bylaZamknieta && document.activeElement && document.activeElement !== document.body) {
      stan.ostatniFocusPrzedMapaZywa = document.activeElement;
    }

    const pelne = stan.kanapka.map(znajdzPelnaWarstweMiksu).filter(Boolean);
    pelne.forEach(function (w) { rozgrzejPolaczenieUslugi(w.adres_uslugi); });

    stan.mapaZywaTrybMiksu = true;
    stan.indeksMapyZywej = 0;
    stan.mapaZywaMiksUkryte.clear();
    stan.mapaZywaMiksTylkoSpod = false;
    stan.mapaZywaMiksKurtyna = false;
    stan.mapaZywaMiksBledy.clear();
    stan.mapaZywaMiksZmieniono = false;
    const zapisanyWidok = wczytajWidokMiksu();
    if (zapisanyWidok && Array.isArray(zapisanyWidok.ukryte)) {
      const idPozycji = stan.kanapka.map(function (x) { return x.id || (x.zbior + "__" + x.warstwa); });
      zapisanyWidok.ukryte.forEach(function (idU) {
        if (idPozycji.indexOf(idU) >= 0) stan.mapaZywaMiksUkryte.add(idU);
      });
      // Gdy zapamiętane ukrycia obejmują wszystko, startujemy od widoku pełnego miksu.
      if (stan.mapaZywaMiksUkryte.size >= idPozycji.length) stan.mapaZywaMiksUkryte.clear();
    }
    if (!stan.mapaZywaMiksKadr && zapisanyWidok && zapisanyWidok.kadr &&
        Number.isFinite(zapisanyWidok.kadr.lat) && Number.isFinite(zapisanyWidok.kadr.lon) && Number.isFinite(zapisanyWidok.kadr.zoom)) {
      stan.mapaZywaMiksKadr = zapisanyWidok.kadr;
    }
    // Gdy spodem miksu leży nakładka (przezroczysta), od razu włączamy podkład OSM.
    const spod = znajdzPelnaWarstweMiksu(stan.kanapka[0]);
    const spodJestNakladka = Boolean(spod) && (Boolean(spod.nakladka) || rozpoznajRoleWarstwy(spod) === "nakladka");
    // Na wąskim ekranie panel warstw zajmuje sporo miejsca, więc startuje zwinięty (przycisk „◧ Warstwy” go otwiera).
    if (typeof window !== "undefined" && window.matchMedia) {
      stan.mapaZywaMiksPanelWidoczny = !window.matchMedia("(max-width: 768px)").matches;
    }
    if (zapisanyWidok && typeof zapisanyWidok.panel === "boolean") {
      stan.mapaZywaMiksPanelWidoczny = zapisanyWidok.panel;
    }
    stan.mapaZywaBledyWidoku = 0;
    stan.wmsOstatniRuchMs = 0;
    stan.wmsTrwaPrzeciaganie = false;
    stan.mapaZywaPodkladOsm = (zapisanyWidok && typeof zapisanyWidok.osm === "boolean") ? zapisanyWidok.osm : spodJestNakladka;
    stan.mapaZywaPodkladReczny = null;
    stan.mapaZywaKrycie = 100;
    anulujAktywneZadanieWms();

    if (stan.mapaZywaMiksKadr) {
      stan.mapaZywaLat = stan.mapaZywaMiksKadr.lat;
      stan.mapaZywaLon = stan.mapaZywaMiksKadr.lon;
      stan.mapaZywaZoom = stan.mapaZywaMiksKadr.zoom;
    } else {
      const start = wybierzStartMiksuNaZywo(pelne);
      stan.mapaZywaLat = start.lat;
      stan.mapaZywaLon = start.lon;
      stan.mapaZywaZoom = start.zoom;
    }
    stan.mapaZywaKursorLat = null;
    stan.mapaZywaKursorLon = null;

    if (ref.mapaZywaTlo) {
      ref.mapaZywaTlo.hidden = false;
    }
    if (ref.odswiezNaglowekMapyZywej) {
      ref.odswiezNaglowekMapyZywej();
    }
    aktualizujBlokadeScrollaTla();
    if (bylaZamknieta && !bezHistorii && stan.indeksModala < 0 && !stan.mikserOtwarty) {
      oznaczHistorieNakladki("mapa-zywa");
    }
    zglosRysowanieMapyZywej();
    if (bylaZamknieta && ref.mapaZywaCanvas) {
      setTimeout(function () {
        if (stan.indeksMapyZywej >= 0 && ref.mapaZywaCanvas) {
          try {
            ref.mapaZywaCanvas.focus({ preventScroll: true });
          } catch (e) {
            // Ignorujemy błąd fokusu
          }
          zglosRysowanieMapyZywej();
        }
      }, 20);
    }
  }

  function otworzMapeZywa(indeks, opcje) {
    if (indeks < 0 || indeks >= stan.widoczne.length) return;
    const zachowajMiejsce = Boolean(opcje && opcje.zachowajMiejsce);
    const bezHistorii = Boolean(opcje && opcje.bezHistorii);
    const bylaZamknieta = stan.indeksMapyZywej < 0;

    if (bylaZamknieta && document.activeElement && document.activeElement !== document.body) {
      stan.ostatniFocusPrzedMapaZywa = document.activeElement;
    }

    const poprzednia = (!stan.mapaZywaTrybMiksu && stan.indeksMapyZywej >= 0) ? stan.widoczne[stan.indeksMapyZywej] : null;
    stan.mapaZywaTrybMiksu = false;
    stan.indeksMapyZywej = indeks;
    const w = stan.widoczne[indeks];
    rozgrzejPolaczenieUslugi(w.adres_uslugi);
    anulujAktywneZadanieWms();
    stan.mapaZywaBledyWidoku = 0;
    stan.wmsOstatniRuchMs = 0;
    stan.wmsTrwaPrzeciaganie = false;

    const rolaNowej = rozpoznajRoleWarstwy(w);
    const rolaPoprz = poprzednia ? rozpoznajRoleWarstwy(poprzednia) : null;
    const domyslnyPodklad = Boolean(w.nakladka) || rolaNowej === "nakladka";

    if (bylaZamknieta || rolaNowej !== rolaPoprz || stan.mapaZywaPodkladReczny === null) {
      stan.mapaZywaPodkladOsm = domyslnyPodklad;
      if (bylaZamknieta) {
        stan.mapaZywaPodkladReczny = null;
        stan.mapaZywaKrycie = 100;
      }
    }

    const start = wybierzStartMapyZywej(w);
    const zMax = maksZoomWarstwy(w);
    if (!zachowajMiejsce || !czyPunktPasujeDoZasieguWarstwy(w, stan.mapaZywaLat, stan.mapaZywaLon)) {
      stan.mapaZywaLat = start.lat;
      stan.mapaZywaLon = start.lon;
      stan.mapaZywaZoom = start.zoom;
    } else {
      stan.mapaZywaZoom = Math.max(MIN_ZOOM_MAPY_ZYWEJ, Math.min(zMax, stan.mapaZywaZoom));
      // Gdy przełączono na bardzo szczegółową warstwę (np. EGiB/KIUT <= 1 m/px) przy dużym oddaleniu, dociągnij zoom
      if ((Number(w.zalecany_piksel) || 2) <= 1 && stan.mapaZywaZoom < start.zoom - 1) {
        stan.mapaZywaZoom = Math.max(stan.mapaZywaZoom, start.zoom - 1);
      }
    }

    stan.mapaZywaKursorLat = null;
    stan.mapaZywaKursorLon = null;

    if (ref.mapaZywaTlo) {
      ref.mapaZywaTlo.hidden = false;
    }
    if (ref.odswiezNaglowekMapyZywej) {
      ref.odswiezNaglowekMapyZywej();
    }
    aktualizujBlokadeScrollaTla();
    if (bylaZamknieta && !bezHistorii && stan.indeksModala < 0 && !stan.mikserOtwarty) {
      oznaczHistorieNakladki("mapa-zywa");
    }
    zglosRysowanieMapyZywej();
    if (bylaZamknieta && ref.mapaZywaCanvas) {
      setTimeout(function () {
        if (stan.indeksMapyZywej >= 0 && ref.mapaZywaCanvas) {
          try {
            ref.mapaZywaCanvas.focus({ preventScroll: true });
          } catch (e) {
            // Ignorujemy błąd fokusu
          }
          zglosRysowanieMapyZywej();
        }
      }, 20);
    }
  }

  function zamknijMapeZywa(bezHistorii) {
    if (stan.indeksMapyZywej < 0 && (!ref.mapaZywaTlo || ref.mapaZywaTlo.hidden)) return;
    if (stan.mapaZywaTrybMiksu) {
      stan.mapaZywaMiksKadr = {
        lat: stan.mapaZywaLat,
        lon: stan.mapaZywaLon,
        zoom: stan.mapaZywaZoom
      };
      zapiszWidokMiksu();
      if (stan.mapaZywaMiksZmieniono && stan.mikserOtwarty) {
        stan.mapaZywaMiksZmieniono = false;
        zglosOdswiezeniePodgladuMiksera(true);
      }
    }
    stan.indeksMapyZywej = -1;
    stan.mapaZywaTrybMiksu = false;
    stan.wmsTrwaPrzeciaganie = false;
    anulujAktywneZadanieWms();
    anulujPorzuconeKafleZywej(null);
    if (ref.mapaZywaTlo) {
      ref.mapaZywaTlo.hidden = true;
    }
    if (stan.rafMapyZywej) {
      cancelAnimationFrame(stan.rafMapyZywej);
      stan.rafMapyZywej = 0;
    }
    aktualizujBlokadeScrollaTla();
    if (!bezHistorii && stan.indeksModala < 0 && !stan.mikserOtwarty) {
      cofnijHistorieNakladki();
    }
    if (stan.ostatniFocusPrzedMapaZywa && document.contains(stan.ostatniFocusPrzedMapaZywa)) {
      try {
        stan.ostatniFocusPrzedMapaZywa.focus({ preventScroll: true });
      } catch (e) {
        // Ignorujemy błąd fokusu
      }
    }
    stan.ostatniFocusPrzedMapaZywa = null;
  }

  function zbudujMapeZywaUi() {
    const tlo = el("div", "gw-mapa-zywa-tlo");
    tlo.hidden = true;
    tlo.setAttribute("role", "dialog");
    tlo.setAttribute("aria-modal", "true");
    tlo.setAttribute("aria-label", "Interaktywny podgląd pełnej warstwy");
    tlo.addEventListener("click", function (e) {
      if (e.target === tlo) zamknijMapeZywa();
    });

    const okno = el("div", "gw-mapa-zywa");

    // 1. Pasek nagłówka
    const naglowek = el("div", "gw-mz-naglowek");
    const tytulWrap = el("div", "gw-mz-tytul-wrap");
    const odznakiWrap = el("div", "gw-mz-odznaki");
    const tekstyWrap = el("div", "gw-mz-teksty");
    const tytul = el("h3", "gw-mz-tytul");
    const podtytul = el("div", "gw-mz-podtytul");
    tekstyWrap.appendChild(tytul);
    tekstyWrap.appendChild(podtytul);
    tytulWrap.appendChild(odznakiWrap);
    tytulWrap.appendChild(tekstyWrap);

    const akcjeGora = el("div", "gw-mz-akcje-gora");
    const nawWrap = el("div", "gw-mz-nawigacja");
    const btnPoprz = el("button", "gw-btn-prosty gw-mz-btn-naw", "←");
    btnPoprz.type = "button";
    btnPoprz.title = "Poprzednia warstwa na liście (zachowuje obecne miejsce na mapie)";
    btnPoprz.setAttribute("aria-label", "Poprzednia warstwa");
    btnPoprz.addEventListener("click", function () {
      if (stan.indeksMapyZywej > 0) {
        otworzMapeZywa(stan.indeksMapyZywej - 1, { zachowajMiejsce: true, bezHistorii: true });
      }
    });

    const licznikPoz = el("span", "gw-mz-licznik");

    const btnNast = el("button", "gw-btn-prosty gw-mz-btn-naw", "→");
    btnNast.type = "button";
    btnNast.title = "Następna warstwa na liście (zachowuje obecne miejsce na mapie)";
    btnNast.setAttribute("aria-label", "Następna warstwa");
    btnNast.addEventListener("click", function () {
      if (stan.indeksMapyZywej < stan.widoczne.length - 1) {
        otworzMapeZywa(stan.indeksMapyZywej + 1, { zachowajMiejsce: true, bezHistorii: true });
      }
    });
    nawWrap.appendChild(btnPoprz);
    nawWrap.appendChild(licznikPoz);
    nawWrap.appendChild(btnNast);

    const btnKanapka = el("button", "gw-btn-kanapka gw-mz-btn-miks", "☐ Dodaj do miksu");
    btnKanapka.type = "button";
    btnKanapka.addEventListener("click", function () {
      const w = stan.widoczne[stan.indeksMapyZywej];
      if (w) przelaczWarstweWKanapce(w);
    });

    let btnWyslij = null;
    if (czyPolaczonoZProgramem()) {
      btnWyslij = el("button", "gw-btn-dodaj-modal gw-mz-btn-wyslij", "Wyślij");
      btnWyslij.type = "button";
      btnWyslij.title = "Dodaj tę warstwę od razu do otwartego programu MapoTero";
      btnWyslij.addEventListener("click", function () {
        if (stan.mapaZywaTrybMiksu) {
          wyslijKanapkeDoMapoTero("okno_glowne", stan.zapiszJakoStyl);
          return;
        }
        const w = stan.widoczne[stan.indeksMapyZywej];
        if (w) wyslijDoMapoTero(w, btnWyslij);
      });
    }

    const btnPelnyEkran = el("button", "gw-btn-prosty gw-mz-btn-ekran", "⛶ Powiększ");
    btnPelnyEkran.type = "button";
    btnPelnyEkran.title = "Maksymalizuj okno mapy na cały ekran";
    btnPelnyEkran.setAttribute("aria-label", "Maksymalizuj okno mapy");
    btnPelnyEkran.addEventListener("click", function () {
      stan.mapaZywaPelnyEkran = !stan.mapaZywaPelnyEkran;
      okno.classList.toggle("pelny-ekran", stan.mapaZywaPelnyEkran);
      btnPelnyEkran.classList.toggle("aktywny", stan.mapaZywaPelnyEkran);
      btnPelnyEkran.textContent = stan.mapaZywaPelnyEkran ? "🗗 Zmniejsz" : "⛶ Powiększ";
      btnPelnyEkran.title = stan.mapaZywaPelnyEkran ? "Przywróć mniejsze okno mapy" : "Maksymalizuj okno mapy na cały ekran";
      zglosRysowanieMapyZywej();
    });

    const btnZamknij = el("button", "gw-modal-zamknij gw-mz-zamknij", "×");
    btnZamknij.type = "button";
    btnZamknij.title = "Zamknij podgląd mapy (Esc)";
    btnZamknij.setAttribute("aria-label", "Zamknij podgląd mapy");
    btnZamknij.addEventListener("click", function () {
      zamknijMapeZywa();
    });

    akcjeGora.appendChild(nawWrap);
    akcjeGora.appendChild(btnKanapka);
    if (btnWyslij) akcjeGora.appendChild(btnWyslij);
    akcjeGora.appendChild(btnPelnyEkran);
    akcjeGora.appendChild(btnZamknij);

    naglowek.appendChild(tytulWrap);
    naglowek.appendChild(akcjeGora);

    // 2. Pasek narzędzi mapy (zoom, skoki lokalizacji, podkład OSM, krycie)
    const narzedzia = el("div", "gw-mz-narzedzia");

    const zoomGrupa = el("div", "gw-mz-zoom-grupa");
    const btnZoomOut = el("button", "gw-btn-prosty gw-mz-btn-zoom", "−");
    btnZoomOut.type = "button";
    btnZoomOut.title = "Oddal mapę";
    btnZoomOut.setAttribute("aria-label", "Oddal mapę");

    const etykietaZoom = el("span", "gw-mz-zoom-opis", "z14");

    const btnZoomIn = el("button", "gw-btn-prosty gw-mz-btn-zoom", "+");
    btnZoomIn.type = "button";
    btnZoomIn.title = "Przybliż mapę";
    btnZoomIn.setAttribute("aria-label", "Przybliż mapę");

    zoomGrupa.appendChild(btnZoomOut);
    zoomGrupa.appendChild(etykietaZoom);
    zoomGrupa.appendChild(btnZoomIn);

    const miejscaGrupa = el("div", "gw-mz-miejsca");
    const btnMiejsceProbki = el("button", "gw-btn-prosty gw-mz-btn-miejsce", "📍 Miejsce próbki");
    btnMiejsceProbki.type = "button";
    btnMiejsceProbki.title = "Wróć do punktu próbki i zalecanej skali tej warstwy";
    btnMiejsceProbki.addEventListener("click", function () {
      if (stan.mapaZywaTrybMiksu) {
        const pelne = stan.kanapka.map(znajdzPelnaWarstweMiksu).filter(Boolean);
        const startM = wybierzStartMiksuNaZywo(pelne);
        stan.mapaZywaLat = startM.lat;
        stan.mapaZywaLon = startM.lon;
        stan.mapaZywaZoom = startM.zoom;
        zglosRysowanieMapyZywej();
        return;
      }
      const w = stan.widoczne[stan.indeksMapyZywej];
      if (!w) return;
      const start = wybierzStartMapyZywej(w);
      stan.mapaZywaLat = start.lat;
      stan.mapaZywaLon = start.lon;
      stan.mapaZywaZoom = start.zoom;
      zglosRysowanieMapyZywej();
    });

    const btnCalyZasieg = el("button", "gw-btn-prosty gw-mz-btn-miejsce", "Cały zasięg");
    btnCalyZasieg.type = "button";
    btnCalyZasieg.title = "Oddal mapę na cały zasięg kraju lub regionu warstwy";
    btnCalyZasieg.addEventListener("click", function () {
      const w = stan.mapaZywaTrybMiksu
        ? znajdzPelnaWarstweMiksu(stan.kanapka[0])
        : stan.widoczne[stan.indeksMapyZywej];
      if (!w) return;
      const rect = canvas.getBoundingClientRect();
      const szer = Math.max(320, rect.width || 800);
      const wys = Math.max(240, rect.height || 520);
      let bbox = null;
      if (w.zasieg && Array.isArray(w.zasieg.bbox) && w.zasieg.bbox.length === 4) {
        bbox = w.zasieg.bbox;
      } else if (w.zasieg && w.zasieg.maska_hex) {
        bbox = obliczBboxMaski(w.zasieg.maska_hex);
      }
      if (!bbox) {
        const kod = (w.zasieg && w.zasieg.kod) || "PL";
        if (kod === "CZ") bbox = [12.1, 48.55, 18.86, 51.06];
        else if (kod === "SK") bbox = [16.84, 47.73, 22.56, 49.61];
        else if (kod === "LT") bbox = [20.95, 53.89, 26.83, 56.45];
        else if (kod === "DE-SN") bbox = [11.87, 50.17, 15.04, 51.68];
        else if (kod === "DE-BB") bbox = [11.26, 51.36, 14.77, 53.56];
        else if (kod === "DE") bbox = [5.87, 47.27, 15.04, 55.06];
        else if (kod === "BALTYK") bbox = [13.5, 53.8, 21.6, 56.4];
        else bbox = [14.1, 49.0, 24.15, 54.85];
      }
      stan.mapaZywaLon = (Number(bbox[0]) + Number(bbox[2])) / 2;
      stan.mapaZywaLat = (Number(bbox[1]) + Number(bbox[3])) / 2;
      let zDop = MIN_ZOOM_MAPY_ZYWEJ;
      for (let z = 14; z >= MIN_ZOOM_MAPY_ZYWEJ; z--) {
        const p1 = latLonDoKafelka(Math.max(bbox[1], bbox[3]), Math.min(bbox[0], bbox[2]), z);
        const p2 = latLonDoKafelka(Math.min(bbox[1], bbox[3]), Math.max(bbox[0], bbox[2]), z);
        if (Math.abs(p2.x - p1.x) * 256 <= szer * 0.88 && Math.abs(p2.y - p1.y) * 256 <= wys * 0.88) {
          zDop = z;
          break;
        }
      }
      stan.mapaZywaZoom = zDop;
      zglosRysowanieMapyZywej();
    });

    const selectSkok = document.createElement("select");
    selectSkok.className = "gw-mz-select-miejsce";
    selectSkok.setAttribute("aria-label", "Skocz do wybranego miejsca");
    const optStart = document.createElement("option");
    optStart.value = "";
    optStart.textContent = "Skocz do miejsca…";
    selectSkok.appendChild(optStart);
    SKROTY_MIEJSC_MAPY_ZYWEJ.forEach(function (m, i) {
      const opt = document.createElement("option");
      opt.value = String(i);
      opt.textContent = m.nazwa;
      selectSkok.appendChild(opt);
    });
    selectSkok.addEventListener("change", function () {
      const idx = parseInt(selectSkok.value, 10);
      selectSkok.value = "";
      if (!Number.isFinite(idx) || idx < 0 || idx >= SKROTY_MIEJSC_MAPY_ZYWEJ.length) return;
      const m = SKROTY_MIEJSC_MAPY_ZYWEJ[idx];
      const w = stan.mapaZywaTrybMiksu
        ? znajdzPelnaWarstweMiksu(stan.kanapka[0])
        : stan.widoczne[stan.indeksMapyZywej];
      stan.mapaZywaLat = m.lat;
      stan.mapaZywaLon = m.lon;
      if (w) {
        const start = wybierzStartMapyZywej(w);
        stan.mapaZywaZoom = Math.max(m.zoom, Math.min(maksZoomWarstwy(w), start.zoom));
      } else {
        stan.mapaZywaZoom = m.zoom;
      }
      zglosRysowanieMapyZywej();
    });

    miejscaGrupa.appendChild(btnMiejsceProbki);
    miejscaGrupa.appendChild(btnCalyZasieg);
    miejscaGrupa.appendChild(selectSkok);

    const wygladGrupa = el("div", "gw-mz-wyglad");
    const lblPodklad = el("label", "gw-mz-chk-podklad");
    const chkPodklad = document.createElement("input");
    chkPodklad.type = "checkbox";
    chkPodklad.addEventListener("change", function () {
      stan.mapaZywaPodkladOsm = chkPodklad.checked;
      stan.mapaZywaPodkladReczny = chkPodklad.checked;
      if (stan.mapaZywaTrybMiksu) zapiszWidokMiksu();
      zglosRysowanieMapyZywej();
    });
    lblPodklad.appendChild(chkPodklad);
    lblPodklad.appendChild(document.createTextNode(" Podkład OSM"));
    lblPodklad.title = "Wyświetl pod spodem mapę drogową OpenStreetMap (przydatne przy nakładkach i porównywaniu z suwakiem krycia)";

    const krycieWrap = el("label", "gw-mz-krycie-wrap");
    const krycieEtyk = el("span", "gw-mz-krycie-etyk", "Krycie 100%");
    const suwakKrycia = document.createElement("input");
    suwakKrycia.type = "range";
    suwakKrycia.className = "gw-mz-suwak-krycia";
    suwakKrycia.min = "10";
    suwakKrycia.max = "100";
    suwakKrycia.step = "5";
    suwakKrycia.value = "100";
    suwakKrycia.setAttribute("aria-label", "Krycie przeglądanej warstwy");
    suwakKrycia.addEventListener("input", function () {
      stan.mapaZywaKrycie = Math.max(10, Math.min(100, parseInt(suwakKrycia.value, 10) || 100));
      krycieEtyk.textContent = "Krycie " + stan.mapaZywaKrycie + "%";
      zglosRysowanieMapyZywej();
    });
    krycieWrap.appendChild(krycieEtyk);
    krycieWrap.appendChild(suwakKrycia);

    const btnPonow = el("button", "gw-btn-prosty gw-mz-btn-ponow", "↻ Ponów kafle");
    btnPonow.type = "button";
    btnPonow.hidden = true;
    btnPonow.title = "Spróbuj ponownie pobrać kafle, których serwer nie zwrócił na czas";
    btnPonow.addEventListener("click", function () {
      const doUsuniecia = [];
      stan.cacheKafelkowZywej.forEach(function (val, key) {
        if (val.status === "err") doUsuniecia.push(key);
      });
      doUsuniecia.forEach(function (k) { stan.cacheKafelkowZywej.delete(k); });
      stan.mapaZywaBledyWidoku = 0;
      stan.mapaZywaMiksBledy.clear();
      stan.wmsOstatniRuchMs = 0;
      anulujAktywneZadanieWms();
      stan.mapaZywaWersjaPonowienia++;
      zglosRysowanieMapyZywej();
    });

    const btnPanelWarstw = el("button", "gw-btn-prosty gw-mz-btn-panel", "◧ Warstwy");
    btnPanelWarstw.type = "button";
    btnPanelWarstw.hidden = true;
    btnPanelWarstw.title = "Pokaż lub ukryj panel boczny z warstwami miksu (klawisz P)";
    btnPanelWarstw.addEventListener("click", function () {
      stan.mapaZywaMiksPanelWidoczny = !stan.mapaZywaMiksPanelWidoczny;
      if (stan.mapaZywaTrybMiksu) zapiszWidokMiksu();
      zastosujWidocznoscPaneluMiksu();
    });

    const btnSpod = el("button", "gw-btn-prosty gw-mz-btn-spod", "⇆ Tylko spód");
    btnSpod.type = "button";
    btnSpod.hidden = true;
    btnSpod.setAttribute("aria-pressed", "false");
    btnSpod.title = "Porównanie przed/po: pokazuje tylko warstwę spodnią, bez nałożonych warstw (klawisz B)";
    function przelaczTylkoSpod() {
      stan.mapaZywaMiksTylkoSpod = !stan.mapaZywaMiksTylkoSpod;
      if (stan.mapaZywaMiksTylkoSpod) stan.mapaZywaMiksKurtyna = false;
      btnSpod.classList.toggle("aktywny", stan.mapaZywaMiksTylkoSpod);
      btnSpod.setAttribute("aria-pressed", stan.mapaZywaMiksTylkoSpod ? "true" : "false");
      btnSpod.textContent = stan.mapaZywaMiksTylkoSpod ? "⇆ Pokaż miks" : "⇆ Tylko spód";
      aktualizujStanKurtyny();
      zglosRysowanieMapyZywej();
    }
    btnSpod.addEventListener("click", przelaczTylkoSpod);

    const btnKurtyna = el("button", "gw-btn-prosty gw-mz-btn-kurtyna", "◫ Kurtyna");
    btnKurtyna.type = "button";
    btnKurtyna.hidden = true;
    btnKurtyna.setAttribute("aria-pressed", "false");
    btnKurtyna.title = "Suwak porównawczy przed/po: po lewej spód, po prawej pełny miks";
    function aktualizujStanKurtyny() {
      const pokaz = stan.mapaZywaTrybMiksu && stan.kanapka.length >= 2 && stan.mapaZywaMiksKurtyna;
      btnKurtyna.classList.toggle("aktywny", pokaz);
      btnKurtyna.setAttribute("aria-pressed", pokaz ? "true" : "false");
      if (kurtynaWrap) {
        kurtynaWrap.hidden = !pokaz;
        kurtynaWrap.style.left = (Math.max(0.05, Math.min(0.95, stan.mapaZywaMiksKurtynaPoz)) * 100).toFixed(2) + "%";
        kurtynaWrap.setAttribute("aria-valuenow", String(Math.round(stan.mapaZywaMiksKurtynaPoz * 100)));
      }
    }
    function wylaczTylkoSpodJesliAktywny() {
      if (!stan.mapaZywaMiksTylkoSpod) return;
      stan.mapaZywaMiksTylkoSpod = false;
      btnSpod.classList.remove("aktywny");
      btnSpod.setAttribute("aria-pressed", "false");
      btnSpod.textContent = "⇆ Tylko spód";
    }
    btnKurtyna.addEventListener("click", function () {
      stan.mapaZywaMiksKurtyna = !stan.mapaZywaMiksKurtyna;
      if (stan.mapaZywaMiksKurtyna) wylaczTylkoSpodJesliAktywny();
      aktualizujStanKurtyny();
      zglosRysowanieMapyZywej();
    });

    const btnKopiujKadr = el("button", "gw-btn-prosty gw-mz-btn-kopiuj", "📋 Współrzędne");
    btnKopiujKadr.type = "button";
    btnKopiujKadr.title = "Kopiuje współrzędne środka mapy i zoom";
    btnKopiujKadr.addEventListener("click", function () {
      const tekst = stan.mapaZywaLat.toFixed(5) + ", " + stan.mapaZywaLon.toFixed(5) + " (zoom " + stan.mapaZywaZoom + ")";
      const pokazSukces = function () {
        btnKopiujKadr.textContent = "✓ Skopiowano";
        setTimeout(function () { btnKopiujKadr.textContent = "📋 Współrzędne"; }, 1500);
      };
      const pokazBlad = function () {
        btnKopiujKadr.textContent = "⚠ Brak dostępu";
        setTimeout(function () { btnKopiujKadr.textContent = "📋 Współrzędne"; }, 2000);
      };
      const kopiujFallback = function () {
        try {
          const ta = document.createElement("textarea");
          ta.value = tekst;
          ta.setAttribute("readonly", "readonly");
          ta.style.position = "fixed";
          ta.style.left = "-9999px";
          document.body.appendChild(ta);
          ta.select();
          const ok = document.execCommand && document.execCommand("copy");
          ta.remove();
          if (ok) pokazSukces();
          else pokazBlad();
        } catch (err) {
          pokazBlad();
        }
      };
      if (global.navigator && global.navigator.clipboard && global.navigator.clipboard.writeText) {
        global.navigator.clipboard.writeText(tekst).then(pokazSukces).catch(kopiujFallback);
      } else {
        kopiujFallback();
      }
    });

    const btnPngMapy = el("button", "gw-btn-prosty gw-mz-btn-png", "💾 PNG");
    btnPngMapy.type = "button";
    btnPngMapy.title = "Zapisuje bieżący widok mapy jako PNG (może być zablokowane, gdy serwer map nie udostępnia obrazu przeglądarce)";
    btnPngMapy.addEventListener("click", function () {
      const stary = btnPngMapy.textContent;
      const komunikat = function (t) {
        btnPngMapy.textContent = t;
        setTimeout(function () { btnPngMapy.textContent = stary; }, 3500);
      };
      const znajdzBlokujaceWarstwy = function () {
        if (!stan.mapaZywaTrybMiksu) return [];
        const nazwy = [];
        stan.kanapka.forEach(function (it, idx) {
          const id = it.id || (it.zbior + "__" + it.warstwa);
          if (stan.mapaZywaMiksUkryte.has(id) || (stan.mapaZywaMiksTylkoSpod && idx > 0)) return;
          const wpis = stan.mapaZywaMiksBufory.get(id);
          if (!wpis) return;
          try {
            wpis.canvas.toDataURL("image/png");
          } catch (e2) {
            nazwy.push(it.nazwa || it.warstwa);
          }
        });
        return nazwy;
      };
      try {
        ref.mapaZywaCanvas.toBlob(function (b) {
          if (!b) { komunikat("⚠ Nie udało się"); return; }
          const url = URL.createObjectURL(b);
          const a = document.createElement("a");
          a.href = url;
          a.download = "mapa-na-zywo.png";
          document.body.appendChild(a);
          a.click();
          a.remove();
          setTimeout(function () { URL.revokeObjectURL(url); }, 2000);
        }, "image/png");
      } catch (err) {
        const blokujace = znajdzBlokujaceWarstwy();
        if (blokujace.length > 0) {
          const listaNazw = blokujace.slice(0, 2).join(", ") + (blokujace.length > 2 ? "…" : "");
          komunikat("⚠ Blokada CORS: " + listaNazw);
        } else {
          komunikat("⚠ Zablokowane przez serwer map");
        }
      }
    });

    wygladGrupa.appendChild(lblPodklad);
    wygladGrupa.appendChild(krycieWrap);
    wygladGrupa.appendChild(btnPonow);
    wygladGrupa.appendChild(btnSpod);
    wygladGrupa.appendChild(btnKurtyna);
    wygladGrupa.appendChild(btnKopiujKadr);
    wygladGrupa.appendChild(btnPngMapy);
    wygladGrupa.appendChild(btnPanelWarstw);

    narzedzia.appendChild(zoomGrupa);
    narzedzia.appendChild(miejscaGrupa);
    narzedzia.appendChild(wygladGrupa);

    // Główna strefa: mapa + stały boczny panel warstw miksera (zwijany/zamykany na życzenie)
    const strefaGlowna = el("div", "gw-mz-glowna-strefa");
    const panelMiksu = el("aside", "gw-mz-panel-miksu");
    panelMiksu.hidden = true;
    panelMiksu.setAttribute("aria-label", "Warstwy w miksie");
    const panelMiksuNaglowek = el("div", "gw-mz-panel-naglowek");
    panelMiksuNaglowek.appendChild(el("strong", null, "Warstwy miksu"));
    const btnZamknijPanel = el("button", "gw-mz-panel-zamknij", "×");
    btnZamknijPanel.type = "button";
    btnZamknijPanel.title = "Ukryj panel warstw (możesz go przywrócić przyciskiem „◧ Warstwy”)";
    btnZamknijPanel.setAttribute("aria-label", "Ukryj panel warstw");
    btnZamknijPanel.addEventListener("click", function () {
      stan.mapaZywaMiksPanelWidoczny = false;
      if (stan.mapaZywaTrybMiksu) zapiszWidokMiksu();
      zastosujWidocznoscPaneluMiksu();
    });
    panelMiksuNaglowek.appendChild(btnZamknijPanel);
    const panelMiksuPodsumowanie = el("div", "gw-mz-panel-podsumowanie", "");
    panelMiksuPodsumowanie.setAttribute("role", "status");
    panelMiksuPodsumowanie.setAttribute("aria-live", "polite");
    const panelMiksuLista = el("div", "gw-mz-panel-lista");
    const panelMiksuNota = el("div", "gw-mz-panel-nota", "Góra listy leży na wierzchu. Zmiany zapisują się od razu w Mikserze. Skróty: 1–9 ukryj/pokaż warstwę, P panel, O podkład OSM, B tylko spód.");
    panelMiksu.appendChild(panelMiksuNaglowek);
    panelMiksu.appendChild(panelMiksuPodsumowanie);
    panelMiksu.appendChild(panelMiksuLista);
    panelMiksu.appendChild(panelMiksuNota);

    function zastosujWidocznoscPaneluMiksu() {
      const pokaz = stan.mapaZywaTrybMiksu && stan.mapaZywaMiksPanelWidoczny;
      panelMiksu.hidden = !pokaz;
      btnPanelWarstw.hidden = !stan.mapaZywaTrybMiksu;
      btnPanelWarstw.classList.toggle("aktywny", pokaz);
      btnPanelWarstw.setAttribute("aria-expanded", pokaz ? "true" : "false");
      btnSpod.hidden = !stan.mapaZywaTrybMiksu || stan.kanapka.length < 2;
      btnKurtyna.hidden = !stan.mapaZywaTrybMiksu || stan.kanapka.length < 2;
      if (btnSpod.hidden && stan.mapaZywaMiksTylkoSpod) przelaczTylkoSpod();
      if (btnKurtyna.hidden && stan.mapaZywaMiksKurtyna) stan.mapaZywaMiksKurtyna = false;
      btnSpod.classList.toggle("aktywny", stan.mapaZywaMiksTylkoSpod);
      btnSpod.setAttribute("aria-pressed", stan.mapaZywaMiksTylkoSpod ? "true" : "false");
      btnSpod.textContent = stan.mapaZywaMiksTylkoSpod ? "⇆ Pokaż miks" : "⇆ Tylko spód";
      aktualizujStanKurtyny();
      zglosRysowanieMapyZywej();
    }

    // 3. Obszar interaktywnego canvasa
    const obszar = el("div", "gw-mz-obszar");
    const canvas = document.createElement("canvas");
    canvas.className = "gw-mz-canvas";
    canvas.tabIndex = 0;
    canvas.setAttribute("aria-label", "Interaktywna mapa warstwy — przeciągaj myszką, aby przesuwać, i kręć kółkiem, aby przybliżać");

    const banerSkali = el("div", "gw-mz-podpowiedz-skali");
    banerSkali.hidden = true;
    const banerSkaliTekst = el("span", "gw-mz-podpowiedz-tekst");
    const btnPrzyblizSkale = el("button", "gw-mz-btn-przybliz-skale", "Przybliż tutaj");
    btnPrzyblizSkale.type = "button";
    btnPrzyblizSkale.addEventListener("click", function () {
      const w = stan.widoczne[stan.indeksMapyZywej];
      if (!w) return;
      const start = wybierzStartMapyZywej(w);
      stan.mapaZywaZoom = Math.max(stan.mapaZywaZoom + 1, start.zoom);
      zglosRysowanieMapyZywej();
    });
    banerSkali.appendChild(banerSkaliTekst);
    banerSkali.appendChild(btnPrzyblizSkale);

    const piguLadowanie = el("div", "gw-mz-ladowanie", "Pobieranie kafli…");
    piguLadowanie.hidden = true;

    const ladowanieSrodek = el("div", "gw-mz-ladowanie-srodek");
    ladowanieSrodek.hidden = true;
    ladowanieSrodek.setAttribute("role", "status");
    ladowanieSrodek.setAttribute("aria-live", "polite");
    const ladowanieKarta = el("div", "gw-mz-ladowanie-karta");
    const ladowanieSpinner = el("span", "gw-mz-spinner");
    ladowanieSpinner.setAttribute("aria-hidden", "true");
    const ladowanieTeksty = el("div", "gw-mz-ladowanie-teksty");
    const ladowanieTytul = el("div", "gw-mz-ladowanie-tytul");
    const ladowanieTytulTekst = el("span", null, "Trwa wczytywanie mapy");
    const ladowanieKropki = el("span", "gw-mz-kropki");
    ladowanieKropki.setAttribute("aria-hidden", "true");
    ladowanieTytul.appendChild(ladowanieTytulTekst);
    ladowanieTytul.appendChild(ladowanieKropki);
    const ladowanieOpis = el("div", "gw-mz-ladowanie-opis", "");
    const ladowaniePasek = el("div", "gw-mz-pasek");
    ladowaniePasek.setAttribute("aria-hidden", "true");
    ladowanieTeksty.appendChild(ladowanieTytul);
    ladowanieTeksty.appendChild(ladowanieOpis);
    ladowanieTeksty.appendChild(ladowaniePasek);
    ladowanieKarta.appendChild(ladowanieSpinner);
    ladowanieKarta.appendChild(ladowanieTeksty);
    ladowanieSrodek.appendChild(ladowanieKarta);

    const podzialkaWrap = el("div", "gw-mz-podzialka");
    const podzialkaKreska = el("div", "gw-mz-podzialka-kreska");
    const podzialkaTekst = el("span", "gw-mz-podzialka-tekst", "1 km");
    podzialkaWrap.appendChild(podzialkaKreska);
    podzialkaWrap.appendChild(podzialkaTekst);

    const kurtynaWrap = el("div", "gw-mz-kurtyna-linia");
    kurtynaWrap.hidden = true;
    kurtynaWrap.tabIndex = 0;
    kurtynaWrap.setAttribute("role", "slider");
    kurtynaWrap.setAttribute("aria-label", "Pozycja kurtyny porównawczej przed/po");
    kurtynaWrap.setAttribute("aria-valuemin", "5");
    kurtynaWrap.setAttribute("aria-valuemax", "95");
    kurtynaWrap.setAttribute("aria-valuenow", "50");
    kurtynaWrap.appendChild(el("span", "gw-mz-kurtyna-uchwyt", "⇆"));
    let dragKurtyna = false;
    kurtynaWrap.addEventListener("pointerdown", function (e) {
      dragKurtyna = true;
      try { kurtynaWrap.setPointerCapture(e.pointerId); } catch (err) { /* brak */ }
      e.preventDefault();
      e.stopPropagation();
    });
    kurtynaWrap.addEventListener("pointermove", function (e) {
      if (!dragKurtyna) return;
      const r = obszar.getBoundingClientRect();
      const poz = Math.max(0.05, Math.min(0.95, (e.clientX - r.left) / Math.max(1, r.width)));
      stan.mapaZywaMiksKurtynaPoz = poz;
      kurtynaWrap.style.left = (poz * 100).toFixed(2) + "%";
      kurtynaWrap.setAttribute("aria-valuenow", String(Math.round(poz * 100)));
      zglosRysowanieMapyZywej();
    });
    function zakonczDragKurtyny() {
      dragKurtyna = false;
    }
    kurtynaWrap.addEventListener("pointerup", zakonczDragKurtyny);
    kurtynaWrap.addEventListener("pointercancel", zakonczDragKurtyny);
    kurtynaWrap.addEventListener("keydown", function (e) {
      if (e.key === "ArrowLeft" || e.key === "ArrowRight") {
        e.preventDefault();
        e.stopPropagation();
        const krok = e.key === "ArrowLeft" ? -0.05 : 0.05;
        stan.mapaZywaMiksKurtynaPoz = Math.max(0.05, Math.min(0.95, stan.mapaZywaMiksKurtynaPoz + krok));
        aktualizujStanKurtyny();
        zglosRysowanieMapyZywej();
      }
    });

    obszar.appendChild(canvas);
    obszar.appendChild(kurtynaWrap);
    obszar.appendChild(ladowanieSrodek);
    obszar.appendChild(banerSkali);
    obszar.appendChild(piguLadowanie);
    obszar.appendChild(podzialkaWrap);

    // 4. Dolny pasek stanu (współrzędne WGS84 + PL-1992 oraz atrybucja źródła)
    const stopka = el("div", "gw-mz-stopka");
    const wspolrzedneTekst = el("span", "gw-mz-wspolrzedne");
    const zrodloTekst = el("span", "gw-mz-zrodlo");
    stopka.appendChild(wspolrzedneTekst);
    stopka.appendChild(zrodloTekst);

    strefaGlowna.appendChild(obszar);
    strefaGlowna.appendChild(panelMiksu);

    okno.appendChild(naglowek);
    okno.appendChild(narzedzia);
    okno.appendChild(strefaGlowna);
    okno.appendChild(stopka);
    tlo.appendChild(okno);

    // Skróty klawiszowe i pułapka fokusu okna mapy (działają, gdy fokus nie jest w polu formularza).
    // Nasłuch na dokumencie, bo po przebudowie panelu warstw fokus wraca na <body> (poza oknem).
    document.addEventListener("keydown", function (e) {
      if (stan.indeksMapyZywej < 0 || tlo.hidden) return;
      obsluzPulapkeFokusu(e, okno);
      if (e.defaultPrevented || e.ctrlKey || e.metaKey || e.altKey) return;
      const tag = e.target && e.target.tagName;
      if (tag === "INPUT" || tag === "SELECT" || tag === "TEXTAREA") return;
      const klawisz = String(e.key || "").toLowerCase();
      if (klawisz === "o") {
        e.preventDefault();
        chkPodklad.click();
      } else if (!stan.mapaZywaTrybMiksu) {
        return;
      } else if (klawisz === "p") {
        e.preventDefault();
        btnPanelWarstw.click();
      } else if (klawisz === "b") {
        e.preventDefault();
        if (!btnSpod.hidden) przelaczTylkoSpod();
      } else if (/^[1-9]$/.test(klawisz)) {
        // Numer liczony od góry listy, tak jak w panelu warstw.
        const idx = stan.kanapka.length - parseInt(klawisz, 10);
        if (idx < 0) return;
        e.preventDefault();
        const item = stan.kanapka[idx];
        const idW = item.id || (item.zbior + "__" + item.warstwa);
        wylaczTylkoSpodJesliAktywny();
        if (stan.mapaZywaMiksUkryte.has(idW)) stan.mapaZywaMiksUkryte.delete(idW);
        else stan.mapaZywaMiksUkryte.add(idW);
        zapiszWidokMiksu();
        zbudujPanelWarstwMiksu();
        zglosRysowanieMapyZywej();
      }
    });

    function zaktualizujPasekWspolrzednych() {
      const jestKursor = stan.mapaZywaKursorLat !== null && stan.mapaZywaKursorLon !== null;
      const lat = jestKursor ? stan.mapaZywaKursorLat : stan.mapaZywaLat;
      const lon = jestKursor ? stan.mapaZywaKursorLon : stan.mapaZywaLon;
      const kierLat = lat >= 0 ? "N" : "S";
      const kierLon = lon >= 0 ? "E" : "W";
      let opis =
        (jestKursor ? "Kursor: " : "Środek: ") +
        Math.abs(lat).toFixed(4).replace(".", ",") + "° " + kierLat + ", " +
        Math.abs(lon).toFixed(4).replace(".", ",") + "° " + kierLon;

      if (lat >= 48.5 && lat <= 55.5 && lon >= 13.5 && lon <= 24.8) {
        const pl92 = wgs84DoPl1992(lat, lon);
        opis += " · PL-1992: X=" + Math.round(pl92.x) + ", Y=" + Math.round(pl92.y);
      }
      wspolrzedneTekst.textContent = opis;
    }

    function odswiezPrzyciskMapyZywejKanapki() {
      if (stan.mapaZywaTrybMiksu) return;
      if (stan.indeksMapyZywej < 0 || stan.indeksMapyZywej >= stan.widoczne.length) return;
      const w = stan.widoczne[stan.indeksMapyZywej];
      const idx = indeksWKanapce(w);
      const wMiksie = idx >= 0;
      btnKanapka.classList.toggle("aktywny", wMiksie);
      btnKanapka.textContent = wMiksie ? "✓ W miksie (#" + (idx + 1) + ")" : "☐ Dodaj do miksu";
      btnKanapka.title = wMiksie
        ? "Usuń tę warstwę z kompozycji w Mikserze warstw"
        : "Dodaj warstwę do kompozycji w Mikserze warstw";
      if (btnWyslij) btnWyslij.hidden = wMiksie;
    }

    function odswiezNaglowekMapyZywej() {
      if (stan.indeksMapyZywej < 0) return;

      if (stan.mapaZywaTrybMiksu) {
        odznakiWrap.innerHTML = "";
        odznakiWrap.appendChild(el("span", "gw-odznaka gw-typ-wms", "MIKS"));
        tytul.textContent = "Podgląd miksu na żywo (" + stan.kanapka.length + ")";
        const maRzezbe = stan.kanapka.some(function (it, idx) {
          return idx > 0 && znajdzTryb(it.tryb).kod === "RzezbaTerenu";
        });
        podtytul.textContent = maRzezbe
          ? "Warstwy łączone w przeglądarce · „7 Rzeźba terenu” w pełnej jakości przy CORS (inaczej Mnożenie)"
          : "Warstwy łączone w przeglądarce z kryciem i trybem mieszania z Miksera";

        nawWrap.hidden = true;
        btnKanapka.hidden = true;
        if (btnWyslij) {
          btnWyslij.hidden = stan.kanapka.length === 0;
          btnWyslij.textContent = "▶ Wyślij miks";
          btnWyslij.title = "Ustawia ten miks warstw w głównym oknie programu MapoTero";
        }
        krycieWrap.hidden = true;
        zastosujWidocznoscPaneluMiksu();
        zbudujPanelWarstwMiksu();

        chkPodklad.checked = stan.mapaZywaPodkladOsm;
        btnMiejsceProbki.title = "Wróć do obszaru wspólnego dla warstw miksera";
        zaktualizujPasekWspolrzednych();
        return;
      }

      if (stan.indeksMapyZywej >= stan.widoczne.length) return;
      nawWrap.hidden = false;
      btnKanapka.hidden = false;
      if (btnWyslij) {
        btnWyslij.hidden = false;
        btnWyslij.textContent = "Wyślij";
        btnWyslij.title = "Dodaj tę warstwę od razu do otwartego programu MapoTero";
      }
      krycieWrap.hidden = false;
      zastosujWidocznoscPaneluMiksu();

      const w = stan.widoczne[stan.indeksMapyZywej];
      odznakiWrap.innerHTML = "";
      odznakiWrap.appendChild(el("span", klasaTypu(w.typ), w.typ || "WMS"));
      if (w.nakladka) {
        odznakiWrap.appendChild(el("span", "gw-odznaka gw-odznaka-nakladka", "Nakładka"));
      }
      tytul.textContent = w.nazwa || w.warstwa;
      const czesciPod = [w.zbior];
      if (w.zalecany_piksel) czesciPod.push("zalecane " + formatujPiksel(w.zalecany_piksel));
      if (w.miejsce_probki) czesciPod.push("próbka: " + w.miejsce_probki);
      podtytul.textContent = czesciPod.join(" · ");

      licznikPoz.textContent = formatujLicznikPozycjiModala(stan.indeksMapyZywej, stan.widoczne.length);
      btnPoprz.disabled = stan.indeksMapyZywej <= 0;
      btnNast.disabled = stan.indeksMapyZywej >= stan.widoczne.length - 1;

      chkPodklad.checked = stan.mapaZywaPodkladOsm;
      suwakKrycia.value = String(stan.mapaZywaKrycie);
      krycieEtyk.textContent = "Krycie " + stan.mapaZywaKrycie + "%";

      const pProbki = parsujMiejsceProbki(w.miejsce_probki);
      btnMiejsceProbki.title = pProbki
        ? "Wróć do miejsca próbki: " + w.miejsce_probki
        : "Wróć do punktu startowego i zalecanej skali warstwy";

      odswiezPrzyciskMapyZywejKanapki();
      zaktualizujPasekWspolrzednych();
    }

    function zmienZoomWokolPunktu(krok, kotwicaPxX, kotwicaPxY) {
      const w = stan.mapaZywaTrybMiksu
        ? znajdzPelnaWarstweMiksu(stan.kanapka[0])
        : stan.widoczne[stan.indeksMapyZywej];
      if (!w) return;
      const zMax = stan.mapaZywaTrybMiksu ? 19 : Math.max(19, maksZoomWarstwy(w));
      const staryZ = stan.mapaZywaZoom;
      const nowyZ = Math.max(MIN_ZOOM_MAPY_ZYWEJ, Math.min(zMax, staryZ + krok));
      if (nowyZ === staryZ) return;

      const rect = canvas.getBoundingClientRect();
      const szer = Math.max(1, rect.width || canvas.clientWidth || 800);
      const wys = Math.max(1, rect.height || canvas.clientHeight || 520);
      const pxX = Number.isFinite(kotwicaPxX) ? kotwicaPxX : szer / 2;
      const pxY = Number.isFinite(kotwicaPxY) ? kotwicaPxY : wys / 2;

      const cStary = latLonDoKafelka(stan.mapaZywaLat, stan.mapaZywaLon, staryZ);
      const ptGeo = kafelekDoLatLon(
        cStary.x + (pxX - szer / 2) / 256,
        cStary.y + (pxY - wys / 2) / 256,
        staryZ
      );
      const ptNowy = latLonDoKafelka(ptGeo.lat, ptGeo.lon, nowyZ);
      const noweCentrum = kafelekDoLatLon(
        ptNowy.x - (pxX - szer / 2) / 256,
        ptNowy.y - (pxY - wys / 2) / 256,
        nowyZ
      );

      stan.mapaZywaLat = Math.max(-85.0, Math.min(85.0, noweCentrum.lat));
      stan.mapaZywaLon = ((noweCentrum.lon + 540) % 360) - 180;
      stan.mapaZywaZoom = nowyZ;
      zglosRysowanieMapyZywej();
    }

    btnZoomIn.addEventListener("click", function () { zmienZoomWokolPunktu(1); });
    btnZoomOut.addEventListener("click", function () { zmienZoomWokolPunktu(-1); });

    // Obsługa przeciągania myszką / jednym palcem, dwukliku, kółka myszy, pinch-to-zoom i klawiatury
    let dragStan = null;
    let pinchStan = null;
    let wheelAkum = 0;
    let ostatniCzasWheel = 0;

    function pozycjaWewnatrzCanvas(clientX, clientY) {
      const rect = canvas.getBoundingClientRect();
      return {
        x: clientX - rect.left,
        y: clientY - rect.top,
        szer: Math.max(1, rect.width || 1),
        wys: Math.max(1, rect.height || 1)
      };
    }

    canvas.addEventListener("pointerdown", function (e) {
      if (e.pointerType === "mouse" && e.button !== 0) return;
      if (pinchStan) return;
      dragStan = {
        pointerId: e.pointerId,
        startX: e.clientX,
        startY: e.clientY,
        cStart: latLonDoKafelka(stan.mapaZywaLat, stan.mapaZywaLon, stan.mapaZywaZoom),
        zoom: stan.mapaZywaZoom,
        ruszono: false
      };
      canvas.classList.add("przeciaganie");
      try {
        canvas.setPointerCapture(e.pointerId);
      } catch (err) {
        // Ignorujemy brak wsparcia
      }
    });

    canvas.addEventListener("pointermove", function (e) {
      const poz = pozycjaWewnatrzCanvas(e.clientX, e.clientY);
      if (dragStan && dragStan.pointerId === e.pointerId && !pinchStan) {
        const dx = e.clientX - dragStan.startX;
        const dy = e.clientY - dragStan.startY;
        if (Math.abs(dx) > 2 || Math.abs(dy) > 2) {
          dragStan.ruszono = true;
          stan.wmsTrwaPrzeciaganie = true;
          stan.wmsOstatniRuchMs = Date.now();
        }
        const n = Math.pow(2, dragStan.zoom);
        const nowyCx = dragStan.cStart.x - dx / 256;
        const nowyCy = Math.max(0.05, Math.min(n - 0.05, dragStan.cStart.y - dy / 256));
        const g = kafelekDoLatLon(nowyCx, nowyCy, dragStan.zoom);
        stan.mapaZywaLat = Math.max(-85.0, Math.min(85.0, g.lat));
        stan.mapaZywaLon = ((g.lon + 540) % 360) - 180;
        zglosRysowanieMapyZywej();
      }

      const cTeraz = latLonDoKafelka(stan.mapaZywaLat, stan.mapaZywaLon, stan.mapaZywaZoom);
      const kGeo = kafelekDoLatLon(
        cTeraz.x + (poz.x - poz.szer / 2) / 256,
        cTeraz.y + (poz.y - poz.wys / 2) / 256,
        stan.mapaZywaZoom
      );
      stan.mapaZywaKursorLat = Math.max(-85.05, Math.min(85.05, kGeo.lat));
      stan.mapaZywaKursorLon = ((kGeo.lon + 540) % 360) - 180;
      zaktualizujPasekWspolrzednych();
    });

    function zakonczDrag(e) {
      if (!dragStan || (e && e.pointerId !== undefined && dragStan.pointerId !== e.pointerId)) return;
      const czyBylRuch = dragStan.ruszono;
      try {
        canvas.releasePointerCapture(dragStan.pointerId);
      } catch (err) {
        // Ignorujemy
      }
      dragStan = null;
      stan.wmsTrwaPrzeciaganie = false;
      canvas.classList.remove("przeciaganie");
      if (czyBylRuch) {
        stan.wmsOstatniRuchMs = 0;
        zglosRysowanieMapyZywej();
      }
    }

    canvas.addEventListener("pointerup", zakonczDrag);
    canvas.addEventListener("pointercancel", zakonczDrag);
    canvas.addEventListener("pointerleave", function () {
      if (!dragStan) {
        stan.mapaZywaKursorLat = null;
        stan.mapaZywaKursorLon = null;
        zaktualizujPasekWspolrzednych();
      }
    });

    canvas.addEventListener("wheel", function (e) {
      e.preventDefault();
      const teraz = Date.now();
      if (teraz - ostatniCzasWheel > 260) {
        wheelAkum = 0;
      }
      ostatniCzasWheel = teraz;

      const mnoznikTrybu = e.deltaMode === 1 ? 36 : (e.deltaMode === 2 ? 120 : 1);
      wheelAkum += e.deltaY * mnoznikTrybu;
      const prog = 48;
      if (Math.abs(wheelAkum) < prog) return;

      const krok = wheelAkum < 0 ? 1 : -1;
      wheelAkum = 0;
      stan.wmsOstatniRuchMs = Date.now();
      const poz = pozycjaWewnatrzCanvas(e.clientX, e.clientY);
      zmienZoomWokolPunktu(krok, poz.x, poz.y);
    }, { passive: false });

    canvas.addEventListener("dblclick", function (e) {
      e.preventDefault();
      const poz = pozycjaWewnatrzCanvas(e.clientX, e.clientY);
      zmienZoomWokolPunktu(e.shiftKey ? -1 : 1, poz.x, poz.y);
    });

    // Obsługa pinch-to-zoom dwoma palcami na urządzeniach dotykowych
    canvas.addEventListener("touchstart", function (e) {
      if (e.touches.length === 2) {
        dragStan = null;
        canvas.classList.remove("przeciaganie");
        const t0 = e.touches[0];
        const t1 = e.touches[1];
        const rect = canvas.getBoundingClientRect();
        pinchStan = {
          dystansStart: Math.hypot(t1.clientX - t0.clientX, t1.clientY - t0.clientY),
          midStart: {
            x: (t0.clientX + t1.clientX) / 2 - rect.left,
            y: (t0.clientY + t1.clientY) / 2 - rect.top
          },
          latStart: stan.mapaZywaLat,
          lonStart: stan.mapaZywaLon,
          zoomStart: stan.mapaZywaZoom
        };
      }
    }, { passive: true });

    canvas.addEventListener("touchmove", function (e) {
      if (!pinchStan || e.touches.length !== 2) return;
      e.preventDefault();
      const t0 = e.touches[0];
      const t1 = e.touches[1];
      const rect = canvas.getBoundingClientRect();
      const dystTeraz = Math.hypot(t1.clientX - t0.clientX, t1.clientY - t0.clientY);
      const midTeraz = {
        x: (t0.clientX + t1.clientX) / 2 - rect.left,
        y: (t0.clientY + t1.clientY) / 2 - rect.top
      };
      const szer = Math.max(1, rect.width || 360);
      const wys = Math.max(1, rect.height || 300);
      const w = stan.mapaZywaTrybMiksu ? null : stan.widoczne[stan.indeksMapyZywej];
      const zMax = stan.mapaZywaTrybMiksu ? 19 : (w ? Math.max(19, maksZoomWarstwy(w)) : 19);
      const dZoom = Math.round(Math.log2(Math.max(0.25, dystTeraz / Math.max(10, pinchStan.dystansStart))));
      const celZ = Math.max(MIN_ZOOM_MAPY_ZYWEJ, Math.min(zMax, pinchStan.zoomStart + dZoom));
      const noweC = obliczNoweCentrumPoPinch(
        pinchStan.latStart,
        pinchStan.lonStart,
        pinchStan.zoomStart,
        celZ,
        pinchStan.midStart,
        midTeraz,
        szer,
        wys
      );
      stan.mapaZywaLat = Math.max(-85.0, Math.min(85.0, noweC.lat));
      stan.mapaZywaLon = ((noweC.lon + 540) % 360) - 180;
      stan.mapaZywaZoom = celZ;
      stan.wmsTrwaPrzeciaganie = true;
      stan.wmsOstatniRuchMs = Date.now();
      zglosRysowanieMapyZywej();
    }, { passive: false });

    canvas.addEventListener("touchend", function (e) {
      if (e.touches.length < 2 && pinchStan) {
        pinchStan = null;
        stan.wmsTrwaPrzeciaganie = false;
        stan.wmsOstatniRuchMs = 0;
        zglosRysowanieMapyZywej();
      }
    }, { passive: true });

    canvas.addEventListener("keydown", function (e) {
      const krokPx = 110;
      if (e.key === "ArrowLeft" || e.key === "ArrowRight" || e.key === "ArrowUp" || e.key === "ArrowDown") {
        e.preventDefault();
        e.stopPropagation();
        const c = latLonDoKafelka(stan.mapaZywaLat, stan.mapaZywaLon, stan.mapaZywaZoom);
        const dx = e.key === "ArrowLeft" ? -krokPx : (e.key === "ArrowRight" ? krokPx : 0);
        const dy = e.key === "ArrowUp" ? -krokPx : (e.key === "ArrowDown" ? krokPx : 0);
        const g = kafelekDoLatLon(c.x + dx / 256, c.y + dy / 256, stan.mapaZywaZoom);
        stan.mapaZywaLat = Math.max(-85.0, Math.min(85.0, g.lat));
        stan.mapaZywaLon = ((g.lon + 540) % 360) - 180;
        zglosRysowanieMapyZywej();
      } else if (e.key === "+" || e.key === "=") {
        e.preventDefault();
        zmienZoomWokolPunktu(1);
      } else if (e.key === "-" || e.key === "_") {
        e.preventDefault();
        zmienZoomWokolPunktu(-1);
      } else if (e.key === "0" || e.key === "Home") {
        e.preventDefault();
        btnMiejsceProbki.click();
      }
    });

    if (typeof ResizeObserver !== "undefined") {
      const ro = new ResizeObserver(function () {
        if (stan.indeksMapyZywej >= 0) zglosRysowanieMapyZywej();
      });
      ro.observe(obszar);
    } else if (typeof window !== "undefined") {
      window.addEventListener("resize", function () {
        if (stan.indeksMapyZywej >= 0) zglosRysowanieMapyZywej();
      }, { passive: true });
    }

    const panelStatusWiersze = new Map();

    function wyczyscWskaznikiUpuszczenia() {
      panelMiksuLista.querySelectorAll(".cel-upuszczenia, .cel-nad, .cel-pod").forEach(function (n) {
        n.classList.remove("cel-upuszczenia", "cel-nad", "cel-pod");
      });
    }

    function obliczDocelowyIndeksDrop(zIndeksu, naIndeks, czyNad) {
      let cel = czyNad
        ? (zIndeksu < naIndeks ? naIndeks : naIndeks + 1)
        : (zIndeksu < naIndeks ? naIndeks - 1 : naIndeks);
      return Math.max(0, Math.min(stan.kanapka.length - 1, cel));
    }

    function zbudujPanelWarstwMiksu() {
      const aktywny = document.activeElement;
      const zapisanyFokus = (aktywny && panelMiksuLista.contains(aktywny) && aktywny.dataset && aktywny.dataset.id && aktywny.dataset.rola)
        ? { id: aktywny.dataset.id, rola: aktywny.dataset.rola }
        : null;

      panelMiksuLista.innerHTML = "";
      panelStatusWiersze.clear();
      if (!stan.kanapka || stan.kanapka.length === 0) return;

      // Wyświetlamy od góry stosu (ostatnia w stan.kanapka = na wierzchu) do spodu (podkład)
      for (let idx = stan.kanapka.length - 1; idx >= 0; idx--) {
        (function (i) {
          const item = stan.kanapka[i];
          const id = item.id || (item.zbior + "__" + item.warstwa);
          const ukryta = stan.mapaZywaMiksUkryte.has(id);
          const jestSpodem = i === 0;
          const trybInfo = jestSpodem ? TRYBY_MIESZANIA[0] : znajdzTryb(item.tryb);
          const jestRzezba = !jestSpodem && trybInfo.kod === "RzezbaTerenu";

          const karta = el("div", "gw-mz-p-warstwa" + (ukryta ? " ukryta" : ""));
          const gora = el("div", "gw-mz-p-gora");

          // Uchwyt do przeciągania kolejności (strzałki ▲▼ zostają dla klawiatury i dotyku).
          const uchwyt = el("span", "gw-mz-p-uchwyt", "⠿");
          uchwyt.draggable = true;
          karta.dataset.idx = String(i);
          // Dotyk i rysik: przeciąganie na zdarzeniach wskaźnika (HTML5 drag&drop nie działa na ekranach dotykowych).
          let dragDotyk = null;
          uchwyt.addEventListener("pointerdown", function (e) {
            if (e.pointerType === "mouse") return;
            dragDotyk = { cel: null };
            try { uchwyt.setPointerCapture(e.pointerId); } catch (err) { /* brak przechwycenia */ }
            karta.classList.add("przeciagana");
            e.preventDefault();
          });
          uchwyt.addEventListener("pointermove", function (e) {
            if (!dragDotyk) return;
            const pod = document.elementFromPoint(e.clientX, e.clientY);
            const kartaCel = pod && pod.closest ? pod.closest(".gw-mz-p-warstwa") : null;
            wyczyscWskaznikiUpuszczenia();
            dragDotyk.cel = kartaCel && kartaCel !== karta ? kartaCel : null;
            if (dragDotyk.cel) {
              const rc = dragDotyk.cel.getBoundingClientRect();
              dragDotyk.nad = e.clientY < rc.top + rc.height / 2;
              dragDotyk.cel.classList.add(dragDotyk.nad ? "cel-nad" : "cel-pod");
            }
          });
          function zakonczDragDotyk() {
            if (!dragDotyk) return;
            const cel = dragDotyk.cel;
            const czyNad = Boolean(dragDotyk.nad);
            dragDotyk = null;
            karta.classList.remove("przeciagana");
            wyczyscWskaznikiUpuszczenia();
            const j = cel ? parseInt(cel.dataset.idx, 10) : NaN;
            if (!Number.isInteger(j) || j === i) return;
            const docelowy = obliczDocelowyIndeksDrop(i, j, czyNad);
            if (docelowy === i) return;
            const przenoszonaD = stan.kanapka.splice(i, 1)[0];
            stan.kanapka.splice(docelowy, 0, przenoszonaD);
            stan.mapaZywaMiksZmieniono = true;
            poZmianieKanapki(true);
            zbudujPanelWarstwMiksu();
            zglosRysowanieMapyZywej();
          }
          uchwyt.addEventListener("pointerup", zakonczDragDotyk);
          uchwyt.addEventListener("pointercancel", zakonczDragDotyk);
          uchwyt.title = "Przeciągnij, aby zmienić kolejność warstwy";
          uchwyt.setAttribute("aria-hidden", "true");
          uchwyt.addEventListener("dragstart", function (e) {
            e.dataTransfer.setData("text/plain", String(i));
            e.dataTransfer.effectAllowed = "move";
            try { e.dataTransfer.setDragImage(karta, 12, 12); } catch (err) { /* bez miniatury */ }
            karta.classList.add("przeciagana");
          });
          uchwyt.addEventListener("dragend", function () {
            karta.classList.remove("przeciagana");
            wyczyscWskaznikiUpuszczenia();
          });
          karta.addEventListener("dragover", function (e) {
            e.preventDefault();
            e.dataTransfer.dropEffect = "move";
            const rc = karta.getBoundingClientRect();
            const czyNad = e.clientY < rc.top + rc.height / 2;
            karta.classList.toggle("cel-nad", czyNad);
            karta.classList.toggle("cel-pod", !czyNad);
          });
          karta.addEventListener("dragleave", function () {
            karta.classList.remove("cel-upuszczenia", "cel-nad", "cel-pod");
          });
          karta.addEventListener("drop", function (e) {
            e.preventDefault();
            const rc = karta.getBoundingClientRect();
            const czyNad = e.clientY < rc.top + rc.height / 2;
            wyczyscWskaznikiUpuszczenia();
            const z = parseInt(e.dataTransfer.getData("text/plain"), 10);
            if (!Number.isInteger(z) || z === i || z < 0 || z >= stan.kanapka.length) return;
            const docelowy = obliczDocelowyIndeksDrop(z, i, czyNad);
            if (docelowy === z) return;
            const przenoszona = stan.kanapka.splice(z, 1)[0];
            stan.kanapka.splice(docelowy, 0, przenoszona);
            stan.mapaZywaMiksZmieniono = true;
            poZmianieKanapki(true);
            zbudujPanelWarstwMiksu();
            zglosRysowanieMapyZywej();
          });

          const statusDot = el("span", "gw-mz-miks-status");
          statusDot.setAttribute("aria-hidden", "true");

          const btnOko = el("button", "gw-mz-p-btn-oko", ukryta ? "○" : "👁");
          btnOko.type = "button";
          btnOko.dataset.id = id;
          btnOko.dataset.rola = "oko";
          btnOko.title = ukryta ? "Pokaż warstwę" : "Ukryj tymczasowo warstwę";
          btnOko.setAttribute("aria-label", btnOko.title);
          btnOko.addEventListener("click", function () {
            wylaczTylkoSpodJesliAktywny();
            if (stan.mapaZywaMiksUkryte.has(id)) stan.mapaZywaMiksUkryte.delete(id);
            else stan.mapaZywaMiksUkryte.add(id);
            zapiszWidokMiksu();
            zbudujPanelWarstwMiksu();
            zglosRysowanieMapyZywej();
          });

          const nazwa = el("div", "gw-mz-p-nazwa", item.nazwa || item.warstwa);
          nazwa.title = item.nazwa || item.warstwa;

          const kolPrzyciski = el("div", "gw-mz-p-kolejnosc");
          const btnSolo = el("button", "gw-mz-p-btn-k", "◎");
          btnSolo.type = "button";
          btnSolo.dataset.id = id;
          btnSolo.dataset.rola = "solo";
          btnSolo.title = "Pokaż tylko tę warstwę (kliknij ponownie, aby przywrócić wszystkie)";
          btnSolo.setAttribute("aria-label", "Pokaż tylko warstwę " + (item.nazwa || item.warstwa));
          btnSolo.addEventListener("click", function () {
            wylaczTylkoSpodJesliAktywny();
            const idPozycji = function (x) { return x.id || (x.zbior + "__" + x.warstwa); };
            const innaWidoczna = stan.kanapka.some(function (x) {
              return idPozycji(x) !== id && !stan.mapaZywaMiksUkryte.has(idPozycji(x));
            });
            if (innaWidoczna || stan.mapaZywaMiksUkryte.has(id)) {
              stan.kanapka.forEach(function (x) { stan.mapaZywaMiksUkryte.add(idPozycji(x)); });
              stan.mapaZywaMiksUkryte.delete(id);
            } else {
              stan.mapaZywaMiksUkryte.clear();
            }
            zapiszWidokMiksu();
            zbudujPanelWarstwMiksu();
            zglosRysowanieMapyZywej();
          });
          kolPrzyciski.appendChild(btnSolo);
          const btnOdswiezW = el("button", "gw-mz-p-btn-k gw-mz-p-btn-r", "↻");
          btnOdswiezW.type = "button";
          btnOdswiezW.dataset.id = id;
          btnOdswiezW.dataset.rola = "odswiez";
          btnOdswiezW.title = "Odśwież tylko tę warstwę (czyści jej bufor i pobiera ponownie)";
          btnOdswiezW.setAttribute("aria-label", "Odśwież warstwę " + (item.nazwa || item.warstwa));
          btnOdswiezW.addEventListener("click", function () {
            anulujZadanieWmsMiksu(id);
            stan.mapaZywaMiksBledy.delete(id);
            stan.wmsKadry = stan.wmsKadry.filter(function (k) { return k.idWarstwy !== id; });
            const doUsun = [];
            stan.cacheKafelkowZywej.forEach(function (val, key) {
              if (key.indexOf("|" + id + "|") >= 0) doUsun.push(key);
            });
            doUsun.forEach(function (k) { stan.cacheKafelkowZywej.delete(k); });
            stan.wmsOstatniRuchMs = 0;
            zglosRysowanieMapyZywej();
          });
          kolPrzyciski.appendChild(btnOdswiezW);

          const btnGora = el("button", "gw-mz-p-btn-k", "▲");
          btnGora.type = "button";
          btnGora.dataset.id = id;
          btnGora.dataset.rola = "gora";
          btnGora.title = "Przesuń wyżej (na wierzch)";
          btnGora.disabled = i >= stan.kanapka.length - 1;
          btnGora.addEventListener("click", function () {
            if (i >= stan.kanapka.length - 1) return;
            const tmp = stan.kanapka[i + 1];
            stan.kanapka[i + 1] = stan.kanapka[i];
            stan.kanapka[i] = tmp;
            stan.mapaZywaMiksZmieniono = true;
            poZmianieKanapki(true);
            zbudujPanelWarstwMiksu();
            zglosRysowanieMapyZywej();
          });

          const btnDol = el("button", "gw-mz-p-btn-k", "▼");
          btnDol.type = "button";
          btnDol.dataset.id = id;
          btnDol.dataset.rola = "dol";
          btnDol.title = "Przesuń niżej (pod spód)";
          btnDol.disabled = i <= 0;
          btnDol.addEventListener("click", function () {
            if (i <= 0) return;
            const tmp = stan.kanapka[i - 1];
            stan.kanapka[i - 1] = stan.kanapka[i];
            stan.kanapka[i] = tmp;
            stan.mapaZywaMiksZmieniono = true;
            poZmianieKanapki(true);
            zbudujPanelWarstwMiksu();
            zglosRysowanieMapyZywej();
          });
          kolPrzyciski.appendChild(btnGora);
          kolPrzyciski.appendChild(btnDol);

          gora.appendChild(uchwyt);
          gora.appendChild(statusDot);
          gora.appendChild(btnOko);
          gora.appendChild(nazwa);
          gora.appendChild(kolPrzyciski);
          karta.appendChild(gora);

          if (jestSpodem) {
            karta.appendChild(el("div", "gw-mz-p-spod-opis", "Podkład bazowy (spód)"));
          } else {
            const krycieWiersz = el("div", "gw-mz-p-wiersz");
            const suwak = document.createElement("input");
            suwak.type = "range";
            suwak.className = "gw-mz-p-suwak";
            suwak.dataset.id = id;
            suwak.dataset.rola = "suwak";
            suwak.min = String(MIN_KRYCIE);
            suwak.max = String(PELNE_KRYCIE);
            suwak.step = "5";
            suwak.value = String(poprawneKrycie(item.krycie));
            suwak.setAttribute("aria-label", "Krycie warstwy " + (item.nazwa || item.warstwa));
            const wart = el("span", "gw-mz-p-krycie-val", poprawneKrycie(item.krycie) + "%");
            suwak.addEventListener("input", function () {
              const v = poprawneKrycie(suwak.value);
              item.krycie = v;
              wart.textContent = v + "%";
              stan.mapaZywaMiksZmieniono = true;
              zglosRysowanieMapyZywej();
            });
            suwak.addEventListener("change", function () {
              poZmianieKanapki(true);
            });
            krycieWiersz.appendChild(suwak);
            krycieWiersz.appendChild(wart);
            karta.appendChild(krycieWiersz);

            const selectTryb = document.createElement("select");
            selectTryb.className = "gw-mz-p-select";
            selectTryb.dataset.id = id;
            selectTryb.dataset.rola = "tryb";
            selectTryb.setAttribute("aria-label", "Tryb mieszania warstwy " + (item.nazwa || item.warstwa));
            TRYBY_MIESZANIA.forEach(function (t) {
              const op = document.createElement("option");
              op.value = t.kod;
              op.textContent = t.kod === "RzezbaTerenu" ? t.nazwa + " (w miarę możliwości pełna)" : t.nazwa;
              if (t.kod === trybInfo.kod) op.selected = true;
              selectTryb.appendChild(op);
            });
            selectTryb.addEventListener("change", function () {
              item.tryb = selectTryb.value;
              stan.mapaZywaMiksZmieniono = true;
              poZmianieKanapki(true);
              zglosRysowanieMapyZywej();
            });
            karta.appendChild(selectTryb);
            if (jestRzezba) {
              karta.appendChild(el("div", "gw-mz-p-uwaga", "Pełna Rzeźba terenu, gdy serwer udostępnia obraz (CORS); w przeciwnym razie Mnożenie."));
            }
          }

          const alertEl = el("div", "gw-mz-p-alert");
          alertEl.hidden = true;
          karta.appendChild(alertEl);

          panelStatusWiersze.set(id, { karta: karta, dot: statusDot, alert: alertEl, nazwa: item.nazwa || item.warstwa });
          panelMiksuLista.appendChild(karta);
        })(idx);
      }

      if (zapisanyFokus) {
        const dopasowany = Array.from(panelMiksuLista.querySelectorAll("[data-id][data-rola]")).find(function (node) {
          return node.dataset.id === zapisanyFokus.id && node.dataset.rola === zapisanyFokus.rola && !node.disabled;
        }) || Array.from(panelMiksuLista.querySelectorAll("[data-id][data-rola='oko']")).find(function (node) {
          return node.dataset.id === zapisanyFokus.id;
        });
        if (dopasowany) {
          try { dopasowany.focus({ preventScroll: true }); } catch (err) { /* ignorujemy */ }
        }
      }
    }

    function odswiezStatusyPaneluMiksu(statusyWarstw, ostrzezeniaWarstw) {
      if (!statusyWarstw) return;
      let nWidocznych = 0;
      let nGotowych = 0;
      let nLadowanych = 0;
      const bledne = [];
      panelStatusWiersze.forEach(function (elW, id) {
        const stZbiorczy = statusyWarstw.get(id);
        if (stZbiorczy && stZbiorczy !== "hidden") {
          nWidocznych++;
          if (stZbiorczy === "ok") nGotowych++;
          else if (stZbiorczy === "loading") nLadowanych++;
          else if (stZbiorczy === "err") bledne.push(elW.nazwa);
        }
      });
      let podsumowanie;
      if (stan.mapaZywaMiksTylkoSpod) {
        podsumowanie = "Pokazuję tylko warstwę spodnią (porównanie przed/po).";
      } else if (nWidocznych === 0) {
        podsumowanie = "Wszystkie warstwy są ukryte.";
      } else {
        podsumowanie = "Gotowe: " + nGotowych + " z " + nWidocznych;
        if (nLadowanych > 0) podsumowanie += " · wczytuje się: " + nLadowanych;
        if (bledne.length > 0) podsumowanie += " · brak odpowiedzi: " + bledne.join(", ");
      }
      panelMiksuPodsumowanie.textContent = podsumowanie;
      panelMiksuPodsumowanie.classList.toggle("blad", bledne.length > 0);
      btnPanelWarstw.textContent = bledne.length > 0 ? "◧ Warstwy (⚠ " + bledne.length + ")" : "◧ Warstwy";

      panelStatusWiersze.forEach(function (elW, id) {
        const st = statusyWarstw.get(id);
        elW.karta.classList.remove("ok", "ladowanie", "blad");
        elW.dot.classList.remove("ok", "ladowanie", "blad");
        if (st === "ok") {
          elW.karta.classList.add("ok");
          elW.dot.classList.add("ok");
        } else if (st === "loading") {
          elW.karta.classList.add("ladowanie");
          elW.dot.classList.add("ladowanie");
        } else if (st === "err") {
          elW.karta.classList.add("blad");
          elW.dot.classList.add("blad");
        }
        if (elW.alert) {
          const tekstAlertu = ostrzezeniaWarstw ? ostrzezeniaWarstw.get(id) : "";
          elW.alert.hidden = !tekstAlertu;
          elW.alert.textContent = tekstAlertu || "";
        }
      });
    }

    function rysujJednaWarstweNaCtx(ctxCel, w, idWarstwy, szer, wys, dpr, c, z, metryNaPx, aktywneKluczeKafli, dlaMiksu) {
      let ladowane = 0;
      let bledy = 0;
      let narysowanoWarstwe = false;
      const czyNakladkaWms = czyWarstwaWymagaPrzezroczystosciWms(w);
      const typUslugi = String(w.typ || "WMS").toUpperCase();
      const konfWmts = typUslugi === "WMTS" ? konfiguracjaWmtsWarstwy(w) : null;

      if (typUslugi === "XYZ" || typUslugi === "TMS" || (konfWmts && konfWmts.tryb === "mercator")) {
        if (!dlaMiksu) anulujAktywneZadanieWms();
        const zNatMax = konfWmts ? konfWmts.zMax : maksZoomWarstwy(w);
        const zEff = Math.min(zNatMax, z);
        const skalaNad = Math.pow(2, z - zEff);
        const bok = 256 * skalaNad;
        const cEff = latLonDoKafelka(stan.mapaZywaLat, stan.mapaZywaLon, zEff);
        const txMin = Math.floor(cEff.x - szer / (2 * bok));
        const txMax = Math.floor(cEff.x + szer / (2 * bok));
        const tyMin = Math.floor(cEff.y - wys / (2 * bok));
        const tyMax = Math.floor(cEff.y + wys / (2 * bok));
        const nEff = Math.pow(2, zEff);
        const prefiks = "m256|" + idWarstwy + "|";

        const listaKafli = [];
        for (let ty = tyMin; ty <= tyMax; ty++) {
          if (ty < 0 || ty >= nEff) continue;
          for (let tx = txMin; tx <= txMax; tx++) {
            const dx = szer / 2 + (tx - cEff.x) * bok;
            const dy = wys / 2 + (ty - cEff.y) * bok;
            const dist2 = Math.pow(dx + bok / 2 - szer / 2, 2) + Math.pow(dy + bok / 2 - wys / 2, 2);
            listaKafli.push({ tx: tx, ty: ty, dx: dx, dy: dy, dist2: dist2 });
          }
        }
        listaKafli.sort(function (a, b) { return a.dist2 - b.dist2; });

        listaKafli.forEach(function (k) {
          const xWrap = ((k.tx % nEff) + nEff) % nEff;
          const klucz = prefiks + zEff + "/" + xWrap + "/" + k.ty;
          const url = konfWmts
            ? konfWmts.budujUrl(zEff, xWrap, k.ty)
            : zbudujAdresKafelkaXyz(w, zEff, xWrap, k.ty);
          const wpis = pobierzKafelZCacheZywej(klucz, url, aktywneKluczeKafli);
          const rx = Math.round(k.dx);
          const ry = Math.round(k.dy);
          const rw = Math.round(k.dx + bok) - rx;
          const rh = Math.round(k.dy + bok) - ry;

          if (wpis && wpis.status === "ok" && wpis.img.naturalWidth > 0) {
            ctxCel.drawImage(wpis.img, rx, ry, rw, rh);
            narysowanoWarstwe = true;
          } else {
            if (wpis && wpis.status === "loading") ladowane++;
            else if (wpis && wpis.status === "err") bledy++;
            if (!rysujGotowychPotomkow256(ctxCel, prefiks, zEff, k.tx, k.ty, rx, ry, rw, rh)) {
              const rodzic = znajdzGotowyKafelRodzica256(prefiks, zEff, k.tx, k.ty);
              if (rodzic) {
                ctxCel.drawImage(rodzic.img, rodzic.sx, rodzic.sy, rodzic.sw, rodzic.sh, rx, ry, rw, rh);
                narysowanoWarstwe = true;
              }
            } else {
              narysowanoWarstwe = true;
            }
          }
        });
      } else if (konfWmts && konfWmts.tryb === "2180") {
        if (!dlaMiksu) anulujAktywneZadanieWms();
        const level = wybierzPoziomWmts2180(konfWmts.skale, metryNaPx);
        const pikselM = konfWmts.skale[level] * 0.00028;
        const spanM = konfWmts.tileSize * pikselM;
        const naroznikiEkranu = [
          kafelekDoLatLon(c.x - szer / 512, c.y - wys / 512, z),
          kafelekDoLatLon(c.x + szer / 512, c.y - wys / 512, z),
          kafelekDoLatLon(c.x - szer / 512, c.y + wys / 512, z),
          kafelekDoLatLon(c.x + szer / 512, c.y + wys / 512, z),
          { lat: stan.mapaZywaLat, lon: stan.mapaZywaLon }
        ];

        let minX92 = Infinity, maxX92 = -Infinity, minY92 = Infinity, maxY92 = -Infinity;
        naroznikiEkranu.forEach(function (pt) {
          const p92 = wgs84DoPl1992(pt.lat, pt.lon);
          if (p92.x < minX92) minX92 = p92.x;
          if (p92.x > maxX92) maxX92 = p92.x;
          if (p92.y < minY92) minY92 = p92.y;
          if (p92.y > maxY92) maxY92 = p92.y;
        });

        const ogrMinX = Math.max(80000, minX92);
        const ogrMaxX = Math.min(850000, maxX92);
        const ogrMinY = Math.max(100000, minY92);
        const ogrMaxY = Math.min(960000, maxY92);

        if (ogrMaxX > ogrMinX && ogrMaxY > ogrMinY) {
          const rowMin = Math.max(0, Math.floor((konfWmts.topX - ogrMaxX) / spanM));
          const rowMax = Math.max(0, Math.floor((konfWmts.topX - ogrMinX) / spanM));
          const colMin = Math.max(0, Math.floor((ogrMinY - konfWmts.leftY) / spanM));
          const colMax = Math.max(0, Math.floor((ogrMaxY - konfWmts.leftY) / spanM));
          const prefiks92 = "wmts92|" + idWarstwy + "|";

          function pl92NaEkran(xPolnoc, yWschod) {
            const g = pl1992DoWgs84(xPolnoc, yWschod);
            const t = latLonDoKafelka(g.lat, g.lon, z);
            return {
              x: szer / 2 + (t.x - c.x) * 256,
              y: wys / 2 + (t.y - c.y) * 256
            };
          }

          const lista92 = [];
          for (let r = rowMin; r <= rowMax; r++) {
            for (let col = colMin; col <= colMax; col++) {
              const tMaxX = konfWmts.topX - r * spanM;
              const tMinX = tMaxX - spanM;
              const tMinY = konfWmts.leftY + col * spanM;
              const tMaxY = tMinY + spanM;
              const nw = pl92NaEkran(tMaxX, tMinY);
              const ne = pl92NaEkran(tMaxX, tMaxY);
              const sw = pl92NaEkran(tMinX, tMinY);
              const srX = (nw.x + ne.x + sw.x) / 3;
              const srY = (nw.y + ne.y + sw.y) / 3;
              const dist2 = Math.pow(srX - szer / 2, 2) + Math.pow(srY - wys / 2, 2);
              lista92.push({
                row: r, col: col, tMaxX: tMaxX, tMinX: tMinX, tMinY: tMinY, tMaxY: tMaxY,
                nw: nw, ne: ne, sw: sw, dist2: dist2
              });
            }
          }
          lista92.sort(function (a, b) { return a.dist2 - b.dist2; });

          const tSize = konfWmts.tileSize;
          lista92.forEach(function (k) {
            const klucz = prefiks92 + level + "/" + k.row + "/" + k.col;
            const url = konfWmts.budujUrl(level, k.row, k.col);
            const wpis = pobierzKafelZCacheZywej(klucz, url, aktywneKluczeKafli);

            const ux = (k.ne.x - k.nw.x) / tSize;
            const uy = (k.ne.y - k.nw.y) / tSize;
            const vx = (k.sw.x - k.nw.x) / tSize;
            const vy = (k.sw.y - k.nw.y) / tSize;

            if (wpis && wpis.status === "ok" && wpis.img.naturalWidth > 0) {
              ctxCel.setTransform(dpr * ux, dpr * uy, dpr * vx, dpr * vy, dpr * k.nw.x, dpr * k.nw.y);
              ctxCel.drawImage(wpis.img, 0, 0, tSize + 0.55, tSize + 0.55);
              narysowanoWarstwe = true;
            } else {
              if (wpis && wpis.status === "loading") ladowane++;
              else if (wpis && wpis.status === "err") bledy++;

              const midX = (k.tMinX + k.tMaxX) / 2;
              const midY = (k.tMinY + k.tMaxY) / 2;
              for (let pLev = level - 1; pLev >= Math.max(0, level - 3); pLev--) {
                const pSpan = tSize * konfWmts.skale[pLev] * 0.00028;
                const pRow = Math.floor((konfWmts.topX - midX) / pSpan);
                const pCol = Math.floor((midY - konfWmts.leftY) / pSpan);
                const wpisP = stan.cacheKafelkowZywej.get(prefiks92 + pLev + "/" + pRow + "/" + pCol);
                if (wpisP && wpisP.status === "ok" && wpisP.img.naturalWidth > 0) {
                  const pMaxX = konfWmts.topX - pRow * pSpan;
                  const pMinY = konfWmts.leftY + pCol * pSpan;
                  const u0 = ((k.tMinY - pMinY) / pSpan) * wpisP.img.naturalWidth;
                  const v0 = ((pMaxX - k.tMaxX) / pSpan) * wpisP.img.naturalHeight;
                  const uw = (spanM / pSpan) * wpisP.img.naturalWidth;
                  const vh = (spanM / pSpan) * wpisP.img.naturalHeight;
                  ctxCel.setTransform(dpr * ux, dpr * uy, dpr * vx, dpr * vy, dpr * k.nw.x, dpr * k.nw.y);
                  ctxCel.drawImage(wpisP.img, u0, v0, uw, vh, 0, 0, tSize + 0.55, tSize + 0.55);
                  narysowanoWarstwe = true;
                  break;
                }
              }
            }
          });
          ctxCel.setTransform(dpr, 0, 0, dpr, 0, 0);
        }
      } else {
        const pEkranNW = kafelekDoLatLon(c.x - szer / 512, c.y - wys / 512, z);
        const pEkranSE = kafelekDoLatLon(c.x + szer / 512, c.y + wys / 512, z);
        const widokBbox = {
          minLon: pEkranNW.lon,
          minLat: pEkranSE.lat,
          maxLon: pEkranSE.lon,
          maxLat: pEkranNW.lat
        };

        const kadryWarstwy = stan.wmsKadry.filter(function (k) { return k.idWarstwy === idWarstwy; });
        const kadryBiezacegoZoomu = kadryWarstwy.filter(function (k) { return k.zoom === z; });
        const kadryInnychZoomow = kadryWarstwy
          .filter(function (k) { return k.zoom !== z; })
          .sort(function (a, b) {
            const dA = Math.abs(a.zoom - z);
            const dB = Math.abs(b.zoom - z);
            if (dA !== dB) return dB - dA;
            return a.czas - b.czas;
          });

        let pelnePokrycieBiezace = null;
        for (let i = kadryBiezacegoZoomu.length - 1; i >= 0; i--) {
          if (czyBboxPokrywaWidok(kadryBiezacegoZoomu[i].bbox, widokBbox)) {
            pelnePokrycieBiezace = kadryBiezacegoZoomu[i];
            break;
          }
        }

        if (pelnePokrycieBiezace) {
          if (rysujKadrWmsNaCanvasie(ctxCel, pelnePokrycieBiezace, c, z, szer, wys)) {
            narysowanoWarstwe = true;
          }
        } else {
          const narysowaneProstokaty = [];
          for (let i = kadryBiezacegoZoomu.length - 1; i >= 0; i--) {
            ctxCel.save();
            if (narysowaneProstokaty.length > 0 && (czyNakladkaWms || dlaMiksu || stan.mapaZywaKrycie < 100)) {
              narysowaneProstokaty.forEach(function (pr) {
                ctxCel.beginPath();
                ctxCel.rect(0, 0, szer, wys);
                ctxCel.rect(pr.x1, pr.y1, pr.w, pr.h);
                ctxCel.clip("evenodd");
              });
            }
            const prNowy = rysujKadrWmsNaCanvasie(ctxCel, kadryBiezacegoZoomu[i], c, z, szer, wys);
            ctxCel.restore();
            if (prNowy) {
              narysowaneProstokaty.push(prNowy);
              narysowanoWarstwe = true;
            }
          }

          if (kadryInnychZoomow.length > 0) {
            ctxCel.save();
            narysowaneProstokaty.forEach(function (pr) {
              ctxCel.beginPath();
              ctxCel.rect(0, 0, szer, wys);
              ctxCel.rect(pr.x1, pr.y1, pr.w, pr.h);
              ctxCel.clip("evenodd");
            });
            if (czyNakladkaWms || dlaMiksu || stan.mapaZywaKrycie < 100) {
              if (rysujKadrWmsNaCanvasie(ctxCel, kadryInnychZoomow[kadryInnychZoomow.length - 1], c, z, szer, wys)) {
                narysowanoWarstwe = true;
              }
            } else {
              for (let i = 0; i < kadryInnychZoomow.length; i++) {
                if (rysujKadrWmsNaCanvasie(ctxCel, kadryInnychZoomow[i], c, z, szer, wys)) {
                  narysowanoWarstwe = true;
                }
              }
            }
            ctxCel.restore();
          }

          const akt = dlaMiksu
            ? stan.mapaZywaMiksWmsZadania.get(idWarstwy)
            : stan.wmsAktywneZadanie;
          if (akt && akt.idWarstwy === idWarstwy && akt.zoom === z && czyBboxPokrywaWidok(akt.bbox, widokBbox)) {
            ladowane = 1;
          } else {
            if (akt && (akt.idWarstwy !== idWarstwy || akt.zoom !== z)) {
              if (dlaMiksu) anulujZadanieWmsMiksu(idWarstwy);
              else anulujAktywneZadanieWms();
            }

            const mnoznikBufora = 1.14;
            const szerZadana = Math.round(szer * mnoznikBufora);
            const wysZadana = Math.round(wys * mnoznikBufora);
            const polSzerKaf = (szerZadana / 2) / 256;
            const polWysKaf = (wysZadana / 2) / 256;
            const bNW = kafelekDoLatLon(c.x - polSzerKaf, c.y - polWysKaf, z);
            const bSE = kafelekDoLatLon(c.x + polSzerKaf, c.y + polWysKaf, z);
            const zadanyBbox = {
              minLon: Math.max(-180, bNW.lon),
              minLat: Math.max(-85.05, bSE.lat),
              maxLon: Math.min(180, bSE.lon),
              maxLat: Math.min(85.05, bNW.lat)
            };

            const czasOdRuchu = Date.now() - stan.wmsOstatniRuchMs;
            const kluczBiezacegoWidoku = kluczWidokuWms(z, zadanyBbox);
            const jestBlad = dlaMiksu
              ? (stan.mapaZywaMiksBledy.get(idWarstwy) === kluczBiezacegoWidoku)
              : Boolean(stan.mapaZywaBledyWidoku);

            if (stan.wmsTrwaPrzeciaganie || czasOdRuchu < 100) {
              ladowane = 1;
              if (stan.wmsTimerDebounce) clearTimeout(stan.wmsTimerDebounce);
              const opoznienie = stan.wmsTrwaPrzeciaganie ? 120 : Math.max(25, 105 - czasOdRuchu);
              stan.wmsTimerDebounce = setTimeout(function () {
                stan.wmsTimerDebounce = 0;
                if (stan.indeksMapyZywej >= 0 && !stan.wmsTrwaPrzeciaganie) {
                  stan.wmsOstatniRuchMs = 0;
                  zglosRysowanieMapyZywej();
                }
              }, opoznienie);
            } else if (!jestBlad) {
              if (dlaMiksu) {
                rozpocznijPobranieKadruWmsMiksu(w, idWarstwy, z, zadanyBbox, szerZadana, wysZadana);
                if (stan.mapaZywaMiksWmsZadania.has(idWarstwy)) ladowane = 1;
              } else {
                rozpocznijPobranieKadruWms(w, idWarstwy, z, zadanyBbox, szerZadana, wysZadana);
                if (stan.wmsAktywneZadanie) ladowane = 1;
              }
            }
          }
        }

        if (dlaMiksu) {
          const pBlad = stan.mapaZywaMiksBledy.get(idWarstwy);
          if (pBlad && pBlad === kluczWidokuWms(z, widokBbox)) bledy = 1;
          else if (pBlad && Math.abs(Number(String(pBlad).split("|")[0]) - z) === 0) {
            // Jeśli serwer zwrócił błąd dla nieco większego bufora na tym samym zoomie, pokaż ikonę błędu tylko przy braku innego kadru
            if (!narysowanoWarstwe) bledy = 1;
          }
        } else if (stan.mapaZywaBledyWidoku > 0) {
          bledy = stan.mapaZywaBledyWidoku;
        }
      }

      return { ladowane: ladowane, bledy: bledy, narysowano: narysowanoWarstwe };
    }

    function rysujMapeZywa() {
      if (stan.indeksMapyZywej < 0) return;
      if (!stan.mapaZywaTrybMiksu && stan.indeksMapyZywej >= stan.widoczne.length) return;
      const rect = obszar.getBoundingClientRect();
      const szer = Math.max(120, Math.round(rect.width || obszar.clientWidth || 800));
      const wys = Math.max(120, Math.round(rect.height || obszar.clientHeight || 520));
      const dpr = Math.min(2, (typeof window !== "undefined" && window.devicePixelRatio) || 1);
      const celW = Math.round(szer * dpr);
      const celH = Math.round(wys * dpr);
      if (canvas.width !== celW || canvas.height !== celH) {
        canvas.width = celW;
        canvas.height = celH;
      }

      const ctx = canvas.getContext("2d");
      if (!ctx) return;
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      ctx.imageSmoothingEnabled = true;

      const z = stan.mapaZywaZoom;
      const c = latLonDoKafelka(stan.mapaZywaLat, stan.mapaZywaLon, z);
      const cosLat = Math.max(0.2, Math.cos((stan.mapaZywaLat * Math.PI) / 180));
      const metryNaPx = (156543.033928 * cosLat) / Math.pow(2, z);
      const aktywneKluczeKafli = new Set();

      const w = stan.mapaZywaTrybMiksu ? null : stan.widoczne[stan.indeksMapyZywej];
      const czyNakladkaWms = w ? czyWarstwaWymagaPrzezroczystosciWms(w) : false;

      if (!stan.mapaZywaPodkladOsm && (stan.mapaZywaTrybMiksu || czyNakladkaWms || stan.mapaZywaKrycie < 100)) {
        const kratka = 16;
        ctx.fillStyle = "#f4f3f8";
        ctx.fillRect(0, 0, szer, wys);
        ctx.fillStyle = "#e7e5ee";
        for (let y = 0; y < wys; y += kratka) {
          const przes = ((y / kratka) % 2) * kratka;
          for (let x = przes; x < szer; x += kratka * 2) {
            ctx.fillRect(x, y, kratka, kratka);
          }
        }
      } else {
        ctx.fillStyle = "#ffffff";
        ctx.fillRect(0, 0, szer, wys);
      }

      // 2. Opcjonalny podkład OpenStreetMap
      if (stan.mapaZywaPodkladOsm) {
        const zOsm = Math.min(19, z);
        const skalaOsm = Math.pow(2, z - zOsm);
        const bokOsm = 256 * skalaOsm;
        const cOsm = latLonDoKafelka(stan.mapaZywaLat, stan.mapaZywaLon, zOsm);
        const txMinO = Math.floor(cOsm.x - szer / (2 * bokOsm));
        const txMaxO = Math.floor(cOsm.x + szer / (2 * bokOsm));
        const tyMinO = Math.floor(cOsm.y - wys / (2 * bokOsm));
        const tyMaxO = Math.floor(cOsm.y + wys / (2 * bokOsm));
        const nOsm = Math.pow(2, zOsm);

        for (let ty = tyMinO; ty <= tyMaxO; ty++) {
          if (ty < 0 || ty >= nOsm) continue;
          for (let tx = txMinO; tx <= txMaxO; tx++) {
            const dx = Math.round(szer / 2 + (tx - cOsm.x) * bokOsm);
            const dy = Math.round(wys / 2 + (ty - cOsm.y) * bokOsm);
            const dw = Math.ceil(bokOsm);
            const wpisO = pobierzKafelekOsmZywej(zOsm, tx, ty, aktywneKluczeKafli);
            if (wpisO && wpisO.status === "ok" && wpisO.img.naturalWidth > 0) {
              ctx.drawImage(wpisO.img, dx, dy, dw, dw);
            } else if (!rysujGotowychPotomkow256(ctx, "osm|", zOsm, tx, ty, dx, dy, dw, dw)) {
              const rodzicO = znajdzGotowyKafelRodzica256("osm|", zOsm, tx, ty);
              if (rodzicO) {
                ctx.drawImage(rodzicO.img, rodzicO.sx, rodzicO.sy, rodzicO.sw, rodzicO.sh, dx, dy, dw, dw);
              }
            }
          }
        }

        if (czyNakladkaWms) {
          ctx.fillStyle = "rgba(248, 250, 252, 0.28)";
          ctx.fillRect(0, 0, szer, wys);
        }
      }

      // 3. Tryb miksera: składanie wielu warstw z kryciem i trybami mieszania
      let ladowane = 0;
      let bledy = 0;
      let narysowanoWarstwe = false;
      let widoczneWMiksie = 0;
      let gotoweWMiksie = 0;

      if (stan.mapaZywaTrybMiksu) {
        const statusy = new Map();
        const ostrzezenia = new Map();
        let czyCosPodSpodem = stan.mapaZywaPodkladOsm;
        const zrodla = [];
        stan.mapaZywaMiksRzezbaFallback = false;
        const uzyjKurtyny = stan.mapaZywaMiksKurtyna && !stan.mapaZywaMiksTylkoSpod && stan.kanapka.length >= 2;
        const granicaKurtynyPx = Math.round(szer * Math.max(0.05, Math.min(0.95, stan.mapaZywaMiksKurtynaPoz)));

        stan.kanapka.forEach(function (item, idx) {
          const id = item.id || (item.zbior + "__" + item.warstwa);
          if (stan.mapaZywaMiksUkryte.has(id)) {
            statusy.set(id, "hidden");
            return;
          }
          if (stan.mapaZywaMiksTylkoSpod && idx > 0) {
            statusy.set(id, "hidden");
            return;
          }
          widoczneWMiksie++;
          const pelna = znajdzPelnaWarstweMiksu(item);
          if (!pelna) return;
          if (pelna.zrodlo && zrodla.indexOf(pelna.zrodlo) < 0) zrodla.push(pelna.zrodlo);

          const typW = String(pelna.typ || "WMS").toUpperCase();
          const zalPxW = Number(pelna.zalecany_piksel) || 0;
          if (pelna.zasieg && pelna.zasieg.maska_hex && !czyPunktWMasceZasiegu(pelna.zasieg.maska_hex, stan.mapaZywaLat, stan.mapaZywaLon, 0.05)) {
            ostrzezenia.set(id, "Poza szacowanym zasięgiem tej warstwy.");
          } else if (typW === "WMS" && zalPxW > 0 && zalPxW <= 1.5 && metryNaPx > Math.max(4, zalPxW * 5)) {
            ostrzezenia.set(id, "Duże oddalenie (zalec. ≤ " + formatujPiksel(zalPxW) + ") — przybliż, aby zobaczyć treść.");
          }

          const bufor = pobierzBuforWarstwyMiksu(id, celW, celH);
          bufor.ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
          bufor.ctx.clearRect(0, 0, szer, wys);
          bufor.ctx.imageSmoothingEnabled = true;

          const wyn = rysujJednaWarstweNaCtx(bufor.ctx, pelna, id, szer, wys, dpr, c, z, metryNaPx, aktywneKluczeKafli, true);
          ladowane += wyn.ladowane;
          bledy += wyn.bledy;
          if (wyn.narysowano) {
            narysowanoWarstwe = true;
            if (wyn.ladowane === 0) gotoweWMiksie++;
            statusy.set(id, wyn.ladowane > 0 ? "loading" : (wyn.bledy > 0 ? "err" : "ok"));

            const trybInfo = (idx === 0 || !czyCosPodSpodem) ? TRYBY_MIESZANIA[0] : znajdzTryb(item.tryb);
            const czyPrzyciacKurtyna = uzyjKurtyny && idx > 0;
            let rzezbaZastosowana = false;
            if (trybInfo.kod === "RzezbaTerenu" && idx > 0 && czyCosPodSpodem) {
              try {
                const startX = czyPrzyciacKurtyna ? Math.max(0, Math.round(granicaKurtynyPx * dpr)) : 0;
                const szerImg = Math.max(0, celW - startX);
                if (szerImg > 0) {
                  const bazaImg = ctx.getImageData(startX, 0, szerImg, celH);
                  const warstwaImg = bufor.ctx.getImageData(startX, 0, szerImg, celH);
                  nalozRzezbeTerenuNaPiksele(bazaImg.data, warstwaImg.data, poprawneKrycie(item.krycie));
                  ctx.putImageData(bazaImg, startX, 0);
                }
                rzezbaZastosowana = true;
              } catch (errRzezba) {
                stan.mapaZywaMiksRzezbaFallback = true;
                if (!ostrzezenia.has(id)) {
                  ostrzezenia.set(id, "Brak dostępu CORS — użyto przybliżenia Mnożenie.");
                }
              }
            }
            if (!rzezbaZastosowana) {
              const trybCss = trybInfo.css || "multiply";
              ctx.save();
              ctx.setTransform(1, 0, 0, 1, 0, 0);
              if (czyPrzyciacKurtyna) {
                const sx = Math.round(granicaKurtynyPx * dpr);
                ctx.beginPath();
                ctx.rect(sx, 0, Math.max(0, celW - sx), celH);
                ctx.clip();
              }
              ctx.globalAlpha = idx === 0 ? 1 : (poprawneKrycie(item.krycie) / 100);
              ctx.globalCompositeOperation = trybCss;
              ctx.drawImage(bufor.canvas, 0, 0);
              ctx.restore();
            }
            czyCosPodSpodem = true;
          } else if (wyn.bledy > 0) {
            statusy.set(id, "err");
          } else {
            statusy.set(id, "loading");
          }
        });

        anulujPorzuconeKafleZywej(aktywneKluczeKafli);
        odswiezStatusyPaneluMiksu(statusy, ostrzezenia);

        stan.mapaZywaLadowaneWidoku = ladowane;
        stan.mapaZywaBledyWidoku = bledy;

        const pxTekstM = metryNaPx < 1
          ? metryNaPx.toFixed(2).replace(".", ",")
          : (metryNaPx < 10 ? metryNaPx.toFixed(1).replace(".", ",") : String(Math.round(metryNaPx)));
        etykietaZoom.textContent = "z" + z + " · ~" + pxTekstM + " m/px";
        btnZoomOut.disabled = z <= MIN_ZOOM_MAPY_ZYWEJ;
        btnZoomIn.disabled = z >= 19;

        const podzM = obliczPodzialkeLiniowa(metryNaPx, Math.min(140, Math.round(szer * 0.28)));
        podzialkaKreska.style.width = podzM.szerPx + "px";
        podzialkaTekst.textContent = podzM.etykieta;

        const pokazSrodekM = ladowane > 0 && !narysowanoWarstwe;
        ladowanieSrodek.hidden = !pokazSrodekM;
        if (pokazSrodekM) {
          ladowanieTytulTekst.textContent = "Trwa wczytywanie warstw miksu (" + gotoweWMiksie + "/" + widoczneWMiksie + ")";
          ladowanieOpis.textContent = "Warstwy WMS pobierają się równolegle — może to potrwać kilka–kilkanaście sekund.";
        }
        piguLadowanie.hidden = ladowane <= 0 || pokazSrodekM;
        if (ladowane > 0 && !pokazSrodekM) {
          piguLadowanie.textContent = "Dogrywanie warstw (" + gotoweWMiksie + "/" + widoczneWMiksie + ")…";
        }
        btnPonow.hidden = bledy <= 0;
        banerSkali.hidden = true;

        let opisZrodlaM = zrodla.length > 0 ? "Źródła: " + zrodla.join(", ") : "";
        if (stan.mapaZywaPodkladOsm) {
          opisZrodlaM += (opisZrodlaM ? " · " : "") + "Podkład: © OpenStreetMap";
        }
        zrodloTekst.textContent = opisZrodlaM;
        zaktualizujPasekWspolrzednych();
        return;
      }

      // Tryb pojedynczej warstwy
      const idWarstwy = w.id || (w.zbior + "__" + w.warstwa);
      ctx.save();
      ctx.globalAlpha = Math.max(0.1, Math.min(1, stan.mapaZywaKrycie / 100));
      const wynikPoj = rysujJednaWarstweNaCtx(ctx, w, idWarstwy, szer, wys, dpr, c, z, metryNaPx, aktywneKluczeKafli, false);
      ladowane = wynikPoj.ladowane;
      bledy = wynikPoj.bledy;
      narysowanoWarstwe = wynikPoj.narysowano;
      anulujPorzuconeKafleZywej(aktywneKluczeKafli);
      ctx.restore();

      // 4. Aktualizacja kontrolek zoomu, podziałki, ostrzeżenia skali i paska stanu
      stan.mapaZywaLadowaneWidoku = ladowane;
      stan.mapaZywaBledyWidoku = bledy;

      const typUslugi = String(w.typ || "WMS").toUpperCase();
      const pxTekst = metryNaPx < 1
        ? metryNaPx.toFixed(2).replace(".", ",")
        : (metryNaPx < 10 ? metryNaPx.toFixed(1).replace(".", ",") : String(Math.round(metryNaPx)));
      etykietaZoom.textContent = "z" + z + " · ~" + pxTekst + " m/px";
      const zMaxBtn = Math.max(19, maksZoomWarstwy(w));
      btnZoomOut.disabled = z <= MIN_ZOOM_MAPY_ZYWEJ;
      btnZoomIn.disabled = z >= zMaxBtn;

      const podz = obliczPodzialkeLiniowa(metryNaPx, Math.min(140, Math.round(szer * 0.28)));
      podzialkaKreska.style.width = podz.szerPx + "px";
      podzialkaTekst.textContent = podz.etykieta;

      const pokazSrodek = ladowane > 0 && !narysowanoWarstwe;
      ladowanieSrodek.hidden = !pokazSrodek;
      if (pokazSrodek) {
        ladowanieTytulTekst.textContent = "Trwa wczytywanie mapy";
        ladowanieOpis.textContent = typUslugi === "WMS"
          ? "Serwer WMS generuje obraz — może to potrwać kilka–kilkanaście sekund."
          : "Pobieranie kafelków z serwera (" + ladowane + ")…";
      }

      piguLadowanie.hidden = ladowane <= 0 || pokazSrodek;
      if (ladowane > 0 && !pokazSrodek) {
        piguLadowanie.textContent = typUslugi === "WMS"
          ? "Pobieranie mapy…"
          : "Pobieranie kafli (" + ladowane + ")…";
      }
      btnPonow.hidden = bledy <= 0;

      const zalPx = Number(w.zalecany_piksel) || 0;
      if (typUslugi === "WMS" && zalPx > 0 && zalPx <= 5 && metryNaPx > Math.max(14, zalPx * 11)) {
        banerSkali.hidden = false;
        banerSkaliTekst.textContent =
          "Duże oddalenie (~" + pxTekst + " m/px) — dla tej warstwy (zalecane " +
          formatujPiksel(zalPx) + ") serwer może rysować treść dopiero po przybliżeniu.";
      } else {
        banerSkali.hidden = true;
      }

      let opisZrodla = w.zrodlo ? "Źródło: " + w.zrodlo : "";
      if (stan.mapaZywaPodkladOsm) {
        opisZrodla += (opisZrodla ? " · " : "") + "Podkład: © OpenStreetMap";
      }
      zrodloTekst.textContent = opisZrodla;
      zaktualizujPasekWspolrzednych();
    }

    return {
      mapaZywaTlo: tlo,
      mapaZywaOkno: okno,
      mapaZywaCanvas: canvas,
      mapaZywaRysuj: rysujMapeZywa,
      odswiezNaglowekMapyZywej: odswiezNaglowekMapyZywej,
      odswiezPrzyciskMapyZywejKanapki: odswiezPrzyciskMapyZywejKanapki
    };
  }

  function zbudujInterfejs() {
    kontener.innerHTML = "";
    stan.cacheKartDom.clear();

    const panel = el("div", "gw-panel-filtrow");
    const wierszGorny = el("div", "gw-wiersz-gorny");

    const szukaj = document.createElement("input");
    szukaj.type = "search";
    szukaj.className = "gw-szukaj";
    szukaj.placeholder = "Szukaj warstwy, zbioru lub źródła (np. orto, BDOT, WIG)…";
    szukaj.value = stan.szukaj;
    szukaj.setAttribute("aria-label", "Szukaj warstwy w galerii");
    szukaj.addEventListener("input", function () {
      stan.szukaj = szukaj.value;
      if (stan.timerSzukania) clearTimeout(stan.timerSzukania);
      stan.timerSzukania = setTimeout(function () {
        stan.timerSzukania = null;
        renderujSiatke();
      }, 150);
    });
    szukaj.addEventListener("search", function () {
      if (stan.timerSzukania) {
        clearTimeout(stan.timerSzukania);
        stan.timerSzukania = null;
      }
      stan.szukaj = szukaj.value;
      renderujSiatke();
    });
    szukaj.addEventListener("keydown", function (e) {
      if (e.key === "Enter") {
        if (stan.timerSzukania) {
          clearTimeout(stan.timerSzukania);
          stan.timerSzukania = null;
        }
        stan.szukaj = szukaj.value;
        renderujSiatke();
      }
    });

    const btnFiltryMobile = el("button", "gw-btn-filtry-mobile", "Filtry");
    btnFiltryMobile.type = "button";
    btnFiltryMobile.setAttribute("aria-expanded", stan.filtryMobileOtwarte ? "true" : "false");

    const selectGrupa = document.createElement("select");
    selectGrupa.className = "gw-select-grupa";
    selectGrupa.setAttribute("aria-label", "Filtruj według grupy tematycznej");
    const opcjaWszystkie = document.createElement("option");
    opcjaWszystkie.value = "WSZYSTKIE";
    opcjaWszystkie.textContent = "Wszystkie grupy tematyczne";
    selectGrupa.appendChild(opcjaWszystkie);

    const unikalneGrupy = [];
    stan.warstwy.forEach(function (w) {
      if (w.grupa && !unikalneGrupy.includes(w.grupa)) unikalneGrupy.push(w.grupa);
    });
    unikalneGrupy.forEach(function (g) {
      const opt = document.createElement("option");
      opt.value = g;
      opt.textContent = g;
      if (g === stan.grupa) opt.selected = true;
      selectGrupa.appendChild(opt);
    });
    selectGrupa.addEventListener("change", function () {
      stan.grupa = selectGrupa.value;
      renderujSiatke();
    });

    wierszGorny.appendChild(szukaj);
    wierszGorny.appendChild(btnFiltryMobile);
    wierszGorny.appendChild(selectGrupa);
    panel.appendChild(wierszGorny);

    const filtryRozwijane = el("div", "gw-filtry-rozwijane");
    btnFiltryMobile.addEventListener("click", function () {
      stan.filtryMobileOtwarte = !stan.filtryMobileOtwarte;
      odswiezPrzyciskFiltrowMobile();
    });

    const wierszDolny = el("div", "gw-wiersz-dolny");
    const pigulkiKontener = el("div", "gw-grupy-pigulek");

    const grTyp = utworzGrupePigulek(
      "Typ:",
      [
        { wartosc: "WSZYSTKIE", tekst: "Wszystkie" },
        { wartosc: "WMS", tekst: "WMS" },
        { wartosc: "WMTS", tekst: "WMTS" },
        { wartosc: "XYZ", tekst: "XYZ" }
      ],
      function () { return stan.typ; },
      function (val) { stan.typ = val; }
    );

    const grRola = utworzGrupePigulek(
      "Rola:",
      [
        { wartosc: "WSZYSTKIE", tekst: "Wszystkie" },
        { wartosc: "PODKLAD", tekst: "Podkład" },
        { wartosc: "NAKLADKA", tekst: "Nakładka" }
      ],
      function () { return stan.rola; },
      function (val) { stan.rola = val; }
    );

    const grWidok = utworzGrupePigulek(
      "Karty:",
      [
        { wartosc: "STANDARD", tekst: "Standardowe" },
        { wartosc: "DUZE", tekst: "Większe" }
      ],
      function () { return stan.rozmiar; },
      function (val) { stan.rozmiar = val; }
    );

    pigulkiKontener.appendChild(grTyp.element);
    pigulkiKontener.appendChild(grRola.element);
    pigulkiKontener.appendChild(grWidok.element);

    const prawaNarzedzia = el("div", "gw-prawa-narzedzia");
    const btnReset = el("button", "gw-btn-reset", "Wyczyść filtry");
    btnReset.type = "button";
    btnReset.hidden = true;
    btnReset.addEventListener("click", function () {
      stan.szukaj = "";
      stan.grupa = "WSZYSTKIE";
      stan.typ = "WSZYSTKIE";
      stan.rola = "WSZYSTKIE";
      szukaj.value = "";
      selectGrupa.value = "WSZYSTKIE";
      grTyp.odswiez();
      grRola.odswiez();
      renderujSiatke();
    });

    const licznik = el("p", "gw-licznik");
    prawaNarzedzia.appendChild(btnReset);
    prawaNarzedzia.appendChild(licznik);

    wierszDolny.appendChild(pigulkiKontener);
    wierszDolny.appendChild(prawaNarzedzia);
    filtryRozwijane.appendChild(wierszDolny);
    panel.appendChild(filtryRozwijane);

    // Pasek szybkich skrótów grup tematycznych (wygodny na mobile)
    const pasekGrup = el("div", "gw-pasek-grup");
    pasekGrup.setAttribute("role", "navigation");
    pasekGrup.setAttribute("aria-label", "Grupy tematyczne");
    const chipWszystkie = el("button", "gw-chip-grupa aktywny", "Wszystkie");
    chipWszystkie.type = "button";
    chipWszystkie.setAttribute("data-grupa", "WSZYSTKIE");
    pasekGrup.appendChild(chipWszystkie);
    unikalneGrupy.forEach(function (g) {
      const chip = el("button", "gw-chip-grupa", g);
      chip.type = "button";
      chip.setAttribute("data-grupa", g);
      pasekGrup.appendChild(chip);
    });
    pasekGrup.addEventListener("click", function (e) {
      const btn = e.target.closest("button[data-grupa]");
      if (!btn) return;
      const g = btn.getAttribute("data-grupa") || "WSZYSTKIE";
      stan.grupa = g;
      selectGrupa.value = g;
      renderujSiatke();
    });

    function odswiezCienPaskaGrup() {
      const naKoncu = pasekGrup.scrollLeft + pasekGrup.clientWidth >= pasekGrup.scrollWidth - 8;
      pasekGrup.classList.toggle("na-koncu", naKoncu);
    }
    pasekGrup.addEventListener("scroll", odswiezCienPaskaGrup, { passive: true });
    if (typeof window !== "undefined") {
      window.addEventListener("resize", odswiezCienPaskaGrup, { passive: true });
    }

    const wyniki = el("div", "gw-wyniki");
    wyniki.addEventListener("pointerover", function (e) {
      const btn = e.target.closest(".gw-btn-mapa-zywa");
      if (!btn) return;
      const karta = btn.closest(".gw-karta");
      if (!karta) return;
      const w = stan.warstwaPoId.get(karta.getAttribute("data-id") || "");
      if (w) rozgrzejPolaczenieUslugi(w.adres_uslugi);
    }, { passive: true });
    wyniki.addEventListener("focusin", function (e) {
      const btn = e.target.closest(".gw-btn-mapa-zywa");
      if (!btn) return;
      const karta = btn.closest(".gw-karta");
      if (!karta) return;
      const w = stan.warstwaPoId.get(karta.getAttribute("data-id") || "");
      if (w) rozgrzejPolaczenieUslugi(w.adres_uslugi);
    });
    wyniki.addEventListener("click", function (e) {
      const btnKanapka = e.target.closest(".gw-btn-kanapka");
      const karta = e.target.closest(".gw-karta");
      if (!karta) return;
      const w = stan.warstwaPoId.get(karta.getAttribute("data-id") || "");
      if (btnKanapka) {
        e.stopPropagation();
        if (w) przelaczWarstweWKanapce(w);
        return;
      }
      const btnMapaZywa = e.target.closest(".gw-btn-mapa-zywa");
      if (btnMapaZywa) {
        e.stopPropagation();
        const idxMapa = parseInt(karta.getAttribute("data-indeks") || "-1", 10);
        if (idxMapa >= 0) otworzMapeZywa(idxMapa);
        return;
      }
      const btnDodaj = e.target.closest(".gw-btn-dodaj");
      if (btnDodaj) {
        e.stopPropagation();
        if (w) wyslijDoMapoTero(w, btnDodaj);
        return;
      }
      const idx = parseInt(karta.getAttribute("data-indeks") || "-1", 10);
      if (idx >= 0) otworzModal(idx);
    });
    wyniki.addEventListener("keydown", function (e) {
      if (e.key !== "Enter" && e.key !== " ") return;
      const karta = e.target.closest(".gw-karta");
      if (!karta || e.target !== karta) return;
      e.preventDefault();
      const idx = parseInt(karta.getAttribute("data-indeks") || "-1", 10);
      if (idx >= 0) otworzModal(idx);
    });

    // Modal pojedynczej warstwy
    const modalTlo = el("div", "gw-modal-tlo");
    modalTlo.hidden = true;
    modalTlo.setAttribute("role", "dialog");
    modalTlo.setAttribute("aria-modal", "true");
    modalTlo.addEventListener("click", function (e) {
      if (e.target === modalTlo) zamknijModal();
    });

    const modal = el("div", "gw-modal");

    // Stały pasek górny na mobile (tytuł + licznik + Zamknij zawsze widoczne u góry ekranu)
    const modalMobileTop = el("div", "gw-modal-mobile-top");
    const modalMobileTytul = el("span", "gw-modal-mobile-tytul");
    const modalMobileLicznik = el("span", "gw-modal-mobile-licznik");
    const modalZamknijMobile = el("button", "gw-modal-zamknij", "×");
    modalZamknijMobile.type = "button";
    modalZamknijMobile.setAttribute("aria-label", "Zamknij podgląd");
    modalZamknijMobile.addEventListener("click", function () { zamknijModal(); });
    modalMobileTop.appendChild(modalMobileTytul);
    modalMobileTop.appendChild(modalMobileLicznik);
    modalMobileTop.appendChild(modalZamknijMobile);

    // Pełnoekranowe powiększenie próbki w modalu (z obsługą pinch-to-zoom)
    const probkaZoomTlo = el("div", "gw-probka-zoom-tlo");
    probkaZoomTlo.hidden = true;
    probkaZoomTlo.setAttribute("role", "dialog");
    probkaZoomTlo.setAttribute("aria-modal", "true");
    probkaZoomTlo.setAttribute("aria-label", "Powiększona próbka mapy");
    const probkaZoomPasek = el("div", "gw-probka-zoom-pasek");
    const probkaZoomTytul = el("span", "gw-probka-zoom-tytul");
    const probkaZoomZamknij = el("button", "gw-probka-zoom-zamknij", "Zamknij ×");
    probkaZoomZamknij.type = "button";
    probkaZoomPasek.appendChild(probkaZoomTytul);
    probkaZoomPasek.appendChild(probkaZoomZamknij);
    const probkaZoomObszar = el("div", "gw-probka-zoom-obszar");
    const probkaZoomImg = document.createElement("img");
    probkaZoomObszar.appendChild(probkaZoomImg);
    const probkaZoomPodp = el("div", "gw-probka-zoom-podpowiedz", "Rozsuń dwoma palcami, aby przybliżyć szczegóły");
    probkaZoomTlo.appendChild(probkaZoomPasek);
    probkaZoomTlo.appendChild(probkaZoomObszar);
    probkaZoomTlo.appendChild(probkaZoomPodp);

    function zamknijZoomProbki() {
      probkaZoomTlo.hidden = true;
    }
    function otworzZoomProbki(src, tytul) {
      probkaZoomImg.src = src;
      probkaZoomImg.alt = "Powiększona próbka: " + (tytul || "");
      probkaZoomTytul.textContent = tytul || "Próbka mapy";
      probkaZoomTlo.hidden = false;
      probkaZoomZamknij.focus({ preventScroll: true });
    }
    probkaZoomZamknij.addEventListener("click", zamknijZoomProbki);
    probkaZoomTlo.addEventListener("click", function (e) {
      if (e.target === probkaZoomTlo || e.target === probkaZoomObszar) zamknijZoomProbki();
    });

    const modalCialo = el("div", "gw-modal-cialo");
    const modalObrazKol = el("div", "gw-modal-obraz-kol");

    const modalTabs = el("div", "gw-modal-tabs");
    modalTabs.setAttribute("role", "tablist");
    modalTabs.setAttribute("aria-label", "Widok podglądu");

    const tabProbka = el("button", "gw-modal-tab aktywny", "🖼️ Próbka mapy");
    tabProbka.type = "button";
    tabProbka.setAttribute("role", "tab");
    tabProbka.setAttribute("aria-selected", "true");

    const tabZasieg = el("button", "gw-modal-tab", "🗺️ Zasięg na mapie");
    tabZasieg.type = "button";
    tabZasieg.setAttribute("role", "tab");
    tabZasieg.setAttribute("aria-selected", "false");

    const btnModalMapaZywa = el("button", "gw-modal-tab gw-modal-tab-zywa", "🧭 Mapa na żywo ↗");
    btnModalMapaZywa.type = "button";
    btnModalMapaZywa.title = "Otwórz pełną warstwę w interaktywnym oknie — przesuwaj myszką i przybliżaj kółkiem";
    btnModalMapaZywa.addEventListener("click", function () {
      if (stan.indeksModala >= 0) {
        otworzMapeZywa(stan.indeksModala);
      }
    });

    modalTabs.appendChild(tabProbka);
    modalTabs.appendChild(tabZasieg);
    modalTabs.appendChild(btnModalMapaZywa);

    const modalPanelProbka = el("div", "gw-modal-panel-probka");
    const modalPanelZasieg = el("div", "gw-modal-panel-zasieg");
    modalPanelZasieg.hidden = true;

    function przelaczWidokModala(nowyWidok) {
      stan.widokModala = nowyWidok;
      if (nowyWidok === "zasieg") {
        tabProbka.classList.remove("aktywny");
        tabProbka.setAttribute("aria-selected", "false");
        tabZasieg.classList.add("aktywny");
        tabZasieg.setAttribute("aria-selected", "true");
        modalPanelProbka.hidden = true;
        modalPanelProbka.style.display = "none";
        modalPanelZasieg.hidden = false;
        modalPanelZasieg.style.display = "flex";
      } else {
        tabZasieg.classList.remove("aktywny");
        tabZasieg.setAttribute("aria-selected", "false");
        tabProbka.classList.add("aktywny");
        tabProbka.setAttribute("aria-selected", "true");
        modalPanelZasieg.hidden = true;
        modalPanelZasieg.style.display = "none";
        modalPanelProbka.hidden = false;
        modalPanelProbka.style.display = "flex";
      }
    }

    tabProbka.addEventListener("click", function () { przelaczWidokModala("probka"); });
    tabZasieg.addEventListener("click", function () { przelaczWidokModala("zasieg"); });

    // Gest swipe lewo/prawo na podglądzie w modalu pojedynczej warstwy
    let swipeStart = null;
    modalObrazKol.addEventListener("touchstart", function (e) {
      if (e.touches.length !== 1) {
        swipeStart = null;
        return;
      }
      swipeStart = {
        x: e.touches[0].clientX,
        y: e.touches[0].clientY,
        czas: Date.now()
      };
    }, { passive: true });
    modalObrazKol.addEventListener("touchend", function (e) {
      if (!swipeStart || e.changedTouches.length !== 1) return;
      const t = e.changedTouches[0];
      const kierunek = wykryjKierunekSwipe(
        t.clientX - swipeStart.x,
        t.clientY - swipeStart.y,
        Date.now() - swipeStart.czas
      );
      swipeStart = null;
      if (kierunek === "nastepna" && stan.indeksModala < stan.widoczne.length - 1) {
        otworzModal(stan.indeksModala + 1, true);
      } else if (kierunek === "poprzednia" && stan.indeksModala > 0) {
        otworzModal(stan.indeksModala - 1, true);
      }
    }, { passive: true });

    modalObrazKol.appendChild(modalTabs);
    modalObrazKol.appendChild(modalPanelProbka);
    modalObrazKol.appendChild(modalPanelZasieg);

    const modalInfoKol = el("div", "gw-modal-info-kol");
    const modalNaglowek = el("div", "gw-modal-naglowek");
    const modalTytul = el("h3", "gw-modal-tytul");
    const modalZamknij = el("button", "gw-modal-zamknij", "×");
    modalZamknij.type = "button";
    modalZamknij.setAttribute("aria-label", "Zamknij podgląd");
    modalZamknij.addEventListener("click", function () { zamknijModal(); });
    modalNaglowek.appendChild(modalTytul);
    modalNaglowek.appendChild(modalZamknij);

    const modalSciezka = el("div", "gw-modal-sciezka");
    const modalTabela = document.createElement("table");
    modalTabela.className = "gw-modal-tabela";

    const modalUsluga = el("details", "gw-modal-usluga");
    const modalUslugaSummary = el("summary", "gw-modal-usluga-summary", "Adres usługi źródłowej");
    const modalUslugaTresc = el("div", "gw-modal-usluga-tresc");
    const modalUslugaEtykieta = el("div", "gw-modal-usluga-etykieta");
    const modalUslugaUrl = el("code", "gw-modal-usluga-url");
    const modalUslugaAkcje = el("div", "gw-modal-usluga-akcje");

    const modalKopiujUsluge = el("button", "gw-btn-prosty gw-btn-kopiuj-usluge", "📋 Kopiuj adres usługi");
    modalKopiujUsluge.type = "button";
    modalKopiujUsluge.title = "Skopiuj oryginalny adres usługi źródłowej do schowka";
    modalKopiujUsluge.addEventListener("click", function () {
      const w = stan.widoczne[stan.indeksModala];
      const adres = w ? bezpiecznyAdresHttp(w.adres_uslugi) : "";
      if (!adres) return;
      if (stan.timerKopiujUsluge) {
        clearTimeout(stan.timerKopiujUsluge);
        stan.timerKopiujUsluge = 0;
      }
      kopiujTekstDoSchowka(adres)
        .then(function () {
          modalKopiujUsluge.textContent = "Skopiowano!";
          stan.timerKopiujUsluge = setTimeout(function () {
            stan.timerKopiujUsluge = 0;
            modalKopiujUsluge.textContent = "📋 Kopiuj adres usługi";
          }, 1400);
        })
        .catch(function () {
          modalKopiujUsluge.textContent = "Błąd schowka";
          stan.timerKopiujUsluge = setTimeout(function () {
            stan.timerKopiujUsluge = 0;
            modalKopiujUsluge.textContent = "📋 Kopiuj adres usługi";
          }, 1400);
        });
    });

    const modalLinkCapabilities = el("a", "gw-btn-prosty gw-link-capabilities", "GetCapabilities ↗");
    modalLinkCapabilities.target = "_blank";
    modalLinkCapabilities.rel = "noopener noreferrer";
    modalLinkCapabilities.title = "Otwórz dokument XML opisu usługi (GetCapabilities) w nowej karcie";

    modalUslugaAkcje.appendChild(modalKopiujUsluge);
    modalUslugaAkcje.appendChild(modalLinkCapabilities);

    const modalUslugaMeta = el("div", "gw-modal-usluga-meta");

    modalUslugaTresc.appendChild(modalUslugaEtykieta);
    modalUslugaTresc.appendChild(modalUslugaUrl);
    modalUslugaTresc.appendChild(modalUslugaAkcje);
    modalUslugaTresc.appendChild(modalUslugaMeta);
    modalUsluga.appendChild(modalUslugaSummary);
    modalUsluga.appendChild(modalUslugaTresc);

    const modalAkcje = el("div", "gw-modal-akcje");
    const modalLinki = el("div", "gw-modal-linki");

    const modalKanapka = el("button", "gw-btn-kanapka", "☐ Dodaj do miksu");
    modalKanapka.type = "button";
    modalKanapka.title = "Dodaj warstwę do kompozycji w Mikserze warstw";
    modalKanapka.addEventListener("click", function () {
      const w = stan.widoczne[stan.indeksModala];
      if (w) przelaczWarstweWKanapce(w);
    });
    modalLinki.appendChild(modalKanapka);

    const modalOtworzMikser = el("button", "gw-btn-prosty", "🧩 Mikser");
    modalOtworzMikser.type = "button";
    modalOtworzMikser.hidden = stan.kanapka.length === 0;
    modalOtworzMikser.title = "Przejdź bezpośrednio do Miksera warstw, aby ułożyć kolejność i krycie";
    modalOtworzMikser.addEventListener("click", function () {
      zamknijModal(true);
      otworzMikser();
    });
    modalLinki.appendChild(modalOtworzMikser);

    let modalDodaj = null;
    if (czyPolaczonoZProgramem()) {
      modalDodaj = el("button", "gw-btn-dodaj-modal", "Wyślij");
      modalDodaj.type = "button";
      modalDodaj.title = "Pomiń mikser i dodaj od razu tylko tę pojedynczą warstwę do MapoTero";
      modalDodaj.addEventListener("click", function () {
        const w = stan.widoczne[stan.indeksModala];
        if (w) wyslijDoMapoTero(w, modalDodaj);
      });
      modalLinki.appendChild(modalDodaj);
    }

    const modalKopiuj = el("button", "gw-btn-prosty", "Kopiuj nazwę");
    modalKopiuj.type = "button";
    modalKopiuj.addEventListener("click", function () {
      const w = stan.widoczne[stan.indeksModala];
      if (!w) return;
      kopiujTekstDoSchowka(w.nazwa)
        .then(function () {
          modalKopiuj.textContent = "Skopiowano!";
          setTimeout(function () {
            modalKopiuj.textContent = "Kopiuj nazwę";
          }, 1400);
        })
        .catch(function () {
          modalKopiuj.textContent = "Błąd schowka";
          setTimeout(function () {
            modalKopiuj.textContent = "Kopiuj nazwę";
          }, 1400);
        });
    });

    const modalKopiujLink = el("button", "gw-btn-prosty", "🔗 Link");
    modalKopiujLink.type = "button";
    modalKopiujLink.title = "Skopiuj bezpośredni link do tej warstwy";
    modalKopiujLink.addEventListener("click", function () {
      const w = stan.widoczne[stan.indeksModala];
      if (!w) return;
      kopiujTekstDoSchowka(zbudujLinkWarstwy(w))
        .then(function () {
          modalKopiujLink.textContent = "Skopiowano!";
          setTimeout(function () {
            modalKopiujLink.textContent = "🔗 Link";
          }, 1400);
        })
        .catch(function () {
          modalKopiujLink.textContent = "Błąd schowka";
          setTimeout(function () {
            modalKopiujLink.textContent = "🔗 Link";
          }, 1400);
        });
    });

    const linkKatalog = el("a", "gw-btn-prosty", "Katalog zbiorów");
    linkKatalog.href = zbioryUrl;
    modalLinki.appendChild(modalKopiuj);
    modalLinki.appendChild(modalKopiujLink);
    modalLinki.appendChild(linkKatalog);

    const nawigacja = el("div", "gw-modal-nawigacja");
    const modalPoprz = el("button", "gw-btn-prosty", "← Poprzednia");
    modalPoprz.type = "button";
    modalPoprz.addEventListener("click", function () {
      otworzModal(stan.indeksModala - 1, true);
    });
    const modalNast = el("button", "gw-btn-prosty", "Następna →");
    modalNast.type = "button";
    modalNast.addEventListener("click", function () {
      otworzModal(stan.indeksModala + 1, true);
    });
    nawigacja.appendChild(modalPoprz);
    nawigacja.appendChild(modalNast);

    modalAkcje.appendChild(modalLinki);
    modalAkcje.appendChild(nawigacja);

    modalInfoKol.appendChild(modalNaglowek);
    modalInfoKol.appendChild(modalSciezka);
    modalInfoKol.appendChild(modalTabela);
    modalInfoKol.appendChild(modalUsluga);
    modalInfoKol.appendChild(modalAkcje);

    modalCialo.appendChild(modalObrazKol);
    modalCialo.appendChild(modalInfoKol);

    // Stała dolna belka nawigacji na mobile
    const modalMobileStopka = el("div", "gw-modal-mobile-stopka");
    const modalMobilePoprz = el("button", "gw-btn-prosty gw-modal-mobile-nav", "←");
    modalMobilePoprz.type = "button";
    modalMobilePoprz.setAttribute("aria-label", "Poprzednia warstwa");
    modalMobilePoprz.addEventListener("click", function () {
      otworzModal(stan.indeksModala - 1, true);
    });

    const modalMobileKanapka = el("button", "gw-btn-kanapka gw-modal-mobile-miks", "☐ Dodaj do miksu");
    modalMobileKanapka.type = "button";
    modalMobileKanapka.addEventListener("click", function () {
      const w = stan.widoczne[stan.indeksModala];
      if (w) przelaczWarstweWKanapce(w);
    });

    let modalMobileDodaj = null;
    if (czyPolaczonoZProgramem()) {
      modalMobileDodaj = el("button", "gw-btn-dodaj-modal", "Wyślij");
      modalMobileDodaj.type = "button";
      modalMobileDodaj.addEventListener("click", function () {
        const w = stan.widoczne[stan.indeksModala];
        if (w) wyslijDoMapoTero(w, modalMobileDodaj);
      });
    }

    const modalMobileNast = el("button", "gw-btn-prosty gw-modal-mobile-nav", "→");
    modalMobileNast.type = "button";
    modalMobileNast.setAttribute("aria-label", "Następna warstwa");
    modalMobileNast.addEventListener("click", function () {
      otworzModal(stan.indeksModala + 1, true);
    });

    modalMobileStopka.appendChild(modalMobilePoprz);
    modalMobileStopka.appendChild(modalMobileKanapka);
    if (modalMobileDodaj) modalMobileStopka.appendChild(modalMobileDodaj);
    modalMobileStopka.appendChild(modalMobileNast);

    modal.appendChild(modalMobileTop);
    modal.appendChild(modalCialo);
    modal.appendChild(modalMobileStopka);
    modalTlo.appendChild(modal);

    const mikserUi = zbudujMikserUi();
    const mapaZywaUi = zbudujMapeZywaUi();

    document.addEventListener("keydown", function (e) {
      if (stan.indeksMapyZywej >= 0) {
        if (e.key === "Escape") {
          e.preventDefault();
          zamknijMapeZywa();
        }
        return;
      }
      if (!probkaZoomTlo.hidden && e.key === "Escape") {
        zamknijZoomProbki();
        return;
      }
      if (stan.mikserOtwarty && e.key === "Escape") {
        if (stan.zakladkaMiksera === "mapa" && stan.punktStartuZaznaczania) {
          stan.punktStartuZaznaczania = null;
          rysujMinimape();
          return;
        }
        zamknijMikser();
        return;
      }
      if (modalTlo.hidden) return;
      if (e.key === "Escape") zamknijModal();
      else if (e.key === "ArrowLeft" && stan.indeksModala > 0) otworzModal(stan.indeksModala - 1, true);
      else if (e.key === "ArrowRight" && stan.indeksModala < stan.widoczne.length - 1) otworzModal(stan.indeksModala + 1, true);
    });

    window.addEventListener("popstate", function () {
      if (stan.indeksMapyZywej >= 0) {
        zamknijMapeZywa(true);
      } else if (stan.mikserOtwarty) {
        zamknijMikser(true);
      } else if (stan.indeksModala >= 0) {
        zamknijModal(true);
      }
    });

    let pasekMapoTero = null;
    if (czyPolaczonoZProgramem()) {
      pasekMapoTero = el(
        "div",
        "gw-pasek-mapotero",
        "Łączenie z działającym programem MapoTero…"
      );
      kontener.appendChild(pasekMapoTero);
      fetch("http://127.0.0.1:" + stan.port + "/ping?token=" + encodeURIComponent(stan.token))
        .then(function (r) {
          if (!r.ok) throw new Error();
          return r.json().catch(function () { return { ok: true }; });
        })
        .then(function (pingDane) {
          stan.funkcjeProgramu = Array.isArray(pingDane.funkcje) ? pingDane.funkcje : ["dodaj"];
          stan.wersjaProgramu = pingDane.wersja || "";
          pasekMapoTero.classList.remove("gw-pasek-blad");
          pasekMapoTero.textContent =
            "Połączono z MapoTero" +
            (stan.wersjaProgramu ? " " + stan.wersjaProgramu : "") +
            " — dodawaj warstwy przyciskiem „Dodaj do miksu” i ułóż je w Mikserze warstw, albo kliknij „Wyślij”, aby dodać warstwę pojedynczo.";
          return pobierzStanZMapoTero(!stan.kanapkaUrlStart, false);
        })
        .catch(function () {
          pasekMapoTero.classList.add("gw-pasek-blad");
          pasekMapoTero.textContent =
            "Brak odpowiedzi z MapoTero — upewnij się, że program nadal jest uruchomiony i że w wyskakującym oknie przeglądarki wyraziłeś zgodę na dostęp do sieci lokalnej (127.0.0.1).";
        });
    }

    kontener.appendChild(panel);
    kontener.appendChild(pasekGrup);
    kontener.appendChild(wyniki);
    kontener.appendChild(mikserUi.mikserDok);
    kontener.appendChild(modalTlo);
    kontener.appendChild(probkaZoomTlo);
    kontener.appendChild(mikserUi.mikserTlo);
    kontener.appendChild(mapaZywaUi.mapaZywaTlo);

    if (stan.dane && stan.dane.wygenerowano) {
      kontener.appendChild(
        el(
          "p",
          "gw-stopka-danych",
          "Stan spisu warstw: " +
            stan.dane.wygenerowano +
            (stan.dane.wersja_programu ? " (MapoTero " + stan.dane.wersja_programu + ")" : "")
        )
      );
    }

    ref = Object.assign({
      pasekMapoTero: pasekMapoTero,
      btnFiltryMobile: btnFiltryMobile,
      filtryRozwijane: filtryRozwijane,
      pasekGrup: pasekGrup,
      licznik: licznik,
      btnReset: btnReset,
      wyniki: wyniki,
      modalTlo: modalTlo,
      modalCialo: modalCialo,
      modalMobileTytul: modalMobileTytul,
      modalMobileLicznik: modalMobileLicznik,
      modalZamknijMobile: modalZamknijMobile,
      otworzZoomProbki: otworzZoomProbki,
      zamknijZoomProbki: zamknijZoomProbki,
      modalObrazKol: modalObrazKol,
      modalPanelProbka: modalPanelProbka,
      modalPanelZasieg: modalPanelZasieg,
      tabProbka: tabProbka,
      tabZasieg: tabZasieg,
      przelaczWidokModala: przelaczWidokModala,
      modalTytul: modalTytul,
      modalInfoKol: modalInfoKol,
      modalSciezka: modalSciezka,
      modalTabela: modalTabela,
      modalUsluga: modalUsluga,
      modalUslugaSummary: modalUslugaSummary,
      modalUslugaEtykieta: modalUslugaEtykieta,
      modalUslugaUrl: modalUslugaUrl,
      modalKopiujUsluge: modalKopiujUsluge,
      modalLinkCapabilities: modalLinkCapabilities,
      modalUslugaMeta: modalUslugaMeta,
      modalKanapka: modalKanapka,
      modalOtworzMikser: modalOtworzMikser,
      modalDodaj: modalDodaj,
      modalKopiuj: modalKopiuj,
      modalKopiujLink: modalKopiujLink,
      modalPoprz: modalPoprz,
      modalNast: modalNast,
      modalZamknij: modalZamknij,
      modalMobileKanapka: modalMobileKanapka,
      modalMobileDodaj: modalMobileDodaj,
      modalMobilePoprz: modalMobilePoprz,
      modalMobileNast: modalMobileNast
    }, mikserUi, mapaZywaUi);

    renderujSiatke();
    odswiezDokKanapki();
    odswiezCienPaskaGrup();
    if (stan.mikserOtwarty) {
      otworzMikser();
    } else if (stan.warstwaUrlStart) {
      const cel = stan.warstwaUrlStart.toLowerCase();
      const idxWarstwy = stan.widoczne.findIndex(function (w) {
        const id = (w.id || (w.zbior + "__" + w.warstwa)).toLowerCase();
        return id === cel;
      });
      if (idxWarstwy >= 0) {
        otworzModal(idxWarstwy, true);
      }
    }
  }

  wczytajParametryUrl();

  fetch(jsonUrl)
    .then(function (resp) {
      if (!resp.ok) throw new Error("HTTP " + resp.status);
      return resp.json();
    })
    .then(function (dane) {
      stan.dane = dane;
      stan.warstwy = Array.isArray(dane.warstwy) ? dane.warstwy : [];
      stan.warstwaPoId = new Map();
      stan.warstwy.forEach(function (w) {
        stan.warstwaPoId.set(w.id || (w.zbior + "__" + w.warstwa), w);
      });
      wczytajKanapkePoczatkowa();
      zbudujInterfejs();
    })
    .catch(function () {
      kontener.innerHTML = "";
      kontener.appendChild(
        el(
          "p",
          "gw-brak-wynikow",
          "Nie udało się wczytać spisu warstw (warstwy.json). Spróbuj odświeżyć stronę."
        )
      );
    });
})(typeof window !== "undefined" ? window : globalThis);
