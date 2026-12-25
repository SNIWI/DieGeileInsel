/* ===== Motor: Federn, Insel, Ringe, Licht, Effekte, Bedienung ===== */
(() => {
  const $ = s => document.querySelector(s), Q = new URLSearchParams(location.search);
  const buehne = $('#buehne'), gruppe = $('#gruppe'), scheinG = $('#scheingruppe'), insel = $('#insel'), schein = $('#schein'), lichter = $('#lichter'), zeiger = $('#zeiger'), ansage = $('#ansage');
  const mq = matchMedia('(prefers-reduced-motion: reduce)');
  let ruhig = mq.matches || Q.has('ruhig');
  const mqQuer = matchMedia('(max-height: 500px) and (min-aspect-ratio: 13/10)');   // Handy quer: Insel links, Text rechts (gleiche Bedingung in stil.css)
  let quer = false, GB = 1, GX = 0;   // GB: Breite der Spalte für die Insel, GX: ihre Mitte
  let VW = 1, VH = 1, KB = 1, K = 1, OB = 34, OBEN = 34, standbild = false;   // KB/OB: Grundmaß, K/OBEN: mit Kamerafahrt

  /* Feder wie bei Apple: Dämpfung und Antwortzeit statt Masse und Steifigkeit. Immer vom aktuellen Wert aus. */
  class Feder {
    constructor(v, r = .42, z = .82) { this.v = v; this.z = v; this.g = 0; this.stell(r, z); }
    stell(r, z) { this.k = (2 * Math.PI / r) ** 2; this.c = 4 * Math.PI * z / r; }
    set(v) { this.z = v; } hart(v) { this.v = this.z = v; this.g = 0; }
    tick(dt) {
      if (ruhig) { this.v = this.z; this.g = 0; return; }
      for (let n = Math.ceil(dt / .009), h = dt / n; n--;) { this.g += (this.k * (this.z - this.v) - this.c * this.g) * h; this.v += this.g * h; }
      if (Math.abs(this.z - this.v) < .0005 && Math.abs(this.g) < .005) { this.v = this.z; this.g = 0; }
    }
  }
  const zufall = (() => { let a = 7; return (x = 1, y = 0) => { a = (a * 16807) % 2147483647; return y + (a / 2147483647) * (x - y); }; })();

  /* ---------- Zustand ---------- */
  let folie = -1, szene = 0, schritt = -1, T = 0, tS = 0, haltSz = false, pause = false, zeit = 0, akt = null, steps = [], letzteLive = null, sondern = null;
  const I = { w: new Feder(16, .44, .78), h: new Feder(16, .44, .8), r: new Feder(8, .4, 1), x: new Feder(0, .5, .82), y: new Feder(-60, .5, .8), druck: new Feder(1, .22, .8), puls: 0 };
  const zoom = new Feder(1, .62, 1), tief = new Feder(0, .62, 1), schwenk = new Feder(0, .62, 1), textY = new Feder(400, .5, .95), sats = new Map(), katzen = [], lichtL = [];
  const Zg = { x: new Feder(0, .42, 1), y: new Feder(120, .42, 1), a: new Feder(0, .3, 1), p: new Feder(0, .2, 1), halte: 0 };

  /* ---------- Folien aufbauen ---------- */
  const folienEl = FOLIEN.map((f, i) => {
    const s = document.createElement('section'); s.className = 'folie'; s.dataset.k = f.k; s.setAttribute('aria-roledescription', 'Folie'); s.setAttribute('aria-label', `${i + 1} von ${FOLIEN.length}: ${f.t}`);
    const h = i ? 'h2' : 'h1', neu = `<span class="neu">Neu in ${f.neu > 1 ? f.neu : '2.6'}</span>`;
    s.innerHTML = `<div class="inhalt"><${h}>${f.t}</${h}><p class="sub">${f.sub}${f.neu ? neu : ''}</p>` +
      (f.sz.length > 1 ? `<ul class="pkte">${f.sz.map((z, j) => `<li><button class="pkt" data-z="${j}" aria-pressed="false"><span class="lauf"><i></i></span><span class="w">${z.p}${z.neu ? neu : ''}</span></button></li>`).join('')}</ul>` : '') +
      (f.ziel ? `<div class="ziel"><a class="gross blau" href="https://github.com/SNIWI/DieGeileInsel/releases/latest">Zum Download</a><a class="gross glas" href="https://github.com/SNIWI/DieGeileInsel">Zum Projekt auf GitHub</a></div><p class="fakten">Für Windows 10 und 11. Eine Datei, kein Konto nötig, keine Telemetrie.</p>` : '') + '</div>';
    $('#folien').append(s);
    return { el: s, inh: s.firstChild, titel: s.querySelector('h1,h2'), sub: s.querySelector('.sub'), rest: [...s.querySelectorAll('.pkte,.ziel,.fakten')], f: new Feder(1, .5, 1), h: 200 };
  });
  $('#punkte').innerHTML = FOLIEN.map((f, i) => `<button data-i="${i}" aria-label="Folie ${i + 1}: ${f.t}"></button>`).join('');
  const punkte = [...document.querySelectorAll('#punkte button')];

  /* ---------- Maße ---------- */
  function messen() {
    VW = buehne.clientWidth; VH = buehne.clientHeight;
    const n = VW <= 760 || mqQuer.matches, war = N, warQuer = quer; quer = mqQuer.matches; GB = quer ? VW * .52 : VW; GX = quer ? VW * .27 : VW / 2; gruppe.style.left = scheinG.style.left = GX + 'px';
    N = n; KB = quer ? Math.min(1.25, GB / 407, (VH - 78) / 306) : n ? Math.min(1.35, VW / 407) : Math.max(.8, Math.min(1.75, VW / 1000, VH / 640)); OB = n ? 18 : Math.round(24 + 8 * KB);
    folienEl.forEach(f => f.h = f.inh.offsetHeight);
    fxLeer = false; for (const c of [fxH, fxV]) { const d = Math.min(2, devicePixelRatio || 1); c.width = VW * d; c.height = VH * d; c.getContext('2d').setTransform(d, 0, 0, d, 0, 0); }
    return war !== n || warQuer !== quer;
  }

  /* ---------- Insel-Inhalt ---------- */
  const schichten = new Map();
  function inhalt(st) {
    for (const [k, e] of schichten) if (k !== st.k && e.el.classList.contains('an')) {
      e.el.classList.remove('an'); e.el.inert = true;
      e.weg = setTimeout(() => { e.el.remove(); schichten.delete(k); }, 420);
    }
    let e = schichten.get(st.k);
    if (!e) {
      const el = document.createElement('div'); el.className = 'sch'; el.style.width = st.s[0] + 'px'; el.style.height = st.s[1] + 'px'; el.innerHTML = st.h;
      insel.append(el); e = { el }; schichten.set(st.k, e); if (!standbild) el.offsetWidth;
    }
    clearTimeout(e.weg); e.el.inert = false; e.el.classList.add('an'); e.el.classList.toggle('leise', !spielt);
    return e.el;
  }

  /* ---------- Ringe und kleine Pillen ---------- */
  function setzeSats(l) {
    const da = new Set(l.map(s => s.id));
    for (const [id, s] of sats) if (!da.has(id)) { s.a.set(0); s.geht = true; }
    l.forEach((d, i) => {
      let s = sats.get(d.id);
      if (!s) {
        const el = document.createElement('div'); el.className = 'sat' + (d.unten ? ' unten' : ''); el.innerHTML = d.unten ? d.html : '<div class="kern"></div><div class="mehr"></div>';
        gruppe.append(el);
        s = { el, a: new Feder(0, .42, .82), w: new Feder(d.wfest || 44, .42, .8), x: new Feder(0, .45, .86), neu: true }; sats.set(d.id, s);
        el.addEventListener('pointerenter', e => { if (e.pointerType === 'mouse' && !d.unten) { s.maus = true; } });
        el.addEventListener('pointerleave', () => { s.maus = false; });
        el.addEventListener('click', () => { if (!gezogen) nachVorn(d.id); });
      }
      if (s.geht || s.neu) s.springt = true;
      s.geht = false; s.d = d; s.i = i; s.a.set(1);
      if (!d.unten) {
        const kern = s.el.firstChild, mehr = s.el.lastChild, t = `<div style="font-weight:600${d.tc ? ';color:' + d.tc : ''}">${d.t}</div><div class="m" style="font-size:12px">${d.s}</div>`;
        if (s.kern !== d.kern) kern.innerHTML = s.kern = d.kern;
        if (s.mehr !== t) { mehr.innerHTML = s.mehr = t; }
      }
      s.neu = false;
    });
  }
  function satsTick(dt) {
    const g = 8, sum = { r: 0, l: 0, u: 0 };
    const l = [...sats.values()].sort((a, b) => (a.d.i ?? a.i) - (b.d.i ?? b.i));
    for (const s of l) {
      const d = s.d, seite = d.seite || 'r', breit = !!(d.breit || s.maus) && !d.unten, w = d.unten ? d.wfest : breit ? Math.min(d.w, GB / K - 40) : 44;
      s.w.set(w); s.w.tick(dt); s.a.tick(dt);
      const a = Math.max(0, Math.min(1.1, s.a.v)), weg = (1 - Math.min(1, a));
      if (seite === 'u') {
        s.x.set(sum.u); if (s.springt) s.x.hart(sum.u);
        s.x.tick(dt); sum.u += s.geht ? 0 : 44 + 7;
        s.px = I.x.v; s.py = I.y.v + I.h.v + 8 + s.x.v - weg * 22;
      } else {
        const v = seite === 'r' ? 1 : -1;
        if (s.seite && s.seite !== seite) s.springt = false;
        s.x.set(v * (sum[seite] + g + w / 2)); if (s.springt) s.x.hart(s.x.z);
        s.x.tick(dt); if (!s.geht) sum[seite] += w + g;
        s.px = I.x.v + Math.sign(s.x.v || v) * I.w.v / 2 * Math.min(1, Math.abs(s.x.v) / 20) + s.x.v - v * weg * 22; s.py = I.y.v;
      }
      s.seite = seite; s.springt = false;
      const e = s.el, W = Math.max(44, s.w.v);
      e.style.width = W + 'px'; e.style.transform = `translate(${(s.px - W / 2).toFixed(2)}px,${s.py.toFixed(2)}px) scale(${(.8 + .2 * a).toFixed(3)})`; e.style.opacity = Math.max(0, Math.min(1, a * 1.25)).toFixed(3);
      if (!d.unten) { const li = seite === 'l'; e.firstChild.style[li ? 'right' : 'left'] = 0; e.firstChild.style[li ? 'left' : 'right'] = 'auto'; e.lastChild.style[li ? 'right' : 'left'] = '46px'; e.lastChild.style[li ? 'left' : 'right'] = 'auto'; e.classList.toggle('breit', breit); }
      if (s.geht && a < .01) { e.remove(); for (const [id, x] of sats) if (x === s) sats.delete(id); }
    }
    schwenk.set(N ? (sum.l - sum.r) / 2 : 0);   // auf dem Handy rückt die ganze Gruppe in die Mitte
  }
  /* Ring antippen: er kommt nach vorn in die Insel */
  function nachVorn(id) {
    const r = RI[id]; if (!r) return; nimm();
    const rest = [...sats.values()].filter(s => !s.geht && !s.d.unten && s.d.id !== id).map(s => Object.assign({}, s.d, { breit: 0 }));
    sonder({ k: 'v' + id, s: B(N ? 310 : 330), h: ban(`<span style="position:relative;width:44px;height:44px;display:grid;place-items:center;flex:none">${r.x}${ringSvg(r.c, r.f, 44, 18)}</span>`, r.t, r.s), sats: rest, licht: r.c });
  }

  /* ---------- Lichtring: ein heller Strich, darunter das Leuchten aus gestapelten breiten Strichen (ohne Unschärfe-Filter) ---------- */
  const LEUCHTEN = [[28, .025], [23, .04], [19, .055], [15, .075], [11, .095], [7.5, .11], [4.5, .12], [2.2, 1]];
  function licht(farbe, an = 'insel') {
    if (!farbe) return;
    let l = lichtL.find(x => x.an === an && x.t > .3) || lichtL.find(x => x.t >= 1);
    if (!l) { l = {}; l.el = LEUCHTEN.map(([dicke, deck]) => { const r = document.createElementNS('http://www.w3.org/2000/svg', 'rect'); r.setAttribute('pathLength', 100); r.style.strokeWidth = dicke; r.style.strokeOpacity = deck; lichter.append(r); return r; }); lichtL.push(l); }
    l.an = an; l.t = 0; l.farbe = farbe; l.el.forEach(r => r.style.stroke = `color-mix(in srgb, ${farbe} 74%, #fff)`);
  }
  function lichtTick(dt) {
    for (const l of lichtL) {
      if (l.t < 1) l.t = Math.min(1, l.t + dt / 1.7);
      const o = l.t >= 1 ? 0 : Math.min(1, l.t * 7) * Math.min(1, (1 - l.t) * 3.6), s = l.an === 'insel' ? null : sats.get(l.an);
      if (o > 0) {
        const w = s ? s.w.v : I.w.v * I.druck.v, h = s ? 44 : I.h.v * I.druck.v, x = (s ? s.px : I.x.v) - w / 2, y = s ? s.py : I.y.v - (h - I.h.v) / 2, r = Math.min(h / 2, s ? 22 : I.r.v);
        const q = l.t * l.t * (3 - 2 * l.t), len = ruhig ? 100 : 16 + 30 * Math.sin(Math.PI * l.t);
        for (const e of l.el) { e.setAttribute('x', x - 1); e.setAttribute('y', y - 1); e.setAttribute('width', Math.max(0, w + 2)); e.setAttribute('height', Math.max(0, h + 2)); e.setAttribute('rx', r + 1); e.setAttribute('stroke-dasharray', `${len} ${100 - len}`); e.setAttribute('stroke-dashoffset', -(q * 145 - 20)); }
      }
      l.el.forEach(e => e.style.opacity = o.toFixed(3));
    }
  }

  /* ---------- Katzen ---------- */
  function setzeKatzen(l) {
    while (katzen.length > l.length) { const k = katzen.pop(); k.geht = true; k.x.set((k.x.z < 0 ? -1 : 1) * (VW / K / 2 + 90)); alteKatzen.push(k); }
    l.forEach((d, i) => {
      let k = katzen[i];
      if (!k) {
        const el = document.createElement('div'); el.className = 'katze'; gruppe.append(el);
        k = { el, x: new Feder(0, 1.25 + i * .07, 1), y: new Feder(0, .5, 1), hop: 0, vh: 0, neu: true }; katzen.push(k);
        el.addEventListener('click', () => { if (!gezogen && k.hop === 0) { k.vh = 235; herz(k); } });
      }
      const key = d.r + (d.z || '') + (d.c || '');
      if (k.key !== key) { k.el.innerHTML = katzSvg(d, 1); k.key = key; }
    });
  }
  const alteKatzen = [];
  function katzenTick(dt) {
    const n = katzen.length, rand = VW / K / 2, unter = N && n > 2, gr = unter ? 58 : N ? 46 : 62;
    const plaetze = i => {
      if (unter) return [(i - (Math.min(n, 6) - 1) / 2) * 63, I.y.v + I.h.v + 14 + gr];
      const re = n === 1 ? -1 : i % 2 ? 1 : -1, j = n === 1 ? 0 : i >> 1, hat = akt && [...sats.values()].filter(s => !s.geht && s.d.seite === (re > 0 ? 'r' : 'l')).length || 0;
      return [re * (I.w.z / 2 + 14 + gr / 2 + j * (gr + 8) + hat * 52), I.y.v + Math.max(48, Math.min(I.h.v, 60))];
    };
    const mal = (k, d, i) => {
      if (!k.geht) { const [x, y] = plaetze(i); if (k.neu) { k.x.hart((x < 0 ? -1 : 1) * (rand + 60 + (i >> 1) * 50)); k.y.hart(y); k.neu = false; } k.x.set(x); k.y.set(y); }
      k.x.tick(dt); k.y.tick(dt);
      if (k.vh || k.hop > 0) { k.hop += k.vh * dt; k.vh -= 900 * dt; if (k.hop <= 0) { k.hop = 0; k.vh = 0; } }
      const lauf = Math.min(1, Math.abs(k.x.g) / 60), takt = akt && akt.takt && !k.geht && !ruhig ? Math.sin(zeit * 2 * Math.PI * 1.9 + (i % 2) * Math.PI) : 0;
      const hoch = k.hop + lauf * Math.abs(Math.sin(k.x.v * .16)) * 7, dreh = takt * 6 + lauf * Math.sin(k.x.v * .16) * 7;
      const s = k.el.firstChild; if (s && k.gr !== gr) { s.setAttribute('width', gr); s.setAttribute('height', gr); k.gr = gr; }
      k.el.style.transformOrigin = `${gr / 2}px ${gr}px`; k.el.style.transform = `translate(${(k.x.v - gr / 2).toFixed(2)}px,${(k.y.v - gr - hoch).toFixed(2)}px) rotate(${dreh.toFixed(2)}deg) scaleY(${(1 + takt * .035).toFixed(3)})`;
      return Math.abs(k.x.v) > rand + 70;
    };
    katzen.forEach((k, i) => mal(k, dt, i));
    for (let i = alteKatzen.length; i--;) if (mal(alteKatzen[i], dt, i) || ruhig) { alteKatzen[i].el.remove(); alteKatzen.splice(i, 1); }
  }
  function herz(k) { const p = seite(k.x.v, k.y.v - 60); for (let i = 0; i < 5; i++) teile.push({ a: 'herz', x: p[0] + zufall(18, -18), y: p[1], vx: zufall(40, -40), vy: -zufall(120, 60), l: 1.1, z: 0, g: zufall(9, 6), c: F.pink }); }
  const seite = (x, y) => [GX + (x + schwenk.v) * K, OBEN + y * K];

  /* ---------- Effekte (Zeichenfläche) ---------- */
  const fxH = $('#fxHinten'), fxV = $('#fxVorn'), fx = { schnee: 0, lichter: 0, feuer: 0, fleder: 0, party: 0, konfetti: 0, stoss: 0, blueten: 0, wind: 0, stern: 0, welle: 0 };
  /* Freie Lichter: Dauer in Sekunden, zwei Farben */
  const RANDLICHT = { stoss: [2.3, F.blau, '#BFE0FF'], blueten: [3, F.pink, '#FFD3DB'], wind: [2.4, F.gruen, '#CFF7DA'], stern: [2.5, F.gelb, '#FFF3C4'], welle: [2.9, F.cyan, '#DDF7FF'] };
  let lichtZeit = 0;
  let fxLeer = false, fxAn = [], teile = [], flocken = [], ballons = [], tiere = [], naechste = 0;
  const BUNT = [F.rot, F.gelb, F.gruen, F.cyan, F.lila, F.orange, F.pink];
  function setzeFx(l) {
    if (l.includes('konfetti') && !fxAn.includes('konfetti') && !ruhig) konfetti(N ? 90 : 170);
    if (l.includes('feuer') && !fxAn.includes('feuer')) naechste = 0;
    if (l.includes('party') && !fxAn.includes('party')) { ballons = []; if (!ruhig) konfetti(N ? 40 : 80); }
    if (l.some(k => RANDLICHT[k] && !fxAn.includes(k))) lichtZeit = -.35;
    fxAn = l;
  }
  const glatt = (t, a, b) => { const x = Math.max(0, Math.min(1, (t - a) / (b - a))); return x * x * (3 - 2 * x); };
  /* Punkt auf dem Rand der Pille, u = 0 oben in der Mitte, im Uhrzeigersinn */
  function randPunkt(u, x0, y0, w, h, r) {
    const g = w - 2 * r, k = h - 2 * r, b = Math.PI * r / 2, l = 2 * (g + k) + 4 * b; let s = ((u % 1) + 1) % 1 * l;
    const teil = [[g / 2, q => [x0 + w / 2 + q, y0]], [b, q => [x0 + w - r + r * Math.sin(q / r), y0 + r - r * Math.cos(q / r)]], [k, q => [x0 + w, y0 + r + q]], [b, q => [x0 + w - r + r * Math.cos(q / r), y0 + h - r + r * Math.sin(q / r)]],
      [g, q => [x0 + w - r - q, y0 + h]], [b, q => [x0 + r - r * Math.sin(q / r), y0 + h - r + r * Math.cos(q / r)]], [k, q => [x0, y0 + h - r - q]], [b, q => [x0 + r - r * Math.cos(q / r), y0 + r - r * Math.sin(q / r)]], [g / 2 + 1, q => [x0 + r + q, y0]]];
    for (const [n, f] of teil) { if (s <= n) return f(s); s -= n; } return [x0 + w / 2, y0];
  }
  function randStueck(c, a, b, x0, y0, w, h, r) { c.beginPath(); const n = Math.max(6, Math.ceil(Math.abs(b - a) * 90)); for (let i = 0; i <= n; i++) { const p = randPunkt(a + (b - a) * i / n, x0, y0, w, h, r); i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1]); } c.stroke(); }
  function freiesLicht(c, k, t, deck, x0, y0, w, h, r) {
    const [, A, B] = RANDLICHT[k], mx = x0 + w / 2, uy = y0 + h; c.save(); c.lineCap = c.lineJoin = 'round'; c.shadowColor = A; c.shadowBlur = 11 * K; c.strokeStyle = A; c.lineWidth = 2.6 * K;
    const deckt = o => { c.globalAlpha = Math.max(0, Math.min(1, o)) * deck; };
    if (k === 'stoss') {                                             // Licht sammelt sich links und rechts und schießt hinaus
      const q = glatt(t, 0, .95), weg = 1 - glatt(t, .95, 1.25), s = glatt(t, .95, 1.25), aus = 1 - glatt(t, 1.35, 2.1);
      deckt(weg); for (const m of [0, .5]) for (const v of [1, -1]) randStueck(c, m + v * .25 * Math.max(0, q - .35), m + v * .25 * q, x0, y0, w, h, r);
      for (const v of [1, -1]) {
        const x = v > 0 ? x0 + w : x0, y = y0 + h / 2, l = 150 * K * s; c.fillStyle = B;
        deckt(q * (1 - glatt(t, 1.2, 1.7))); c.beginPath(); c.arc(x, y, (2 + 4 * q) * K, 0, 7); c.fill();
        if (s > 0) { deckt(aus); const g = c.createLinearGradient(x, y, x + v * l, y); g.addColorStop(0, B); g.addColorStop(.25, A); g.addColorStop(1, 'transparent'); c.fillStyle = g; c.beginPath(); c.moveTo(x, y - 4.5 * K * aus); c.quadraticCurveTo(x + v * l * .3, y - 1.4 * K, x + v * l, y); c.quadraticCurveTo(x + v * l * .3, y + 1.4 * K, x, y + 4.5 * K * aus); c.fill();
          const e = glatt(t, .98, 1.7); deckt(1 - e); c.lineWidth = 1.6 * K; c.beginPath(); c.arc(x, y, (6 + 22 * e) * K, 0, 7); c.stroke(); c.lineWidth = 2.6 * K; }
      }
    } else if (k === 'blueten') {                                     // Ranken wachsen herunter, Blüten springen auf und wippen
      const n = N ? 7 : 9, zu = glatt(t, 2.45, 2.95), br = w - r * 1.3;
      deckt(1 - zu); c.beginPath(); c.moveTo(mx - br / 2 * glatt(t, 0, .4), uy); c.lineTo(mx + br / 2 * glatt(t, 0, .4), uy); c.stroke();
      for (let i = 0; i < n; i++) {
        const a = i / (n - 1) - .5, d = Math.abs(a) * .5, wa = glatt(t, .15 + d, .8 + d) * (1 - zu), f = glatt(t, .6 + d, .95 + d), auf = (f + .35 * Math.sin(f * Math.PI)) * (1 - zu); if (wa < .03) continue;
        const wipp = Math.sin((t + i * .13) * 5.2) * 4 * glatt(t, .9, 1.3), l = (17 + (i * 7 % 5) * 3) * K * wa, xa = mx + a * br, xb = xa + (Math.sin(i * 2.1) * 3 + wipp) * K, yb = uy + l;
        deckt(.9); c.strokeStyle = A; c.lineWidth = 1.5 * K; c.beginPath(); c.moveTo(xa, uy); c.quadraticCurveTo(xa - (xb - xa) * .4, uy + l * .6, xb, yb); c.stroke();
        if (auf > .02) { const g = 2.9 * K * auf; c.fillStyle = i % 2 ? B : A; for (let j = 0; j < 5; j++) { const q = j * 1.2566 + i + wipp * .05; c.beginPath(); c.arc(xb + Math.cos(q) * g * 1.15, yb + Math.sin(q) * g * 1.15, g, 0, 7); c.fill(); } c.fillStyle = '#fff'; c.beginPath(); c.arc(xb, yb, g * .62, 0, 7); c.fill(); }
      }
    } else if (k === 'wind') {                                        // Böen ziehen vorbei, Blätter fliegen mit
      for (let i = 0; i < 5; i++) {
        const s = glatt(t, i * .14, 1.5 + i * .14), e = glatt(t, .45 + i * .14, 1.95 + i * .14), oben = i === 4, y = oben ? y0 - 9 * K : uy + (9 + i * 8) * K, l0 = x0 - 60 * K + i * 14 * K, br = w + 110 * K - i * 22 * K; if (s - e < .01) continue;
        const wo = u => [l0 + br * u, y + Math.sin(u * 5 + i) * 3.2 * K]; deckt(.85); c.strokeStyle = i % 2 ? B : A; c.lineWidth = (2.2 - i * .2) * K; c.beginPath(); for (let j = 0; j <= 40; j++) { const p = wo(e + (s - e) * j / 40); j ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1]); }
        if (s > .97) { const p = wo(1), z = 5 * K; for (let j = 1; j <= 16; j++) { const q = j / 16 * 5; c.lineTo(p[0] + Math.sin(q) * z * (1 - j / 26), p[1] - z + Math.cos(q) * z * (1 - j / 26)); } } c.stroke();
      }
      for (let i = 0; i < 8; i++) { const u = t * .62 - i * .07, o = glatt(u, 0, .12) * (1 - glatt(u, .8, 1)); if (o <= 0) continue; const x = x0 - 50 * K + (w + 100 * K) * u, y = uy + (6 + i * 5 % 32 + Math.sin(t * 5 + i * 2) * 5) * K; deckt(o); c.fillStyle = i % 2 ? A : B; c.save(); c.translate(x, y); c.rotate(t * 4 + i); c.beginPath(); c.ellipse(0, 0, 4 * K, 1.8 * K, 0, 0, 7); c.fill(); c.restore(); }
    } else if (k === 'stern') {                                       // Ein Stern läuft einmal herum und zerstiebt
      const u = glatt(t, .05, 1.6), p = randPunkt(u, x0, y0, w, h, r), da = 1 - glatt(t, 1.55, 1.7);
      for (let i = 0; i < 9; i++) { const a = u - (i + 1) * .028, b = u - i * .028; if (b <= 0) break; deckt((1 - i / 9) * da); c.lineWidth = (3.4 - i * .3) * K; c.strokeStyle = i < 2 ? B : A; randStueck(c, Math.max(0, a), b, x0, y0, w, h, r); }
      deckt(da); c.fillStyle = '#fff'; c.save(); c.translate(p[0], p[1]); c.rotate(t * 5); c.beginPath(); for (let i = 0; i < 10; i++) { const q = i * Math.PI / 5, g = (i % 2 ? 3 : 7) * K; c.lineTo(Math.cos(q) * g, Math.sin(q) * g); } c.closePath(); c.fill(); c.restore();
      const z = glatt(t, 1.6, 2.4); if (z > 0) for (let i = 0; i < 16; i++) { const q = i * .3927, l = (12 + i * 11 % 26) * K * Math.sqrt(z); deckt(1 - z); c.fillStyle = i % 3 ? A : B; c.beginPath(); c.arc(p[0] + Math.cos(q) * l, p[1] + Math.sin(q) * l + 14 * K * z * z, 1.9 * K, 0, 7); c.fill(); }
    } else {                                                          // Ein Tropfen fällt, Wasserringe laufen auseinander
      const f = glatt(t, .1, .75), ty = uy + 30 * K; deckt(1 - glatt(t, .72, .8)); c.fillStyle = B; c.beginPath(); c.ellipse(mx, uy + 30 * K * f * f, 2.6 * K, 3.8 * K, 0, 0, 7); c.fill();
      for (let i = 0; i < 4; i++) { const z = glatt(t, .74 + i * .22, 2.1 + i * .22); if (z <= 0) continue; deckt((1 - z) * .95); c.strokeStyle = i % 2 ? B : A; c.lineWidth = 1.9 * K; c.beginPath(); c.ellipse(mx, ty, (8 + 92 * z) * K, (2.4 + 13 * z) * K, 0, 0, 7); c.stroke(); }
      const q = glatt(t, .8, 1.5); if (q > 0) { deckt(1 - glatt(t, 1.7, 2.6)); c.strokeStyle = A; c.lineWidth = 2.4 * K; for (const v of [1, -1]) { c.beginPath(); for (let i = 0; i <= 60; i++) { const p = randPunkt(.5 + v * .5 * q * i / 60, x0, y0, w, h, r), s = Math.sin(i * .5 - t * 9) * 1.7 * K * (1 - q * i / 80); i ? c.lineTo(p[0], p[1] + s) : c.moveTo(p[0], p[1] + s); } c.stroke(); } }
    }
    c.restore();
  }
  function konfetti(n) { const p = seite(0, 40); for (let i = 0; i < n; i++) { const w = zufall(Math.PI * 2), v = zufall(VW * .62, 120); teile.push({ a: 'konf', x: p[0], y: p[1], vx: Math.cos(w) * v, vy: Math.sin(w) * v * .5 - 130, l: zufall(3.6, 2), z: 0, g: zufall(9, 5), c: BUNT[i % 7], w: zufall(6), dw: zufall(9, -9) }); } }
  function rakete() {
    const li = zufall() < .5, x = VW * (N ? zufall(.95, .05) : li ? zufall(.2, .05) : zufall(.95, .8)), y = VH * (N ? (li ? zufall(.2, .04) : zufall(.84, .7)) : zufall(.42, .13)), c = BUNT[Math.floor(zufall(7))], n = N ? 60 : 110, c2 = zufall() < .5 ? '#FFF3C4' : c;
    for (let i = 0; i < n; i++) { const w = i * 2.39996, v = Math.pow((i + .5) / n, .42) * zufall(1.06, .94) * (N ? 150 : 270); teile.push({ a: 'funk', x, y, vx: Math.cos(w) * v, vy: Math.sin(w) * v, l: zufall(1.9, 1.2), z: 0, g: N ? 2 : 2.6, c: i % 3 ? c : c2 }); }
    teile.push({ a: 'blitz', x, y, vx: 0, vy: 0, l: .5, z: 0, g: N ? 90 : 170, c });
  }
  function fxTick(dt) {
    const voll = teile.length || fxAn.length || Object.values(fx).some(x => x > .01); if (!voll && fxLeer) return; fxLeer = !voll;
    const h = fxH.getContext('2d'), v = fxV.getContext('2d'); h.clearRect(0, 0, VW, VH); v.clearRect(0, 0, VW, VH);
    for (const k in fx) { const z = fxAn.includes(k) ? 1 : 0; fx[k] = ruhig ? z : fx[k] + Math.max(-dt * 1.6, Math.min(dt * 1.1, z - fx[k])); }
    const [ix, iy] = seite(I.x.v, I.y.v), iw = I.w.v * K, ih = I.h.v * K, x0 = ix - iw / 2, r = Math.min(I.r.v * K, ih / 2);
    /* Schnee */
    if (fx.schnee > .01) {
      while (flocken.length < (N ? 60 : 130)) flocken.push({ x: zufall(1), y: zufall(1.05, -.05), t: zufall(1, .3), p: zufall(6) });
      h.fillStyle = '#fff';
      for (const f of flocken) { if (!ruhig && !pause) { f.y += dt * (.045 + .085 * f.t); f.x += Math.sin(zeit * .7 + f.p) * dt * .012; if (f.y > 1.04) { f.y = -.04; f.x = zufall(1); } } h.globalAlpha = fx.schnee * (.2 + .55 * f.t); h.beginPath(); h.arc(f.x * VW, f.y * VH, .9 + 2.9 * f.t * f.t, 0, 7); h.fill(); }
      h.globalAlpha = 1;
      /* Schneedecke: eine weiche Haube, die der Rundung folgt und unten kleine Nasen hat */
      const a = fx.schnee, l0 = x0 + r * .24, br = iw - r * .48, oben = [], untenP = [], u0 = i => { const px = l0 + br * i, ab = Math.max(0, r - Math.min(px - x0, x0 + iw - px)); return [px, iy + r - Math.sqrt(Math.max(0, r * r - ab * ab))]; };
      for (let i = 0; i <= 90; i++) { const u = i / 90, [px, py] = u0(u), ende = Math.pow(Math.sin(Math.PI * u), .42), q = px / K, d = (5.2 + 1.5 * Math.sin(q * .06 + 1) + .9 * Math.sin(q * .15)) * ende * a * K, e = (3.4 + 2.6 * Math.pow(.5 + .5 * Math.sin(q * .115 + .6), 2) + 1.2 * Math.sin(q * .27)) * ende * a * K; oben.push([px, py - d]); untenP.push([px, py + e]); }
      const form = dy => { v.beginPath(); oben.forEach((p, i) => i ? v.lineTo(p[0], p[1]) : v.moveTo(p[0], p[1])); for (let i = 91; i--;) v.lineTo(untenP[i][0], untenP[i][1] + dy); v.closePath(); v.fill(); };
      v.fillStyle = '#A9C6E6'; form(1.6 * K); const g = v.createLinearGradient(0, iy - 7 * K, 0, iy + 8 * K); g.addColorStop(0, '#FFFFFF'); g.addColorStop(1, '#E4EFFB'); v.fillStyle = g; form(0);
    }
    /* Lichterkette */
    if (fx.lichter > .01) {
      const a = fx.lichter, n = Math.max(4, Math.round(iw / (62 * K))), l0 = x0 + r * .55, br = iw - r * 1.1, uy = iy + ih - 2.5 * K, F4 = ['#FF453A', '#FFD60A', '#30D158', '#64A8FF']; let q = 0;
      for (let i = 0; i < n; i++) {
        const a0 = l0 + br * i / n, a1 = l0 + br * (i + 1) / n, sag = 17 * K * a; v.strokeStyle = '#3F7A55'; v.lineWidth = 1.5 * K; v.globalAlpha = a; v.beginPath(); v.moveTo(a0, uy); v.quadraticCurveTo((a0 + a1) / 2, uy + sag * 2, a1, uy); v.stroke();
        for (const u of [.2, .5, .8]) { const px = a0 + (a1 - a0) * u, py = uy + sag * 4 * u * (1 - u) + 4.5 * K, c = F4[q % 4], hell = ruhig ? 1 : .5 + .5 * Math.max(0, Math.sin(zeit * 2.6 + q * 1.9)); q++;
          const g = v.createRadialGradient(px, py, 0, px, py, 17 * K); g.addColorStop(0, c); g.addColorStop(1, 'transparent'); v.globalAlpha = a * hell * .6; v.fillStyle = g; v.fillRect(px - 17 * K, py - 17 * K, 34 * K, 34 * K); v.globalAlpha = a; v.fillStyle = c; v.beginPath(); v.ellipse(px, py, 2.9 * K, 4 * K, 0, 0, 7); v.fill(); v.globalAlpha = a * hell * .8; v.fillStyle = '#fff'; v.beginPath(); v.arc(px - .7 * K, py - 1 * K, 1.1 * K, 0, 7); v.fill(); }
      } v.globalAlpha = 1;
    }
    /* Freie Lichter */
    if (!pause) lichtZeit += dt;
    for (const k in RANDLICHT) if (fx[k] > .01) { const [d] = RANDLICHT[k]; freiesLicht(v, k, ruhig ? d * .5 : Math.max(0, lichtZeit % (d + .5)), fx[k], x0, iy, iw, ih, r); }
    /* Feuerwerk */
    if (fx.feuer > .5 && !ruhig && !pause && fxAn.includes('feuer')) { naechste -= dt; if (naechste <= 0) { rakete(); naechste = zufall(.62, .24); } }
    /* Fledermäuse */
    if (fx.fleder > .01) {
      while (tiere.length < (N ? 6 : 11)) tiere.push({ x: zufall(1.1, -.1), y: zufall(.62, .06), t: zufall(1, .45), p: zufall(6), v: zufall() < .5 ? -1 : 1 });
      for (const b of tiere) { if (!ruhig && !pause) { b.x += b.v * dt * (.05 + .05 * b.t); if (b.x > 1.12) b.x = -.12; if (b.x < -.12) b.x = 1.12; }
        const s = (N ? 15 : 26) * b.t, fl = ruhig ? .3 : Math.sin(zeit * (9 + 3 * b.t) + b.p), x = b.x * VW, y = (b.y + Math.sin(zeit * .9 + b.p) * .03) * VH; h.globalAlpha = fx.fleder * (.45 + .5 * b.t); h.fillStyle = '#0D0614'; h.save(); h.translate(x, y);
        h.beginPath(); h.moveTo(0, s * .42); for (const m of [1, -1]) { h.moveTo(0, -s * .1); h.quadraticCurveTo(m * s * .5, -s * (.3 + .6 * fl), m * s * 1.5, -s * .55 * fl); h.quadraticCurveTo(m * s * 1.1, s * (.05 - .1 * fl), m * s * 1, s * (.34 - .16 * fl)); h.quadraticCurveTo(m * s * .72, s * .04, m * s * .5, s * .4); h.quadraticCurveTo(m * s * .3, s * .12, 0, s * .45); }
        h.moveTo(s * .2, 0); h.ellipse(0, s * .08, s * .2, s * .34, 0, 0, 7); h.moveTo(-s * .17, -s * .16); h.lineTo(-s * .14, -s * .42); h.lineTo(0, -s * .22); h.lineTo(s * .14, -s * .42); h.lineTo(s * .17, -s * .16); h.fill(); h.restore(); } h.globalAlpha = 1;
    }
    /* Ballons */
    if (fx.party > .01) {
      while (ballons.length < (N ? 6 : 12)) { const i = ballons.length, l = i % 2; ballons.push({ x: l ? zufall(.985, .915) : zufall(.085, .015), y: ruhig ? zufall(.8, .2) : zufall(1.7, 1.05), t: zufall(1, .65), p: zufall(6), c: BUNT[i % 7] }); }
      for (const b of ballons) { if (!ruhig && !pause) { b.y -= dt * (.11 + .07 * b.t); if (b.y < -.2 && fxAn.includes('party')) b.y = 1.2; }
        const s = (N ? 17 : 32) * b.t, x = (b.x + Math.sin(zeit * .8 + b.p) * .012) * VW, y = b.y * VH; h.globalAlpha = fx.party * .92; h.strokeStyle = 'rgba(255,255,255,.4)'; h.lineWidth = 1.2; h.beginPath(); h.moveTo(x, y + s * 1.2); h.quadraticCurveTo(x + Math.sin(zeit * 1.4 + b.p) * s * .5, y + s * 2.2, x, y + s * 3.3); h.stroke();
        h.fillStyle = b.c; h.beginPath(); h.ellipse(x, y, s, s * 1.2, 0, 0, 7); h.fill(); h.beginPath(); h.moveTo(x, y + s * 1.13); h.lineTo(x - s * .17, y + s * 1.38); h.lineTo(x + s * .17, y + s * 1.38); h.fill(); h.fillStyle = 'rgba(255,255,255,.38)'; h.beginPath(); h.ellipse(x - s * .36, y - s * .5, s * .17, s * .3, .5, 0, 7); h.fill(); } h.globalAlpha = 1;
    }
    /* Teilchen */
    for (let i = teile.length; i--;) {
      const p = teile[i]; if (!pause) { p.z += dt / p.l; const br = p.a === 'funk' ? Math.exp(-dt * 1.7) : p.a === 'konf' ? Math.exp(-dt * 1.5) : 1; p.vx *= br; p.vy = p.vy * br + (p.a === 'funk' ? 70 : p.a === 'konf' ? 210 : 0) * dt; p.x += p.vx * dt; p.y += p.vy * dt; }
      if (p.z >= 1) { teile.splice(i, 1); continue; }
      const o = Math.min(1, (1 - p.z) * 2.2);
      if (p.a === 'funk') { h.globalCompositeOperation = 'lighter'; h.globalAlpha = o; h.strokeStyle = p.c; h.lineWidth = p.g; h.lineCap = 'round'; h.beginPath(); h.moveTo(p.x, p.y); h.lineTo(p.x - p.vx * .13, p.y - p.vy * .13); h.stroke(); h.globalCompositeOperation = 'source-over'; }
      else if (p.a === 'blitz') { const g = h.createRadialGradient(p.x, p.y, 0, p.x, p.y, p.g); g.addColorStop(0, p.c); g.addColorStop(1, 'transparent'); h.globalAlpha = (1 - p.z) * .5; h.fillStyle = g; h.fillRect(p.x - p.g, p.y - p.g, p.g * 2, p.g * 2); }
      else if (p.a === 'konf') { p.w += p.dw * dt; h.save(); h.globalAlpha = o; h.translate(p.x, p.y); h.rotate(p.w); h.scale(1, Math.abs(Math.cos(p.w * 1.3 + i)) * .8 + .2); h.fillStyle = p.c; h.fillRect(-p.g / 2, -p.g / 3, p.g, p.g * .66); h.restore(); }
      else { const s = p.g * 2.2 / 24; v.save(); v.globalAlpha = o; v.translate(p.x - p.g, p.y - p.g); v.scale(s, s); v.fillStyle = p.c; v.fill(HERZ); v.restore(); }
    }
    h.globalAlpha = v.globalAlpha = 1;
  }
  const HERZ = new Path2D('M12 20S4 15 4 9.300A4.300 4.300 0 0 1 12 7a4.300 4.300 0 0 1 8 2.300C20 15 12 20 12 20z');

  /* Kamera: kleine Zustände holt sie näher heran, große Seiten zeigt sie ganz. Pro Szene fest, damit das Wachsen der Insel wirkt. */
  function kamera(l, katz) {
    let b = 0, h = 0, ringe = 0, w = 0; const breit = s => s.unten ? 0 : (s.breit ? s.w : 44) + 8;
    for (const s of l) {
      if (s.s) w = s.s[0]; h = Math.max(h, s.s ? s.s[1] : 0);
      if (s.sats) { const r = s.sats.filter(x => x.seite === 'r').reduce((a, x) => a + breit(x), 0), li = s.sats.filter(x => x.seite === 'l').reduce((a, x) => a + breit(x), 0); ringe = N ? r + li : 2 * Math.max(r, li); if (s.sats.some(x => x.unten)) h = Math.max(h, 66 + 51 * s.sats.length); }
      const k = s.katzen || katz || []; b = Math.max(b, w + ringe + 2 * Math.abs(s.x || 0) + (N && k.length > 2 ? 0 : Math.ceil(k.length / 2) * 150)); if (N && k.length > 2) { b = Math.max(b, k.length * 63); h = Math.max(h, 130); }
    }
    const nachH = h <= 78 ? 1.6 : h <= 120 ? 1.4 : h <= 155 ? 1.28 : 1.22, platz = quer ? (VH - 78) / (h * KB) : (VH - (N ? 122 : 108) - folienEl[folie].h - (N ? 24 : 56) - OB) / (h * KB);
    zoom.set(Math.max(.74, Math.min(nachH, platz, GB * (N ? .955 : .9) / (KB * b))));
    /* reicht die Gruppe bis zu den Ecken, rückt sie unter die Beschriftung */
    const kopf = [...l, { katzen: katz }].some(s => (s.katzen || []).length > 3) ? 26 * KB * zoom.z : 0; tief.set(!N && KB * zoom.z * b > VW - 380 ? Math.max(0, 80 + kopf - obenBei(zoom.z)) : 0);
  }
  const obenBei = z => OB + Math.max(0, z - 1) * (N ? 46 : VH * .115);

  /* ---------- Schritt anwenden ---------- */
  function anwenden(st) {
    if (st.s) {
      I.w.set(st.s[0]); I.h.set(st.s[1]); I.r.set(Math.min(st.s[1] / 2, st.r || 33));
      const el = inhalt(st); letzteLive = { el, st, t: 0 }; insel.style.cursor = 'pointer'; I.puls = st.puls || 0;
      I.y.set(st.y || 0); I.x.set(st.x || 0);
    } else { if ('x' in st) I.x.set(st.x); if ('y' in st) I.y.set(st.y); }
    if (st.sats) setzeSats(st.sats);
    if (st.licht) licht(st.licht, st.lichtAn);
    if ('z' in st) { if (st.z) { if (Zg.a.z === 0 && Zg.a.v < .05) { Zg.x.hart(st.z[0]); Zg.y.hart(st.z[1]); } Zg.x.set(st.z[0]); Zg.y.set(st.z[1]); Zg.a.set(ruhig ? 0 : 1); Zg.p.set(st.z[2] ? 1 : 0); } else Zg.a.set(0); }
    Zg.halte = st.halte ? 1 : 0;
    if (st.fx) setzeFx(st.fx); if (st.katzen) setzeKatzen(st.katzen);
    if ('dunkel' in st) buehne.classList.toggle('dunkel', !!st.dunkel);
  }
  function farben() {
    const f = FOLIEN[folie], l = akt.l || f.l, s = buehne.style;
    s.setProperty('--tint', akt.tint || f.tint); s.setProperty('--tint-halb', (akt.tint || f.tint) + '73'); s.setProperty('--l1', l[0]); s.setProperty('--l2', l[1]); s.setProperty('--l3', l[2]);
    [...document.querySelectorAll('.licht i')].forEach((e, i) => { const w = folie * 1.9 + i * 2.1 + szene * .5; e.style.transform = `translate(${(Math.sin(w) * 9).toFixed(1)}%,${(Math.cos(w * 1.3) * 7).toFixed(1)}%) scale(${(1 + .12 * Math.sin(w * .7)).toFixed(2)})`; });
  }
  function spiel(z, vonHand) {
    szene = z; akt = FOLIEN[folie].sz[z]; T = tS = 0; schritt = -1; sondern = null; haltSz = !!vonHand; delete akt.stumm;
    steps = akt.st(); const erst = steps[0];
    if (!erst.sats) setzeSats([]); if (!('z' in erst)) { Zg.a.set(0); Zg.p.set(0); Zg.halte = 0; }
    if (!erst.fx) setzeFx(akt.fx || []); if (!erst.katzen) setzeKatzen((akt.katzen || []).slice(0, 6)); if (!('dunkel' in erst)) buehne.classList.remove('dunkel');
    farben(); kamera(steps, akt.katzen);
    folienEl[folie].el.querySelectorAll('.pkt').forEach((p, i) => { p.setAttribute('aria-pressed', i === z); if (i !== z) p.querySelector('i').style.transform = 'scaleX(0)'; });
    if (ruhig) { const n = akt.still ?? steps.length - 1; const o = Object.assign({}, ...steps.slice(0, n + 1)); delete o.licht; anwenden(o); if (o.live) letzteLive.t = 2.5; schritt = steps.length; }
    else weiterSchritt();
  }
  function weiterSchritt() { while (schritt + 1 < steps.length && T >= steps[schritt + 1].at) { schritt++; tS = 0; anwenden(steps[schritt]); } }
  /* Eigener Zustand nach einem Klick: bleibt stehen, bis man etwas anderes wählt */
  function sonder(st) { sondern = st; schritt = steps.length; kamera([st], katzen); anwenden(Object.assign({ z: null }, st)); }
  function nimm() { haltSz = true; }

  /* ---------- Blättern ---------- */
  function geh(i, o = {}) {
    i = Math.max(0, Math.min(FOLIEN.length - 1, i));
    if (i === folie && !o.neu) { folienEl[folie].f.set(0); return; }
    const alt = folie; folie = i;
    folienEl.forEach((f, j) => {
      const ziel = j === i ? 0 : j < i ? -1 : 1;
      if (j === i && Math.abs(f.f.v) >= .999 && alt >= 0) f.f.hart(alt < i ? 1 : -1);
      f.f.set(ziel); if (j !== i && j !== alt && Math.abs(f.f.v) > .74) f.f.hart(ziel);
      f.el.classList.toggle('an', j === i); f.inh.inert = j !== i;
    });
    if (o.v !== undefined) folienEl[i].f.g = o.v;
    if (alt < 0) folienEl[i].f.hart(0);
    punkte.forEach((p, j) => j === i ? p.setAttribute('aria-current', 'step') : p.removeAttribute('aria-current'));
    $('.zur').disabled = i === 0; const w = $('.wei'); w.textContent = i === 0 ? 'Rundgang starten' : i === FOLIEN.length - 1 ? 'Von vorn' : 'Weiter';
    const skip = i === FOLIEN.length - 1; document.querySelectorAll('.skip').forEach(e => { e.style.visibility = skip ? 'hidden' : ''; });
    if (!o.ohneLink) try { history.replaceState(null, '', i ? '#' + (i + 1) : location.pathname + location.search); } catch (e) { }
    if (alt >= 0) ansage.textContent = `Folie ${i + 1} von ${FOLIEN.length}: ${FOLIEN[i].t}`;
    spiel(o.z || 0, o.z !== undefined && o.hand);
  }
  const vor = () => geh(folie === FOLIEN.length - 1 ? 0 : folie + 1), zurueck = () => geh(folie - 1);

  /* ---------- Bild für Bild ---------- */
  function tick(dt) {
    if (!pause) { zeit += dt; if (!ruhig) { T += dt; tS += dt; } }
    if (!ruhig && !pause) {
      if (!sondern) weiterSchritt();
      const d = akt.d, n = FOLIEN[folie].sz.length, b = folienEl[folie].el.querySelector('.pkt[aria-pressed="true"] i');
      if (b) b.style.transform = `scaleX(${haltSz ? 1 : Math.min(1, T / d).toFixed(4)})`;
      if (T >= d && !haltSz && !ziehe && !standbild) spiel((szene + 1) % n);
    } else if (ruhig) { const b = folienEl[folie].el.querySelector('.pkt[aria-pressed="true"] i'); if (b) b.style.transform = 'scaleX(1)'; }
    if (letzteLive && letzteLive.st.live) { if (!pause && !ruhig) letzteLive.t += dt; letzteLive.st.live(letzteLive.el, letzteLive.t, ruhig ? 9 : T, akt, ruhig); }
    /* Insel */
    zoom.tick(dt); tief.tick(dt); schwenk.tick(dt); K = KB * zoom.v; OBEN = obenBei(zoom.v) + tief.v; scheinG.style.transform = gruppe.style.transform = `translate(${(schwenk.v * K).toFixed(2)}px,${OBEN.toFixed(2)}px) scale(${K.toFixed(4)})`;
    for (const k of ['w', 'h', 'r', 'x', 'y', 'druck']) I[k].tick(dt);
    const p = I.puls && !ruhig ? 1 + .16 * Math.sin(zeit * 5) : 1, w = Math.max(8, I.w.v), h = Math.max(8, I.h.v), s = I.druck.v * p;
    insel.style.width = w.toFixed(2) + 'px'; insel.style.height = h.toFixed(2) + 'px'; insel.style.borderRadius = Math.min(h / 2, I.r.v).toFixed(2) + 'px';
    insel.style.transform = `translate(${(I.x.v - w / 2).toFixed(2)}px,${I.y.v.toFixed(2)}px)` + (Math.abs(s - 1) > .0005 ? ` scale(${s.toFixed(4)})` : '');
    schein.style.width = w + 150 + 'px'; schein.style.height = h + 130 + 'px'; schein.style.transform = `translate(${(I.x.v - w / 2 - 75).toFixed(1)}px,${(I.y.v - 45).toFixed(1)}px)`;
    satsTick(dt); lichtTick(dt); katzenTick(dt);
    /* Zeiger */
    for (const k of ['x', 'y', 'a', 'p']) Zg[k].tick(dt);
    zeiger.style.opacity = Zg.a.v.toFixed(3); if (Zg.a.v > .01) { zeiger.style.transform = `translate(${(Zg.x.v).toFixed(2)}px,${Zg.y.v.toFixed(2)}px) scale(${(1 - .14 * Zg.p.v).toFixed(3)})`; const c = zeiger.querySelector('.hr'); c.style.opacity = Zg.p.v; c.setAttribute('stroke-dasharray', `${Zg.halte ? Math.min(82, tS / .85 * 82) : 82} 82`); c.style.strokeOpacity = Zg.halte ? 1 : .55; }
    /* Text */
    const f = folienEl[folie], unterKatz = N && katzen.length > 2 ? 78 : 0, uSats = [...sats.values()].filter(s => s.d.unten && !s.geht).length * 51;
    const unten = obenBei(zoom.z) + tief.z + (Math.max(I.h.z, 60) + unterKatz + uSats) * KB * zoom.z, fuss = VH - (N ? 122 : 108), frei = fuss - unten, luft = N ? 16 : 26;
    textY.set(Math.round(quer ? Math.max(8, (VH - 60 - f.h) / 2) : unten + Math.max(luft, (frei - f.h) * (N ? .4 : .5)))); textY.tick(dt);
    const D = Math.min(420, VW * .6);
    for (const x of folienEl) {
      x.f.tick(dt); const o = x.f.v, a = Math.max(0, 1 - Math.abs(o) * 2.05), da = a > .004;
      if (x.da !== da) { x.el.classList.toggle('da', da); x.da = da; }
      if (!da) continue;
      const t = (e, q, al) => { e.style.transform = ruhig ? '' : `translate3d(${(o * D * q).toFixed(2)}px,0,0)`; e.style.opacity = Math.max(0, 1 - Math.abs(o) * al).toFixed(3); };
      x.el.style.transform = `translate3d(0,${textY.v.toFixed(2)}px,0)`; t(x.titel, 1, 2.05); t(x.sub, 1.22, 2.3); x.rest.forEach((r, i) => t(r, 1.44 + i * .2, 2.6));
    }
    fxTick(dt);
  }

  /* ---------- Bedienen ---------- */
  let ziehe = null, gezogen = false, warmMs = 0;
  const tippen = () => {
    if (sondern) { spiel(szene, true); return; }
    const n = FOLIEN[folie].sz.length, t = akt.tap;
    if (n > 1) { spiel(t !== undefined ? t : (szene + 1) % n, true); return; }
    if (folie === 0) { nimm(); if (sondern) spiel(0); else sonder({ ...uebersicht(), sats: [] }); } else sonder({ ...uebersicht(), sats: [], katzen: [] });
  };
  const TU = {
    spiel: () => { spielt = !spielt; document.querySelectorAll('.spielt').forEach(b => b.innerHTML = ic(spielt ? 'pause' : 'play', 34)); insel.querySelectorAll('.sch').forEach(s => s.classList.toggle('leise', !spielt)); nimm(); },
    lied: b => liedWahl(+b.dataset.i), vor: () => liedWahl((lied + 1) % 3), zurueck: () => liedWahl((lied + 2) % 3),
    stumm: () => { nimm(); akt.stumm = !(akt.stumm ?? T > 2.6); }, weiter: () => { nimm(); T = steps[Math.min(schritt + 3, steps.length - 1)].at; Zg.a.set(0); steps.forEach(s => { if (s.z) s.z = null; }); weiterSchritt(); steps = steps.slice(0, schritt + 1); },
    ok: b => { nimm(); const t = b.dataset.ok, nein = t === 'Abgelehnt'; sonder({ k: 'ok' + t, s: [Math.max(150, t.length * 7.6 + 66), 44], h: `<div class="reihe pille" style="justify-content:center">${ic(nein ? 'kreuz' : 'haken', 18, nein ? F.rot : F.gruen, 3)}<b style="white-space:nowrap">${t}</b></div>`, licht: nein ? F.rot : F.gruen }); },
    szene: b => { if (b.dataset.f) { const i = FOLIEN.findIndex(f => f.k === b.dataset.f); geh(i, { z: +b.dataset.z, hand: 1 }); } else spiel(+b.dataset.z, true); },
  };
  function liedWahl(i) { nimm(); lied = i; spielt = true; const e = letzteLive && letzteLive.el; if (!e) return; txt(e, '.t1', LIEDER[i][0]); txt(e, '.t2', LIEDER[i][1]); const c = e.querySelector('.cv'); if (c) { c.innerHTML = cover(N ? 62 : 72, LIEDER[i][2], 14); c.animate([{ transform: 'scale(.86)', opacity: .4 }, { transform: 'none', opacity: 1 }], { duration: ruhig ? 1 : 320, easing: 'cubic-bezier(.2,.9,.25,1)' }); } letzteLive.t = -84; const sp = e.querySelector('.spielt'); if (sp) sp.innerHTML = ic('pause', 34); e.classList.remove('leise'); licht([F.pink, F.cyan, F.gruen][i]); }

  insel.addEventListener('pointerdown', () => I.druck.set(.965));
  insel.addEventListener('pointerenter', e => { if (e.pointerType === 'mouse') I.druck.set(1.025); });
  insel.addEventListener('pointerleave', () => I.druck.set(1));
  addEventListener('pointerup', () => I.druck.set(insel.matches(':hover') && matchMedia('(hover:hover)').matches ? 1.025 : 1));
  insel.addEventListener('click', e => { if (gezogen) return; const b = e.target.closest('[data-tu]'); if (b) TU[b.dataset.tu](b); else tippen(); });
  $('#folien').addEventListener('click', e => { if (gezogen) return; const b = e.target.closest('.pkt'); if (b) spiel(+b.dataset.z, true); });
  $('#punkte').addEventListener('click', e => { const b = e.target.closest('button'); if (b) geh(+b.dataset.i); });
  $('.zur').onclick = zurueck; $('.wei').onclick = vor; document.querySelectorAll('.skip').forEach(e => e.onclick = () => geh(FOLIEN.length - 1));
  const halt = $('#halt'); const zeigHalt = () => { halt.innerHTML = ic(pause ? 'play' : 'pause', 20); halt.setAttribute('aria-label', pause ? 'Animation fortsetzen' : 'Animation anhalten'); halt.title = pause ? 'Fortsetzen' : 'Anhalten'; buehne.classList.toggle('pause', pause); };
  halt.onclick = () => { pause = !pause; zeigHalt(); }; zeigHalt(); halt.hidden = ruhig;
  addEventListener('keydown', e => {
    if (e.ctrlKey || e.metaKey || e.altKey) return; const knopf = e.target.closest && e.target.closest('button,a');
    if (e.key === 'ArrowRight' || e.key === 'PageDown') vor(); else if (e.key === 'ArrowLeft' || e.key === 'PageUp') zurueck(); else if (e.key === ' ' && !knopf) e.shiftKey ? zurueck() : vor();
    else if (e.key === 'Home') geh(0); else if (e.key === 'End' || e.key === 'Escape') geh(FOLIEN.length - 1); else if (/^[1-9]$/.test(e.key) && FOLIEN[folie].sz[e.key - 1] && FOLIEN[folie].sz.length > 1) spiel(e.key - 1, true); else return;
    e.preventDefault();
  });
  addEventListener('hashchange', () => { const n = parseInt(location.hash.slice(1)); if (n >= 1 && n <= FOLIEN.length) geh(n - 1); });

  /* Wischen: folgt dem Finger 1:1, übergibt beim Loslassen das Tempo an die Feder */
  buehne.addEventListener('pointerdown', e => { gezogen = false; if (e.button || e.target.closest('#steuer,.ecke,a,[data-tu]')) return; ziehe = { id: e.pointerId, x: e.clientX, y: e.clientY, l: [[e.timeStamp, e.clientX]], f: folienEl[folie].f, start: folienEl[folie].f.v }; });
  addEventListener('pointermove', e => {
    if (!ziehe || e.pointerId !== ziehe.id) return; const dx = e.clientX - ziehe.x, dy = e.clientY - ziehe.y;
    if (!ziehe.an) { if (Math.abs(dy) > 10 && Math.abs(dy) > Math.abs(dx)) { ziehe = null; return; } if (Math.abs(dx) < 10) return; ziehe.an = true; gezogen = true; I.druck.set(1); }
    ziehe.l.push([e.timeStamp, e.clientX]); if (ziehe.l.length > 6) ziehe.l.shift();
    const D = Math.min(420, VW * .6), rand = (dx > 0 && folie === 0) || (dx < 0 && folie === FOLIEN.length - 1), o = ziehe.start + (rand ? .22 * Math.sign(dx) * (1 - Math.exp(-Math.abs(dx) / 160)) : dx / D);
    ziehe.f.hart(o); const nb = folienEl[folie + (dx < 0 ? 1 : -1)]; folienEl.forEach((f, j) => { if (j !== folie) f.f.hart(j < folie ? -1 : 1); }); if (nb && !rand) nb.f.hart(o + (dx < 0 ? 1 : -1));
  });
  const los = e => {
    if (!ziehe || e.pointerId !== ziehe.id) return; const z = ziehe; ziehe = null; if (!z.an) return; setTimeout(() => gezogen = false, 0);
    const D = Math.min(420, VW * .6), a = z.l[0], dx = e.clientX - z.x, v = e.type === 'pointercancel' ? 0 : (e.clientX - a[1]) / Math.max(16, e.timeStamp - a[0]) * 1000, ziel = dx + v * .18, g = v / D;
    if (ziel < -D * .36 && folie < FOLIEN.length - 1) geh(folie + 1, { v: g }); else if (ziel > D * .36 && folie > 0) geh(folie - 1, { v: g }); else { z.f.set(0); z.f.g = g; folienEl.forEach((f, j) => { if (j !== folie) f.f.set(j < folie ? -1 : 1); }); }
  };
  addEventListener('pointerup', los); addEventListener('pointercancel', los);

  let warten; addEventListener('resize', () => { clearTimeout(warten); warten = setTimeout(() => { if (messen()) { schichten.forEach(e => e.el.remove()); schichten.clear(); spiel(szene, haltSz); } else kamera(sondern ? [sondern] : steps, akt.katzen); }, 60); });
  mq.addEventListener && mq.addEventListener('change', () => { ruhig = mq.matches; halt.hidden = ruhig; spiel(szene, haltSz); });

  /* ---------- Vorwärmen ----------
     Browser übersetzen für jede neue Art zu zeichnen (Verlauf mit runden Ecken, Linien, Schatten …) erst ein kleines Programm für die Grafikkarte.
     Passiert das mitten im Überblenden, hakt es. Darum steht zuerst die Überschrift da, dann werden Proben aller Folien fast unsichtbar gezeichnet,
     und erst danach bewegt sich etwas. Beim zweiten Besuch hat der Browser die Programme schon, dann geht es sofort los. */
  function vorwaermen() {
    const w = document.createElement('div'); w.className = 'proben'; w.setAttribute('aria-hidden', 'true'); w.inert = true; buehne.append(w);
    let nr = 0; const probe = st => { const i = nr++; return `<div class="probe" style="width:${st.s[0]}px;height:${st.s[1]}px;border-radius:${Math.min(st.s[1] / 2, st.r || 33)}px;transform:translate(${(i % 3) * VW * .18 + 12.4}px,${(i % 4) * 70 + 10.3}px) scale(${(KB * 1.22).toFixed(3)})"><div class="sch" style="width:${st.s[0]}px;height:${st.s[1]}px;opacity:${i % 3 === 1 ? 1 : .55};transform:translateX(-50%) scale(${i % 3 ? 1 : .974})">${st.h}</div></div>`; };
    const dazu = (...l) => w.insertAdjacentHTML('beforeend', l.join('')), sz = (f, z, s = 0) => FOLIEN[f].sz[z].st()[s];
    const ring = (r, i) => `<div class="sat breit" style="width:170px;opacity:${i ? 1 : .6};transform:translate(${200 + i * 210}px,400.6px) scale(.93)"><div class="kern">${ringSvg(RI[r].c, .6)}${RI[r].x}</div><div class="mehr" style="left:46px;opacity:${i ? 1 : .5};will-change:opacity">${RI[r].t}</div></div>`;
    const schritte = [
      () => { const x = fxH.getContext('2d'), r = x.createRadialGradient(6, 6, 0, 6, 6, 6); r.addColorStop(0, '#FF453A'); r.addColorStop(1, 'transparent');   // Zeichenflächen, winzig in der Ecke
        x.globalAlpha = .012; x.fillStyle = '#fff'; x.beginPath(); x.arc(4, 4, 3, 0, 7); x.fill(); x.fillStyle = r; x.fillRect(0, 0, 12, 12); x.strokeStyle = '#fff'; x.lineWidth = 2.5; x.lineCap = 'round'; x.beginPath(); x.moveTo(2, 6); x.quadraticCurveTo(6, 12, 12, 6); x.stroke(); x.globalAlpha = 1; },
      () => { const x = fxV.getContext('2d'), g = x.createLinearGradient(0, 0, 0, 4); g.addColorStop(0, '#15162A'); g.addColorStop(1, '#101120'); x.fillStyle = g; x.beginPath(); for (let i = 0; i < 40; i++) x.lineTo(i * .1, 2 + Math.sin(i)); x.closePath(); x.fill(); },
      () => dazu(probe(Z.musikPille()), probe(sz(3, 0, 1)), ring('claude', 0)), () => dazu(probe(player()), probe(sz(3, 1, 1)), ring('urlaub', 1)), () => dazu(probe(gross()), probe(ruhe())),
      () => dazu(probe(uebersicht()), probe(sz(5, 0)), probe(sz(8, 2))), () => dazu(probe(sz(9, 3)), probe(sz(10, 2, 1)), katzSvg({ r: 'smoking', z: 'party' }, 62)),
      () => { w.querySelectorAll('b,.t').forEach(e => { e.textContent += ' '; e.style.letterSpacing = '.01em'; }); w.querySelectorAll('.bogen').forEach(e => e.setAttribute('stroke-dasharray', '20 80')); },   // auch kleine Änderungen in fertigen Bildern
    ];
    /* Wer schon klickt oder tippt, wartet nicht */
    let eilig = false; const jetzt = () => { eilig = true; }; for (const e of ['pointerdown', 'keydown', 'wheel']) addEventListener(e, jetzt, { once: true, capture: true });
    return new Promise(gut => { const start = performance.now(); let alt = start, glatt = 0, n = 0;
      const f = () => { const t = performance.now(); glatt = t - alt < 30 ? glatt + 1 : 0; alt = t; n++;
        if (eilig || t - start > 2500 || (!schritte.length && glatt > 2)) { w.remove(); fxLeer = false; gut(Math.round(t - start)); return; }
        if (n > 2 && n % 2 && schritte.length) schritte.shift()(); requestAnimationFrame(f); };
      requestAnimationFrame(f); });
  }

  /* ---------- Start ---------- */
  standbild = Q.has('t'); if (standbild) buehne.classList.add('still');
  messen();
  const n = parseInt(Q.get('s') || location.hash.slice(1)); I.y.hart(-60);
  geh(n >= 1 && n <= FOLIEN.length ? n - 1 : 0, { neu: 1, z: Q.has('z') ? Q.get('z') - 1 : undefined, ohneLink: 1 }); zoom.hart(zoom.z); tief.hart(tief.z); schwenk.hart(schwenk.z);
  textY.hart(textY.z = VH * .4);
  if (standbild) { for (let i = 0, m = Math.round(Q.get('t') * 60); i < m; i++) tick(1 / 60); if (Q.has('nach')) { geh(Q.get('nach') - 1, { ohneLink: 1 }); for (let i = 0, m = Math.round(Q.get('nt') * 60); i < m; i++) tick(1 / 60); } }
  else if (!Q.has('hand')) { tick(0); textY.hart(textY.z); tick(0); let alt = 0; const lauf = jetzt => { tick(alt ? Math.min(.034, Math.max(0, (jetzt - alt) / 1000)) : 0); alt = jetzt; requestAnimationFrame(lauf); }; vorwaermen().then(ms => { warmMs = ms; requestAnimationFrame(lauf); }); }
  document.fonts && document.fonts.ready.then(() => { folienEl.forEach(f => f.h = f.inh.offsetHeight); if (standbild) for (let i = 0; i < 90; i++) { const p = pause; textY.set(textY.z); textY.tick(1 / 60); } });
  window.RUNDGANG = { geh, spiel, vor, zurueck, tick, get stand() { return { folie, szene, schritt, sats: sats.size, schichten: schichten.size, katzen: katzen.length, teile: teile.length, w: I.w.v, ziel: I.w.z, sichtbar: folienEl.filter(f => f.da).length, sondern: !!sondern, warmMs }; } };
})();
