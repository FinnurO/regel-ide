/*!
 * Begrepsregisteret (nettside/begreper/). Data: data/begreper/oversikt.json (alle begrepene, kort) og data/begreper/eier/<eier>.json
 * (definisjonen og hvor begrepet er tagget), eksportert med nettside/tools/eksporter-begrepsregister.py.
 * Filtrene (q, status, eier, kategori) står i adressen. Et begrep åpnes med #<id>, #begrep-<id> (eldre lenker) eller ?id=<id>.
 */
(function () {
  'use strict';
  var S = DigRettSite;
  var SIDE = 100;
  var STATUS = { publisert: 'Publisert', maskinelt_foreslatt: 'Maskinelt foreslått', utkast: 'Utkast' };
  var KATEGORI = { klasse: 'Klasse', rolle: 'Rolle', omrade: 'Område', gruppe: 'Gruppe' };
  var data, eierNavn = {}, eierFiler = {}, vist = SIDE, rader = [];

  function tall(x) { return x.toLocaleString('nb-NO'); }
  function desimal(x) { return x == null ? '–' : x.toLocaleString('nb-NO', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
  function dato(iso) { return new Date(iso).toLocaleDateString('nb-NO', { day: 'numeric', month: 'long', year: 'numeric' }); }

  /** «§ 2 ledd 1 punkt 18» av en eId (relativ til rettskilden eller hel). */
  function hjemmelTekst(eid) {
    if (!eid) return null;
    var i = eid.indexOf('/nor/');
    var rest = i >= 0 ? eid.slice(i + 5) : eid;
    return rest.split('/').filter(Boolean).map(function (p) {
      return p.charAt(0) === '§' ? p.replace(/^§/, '§ ') : p.replace(/-/g, ' ');
    }).join(' ');
  }
  function helEid(eid, eli) { return !eid ? null : (eid.indexOf('https://') === 0 || !eli ? eid : eli + '/' + eid); }
  function lovdata(eid, tekst) {
    var url = S.lovdataLenke(eid);
    return url ? '<a href="' + S.esc(url) + '" target="_blank" rel="noopener">' + S.esc(tekst) + '</a>' : S.esc(tekst);
  }

  function kategoriTekst(k) { return k ? (KATEGORI[k] || k) : 'Definert i en rettskilde'; }

  /** Merket etter docs/09 §62: «KI-forslag, 0,96 (0,85–0,99), n=45, målt av KI-jurist 24. desember 2026» eller «KI-forslag, ikke målt». */
  function merke(b, kort) {
    if (b.status !== 'maskinelt_foreslatt') {
      return '<span class="pill" data-tone="' + (b.status === 'publisert' ? 'success' : 'neutral') + '">' + S.esc(STATUS[b.status] || b.status) + '</span>';
    }
    var r = b.regel && data.presisjon[b.regel];
    var m = r && r.maling;
    if (!m) return '<span class="pill" data-tone="warning" data-ramme="stiplet" title="Ingen måling for regelen bak forslaget">KI-forslag, ikke målt</span>';
    var hvem = m.maltAv === 'ki-jurist' ? 'målt av KI-jurist' : m.maltAv === 'ki-fasit' ? 'målt mot KI-fasit' : 'målt';
    var lang = 'KI-forslag, ' + desimal(m.presisjon) + ' (' + desimal(m.wilsonLav) + '–' + desimal(m.wilsonHoy) + '), n=' + m.n + ', ' + hvem + ' ' + dato(m.dato);
    // I tabellen står den korte formen; hele merket står i title og på begrepet.
    return '<span class="pill" data-tone="accent" title="' + S.esc(lang + '. ' + r.navn + '. ' + m.riktige + ' av ' + m.n + ' riktige.') + '">' +
      S.esc(kort ? 'KI-forslag, ' + desimal(m.presisjon) + ' (' + desimal(m.wilsonLav) + '–' + desimal(m.wilsonHoy) + ')' : lang) + '</span>';
  }

  function lovkildeTittel(id) { var k = id && data.lovkilder[id]; return k ? (k.kortnavn || k.tittel) : null; }

  function hjemmelCelle(b) {
    var k = b.lovkilde && data.lovkilder[b.lovkilde];
    var eid = helEid(b.hjemmel, k && k.eli);
    if (!eid) return '<span class="meta">ikke angitt</span>';
    return lovdata(eid, hjemmelTekst(eid)) + (k ? '<span class="meta">' + S.esc(k.kortnavn || k.tittel) + '</span>' : '');
  }

  // ---------- filtre i adressen

  var felt = { q: 'q', status: 'f-status', eier: 'f-eier', kategori: 'f-kategori' };
  function lesFiltre() {
    var p = new URLSearchParams(location.search);
    Object.keys(felt).forEach(function (k) { document.getElementById(felt[k]).value = p.get(k) || ''; });
  }
  function skrivFiltre() {
    var p = new URLSearchParams(location.search);
    Object.keys(felt).forEach(function (k) {
      var v = document.getElementById(felt[k]).value;
      if (v) p.set(k, v); else p.delete(k);
    });
    var qs = p.toString();
    history.replaceState(null, '', location.pathname + (qs ? '?' + qs : '') + location.hash);
  }

  function filtrer() {
    var q = document.getElementById('q').value.trim();
    var st = document.getElementById('f-status').value;
    var ei = document.getElementById('f-eier').value;
    var ka = document.getElementById('f-kategori').value;
    rader = data.begreper.filter(function (b) {
      return (!st || b.status === st) && (!ei || b.eier === ei) &&
        (!ka || (ka === 'definert' ? !b.kategori : b.kategori === ka)) &&
        S.matches(q, [b.term]);
    });
    vist = SIDE;
    tegn();
  }

  function tegn() {
    var tbody = document.getElementById('begrep-tbody');
    document.getElementById('result-count').textContent = tall(rader.length) + ' av ' + tall(data.begreper.length) + ' begreper';
    if (!rader.length) {
      tbody.innerHTML = '<tr><td colspan="6"><div class="empty-state">Ingen begreper passer filtrene.</div></td></tr>';
    } else {
      tbody.innerHTML = rader.slice(0, vist).map(function (b) {
        return '<tr>' +
          '<td><button type="button" class="term-knapp" data-id="' + S.esc(b.id) + '">' + S.esc(b.term) + '</button></td>' +
          '<td>' + S.esc(kategoriTekst(b.kategori)) + '</td>' +
          '<td>' + merke(b, true) + '</td>' +
          '<td>' + S.esc(eierNavn[b.eier] || '') + '</td>' +
          '<td>' + hjemmelCelle(b) + '</td>' +
          '<td>' + (b.tagger ? tall(b.tagger) + '<span class="meta">i ' + tall(b.rettskilder) + ' rettskilde' + (b.rettskilder === 1 ? '' : 'r') + '</span>' : '<span class="meta">ikke tagget</span>') + '</td>' +
          '</tr>';
      }).join('');
    }
    document.getElementById('vis-flere').hidden = rader.length <= vist;
  }

  // ---------- detaljen

  function hentEier(eier) {
    if (!eierFiler[eier]) eierFiler[eier] = S.fetchData('begreper/eier/' + eier + '.json');
    return eierFiler[eier];
  }

  function rettskildeLenke(t) {
    var nokkel = t.eli && data.eksempelsider[t.eli];
    var tittel = t.kortnavn || t.tittel;
    var hoved = nokkel
      ? '<a href="../rettskilder/eksempel/#' + encodeURIComponent(nokkel) + '">' + S.esc(tittel) + '</a> <span class="pill" data-tone="accent">lovteksten med taggene</span>'
      : (t.eli ? lovdata(t.eli, tittel) : S.esc(tittel));
    return hoved;
  }

  var MAKS_LEDD = 25;
  var MAKS_KILDER = 50;
  function taggetIListe(b, kilder, alle) {
    if (!b.taggetI.length) return '<p class="empty-state">Begrepet er ikke tagget i noen rettskilde ennå.</p>';
    // Flest tagger først, så tittel (API-et sorterer på tittel).
    var sortert = b.taggetI.slice().sort(function (x, y) { return y.antall - x.antall; });
    var liste = alle ? sortert : sortert.slice(0, MAKS_KILDER);
    return '<ul class="tagget-i">' + liste.map(function (ti) {
      var rk = kilder[ti.rettskilde] || { tittel: ti.rettskilde };
      var t = { tittel: rk.tittel, kortnavn: rk.kortnavn, eli: rk.eli, antall: ti.antall, antallLedd: ti.antallLedd, noder: ti.noder };
      var ledd = t.noder.slice(0, MAKS_LEDD).map(function (n) {
        var eid = helEid(n[0], t.eli);
        return lovdata(eid, hjemmelTekst(eid) || n[0]) + (n[1] > 1 ? ' (' + n[1] + ')' : '');
      });
      var flere = (t.antallLedd || t.noder.length) - ledd.length;
      if (flere > 0) ledd.push('og ' + tall(flere) + ' ledd til');
      return '<li><div>' + rettskildeLenke(t) + ' <span class="pill" data-tone="neutral">' + tall(t.antall) + ' tagg' + (t.antall === 1 ? '' : 'er') + '</span></div>' +
        '<div class="ledd">' + ledd.join(' · ') + '</div></li>';
    }).join('') + '</ul>' + (!alle && b.taggetI.length > MAKS_KILDER
      ? '<button type="button" class="ds-button" data-size="sm" data-variant="secondary" id="vis-alle-kilder">Vis alle ' + tall(b.taggetI.length) + ' rettskildene</button>' : '');
  }

  function visDetalj(id, rull) {
    var kort = data.begreper.filter(function (b) { return b.id === id; })[0];
    var el = document.getElementById('detalj');
    if (!kort) {
      el.innerHTML = '<p class="empty-state">Fant ikke begrepet ' + S.esc(id) + ' i registeret på nettsiden. Det kan være avvist, eller forslaget kan være under terskelen.</p>';
      return;
    }
    el.innerHTML = '<p class="loading-note">Laster ' + S.esc(kort.term) + ' …</p>';
    hentEier(kort.eier).then(function (fil) {
      var b = fil.begreper.filter(function (x) { return x.id === id; })[0];
      if (!b) throw new Error('Begrepet mangler i eierfila');
      var lk = b.lovkilde;
      var klasseside = data.klassesider.indexOf(b.id) !== -1
        ? '<p><a class="ds-link" href="../klasser/?id=' + encodeURIComponent(b.id) + '">Se medlemmene →</a></p>' : '';
      el.innerHTML = '<div class="detalj-kort" id="begrep-' + S.esc(b.id) + '">' +
        '<div style="display:flex; align-items:center; gap:var(--ds-size-3); flex-wrap:wrap;"><h3>' + S.esc(b.term) + '</h3>' +
          '<span class="pill" data-tone="accent">' + S.esc(kategoriTekst(b.kategori)) + '</span>' + merke(kort) + '</div>' +
        (b.definisjon
          ? '<blockquote class="quote-block" style="margin:var(--ds-size-4) 0 0;">' + S.esc(b.definisjon) +
            (b.hjemmel ? '<cite>' + lovdata(b.hjemmel, (lk ? (lk.kortnavn || lk.tittel) + ' ' : '') + hjemmelTekst(b.hjemmel)) + '</cite>' : '') + '</blockquote>'
          : '<p class="meta" style="margin-top:var(--ds-size-4);">Ingen definisjon registrert.</p>') +
        '<dl>' +
          '<dt>Eier</dt><dd>' + S.esc(fil.eier.navn) + '</dd>' +
          '<dt>Status i registeret</dt><dd>' + S.esc(b.statusIRegisteret) + (b.godkjenning ? ', godkjenning ' + S.esc(b.godkjenning.replace(/_/g, ' ')) : '') + '</dd>' +
          (b.kunnskapsstatus ? '<dt>Kunnskapsstatus</dt><dd>' + S.esc(b.kunnskapsstatus) + '</dd>' : '') +
          '<dt>Oppdaget av</dt><dd>' + (b.oppdagelsesKilde ? '<code>' + S.esc(b.oppdagelsesKilde) + '</code>' : 'ikke registrert') + '</dd>' +
          '<dt>Tagget</dt><dd>' + tall(b.antallTagger) + ' tagg' + (b.antallTagger === 1 ? '' : 'er') + ' i ' + tall(b.taggetI.length) + ' rettskilde' + (b.taggetI.length === 1 ? '' : 'r') + '</dd>' +
        '</dl>' + klasseside +
        '<h4 style="margin:var(--ds-size-4) 0 var(--ds-size-2);">Brukt i rettskildene (tagget)</h4>' +
        '<p class="meta" style="display:block; margin:0 0 var(--ds-size-3);">Rettskildene og leddene der begrepet er tagget. Bare tagger fra en delt prosess (fasit, mønster, KI eller begrepsforekomst) er med. Leddene lenker til paragrafen hos Lovdata.</p>' +
        '<div id="tagget-i">' + taggetIListe(b, fil.rettskilder) + '</div>' +
      '</div>';
      var alleKnapp = document.getElementById('vis-alle-kilder');
      if (alleKnapp) alleKnapp.addEventListener('click', function () {
        document.getElementById('tagget-i').innerHTML = taggetIListe(b, fil.rettskilder, true);
      });
      if (rull) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }).catch(function (err) { S.renderError(el, err); });
  }

  function idFraAdressen() {
    var h = decodeURIComponent(location.hash.slice(1)).replace(/^begrep-/, '');
    return h || new URLSearchParams(location.search).get('id');
  }

  // ---------- presisjon og terskel

  function tegnPresisjon() {
    var perRegel = {};
    data.begreper.forEach(function (b) { if (b.regel) perRegel[b.regel] = (perRegel[b.regel] || 0) + 1; });
    var ider = Object.keys(data.presisjon).sort();
    var tbody = document.querySelector('#presisjon-tabell tbody');
    var ikkeMalt = data.begreper.filter(function (b) { return b.status === 'maskinelt_foreslatt' && !(b.regel && data.presisjon[b.regel].maling); }).length;
    tbody.innerHTML = ider.map(function (id) {
      var r = data.presisjon[id], m = r.maling;
      return '<tr><td>' + S.esc(r.navn) + '<span class="meta"><code>' + S.esc(id) + '</code></span></td>' +
        '<td>' + tall(perRegel[id] || 0) + '</td>' +
        '<td>' + (m ? desimal(m.presisjon) + '<span class="meta">(' + desimal(m.wilsonLav) + '–' + desimal(m.wilsonHoy) + '; ' + m.riktige + ' av ' + m.n + ')</span>' : 'ikke målt') + '</td>' +
        '<td>' + (m ? (m.maltAv === 'ki-jurist' ? 'KI-jurist' : S.esc(m.maltAv)) + '<span class="meta">' + S.esc(dato(m.dato)) + '</span>' : '') + '</td>' +
        '<td><span class="meta">' + S.esc(r.merknad || '') + '</span></td></tr>';
    }).join('') + (ikkeMalt ? '<tr><td>Andre maskinelle forslag (klasser, roller og områder fra mønstre og fasiter)</td><td>' + tall(ikkeMalt) +
      '</td><td>ikke målt</td><td></td><td><span class="meta">Begrepene er vist med «KI-forslag, ikke målt». Taggene deres er målt for seg (docs/39 §8).</span></td></tr>' : '');

    var u = data.underTerskel || [];
    document.getElementById('under-terskel-innhold').innerHTML = u.length
      ? '<p>Disse forslagene er ikke med i registeret under, fordi regelen bak dem ikke holder målet.</p><ul>' + u.map(function (x) {
          return '<li><strong>' + tall(x.antall) + '</strong> fra «' + S.esc(x.navn) + '»: ' + S.esc(x.grunn) + '.</li>';
        }).join('') + '</ul>'
      : '<p>Ingen. Alle målte regler holder målet (presisjon minst ' + desimal(data.terskel.presisjon) + ' og nedre grense minst ' + desimal(data.terskel.nedreGrense) + ').</p>';
  }

  S.fetchData('begreper/oversikt.json').then(function (d) {
    data = d;
    data.eiere.forEach(function (e) { eierNavn[e.id] = e.navn; });
    document.getElementById('eksportert').innerHTML = 'Eksportert ' + S.esc(dato(d.generert)) + ' med <code>nettside/tools/eksporter-begrepsregister.py</code> (bare lesing). ' +
      '<a href="../data/begreper/oversikt.json">oversikt.json</a>';
    function stat(k, n) {
      var t = document.querySelector('.stat-tile[data-stat="' + k + '"]');
      t.classList.remove('is-loading'); t.querySelector('.n').textContent = tall(n);
    }
    stat('antall', d.antall);
    stat('maskinelt_foreslatt', d.perStatus.maskinelt_foreslatt || 0);
    stat('publisert', d.perStatus.publisert || 0);
    stat('tagger', d.antallTagger);
    stat('under', (d.underTerskel || []).reduce(function (s, x) { return s + x.antall; }, 0));
    document.getElementById('terskel').textContent = 'De maskinelt foreslåtte begrepene er laget fra definisjonsbestemmelsene og ikke godkjent av et menneske. ' +
      'Presisjonen er målt av en KI-jurist på et utvalg, ikke av jurister. Målet er presisjon minst ' + desimal(d.terskel.presisjon) +
      ' og nedre grense minst ' + desimal(d.terskel.nedreGrense) + '.';

    document.getElementById('f-eier').innerHTML = '<option value="">Alle eiere</option>' + d.eiere.map(function (e) {
      return '<option value="' + S.esc(e.id) + '">' + S.esc(e.navn) + ' (' + tall(e.antall) + ')</option>';
    }).join('');

    tegnPresisjon();
    lesFiltre();
    filtrer();
    document.getElementById('q').addEventListener('input', S.debounce(function () { skrivFiltre(); filtrer(); }, 200));
    ['f-status', 'f-eier', 'f-kategori'].forEach(function (id) {
      document.getElementById(id).addEventListener('change', function () { skrivFiltre(); filtrer(); });
    });
    document.getElementById('vis-flere').addEventListener('click', function () { vist += SIDE; tegn(); });
    document.getElementById('begrep-tbody').addEventListener('click', function (e) {
      var knapp = e.target.closest('.term-knapp');
      if (!knapp) return;
      var id = knapp.getAttribute('data-id');
      if (location.hash.slice(1) === id) visDetalj(id, true); else location.hash = id;
    });
    window.addEventListener('hashchange', function () { var id = idFraAdressen(); if (id) visDetalj(id, true); });
    var id = idFraAdressen();
    if (id) visDetalj(id, true);
  }).catch(function (err) {
    S.renderError(document.getElementById('begrep-tbody').parentElement.parentElement, err);
  });
})();
