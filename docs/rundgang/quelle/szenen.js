'use strict';
/* ===== Farben, Symbole, Bausteine ===== */
const F = { gruen: '#30D158', rot: '#FF453A', pink: '#FF6482', orange: '#FF9F0A', gelb: '#FFD60A', blau: '#0A84FF', cyan: '#64D2FF', lila: '#BF5AF2', indigo: '#5E5CE6', claude: '#D97757', grau: '#8E8E93' };
let N = false;                                   // schmal (Handy)

const IC = {
  chat: '<path fill="currentColor" stroke="none" d="M12 4c5 0 9 3.100 9 7s-4 7-9 7c-1 0-2-.1-2.900-.4-1.200 1-2.700 1.500-4.300 1.600.8-.8 1.200-1.700 1.300-2.700C4.200 15.200 3 13.200 3 11c0-3.900 4-7 9-7z"/>',
  bolt: '<path fill="currentColor" stroke="none" d="M13.600 2.600 5.200 13.400h5.300L9.600 21.400 18.900 9.900h-5.700z"/>',
  uhr: '<circle cx="12" cy="12" r="8.500"/><path d="M12 7.300V12l3.200 2"/>',
  runter: '<path d="M12 4.500v12M6.800 11.800 12 17l5.200-5.200M6 20.500h12"/>',
  kal: '<rect x="4" y="5.500" width="16" height="14.500" rx="3.500"/><path d="M4 10.200h16M8.500 3.500v3.500M15.500 3.500v3.500"/>',
  sonne: '<circle cx="12" cy="12" r="4.200" fill="currentColor" stroke="none"/><path d="M12 3v2M12 19v2M3 12h2M19 12h2M5.600 5.600 7 7M17 17l1.400 1.400M18.400 5.600 17 7M7 17l-1.400 1.400"/>',
  wolke: '<path fill="currentColor" stroke="none" d="M7.500 18.500a4.300 4.300 0 0 1-.6-8.550 5.600 5.600 0 0 1 10.700 1.050 3.800 3.800 0 0 1-.5 7.500z"/>',
  regen: '<path fill="currentColor" stroke="none" d="M7.500 14.500a3.900 3.900 0 0 1-.5-7.750 5.200 5.200 0 0 1 9.900 1 3.450 3.450 0 0 1-.4 6.750z"/><path d="M9 17.500l-.8 2.300M13 17.500l-.8 2.300M17 17.500l-.8 2.300"/>',
  haken: '<path d="M5 12.800l4.600 4.600L19.200 7.200"/>',
  kreuz: '<path d="M6.500 6.500l11 11M17.500 6.500l-11 11"/>',
  mond: '<path fill="currentColor" stroke="none" d="M19.800 14.600A8.200 8.200 0 0 1 9.400 4.200a8.200 8.200 0 1 0 10.400 10.400z"/>',
  glocke: '<path d="M6.500 16.500V11a5.500 5.500 0 0 1 11 0v5.500l1.500 1.500H5zM10 20.500h4"/>',
  tel: '<path fill="currentColor" stroke="none" d="M6.700 3.500 9.400 4c.5.1.8.4.9.9l.6 2.900c.1.400 0 .8-.4 1.100L8.700 10.400a12 12 0 0 0 4.900 4.900l1.500-1.800c.3-.3.7-.5 1.100-.4l2.900.6c.5.1.8.400.9.900l.5 2.700c.1.700-.4 1.200-1 1.200C10.800 18.500 5.500 13.200 5.500 4.500c0-.6.5-1.100 1.200-1z"/>',
  mikro: '<rect x="9" y="3.500" width="6" height="11" rx="3" fill="currentColor"/><path d="M5.500 11.500a6.500 6.500 0 0 0 13 0M12 18v3"/>',
  mikroaus: '<rect x="9" y="3.500" width="6" height="11" rx="3" fill="currentColor"/><path d="M5.500 11.500a6.500 6.500 0 0 0 13 0M12 18v3"/><path d="M4 4l16 16" stroke-width="2.600"/>',
  play: '<path fill="currentColor" stroke-width="2.500" d="M8 5.500v13L18.500 12z"/>',
  pause: '<path d="M8.500 6v12M15.500 6v12" stroke-width="4"/>',
  vor: '<path fill="currentColor" d="M5.500 6.500v11L13 12zM13 6.500v11L20 12z"/>',
  zur: '<path fill="currentColor" d="M18.500 6.500v11L11 12zM11 6.500v11L4 12z"/>',
  zweig: '<circle cx="7" cy="6" r="2.300"/><circle cx="7" cy="18" r="2.300"/><circle cx="17" cy="8" r="2.300"/><path d="M7 8.300v7.400M17 10.300c0 3.700-5 3.200-8.400 5.600"/>',
  notiz: '<rect x="5" y="4" width="14" height="16" rx="3"/><path d="M8.500 9h7M8.500 12.500h7M8.500 16h4"/>',
  funke: '<path fill="currentColor" stroke="none" d="M12 3c.8 5 3.500 7.800 9 9-5.500 1.200-8.200 4-9 9-.8-5-3.500-7.800-9-9 5.500-1.200 8.200-4 9-9z"/>',
  kopie: '<rect x="8.500" y="8.500" width="11" height="11.500" rx="2.500"/><path d="M15.500 5.500a2 2 0 0 0-2-2H6.500a2 2 0 0 0-2 2V13a2 2 0 0 0 2 2"/>',
  chip: '<rect x="6.500" y="6.500" width="11" height="11" rx="2.500"/><path d="M9.500 3.500v3M14.500 3.500v3M9.500 17.500v3M14.500 17.500v3M3.500 9.500h3M3.500 14.500h3M17.500 9.500h3M17.500 14.500h3"/>',
  term: '<rect x="3.500" y="5" width="17" height="14" rx="3"/><path d="M7 9.500l3 2.500-3 2.500M12.500 15H16"/>',
  kamera: '<rect x="3.500" y="7" width="11.500" height="10" rx="2.500"/><path d="M15 11l5-2.500v7L15 13z"/>',
  ordner: '<path d="M3.500 8a2 2 0 0 1 2-2h4l2 2.200h7a2 2 0 0 1 2 2V17a2 2 0 0 1-2 2h-13a2 2 0 0 1-2-2z"/>',
  noten: '<path d="M9 17.500V6.300l9-2v11.200"/><circle cx="6.600" cy="17.500" r="2.500" fill="currentColor"/><circle cx="15.600" cy="15.500" r="2.500" fill="currentColor"/>',
  hand: '<path d="M8 12V6.500a1.500 1.500 0 0 1 3 0V11V5a1.500 1.500 0 0 1 3 0v6V6.500a1.500 1.500 0 0 1 3 0V14a6 6 0 0 1-6 6c-3 0-4.500-1.700-6-4.500L3.800 13a1.400 1.400 0 0 1 2.400-1.400z"/>',
  kuerbis: '<path d="M12 7.500V5c0-1 .8-1.800 2-2" stroke="#6FBF4B" stroke-width="2.200"/><path fill="#FF9F0A" stroke="none" d="M12 7c1-.8 2.300-1 3.500-.7C19 7 21 10 21 13.500S18.500 20.500 15 20.500c-1 0-2-.2-3-.7-1 .5-2 .7-3 .7-3.500 0-6-3.500-6-7S5 7 8.500 6.300C9.700 6 11 6.200 12 7z"/><path fill="#3A1D00" stroke="none" d="M7.500 12.500l1.700-2.300 1.700 2.300zM13.100 12.500l1.700-2.300 1.700 2.300zM7 14.800c3 1.300 7 1.300 10 0-.8 2.500-2.800 3.700-5 3.700s-4.200-1.200-5-3.700z"/>',
  geschenk: '<rect x="4" y="9.500" width="16" height="4" rx="1.200"/><path d="M5.500 13.500V20h13v-6.500M12 9.500V20M12 9.500C9 9.500 7 8.500 7 6.700 7 5 9.500 4 12 9.500zM12 9.500c3 0 5-1 5-2.800C17 5 14.500 4 12 9.500z"/>',
  flocke: '<path d="M12 3v18M4.200 7.500l15.600 9M19.800 7.500l-15.600 9M9.500 4.500 12 7l2.500-2.500M9.500 19.500 12 17l2.500 2.500"/>',
  torte: '<path d="M5 20v-6a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v6zM5 16c1.700 1.400 3 1.400 4.700 0 1.600 1.400 3 1.400 4.600 0 1.700 1.400 3 1.400 4.700 0M12 12V8.500"/><path fill="currentColor" stroke="none" d="M12 3c1.300 1.500 1.700 2.300 1.700 3.100a1.700 1.700 0 0 1-3.400 0C10.300 5.300 10.700 4.500 12 3z"/>',
  haus: '<path d="M4.500 11.500 12 5l7.500 6.500M6.500 10.500V19h11v-8.500M10.300 19v-4.500h3.400V19"/>',
  herz: '<path fill="currentColor" stroke="none" d="M12 20S4 15 4 9.300A4.300 4.300 0 0 1 12 7a4.300 4.300 0 0 1 8 2.300C20 15 12 20 12 20z"/>',
};
const ic = (n, s = 20, c = '', sw = 2) => `<svg width="${s}" height="${s}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="${sw}" stroke-linecap="round" stroke-linejoin="round"${c ? ` style="color:${c}"` : ''} aria-hidden="true">${IC[n]}</svg>`;

/* Claude-Strahlenkranz, gleiche Rechnung wie in Activities/Logos.cs */
const STRAHLEN = (() => {
  const len = [11.2, 9.4, 10.6, 8.8, 11, 9.6, 10.2, 8.9, 10.8, 9.7, 10.4], jit = [0, .06, -.04, .07, -.03, .05, -.06, .03, -.02, .06, -.05];
  let d = ''; const p = (x, y) => x.toFixed(2) + ' ' + y.toFixed(2);
  len.forEach((L, i) => {
    const a = i * Math.PI * 2 / 11 - Math.PI / 2 + jit[i], x = Math.cos(a), y = Math.sin(a), q = (l, w) => p(12 + x * l - y * w, 12 + y * l + x * w);
    d += `M${q(0, 1)}L${q(L * .42, 1.45)}L${q(L - .8, .75)}A.75 .75 0 0 0 ${q(L - .8, -.75)}L${q(L * .42, -1.45)}L${q(0, -1)}Z`;
  });
  return d;
})();
const claude = (s = 22, c = F.claude, cls = '') => `<svg class="${cls}" width="${s}" height="${s}" viewBox="0 0 24 24" fill="${c}" aria-hidden="true"><circle cx="12" cy="12" r="2.500"/><path d="${STRAHLEN}"/></svg>`;

const ringSvg = (c, f, s = 44, r = 15.5, b = 3) => { const u = 2 * Math.PI * r; return `<svg width="${s}" height="${s}" viewBox="${-s / 2} ${-s / 2} ${s} ${s}" style="position:absolute;inset:0" aria-hidden="true"><circle r="${r}" fill="none" stroke="${c}" stroke-opacity=".24" stroke-width="${b}"/><circle class="bogen" r="${r}" fill="none" stroke="${c}" stroke-width="${b}" stroke-linecap="round" stroke-dasharray="${(u * f).toFixed(1)} ${u.toFixed(1)}" transform="rotate(-90)" data-u="${u.toFixed(2)}"/></svg>`; };
const setBogen = (el, f, i = 0) => { const b = el && el.querySelectorAll('.bogen')[i]; if (b) b.setAttribute('stroke-dasharray', (b.dataset.u * Math.max(.001, Math.min(1, f))).toFixed(1) + ' ' + b.dataset.u); };
const app = (i, c, k = '') => `<span class="app ${k}" style="--c:${c}">${i === 'claude' ? claude(k ? 16 : 24, '#fff') : ic(i, k ? 15 : 22)}</span>`;
const ban = (a, t, s, r = '', c = '') => `<div class="reihe ban">${a}<div class="f"><div class="t"${c ? ` style="color:${c}"` : ''}>${t}</div><div class="s">${s}</div></div>${r}</div>`;
const eq = (c = F.pink) => `<span class="eq" style="--c:${c}"><i></i><i></i><i></i><i></i></span>`;
const cover = (s, k = '', r = 12) => `<span class="cover ${k}" style="width:${s}px;height:${s}px;border-radius:${r}px">${ic('noten', s * .48, '', 1.8)}</span>`;
const uhrzeit = s => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
const txt = (el, q, v) => { const e = el.querySelector(q); if (e && e.textContent !== v) e.textContent = v; };

/* ===== Katzen (Formen aus Activities/Cats.cs) ===== */
const mix = (a, b, t) => { const h = x => [1, 3, 5].map(i => parseInt(x.substr(i, 2), 16)), A = h(a), B = h(b); return '#' + A.map((v, i) => Math.round(v + (B[i] - v) * t).toString(16).padStart(2, '0')).join(''); };
const RASSE = {
  smoking: { f: '#1C1C1E', e: F.gruen, m: '#F5F5F7', p: 'tux' }, getigert: { f: '#E8893A', e: F.gruen, m: '#B0561C', p: 'tabby' }, siam: { f: '#EFE3CF', e: F.cyan, m: '#5B3A29', p: 'points' },
  glueck: { f: '#F5F5F7', e: F.orange, m: '#E8893A', n: '#2C2C2E', p: 'calico' }, creme: { f: '#E9D3A8', e: F.gruen, m: '#CFAF78', p: 'tabby' }, schwarz: { f: '#1C1C1E', e: F.gelb, m: '#1C1C1E', p: '' },
  weiss: { f: '#F2F2F7', e: F.cyan, m: '#F2F2F7', p: '' }, karthaus: { f: '#7C8794', e: F.orange, m: '#7C8794', p: '' }, grau: { f: '#9A9AA0', e: F.gelb, m: '#55555B', p: 'tabby' },
};
const ZUB = {
  kopfhoerer: c => `<g fill="none" stroke-linecap="round"><path d="M6.400 11Q6 1.600 15 1.800 24 1.600 23.600 11" stroke="${mix(c, '#000000', .35)}" stroke-width="1.800"/><path d="M6.400 11Q6 1.600 15 1.800 24 1.600 23.600 11" stroke="${c}" stroke-width="1.100"/></g><rect x="4.400" y="9.200" width="3.200" height="5" rx="1.400" fill="${c}"/><rect x="22.400" y="9.200" width="3.200" height="5" rx="1.400" fill="${c}"/>`,
  krone: () => `<path d="M10.400 5.600V1.800l2.200 1.800L15 .6l2.400 3 2.200-1.800v3.800z" fill="#FFD60A" stroke="#A68B06" stroke-width=".5" stroke-linejoin="round"/><circle cx="15" cy="4.100" r=".7" fill="#fff"/>`,
  schleife: c => `<g fill="${c}" stroke="${mix(c, '#000000', .35)}" stroke-width=".5" stroke-linejoin="round"><path d="M5.600 2.600 5.800 7l2.800-2.200zM8.600 4.800l2.800-2.400v4.400z"/><circle cx="8.600" cy="4.800" r="1.100"/></g>`,
  schal: c => `<g fill="none" stroke-linecap="round"><path d="M8.200 17.200Q15 21.800 21.800 17.200" stroke="${mix(c, '#000000', .35)}" stroke-width="3.400"/><path d="M8.200 17.200Q15 21.800 21.800 17.200" stroke="${c}" stroke-width="2.600"/></g><path d="M17.600 18.800l2.200-.6 1 5.400-2.200.4z" fill="${c}" stroke="${mix(c, '#000000', .35)}" stroke-width=".5"/>`,
  brille: c => `<g fill="rgba(255,255,255,.12)" stroke="${c}" stroke-width=".85"><circle cx="11.300" cy="11.300" r="2.700"/><circle cx="18.700" cy="11.300" r="2.700"/><path d="M14 11Q15 10.200 16 11" fill="none"/></g>`,
  blume: c => `<g fill="${c}">${[0, 1, 2, 3, 4].map(i => { const a = i * Math.PI * .4 - Math.PI / 2; return `<circle cx="${(20.5 + Math.cos(a) * 1.7).toFixed(2)}" cy="${(4.4 + Math.sin(a) * 1.7).toFixed(2)}" r="1.300"/>`; }).join('')}</g><circle cx="20.500" cy="4.400" r=".9" fill="#FFD60A"/>`,
  party: c => `<path d="M11 5.400 15-5.400 19 5.400z" fill="${c}" stroke="${mix(c, '#000000', .35)}" stroke-width=".5" stroke-linejoin="round"/><path d="M12.200 2.600l5.400 1.200M13.400-.6l3 .8" stroke="#fff" stroke-width=".8" stroke-linecap="round" opacity=".85"/><circle cx="15" cy="-5.500" r="1.500" fill="#fff"/>`,
  niko: () => `<path d="M7.600 5.400Q11-3.600 20-1.400 23.400-.4 24.200 3l-2.600.4Q21 2.400 20 2.200l2.200 3.200z" fill="#FF453A" stroke="#A62D26" stroke-width=".4"/><rect x="6.500" y="3.800" width="17" height="3.400" rx="1.700" fill="#F5F5F7"/><circle cx="23.100" cy="3.800" r="1.800" fill="#F5F5F7"/>`,
  hexe: c => `<path d="M9.600 4.800 17.600-5.600Q17-1.600 20.400 4.800z" fill="#2A1B3D" stroke="#6A4C8A" stroke-width=".45"/><ellipse cx="15" cy="5.400" rx="10" ry="1.800" fill="#2A1B3D" stroke="#6A4C8A" stroke-width=".45"/><path d="M10.200 3.900Q15 5 19.800 3.900" fill="none" stroke="${c}" stroke-width="1.300"/>`,
};
let katzId = 0;
function katzSvg(k, s) {
  const r = RASSE[k.r], hell = parseInt(r.f.substr(1, 2), 16) > 90, id = 'k' + (++katzId);
  const li = hell ? mix(r.f, '#000000', .45) : mix(r.f, '#ffffff', .38), pt = r.p === 'points', tux = r.p === 'tux';
  const oh = pt ? r.m : r.f, pf = pt || tux ? r.m : mix(r.f, '#ffffff', .3), e = (x, y, w, h, c, a = '') => `<ellipse cx="${x + w / 2}" cy="${y + h / 2}" rx="${w / 2}" ry="${h / 2}" fill="${c}" ${a}/>`;
  const st = (d, c, w) => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round"/>`;
  let bm = '', hm = '';
  if (r.p === 'tabby') { bm = st('M7.500 19Q10 19.400 10.600 21.200M7.200 22.400Q9.800 22.800 10.400 24.600M22.500 19Q20 19.400 19.400 21.200M22.800 22.400Q20.200 22.800 19.600 24.600', r.m, 1.1); hm = st('M13 4.500 13.600 8M15 4.200V7.800M17 4.500 16.400 8M6.500 12l2.500.4M23.500 12l-2.500.4', r.m, 1); }
  if (tux) { bm = e(11, 16.5, 8, 11, r.m); hm = e(11, 12.2, 8, 5.5, r.m); }
  if (r.p === 'calico') { bm = e(6, 15, 8, 7, r.m) + e(17, 21, 7, 6, r.n); hm = e(4.5, 3, 9, 8, r.m) + e(18.5, 3.5, 7, 6.5, r.n); }
  if (pt) hm = e(10, 9.5, 10, 8, r.m, 'opacity=".9"');
  const T = 'M19 26C27 27 29.500 20 27 13', L = `stroke="${li}" stroke-width=".8" stroke-linejoin="round"`;
  return `<svg width="${s}" height="${s}" viewBox="0 0 30 30" aria-hidden="true"><defs><clipPath id="${id}a"><ellipse cx="15" cy="21.500" rx="8" ry="7.500"/></clipPath><clipPath id="${id}b"><ellipse cx="15" cy="11.500" rx="9" ry="7.500"/></clipPath></defs>
<g class="schwanz">${st(T, li, 4.4)}${st(T, pt ? r.m : r.f, 3)}</g>${e(7, 14, 16, 15, r.f, L)}<g clip-path="url(#${id}a)">${bm}</g>${e(9.6, 26.3, 4.6, 3, pf, `stroke="${li}" stroke-width=".6"`)}${e(15.8, 26.3, 4.6, 3, pf, `stroke="${li}" stroke-width=".6"`)}
<path d="M6.600 9.500 8 .8l5.500 4zM16.500 4.800 22 .8l1.400 8.700z" fill="${oh}" ${L}/>${e(6, 4, 18, 15, r.f, L)}<g clip-path="url(#${id}b)">${hm}</g><path d="M9 6l.3-3 2.100 1.900zM18.600 4.900 20.700 3l.3 3z" fill="#FF8FA3" opacity=".75"/>
<g class="augen" style="--d:-${(k.r.length * 1.3 % 4).toFixed(1)}s">${e(9.6, 9.4, 3.4, 3.8, r.e)}${e(17, 9.4, 3.4, 3.8, r.e)}${e(10.65, 9.9, 1.3, 2.8, '#000')}${e(18.05, 9.9, 1.3, 2.8, '#000')}</g>
<path d="M14.100 13.600h1.800L15 14.700z" fill="#FF8FA3"/>${st('M15 14.700Q14.200 15.800 13.300 15.300M15 14.700Q15.800 15.800 16.700 15.300', pt ? r.f : li, .6)}${st('M12 14.200 7.400 13.500M12 15 7.500 15.700M18 14.200l4.600-.7M18 15l4.500.7', !hell || pt ? 'rgba(255,255,255,.45)' : 'rgba(0,0,0,.35)', .4)}
${k.z ? `<g class="zub">${ZUB[k.z](k.c || '#FF453A')}</g>` : ''}</svg>`;
}

/* ===== Zustände der Insel ===== */
const Z = {
  leer: () => ({ k: 'leer', s: [120, 44], h: '' }),
  uhr: (w = N ? 170 : 200) => ({ k: 'uhr' + w, s: [w, 44], h: `<div class="reihe pille"><b class="z">20:15</b><span class="f"></span><span class="m z">82 %</span></div>` }),
  wort: (t, w, c = '#fff', i = '') => ({ k: 'w' + t, s: [w, 44], h: `<div class="reihe pille" style="justify-content:center">${i}<b style="color:${c};white-space:nowrap">${t}</b></div>` }),
  musikPille: () => ({ k: 'mp', s: [N ? 230 : 250, 44], h: `<div class="reihe" style="padding:0 14px 0 7px">${cover(30, '', 9)}<b class="f" style="font-size:13.500px;font-weight:600;white-space:nowrap">Dein Lieblingslied</b>${eq()}</div>` }),
  claudePille: () => ({ k: 'cp', s: [N ? 250 : 270, 44], h: `<div class="reihe" style="padding:0 16px 0 12px">${claude(22, F.claude)}<b class="f" style="font-weight:600;font-size:13.500px">Claude arbeitet</b><span class="m z">3:42</span></div>` }),
};
const B = (w = 0) => [w || (N ? 340 : 372), 66];

function kacheln(l, sp = 4) { return `<div class="gitter" style="grid-template-columns:repeat(${sp},1fr);gap:${N ? 9 : 10}px ${N ? 8 : 12}px">${l.map(([i, c, t]) => `<div class="werk"><span class="app" style="--c:${c};width:42px;height:42px;border-radius:12px">${i === 'claude' ? claude(24, '#fff') : ic(i, 22)}</span>${t}</div>`).join('')}</div>`; }

const uebersicht = () => ({ k: 'ueb', s: N ? [352, 240] : [500, 176], r: 34, h: `<div style="display:flex;${N ? 'flex-direction:column;gap:16px;padding:20px 22px' : 'gap:26px;padding:22px 26px;align-items:center'};height:100%">
<div style="${N ? 'display:flex;align-items:flex-end;justify-content:space-between' : 'width:158px'}"><div><div class="z" style="font-size:${N ? 40 : 46}px;font-weight:600;letter-spacing:-.03em;line-height:1">20:15</div><div class="m" style="margin-top:6px">Dienstag, 14. Oktober</div></div>
<div style="display:flex;align-items:center;gap:8px;margin-top:${N ? 0 : 16}px">${ic('sonne', 26, F.gelb)}<div><b style="font-size:17px">19°</b><div class="m" style="font-size:11.500px">klar</div></div></div></div>
<div class="f">${kacheln([['noten', '#FF375F', 'Musik'], ['kal', F.rot, 'Kalender'], ['wolke', F.blau, 'Wetter'], ['claude', F.claude, 'Claude'], ['notiz', '#E0A800', 'Notiz'], ['uhr', F.orange, 'Timer'], ['funke', F.lila, 'KI-Chat'], ['chip', '#2FA8B8', 'System']])}</div></div>` });

const WETTER = [['Di', 'sonne', 9, 19], ['Mi', 'sonne', 10, 21], ['Do', 'wolke', 11, 18], ['Fr', 'regen', 8, 14], ['Sa', 'regen', 7, 13], ['So', 'wolke', 8, 16], ['Mo', 'sonne', 9, 20]];
const wetterInhalt = () => `<div style="display:flex;${N ? 'flex-direction:column;gap:12px' : 'gap:26px;align-items:center'};height:100%;padding:${N ? '18px 20px' : '20px 26px'}">
<div style="display:flex;align-items:center;gap:12px;${N ? '' : 'width:142px;flex-direction:column;align-items:flex-start;gap:4px'}">${ic('sonne', 38, F.gelb)}<div><div style="font-size:36px;font-weight:600;letter-spacing:-.03em;line-height:1.05">19°</div><div class="m">klar, bis 22 Uhr</div></div></div>
<div class="f" style="display:grid;grid-template-columns:repeat(7,1fr);width:100%;height:${N ? 128 : 134}px">${WETTER.map(([t, i, a, b], j) => `<div style="display:flex;flex-direction:column;align-items:center;gap:5px;font-size:12px"><span class="${j ? 'm' : ''}" style="font-weight:600">${j ? t : 'Heute'.slice(0, N ? 2 : 5)}</span>${ic(i, 20, i === 'sonne' ? F.gelb : i === 'regen' ? F.cyan : '#D5D5DB')}<b class="z">${b}°</b><div style="flex:1;width:5px;border-radius:5px;background:#2C2C2E;position:relative"><i style="position:absolute;left:0;right:0;border-radius:5px;top:${(21 - b) * 6}%;bottom:${(a - 7) * 9}%;background:linear-gradient(#FFB340,#64D2FF)"></i></div><span class="m z">${a}°</span></div>`).join('')}</div></div>`;
const wetter = () => ({ k: 'wetter', s: N ? [352, 214] : [500, 178], r: 34, h: wetterInhalt() });

const LIEDER = [['Dein Lieblingslied', 'Beispielband', ''], ['Der Ohrwurm von gestern', 'Beispielband', 'zwei'], ['Noch ein guter Titel', 'Andere Beispielband', 'drei']];
const TEXT = ['Die Stadt wird leise, Licht geht an,', 'und oben fängt was zu leuchten an.', 'Nur noch dieses eine Lied,', 'dann mach ich wirklich aus.'];
let lied = 0, spielt = true;
const knoepfe = (g = 40) => `<div style="display:flex;align-items:center;gap:${N ? 16 : 18}px;justify-content:center"><button data-tu="zurueck" aria-label="Voriger Titel">${ic('zur', g * .62)}</button><button data-tu="spiel" class="spielt" aria-label="Abspielen oder anhalten">${ic(spielt ? 'pause' : 'play', g)}</button><button data-tu="vor" aria-label="Nächster Titel">${ic('vor', g * .62)}</button></div>`;
const player = () => ({ k: 'player', s: N ? [352, 306] : [560, 204], r: 36, h: `<div style="display:flex;${N ? 'flex-direction:column;gap:12px;padding:20px' : 'gap:22px;padding:22px 24px;align-items:center'};height:100%">
<div class="f" style="${N ? 'flex:none' : ''}"><div style="display:flex;gap:14px;align-items:center"><span class="cv">${cover(N ? 62 : 72, LIEDER[lied][2], 14)}</span><div class="f"><div class="t1" style="font-size:16px;font-weight:600;letter-spacing:-.01em">${LIEDER[lied][0]}</div><div class="t2 m">${LIEDER[lied][1]}</div></div>${eq()}</div>
<div style="display:flex;align-items:center;gap:9px;margin:${N ? 14 : 16}px 0 ${N ? 8 : 10}px;font-size:11px" class="m z"><span class="zt">1:24</span><div class="balken f"><i class="zb" style="width:42%"></i></div><span>3:21</span></div>${knoepfe(34)}</div>
<div style="${N ? 'border-top:1px solid #232326;padding-top:9px' : 'width:214px;border-left:1px solid #232326;padding-left:16px'}"><div class="m" style="font-size:11.500px;font-weight:600;margin:0 7px 4px">Als Nächstes</div>${[1, 2, 0].map(i => `<button class="lied" data-tu="lied" data-i="${i}">${cover(28, LIEDER[i][2], 8)}<span class="f" style="white-space:nowrap;overflow:hidden;text-overflow:ellipsis">${LIEDER[i][0]}</span></button>`).slice(0, N ? 2 : 3).join('')}</div></div>` });
const spielzeit = (el, t) => { const s = (84 + t) % 201; txt(el, '.zt', uhrzeit(s)); const b = el.querySelector('.zb'); if (b) b.style.width = s / 2.01 + '%'; };
const gross = () => ({ k: 'gross', s: N ? [364, 300] : [680, 268], r: 40, h: `<div style="position:absolute;inset:0;background:radial-gradient(70% 120% at 12% 20%,#7A2B12,transparent),radial-gradient(70% 130% at 90% 90%,#5B1E6B,transparent),#160A12"></div><div style="position:relative;display:flex;${N ? 'flex-direction:column;gap:14px;padding:20px 22px' : 'gap:30px;padding:28px 32px;align-items:center'};height:100%">
<div style="${N ? 'display:flex;gap:12px;align-items:center' : 'width:150px'}">${cover(N ? 56 : 150, '', N ? 13 : 20)}<div style="margin-top:${N ? 0 : 12}px"><div style="font-size:14.500px;font-weight:600;white-space:nowrap">Dein Lieblingslied</div><div style="color:rgba(255,255,255,.62)">Beispielband</div></div></div>
<div class="f" style="font-size:${N ? 19 : 25}px;font-weight:700;letter-spacing:-.02em;line-height:1.2;display:grid;gap:${N ? 10 : 11}px;align-content:center">${TEXT.map(z => `<div class="zeile">${z}</div>`).join('')}</div></div>`,
  live: (el, t) => { const a = Math.min(3, Math.floor(t / 1.35)); el.querySelectorAll('.zeile').forEach((z, i) => { z.style.opacity = i === a ? 1 : .34; z.style.transform = i === a ? 'scale(1)' : 'scale(.955)'; }); } });
const ruhe = () => ({ k: 'ruhe', s: N ? [270, 306] : [276, 288], r: 46, h: `<div style="position:absolute;inset:0;background:radial-gradient(90% 80% at 50% 25%,#6B2A18,#1A0B14 78%)"></div><div style="position:relative;height:100%;display:grid;justify-items:center;align-content:center;gap:4px;text-align:center"><span style="border-radius:26px;box-shadow:0 14px 26px rgba(0,0,0,.5)">${cover(168, '', 26)}</span><div style="font-size:16px;font-weight:600;margin-top:14px">Dein Lieblingslied</div><div style="color:rgba(255,255,255,.62)">Beispielband</div></div>` });

const bubble = t => `<div class="kachel" style="padding:8px 12px;border-radius:16px 16px 16px 5px;width:max-content;max-width:250px">${t}</div>`;

/* Ringe */
const RI = {
  claude: { c: F.claude, f: .45, x: claude(17), t: 'Claude arbeitet', s: 'Tests laufen · 3:42' },
  timer: { c: F.orange, f: .62, x: ic('uhr', 17, F.orange, 2.4), t: 'Timer', s: 'noch 4:12' },
  fokus: { c: '#7D7AFF', f: .72, x: ic('mond', 16, '#7D7AFF'), t: 'Fokus', s: 'noch 18 min' },
  down: { c: F.blau, f: .85, x: ic('runter', 16, F.blau, 2.6), t: 'Download', s: '85 % · 12 MB/s' },
  lauf: { c: '#FFB340', f: .5, x: ic('zweig', 17, '#FFB340', 2.3), t: 'CI · website', s: '3 von 6 Jobs fertig' },
  termin: { c: F.rot, f: .33, x: ic('kal', 16, F.rot, 2.3), t: 'Teambesprechung', s: 'in 20 Minuten' },
  urlaub: { c: F.pink, f: .8, x: '<b style="font-size:13px">12</b>', t: 'Urlaub', s: 'in 12 Tagen' },
  frei: { c: F.gruen, f: 1, x: ic('haus', 17, F.gruen, 2.3), t: 'Morgen frei', s: 'Tag der Arbeit' },
  spaeter: { c: F.orange, f: 1, x: '<b style="font-size:13px">10</b>', t: 'Paket abholen', s: 'noch 10 Min' },
  musik: { c: F.pink, f: .42, x: ic('noten', 16, F.pink, 2.2), t: 'Dein Lieblingslied', s: 'Beispielband' },
};
const sat = (id, o = {}) => { const r = RI[id], d = Object.assign({ id, seite: 'r', kern: ringSvg(r.c, r.f) + `<span style="position:relative">${r.x}</span>`, t: r.t, s: r.s }, o); d.w = 46 + Math.max(d.t.length * 7.5, d.s.length * 6.4) + 18; return d; };
const satz = (l, o = {}) => l.map(i => sat(i, o));
const unten = (id, i, c, t, s, w) => ({ id, seite: 'u', unten: true, wfest: w, html: `<div class="reihe" style="padding:0 15px 0 9px;gap:9px">${app(i, c, 'k')}<b style="font-weight:600;white-space:nowrap">${t}</b><span class="m f" style="white-space:nowrap;overflow:hidden;text-overflow:ellipsis">${s}</span></div>` });

/* Claude-Büro: Bildstreifen aus der echten Zeichnung der Insel (docs/rundgang/buero): alle Bilder untereinander, 10 pro Sekunde */
const STREIFEN = {};
const streifen = n => { if (!STREIFEN[n]) (STREIFEN[n] = new Image()).src = 'buero/' + n + '.png'; return STREIFEN[n]; };
const buero = (n, o = {}) => {
  const w = N ? o.schmal || 201 : 299, h = o.hoch ? 106 : 62, b = N ? 352 : 598, m = b / w, img = streifen(n + (N ? '-schmal' : ''));
  const kopf = ['haus', 'noten', '', 'kal', 'haken', 'wolke'].map(i => i ? `<span style="color:#7C7C86;display:flex">${ic(i, 12)}</span>` : `<span style="background:rgba(217,119,87,.28);border-radius:9px;padding:3px 7px;display:flex">${claude(11, F.claude)}</span>`).join('');
  return { k: 'bu' + n, s: [b, Math.round((o.gross ? h : 62) * m) + 24], r: N ? 30 : 34,
    h: `<div style="height:24px;display:flex;align-items:center;justify-content:center;gap:10px">${kopf}</div><canvas role="img" aria-label="${o.text}" width="${w}" height="${h}" style="position:static;display:block;width:${b}px;height:${(h * m).toFixed(1)}px;image-rendering:pixelated"></canvas>`,
    live: (el, t, T, sz, ruhig) => { const c = el.querySelector('canvas'), z = Math.round(img.naturalHeight / h); if (!img.complete || !z) return; const i = ruhig ? o.still ?? z - 1 : Math.floor(T * 10) % z; if (c.bild !== i) { c.bild = i; c.getContext('2d').drawImage(img, 0, i * h, w, h, 0, 0, w, h); } } };
};

/* ===== Die Folien ===== */
const L = { // Hintergrundlicht: drei Farben
  start: ['#5B3BD6', '#C4284F', '#0B5FC0'], bedienung: ['#0A5BD0', '#4A3BD6', '#0B7FA8'], musik: ['#B4234F', '#B4561A', '#5A2CB0'], hinweise: ['#A8580C', '#B02A3C', '#3B3AA8'],
  ringe: ['#4744C8', '#8A34B8', '#0B5FC0'], claude: ['#A34A2C', '#7A3560', '#2F3C94'], chat: ['#0F7F45', '#0B7C86', '#1E4FA8'], kal: ['#B02A36', '#A8580C', '#0B66B8'],
  apps: ['#0E7C92', '#0B5FC0', '#2D8A5A'], buero: ['#A34A2C', '#4A3BB0', '#5A2A6B'], feste: ['#3D6FB8', '#5E7FC0', '#1C4A8A'], katzen: ['#B0561A', '#C22E5C', '#6A2CB0'], ende: ['#0F7F45', '#0B7C86', '#0B5FC0'],
};

const FOLIEN = [
  { k: 'start', t: 'Die Geile Insel', tint: F.gelb, l: L.start,
    sub: 'Deine Insel oben am Bildschirmrand: Musik, Hinweise, Werkzeuge und Katzen an einem Ort.',
    sz: [{ d: 15.5, st: () => [
      { at: 0, k: 'punkt', s: [16, 16], h: '', y: 14, puls: 1 },
      { at: .7, ...Z.wort('Hallo', 116), licht: F.gelb },
      { at: 2.7, ...Z.uhr() },
      { at: 4.2, ...Z.musikPille(), sats: satz(['timer']) },
      { at: 7, k: 'c1', s: B(N ? 300 : 330), h: ban(`<span class="app" style="background:rgba(217,119,87,.22)">${claude(24)}</span>`, 'Claude ist fertig', 'nach 4:12', ic('haken', 24, F.claude, 2.6), '#F0A58A'), licht: F.claude, sats: satz(['timer']) },
      { at: 10.2, ...Z.uhr(N ? 150 : 200), sats: satz(N ? ['timer', 'fokus', 'down'] : ['timer', 'fokus', 'down', 'termin']) },
      { at: 14, ...Z.uhr(N ? 150 : 200), sats: [] },
    ], still: 5 }] },

  { k: 'bedienung', t: 'Vier Gesten', sub: 'Mehr brauchst du nicht. Die Insel hier kannst du auch selbst antippen.', tint: F.blau, l: L.bedienung,
    sz: [
      { p: 'Antippen klappt die Insel auf', d: 5.2, st: () => [{ at: 0, ...Z.uhr(), z: [130, 110] }, { at: .5, z: [26, 24] }, { at: 1.25, z: [26, 24, 1] }, { at: 1.42, ...uebersicht(), z: [26, 24] }, { at: 2.2, z: null }], still: 3 },
      { p: 'Halten zeigt alle Funktionen', d: 5.6, st: () => [{ at: 0, ...Z.musikPille(), z: [20, 26] }, { at: .7, z: [20, 26, 1], halte: 1 }, { at: 1.6, k: 'menue', s: N ? [352, 186] : [420, 178], r: 34, z: [20, 26], h: `<div style="padding:${N ? 22 : 24}px">${kacheln([['noten', '#FF375F', 'Player'], ['runter', F.blau, 'Downloads'], ['kopie', '#48A868', 'Kopiert'], ['term', '#3A3A3C', 'Terminal'], ['mond', F.indigo, 'Fokus'], ['kamera', '#2FA8B8', 'Spiegel'], ['ordner', '#4A90E2', 'Ablage'], ['glocke', F.rot, 'Hinweise']])}</div>` }, { at: 2.5, z: null }], still: 2 },
      { p: 'Wischen wechselt die Seite', d: 6, st: () => { const w = N ? 352 : 500, h = N ? 240 : 200; return [{ at: 0, k: 'wisch', s: [w, h], r: 34, z: [90, 90],
        h: `<div class="streifen" style="width:${w * 3}px;height:${h - 18}px"><div style="width:${w}px">${wetterInhalt()}</div><div style="width:${w}px;position:relative">${uebersicht().h}</div><div style="width:${w}px;padding:20px 26px"><b style="font-size:16px">To Do</b><div style="display:grid;gap:8px;margin-top:12px">${['Geschenk für Oma', 'Reifen wechseln', 'Rezept für Sonntag'].map((x, i) => `<div class="kachel" style="padding:${N ? 11 : 9}px 14px;display:flex;gap:10px;align-items:center"><i style="width:14px;height:14px;border-radius:14px;border:2px solid ${i ? '#6E6E73' : F.blau}"></i>${x}</div>`).join('')}</div></div></div><div class="punkte" style="position:absolute;left:0;right:0;bottom:11px"><i></i><i></i><i></i></div>`,
        live: (el, t, u) => { const a = u < 1.3 ? 0 : u < 3.4 ? 1 : 2, s = el.querySelector('.streifen'); if (s.dataset.a != a) { s.dataset.a = a; s.style.transition = 'transform .55s cubic-bezier(.2,.9,.25,1)'; s.style.transform = `translateX(${-a * w}px)`; el.querySelectorAll('.punkte i').forEach((p, i) => p.classList.toggle('an', i === a)); } } },
        { at: .9, z: [90, 90, 1] }, { at: 1.15, z: [-90, 96, 1] }, { at: 1.7, z: [-90, 96] }, { at: 2.4, z: [90, 90] }, { at: 3, z: [90, 90, 1] }, { at: 3.25, z: [-90, 96, 1] }, { at: 3.8, z: null }]; }, still: 0 },
      { p: 'Rechts ziehen verschiebt sie, auch auf den anderen Bildschirm', d: 5.8, st: () => { const x = N ? 100 : 250; return [{ at: 0, ...Z.uhr(), z: [24, 26] }, { at: .7, z: [24, 26, 1] }, { at: 1, x: x, y: N ? 40 : 70, z: [24 + x, 26 + (N ? 40 : 70), 1] }, { at: 2, x: -x, y: N ? 60 : 100, z: [24 - x, 26 + (N ? 60 : 100), 1] }, { at: 3.2, x: 0, y: 0, z: [24, 26, 1] }, { at: 4.1, x: 0, y: 0, z: [24, 26] }, { at: 4.6, z: null }]; }, still: 0 },
    ] },

  { k: 'musik', t: 'Musik', sub: 'Spotify mit Cover, Songtexten im Takt und Warteschlange. Jeder andere Windows-Player geht auch.', tint: F.pink, l: L.musik,
    sz: [
      { p: 'Die Songtext-Zeile läuft mit', d: 5.6, st: () => [{ at: 0, k: 'zeile', s: [N ? 356 : 430, 56], r: 28, h: `<div class="reihe" style="padding:0 18px 0 9px;gap:12px">${cover(38, '', 11)}<div class="f" style="position:relative;height:20px;font-size:${N ? 13 : 14.5}px;font-weight:600;white-space:nowrap">${TEXT.slice(0, 3).map(z => `<div class="zeile" style="position:absolute;left:0;top:0">${z}</div>`).join('')}</div>${eq()}</div>`,
        live: (el, t) => { const a = Math.min(2, Math.floor((t + .2) / 1.9)); el.querySelectorAll('.zeile').forEach((z, i) => { z.style.opacity = i === a ? 1 : 0; z.style.transform = `translateY(${(i - a) * 16}px)`; }); } }], tap: 1 },
      { p: 'Als Nächstes: nächste Titel antippen', d: 5.4, st: () => [{ at: 0, ...player(), live: spielzeit }], tap: 0 },
      { p: 'Großer Player mit Songtext', d: 6, st: () => [{ at: 0, ...gross() }], tap: 1 },
      { p: 'Ruhe-Player, wenn du weg bist', d: 4.6, st: () => [{ at: 0, ...ruhe() }], tap: 1 },
    ] },

  { k: 'hinweise', t: 'Hinweise mit Gefühl', sub: 'Jeder Hinweis bekommt seine eigene Bewegung.', tint: F.orange, l: L.hinweise,
    sz: [
      { p: 'Nachricht mit App-Logo und Lichtring', d: 4.4, st: () => [{ at: 0, ...Z.uhr() }, { at: .45, k: 'n1', s: B(), h: ban(app('chat', F.gruen), 'Mama', 'Bringst du Brot mit?', `<button class="kn" data-tu="szene" data-f="chat" data-z="1">Antworten</button>`), licht: F.gruen }] },
      { p: 'Laden mit Akkufüllung und Blitz', d: 4.6, st: () => [{ at: 0, ...Z.uhr() }, { at: .4, k: 'lade', s: B(N ? 310 : 330), licht: F.gruen, h: `<div class="fuell" style="position:absolute;left:0;top:0;bottom:0;width:0;background:linear-gradient(90deg,rgba(48,209,88,.12),rgba(48,209,88,.42));transition:none"></div><div style="position:relative;height:100%">${ban(app('bolt', F.gruen), 'Lädt', 'voll in 45 min', `<b class="pz z" style="font-size:19px;color:${F.gruen}">72 %</b>`)}</div>`,
        live: (el, t) => { const q = 1 - Math.pow(1 - Math.min(1, t / 1.5), 3); el.querySelector('.fuell').style.width = 72 * q + '%'; txt(el, '.pz', Math.round(72 * q) + ' %'); } }] },
      { p: 'Mehrere Hinweise gleichzeitig', d: 5, st: () => { const a = { k: 'm1', s: B(N ? 300 : 320), h: ban(app('kal', F.rot), 'Teambesprechung', 'in 5 Min · 10:00') }, u1 = unten('u1', 'runter', F.blau, 'Download fertig', 'urlaub.zip', N ? 280 : 300), u2 = unten('u2', 'chat', F.gruen, 'Oma', 'Der Kuchen ist fertig', N ? 280 : 300); return [{ at: 0, ...a, licht: F.rot, sats: [] }, { at: .8, sats: [u1] }, { at: 1.5, sats: [u1, u2] }]; } },
      { p: 'Mond antippen: später noch einmal', neu: 1, d: 6.8, st: () => { const kopf = (r) => ban(app('kal', F.rot), 'Paket abholen', 'heute, 18 Uhr', r); return [
        { at: 0, k: 's1', s: B(), h: kopf(`<button class="rund" data-tu="weiter" aria-label="Schlummern">${ic('mond', 18, '#B9B8FF')}</button>`), z: [150, 100] }, { at: .7, z: [N ? 146 : 160, 36] }, { at: 1.4, z: [N ? 146 : 160, 36, 1] },
        { at: 1.55, k: 's2', s: [N ? 340 : 372, 116], r: 34, z: [N ? 146 : 160, 36], h: `<div style="height:66px">${kopf(`<span class="rund voll" style="--c:${F.indigo}">${ic('mond', 18)}</span>`)}</div><div style="display:flex;gap:8px;padding:0 14px">${['10 Min', '1 Std', 'Morgen'].map(x => `<button class="kn f" style="justify-content:center;height:36px" data-tu="${x === '10 Min' ? 'weiter' : 'ok'}" data-ok="${x === 'Morgen' ? 'Bis morgen' : 'Bis in einer Stunde'}">${x}</button>`).join('')}</div>` },
        { at: 2.4, z: [N ? -106 : -116, 88] }, { at: 3.1, z: [N ? -106 : -116, 88, 1] }, { at: 3.3, z: null, ...Z.uhr(), k: 's3', sats: [sat('spaeter')] }, { at: 4.2, sats: [sat('spaeter', { breit: 1 })] }]; }, still: 3 },
    ] },

  { k: 'licht', t: 'Lichter am Rand', neu: 2.8, sub: 'Fünf Lichter für alles, was ankommt. Welches wann läuft, suchst du selbst aus.', tint: F.blau, l: ['#0B5FC0', '#7A2C9E', '#0B7C86'],
    sz: [['stoss', 'Lichtstoß schießt links und rechts hinaus', F.blau, 'haken', 'Download fertig', 'Urlaubsfotos.zip', 5.4], ['blueten', 'Blütenfest wächst unten heraus', F.pink, 'torte', 'Heute feiert Lena', 'Geburtstag', 6.8], ['wind', 'Windstoß mit Blättern', F.gruen, 'chat', 'Mama', 'Bringst du Brot mit?', 5.6],
      ['stern', 'Sternschnuppe läuft einmal herum', F.gelb, 'glocke', 'Timer abgelaufen', 'Pizza', 5.8], ['welle', 'Wellenschlag mit Wasserringen', F.cyan, 'kal', 'Gleich geht es los', 'Schwimmen um 18 Uhr', 6.6]]
      .map(([k, p, tint, bild, a, b, d]) => ({ p, d, tint, fx: [k], st: () => [{ at: 0, k: 'l' + k, s: B(N ? 300 : 320), h: ban(app(bild, tint), a, b, '') }] })) },

  { k: 'ringe', t: 'Ringe und Rangfolge', neu: 1, sub: 'Läuft mehreres gleichzeitig, bekommt alles seinen Platz.', tint: F.indigo, l: L.ringe,
    sz: [
      { p: 'Bis zu 8 kleine Ringe neben der Insel', d: 6.2, st: () => { const a = ['claude', 'timer', 'fokus', 'down', 'lauf', 'termin', 'urlaub', 'frei'], m = N ? 6 : 8, u = Z.uhr(N ? 96 : 200); if (N) u.h = `<div class="reihe" style="justify-content:center"><b class="z" style="font-size:14px">20:15</b></div>`;
        return [{ at: 0, ...u, sats: satz(a.slice(0, 1)) }, { at: .5, sats: satz(a.slice(0, 2)) }, { at: .9, sats: satz(a.slice(0, 3)) }, ...(N ? [] : [{ at: 1.3, sats: satz(a.slice(0, 4)) }]), { at: 2.3, sats: a.slice(0, m).map((i, j) => sat(i, { seite: j % 2 ? 'l' : 'r' })) }]; } },
      { p: 'Drüberfahren zeigt mehr, Antippen holt es nach vorn', d: 6.4, st: () => { const l = N ? ['claude', 'urlaub'] : ['claude', 'urlaub', 'timer'], u = Z.uhr(N ? 100 : 200); if (N) u.h = `<div class="reihe" style="justify-content:center"><b class="z" style="font-size:14px">20:15</b></div>`; const w = u.s[0] / 2 + 30, mit = b => l.map(i => sat(i, { breit: i === b })); return [{ at: 0, ...u, sats: mit(), z: [w + 30, 110] }, { at: .7, sats: mit('claude'), z: [w, 26] }, { at: 2.6, sats: mit('urlaub'), z: [w + 52, 26] }, { at: 4.6, sats: mit(), z: null }]; }, still: 1 },
      { p: 'Hinweise gehen im passenden Ring auf', d: 6.4, st: () => { const u = Z.uhr(N ? 100 : 200); if (N) u.h = `<div class="reihe" style="justify-content:center"><b class="z" style="font-size:14px">20:15</b></div>`; const r = N ? ['claude', 'timer'] : ['claude', 'timer', 'fokus'], fertig = { t: 'Claude ist fertig', s: 'nach 4:12', tc: '#F0A58A', kern: ringSvg(F.claude, 1) + `<span style="position:relative">${claude(17)}</span>`, breit: 1 }, ab = { t: 'Timer abgelaufen', s: '20:15', tc: F.orange, kern: ringSvg(F.orange, 1) + `<span class="schwing" style="position:relative">${ic('glocke', 17, F.orange, 2.3)}</span>`, breit: 1 };
        return [{ at: 0, ...u, sats: satz(r) }, { at: .6, sats: r.map(i => i === 'claude' ? sat(i, fertig) : sat(i)), licht: F.claude, lichtAn: 'claude' }, { at: 3.1, sats: r.filter(i => i !== 'claude').map(i => i === 'timer' ? sat(i, ab) : sat(i)), licht: F.orange, lichtAn: 'timer' }, { at: 5.6, sats: r.filter(i => i !== 'claude').map(i => sat(i)) }]; }, still: 1 },
      { p: 'Rangfolge, Seite und Stil stellst du in den Einstellungen ein', d: 5.4, st: () => { const a = [['claude', 'Claude'], ['timer', 'Timer'], ['fokus', 'Fokus'], ['lauf', 'GitHub']], h = 40, w = N ? 210 : 300; const pg = { k: 'rang', s: [w, h * 4 + 28], r: 30, h: `<div style="position:absolute;inset:14px 14px">${a.map(([i, t], j) => `<div class="rz" data-j="${j}" style="position:absolute;left:0;right:0;height:${h - 5}px;transition:transform .5s cubic-bezier(.2,.9,.25,1),background .3s;border-radius:11px;background:#1C1C1E;display:flex;align-items:center;gap:10px;padding:0 12px;font-weight:600"><i style="width:10px;height:10px;border-radius:10px;background:${RI[i].c}"></i><span class="f">${t}</span><span class="m" style="display:flex;gap:7px"><svg width="12" height="12" viewBox="0 0 12 12" fill="none" stroke="${j === 2 ? '#fff' : 'currentColor'}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M2 8l4-4 4 4"/></svg><svg width="12" height="12" viewBox="0 0 12 12" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M2 4l4 4 4-4"/></svg></span></div>`).join('')}</div>`,
        live: (el, t, u) => { const o = u < 1.6 ? [0, 1, 2, 3] : [1, 2, 0, 3]; el.querySelectorAll('.rz').forEach((z, j) => { z.style.transform = `translateY(${o[j] * h}px)` + (j === 2 && u > 1 && u < 2.1 ? ' scale(1.03)' : ''); z.style.background = j === 2 && u > 1 && u < 2.1 ? '#3A3A3C' : '#1C1C1E'; }); } };
        const l = N ? ['claude', 'timer', 'fokus'] : ['claude', 'timer', 'fokus', 'lauf'], m = N ? ['fokus', 'claude', 'timer'] : ['fokus', 'claude', 'timer', 'lauf']; const so = x => N ? x.map(i => sat(i, { seite: x.indexOf(i) === 1 ? 'l' : 'r' })).filter((s, j) => j < 2) : satz(x); return [{ at: 0, ...pg, sats: so(l) }, { at: 1.65, sats: so(m) }]; } },
    ] },

  { k: 'claude', t: 'Claude Code', sub: 'Sieh, woran Claude gerade arbeitet und wann es dich braucht.', tint: F.claude, l: L.claude,
    sz: [
      { p: 'Laufzeit und aktuelles Werkzeug', d: 5, st: () => [{ at: 0, k: 'ca', s: B(N ? 330 : 360), r: 33, h: ban(`<span style="position:relative;width:44px;height:44px;display:grid;place-items:center;flex:none">${ringSvg(F.claude, .3, 44, 18)}${claude(20, F.claude, 'pochen')}</span>`, 'Claude arbeitet', '<span class="wz">Liest Dateien</span>', `<b class="zt z" style="font-size:16px;font-weight:600">3:42</b>`),
        live: (el, t) => { txt(el, '.zt', uhrzeit(222 + t)); txt(el, '.wz', ['Liest Dateien', 'Ändert den Code', 'Startet die Tests'][Math.min(2, Math.floor(t / 1.6))]); setBogen(el, .3 + t * .1); } }] },
      { p: 'Sagt Bescheid, wenn es dich braucht', d: 4.8, st: () => [{ at: 0, ...Z.claudePille() }, { at: .5, k: 'cf', s: B(N ? 320 : 372), r: 33, licht: F.gelb, h: ban(`<span class="app" style="background:rgba(255,214,10,.18)">${claude(24, F.gelb)}</span>`, 'Claude wartet auf dich', 'Braucht deine Erlaubnis', `<b style="color:${F.gelb};font-size:20px;padding-right:6px">!</b>`, F.gelb) }] },
      { p: '„Fertig“-Meldung mit Lichteffekt', d: 4.4, st: () => [{ at: 0, ...Z.claudePille() }, { at: .5, k: 'c1', s: B(N ? 300 : 330), h: ban(`<span class="app" style="background:rgba(217,119,87,.22)">${claude(24)}</span>`, 'Claude ist fertig', 'nach 4:12', ic('haken', 24, F.claude, 2.6), '#F0A58A'), licht: F.claude }] },
      { p: 'Nutzungs-Limits im Blick', d: 5, st: () => [{ at: 0, k: 'cl', s: [N ? 340 : 400, 142], r: 36, h: `<div style="display:grid;grid-template-columns:1fr 1fr;height:100%;align-items:center;padding:0 ${N ? 14 : 24}px">${[['5 Stunden', 42, 'frei um 22:00'], ['Woche', 18, 'frei Mo 09:00']].map(([t, p, s]) => `<div style="display:flex;align-items:center;gap:${N ? 9 : 12}px"><span style="position:relative;width:${N ? 62 : 74}px;height:${N ? 62 : 74}px;display:grid;place-items:center;flex:none">${ringSvg(F.claude, p / 100, N ? 62 : 74, N ? 27 : 32, N ? 5 : 6)}<b class="z" style="font-size:${N ? 14 : 16}px">${p} %</b></span><div><b>${t}</b><div class="m" style="font-size:11.500px;margin-top:2px;white-space:nowrap">${s}</div></div></div>`).join('')}</div>`,
        live: (el, t) => { const q = 1 - Math.pow(1 - Math.min(1, t / 1.1), 3); setBogen(el, .42 * q, 0); setBogen(el, .18 * q, 1); } }] },
    ] },

  { k: 'buero', t: 'Dein Claude-Büro', neu: 1, sub: 'Jeder Chat ist ein Mitarbeiter, Subagents arbeiten beim Boss. Mit der Maus liest du, was jeder gerade macht.', tint: F.claude, l: L.buero,
    sz: [
      { p: 'Alle Chats auf einen Blick', d: 7, st: () => [{ at: 0, ...buero('arbeit', { schmal: 205, text: 'Pixel-Büro: Neue Mitarbeiter kommen herein und setzen sich an den Schreibtisch' }) }] },
      { p: 'Wer eine Erlaubnis braucht, kommt nach vorne', d: 8, st: () => [{ at: 0, ...buero('frage', { schmal: 205, still: 42, text: 'Eine Figur fragt: Darf ich die Tests starten?' }) }, { at: 2.2, licht: F.gelb }] },
      { p: 'Wer fertig ist, stellt sich an und präsentiert', d: 10, st: () => { const o = { hoch: 1, text: 'Eine Figur stellt sich an und zeigt ihr Ergebnis auf einer Karte' }; return [{ at: 0, ...buero('fertig', o) }, { at: N ? 3.3 : 4.5, ...buero('fertig', { ...o, gross: 1 }) }]; } },
      { p: 'An Weihnachten mit Baum und Mützen', d: 7, tint: F.rot, l: ['#8E1F2C', '#0F6B3C', '#5A2A12'], fx: ['schnee'], st: () => [{ at: 0, ...buero('weihnachten', { text: 'Das Büro mit Weihnachtsbaum, Lichterketten und Nikolausmützen' }), katzen: N ? [] : [{ r: 'getigert', z: 'niko' }, { r: 'weiss', z: 'niko' }] }] },
      { p: 'An Silvester mit Feuerwerk im Fenster', d: 7, tint: F.gelb, l: ['#231A5C', '#4A1A4A', '#0A2450'], st: () => [{ at: 0, fx: [], ...buero('silvester', { text: 'Das Büro mit Wimpeln und Partyhüten, um Mitternacht Raketen im Fenster' }) }, { at: 2, fx: ['feuer'], licht: F.gelb }] },
    ] },

  { k: 'chat', t: 'Nachrichten und Anrufe', sub: 'Windows-Mitteilungen mit App-Logo. Antworten und annehmen geht direkt in der Insel.', tint: F.gruen, l: L.chat,
    sz: [
      { p: 'WhatsApp, Teams, Discord, Telegram …', d: 4.6, st: () => [{ at: 0, k: 'n1', s: B(), h: ban(app('chat', F.gruen), 'Mama', 'Bringst du Brot mit?', `<button class="kn" data-tu="szene" data-z="1">Antworten</button>`), licht: F.gruen }, { at: 2, k: 'n2', s: B(), h: ban(app('chat', F.indigo), 'Spielerunde', 'Wer ist heute Abend dabei?', `<button class="kn" data-tu="szene" data-z="1">Antworten</button>`), licht: F.indigo }] },
      { p: 'Antwort direkt in der Insel tippen', d: 5.8, st: () => [{ at: 0, k: 'an', s: [N ? 340 : 380, N ? 168 : 164], r: 36, h: `<div style="padding:18px 18px 16px;display:flex;flex-direction:column;height:100%;gap:9px"><div style="display:flex;align-items:center;gap:9px">${app('chat', F.gruen, 'k')}<b>Mama</b></div>${bubble('Bringst du Brot mit?')}<div style="flex:1"></div><div style="display:flex;gap:8px;align-items:center"><div class="f" style="height:38px;border-radius:99px;background:#1C1C1E;padding:0 15px;display:flex;align-items:center"><span class="ein"></span><i class="blink" style="width:2px;height:17px;background:${F.gruen};margin-left:1px"></i></div><button class="rund voll" style="--c:${F.gruen}" data-tu="ok" data-ok="Gesendet an Mama" aria-label="Senden">${ic('haken', 19, '', 2.8)}</button></div></div>`,
        live: (el, t) => txt(el, '.ein', 'Klar, bin gleich da!'.slice(0, Math.max(0, Math.floor((t - .5) * 11)))) }, { at: 3.7, k: 'gesendet', s: [N ? 206 : 216, 44], h: `<div class="reihe pille" style="justify-content:center">${ic('haken', 18, F.gruen, 3)}<b style="white-space:nowrap">Gesendet an Mama</b></div>`, licht: F.gruen }], still: 0 },
      { p: 'Anrufe annehmen oder ablehnen', d: 5.6, st: () => [{ at: 0, k: 'ruf', s: [N ? 340 : 372, 74], h: ban(`<span class="app schwing" style="--c:${F.gruen};border-radius:50%;width:46px;height:46px">${ic('tel', 24)}</span>`, 'Oma', 'ruft an …', `<button class="rund voll" style="--c:${F.rot};width:42px;height:42px" data-tu="ok" data-ok="Abgelehnt" aria-label="Ablehnen">${ic('kreuz', 20, '', 2.8)}</button><button class="rund voll" style="--c:${F.gruen};width:42px;height:42px" data-tu="ok" data-ok="Angenommen" aria-label="Annehmen">${ic('haken', 21, '', 2.8)}</button>`), licht: F.gruen }, { at: 3.2, k: 'ge', s: [N ? 176 : 186, 44], h: `<div class="reihe pille" style="justify-content:center">${ic('tel', 18, F.gruen)}<b>Angenommen</b></div>`, licht: F.gruen }], still: 0 },
      { p: 'Discord und Teams: mit einem Tipp stumm', d: 5.4, st: () => [{ at: 0, k: 'voice', s: [N ? 346 : 400, 74], h: `<div class="reihe" style="padding:0 16px;gap:${N ? 9 : 12}px">${[['F', '#FF9F0A'], ['O', '#64D2FF'], ['D', '#BF5AF2']].map(([b, c]) => `<span class="ava" style="width:38px;height:38px;border-radius:50%;background:${c};color:#111;font-weight:700;font-size:15px;display:grid;place-items:center;transition:box-shadow .2s;flex:none">${b}</span>`).join('')}<div class="f" style="white-space:nowrap"><b>Sprachkanal</b><div class="wer m" style="font-size:12px"></div></div><button class="rund mi" data-tu="stumm" aria-label="Stummschalten">${ic('mikro', 19)}</button></div>`,
        live: (el, t, u, sc) => { const s = Math.floor(t / 1.1) % 3, aus = sc.stumm ?? t > 2.6; el.querySelectorAll('.ava').forEach((a, i) => a.classList.toggle('spricht', i === s && !(i === 2 && aus))); txt(el, '.wer', aus ? 'Du bist stumm' : ['Fuchs spricht', 'Otter spricht', 'Du sprichst'][s]); const m = el.querySelector('.mi'); if (m.dataset.a !== String(aus)) { m.dataset.a = aus; m.innerHTML = ic(aus ? 'mikroaus' : 'mikro', 19); m.style.background = aus ? F.rot : ''; } } }] },
    ] },

  { k: 'kal', t: 'Kalender und Wetter', sub: 'Was heute ansteht, wie das Wetter wird und wann du frei hast.', tint: F.rot, l: L.kal,
    sz: [
      { p: 'Termine mit Erinnerung und „Beitreten“', d: 6, st: () => [{ at: 0, k: 'm1', s: B(N ? 300 : 320), h: ban(app('kal', F.rot), 'Teambesprechung', 'in 5 Min · 10:00'), licht: F.rot }, { at: 1.9, k: 'tage', s: [N ? 344 : 420, 176], r: 34, h: `<div style="padding:18px 20px;display:grid;gap:7px"><b style="font-size:15px;margin-bottom:3px">Heute</b>${[['10:00', 'Teambesprechung', 1], ['13:30', 'Zahnarzt', 0], ['18:00', 'Paket abholen', 0]].map(([z, w, b]) => `<div class="kachel" style="display:flex;gap:10px;padding:0 ${b ? 5 : 12}px 0 12px;height:36px;align-items:center;font-size:13px;border-radius:11px"><i style="width:4px;height:18px;border-radius:4px;background:${b ? F.rot : F.blau}"></i><b class="z" style="width:42px">${z}</b><span class="f" style="white-space:nowrap">${w}</span>${b ? `<button class="kn voll" style="--c:${F.gruen};height:28px" data-tu="ok" data-ok="Öffnet die Besprechung">Beitreten</button>` : ''}</div>`).join('')}</div>` }], still: 1 },
      { p: 'Wetter für die ganze Woche', d: 5, tint: F.cyan, st: () => [{ at: 0, ...wetter() }] },
      { p: 'Weltuhr für bis zu 6 Städte', d: 5, st: () => [{ at: 0, k: 'welt', s: N ? [350, 134] : [470, 150], r: 36, h: `<div style="display:grid;grid-template-columns:repeat(4,1fr);height:100%;align-items:center;padding:0 ${N ? 10 : 18}px">${[['Berlin', 20], ['New York', 14], ['Tokio', 3], ['Sydney', 5]].map(([o, h]) => { const tag = h > 6 && h < 19, a = (h % 12 + .25) * 30, s = N ? 58 : 70; return `<div style="display:grid;justify-items:center;gap:4px;font-size:12px"><svg width="${s}" height="${s}" viewBox="-35 -35 70 70"><circle r="33" fill="${tag ? '#F2F2F7' : '#1C1C1E'}"/>${[0, 1, 2, 3].map(i => `<path d="M0-29V-25" stroke="${tag ? '#8E8E93' : '#5A5A5F'}" stroke-width="2.500" stroke-linecap="round" transform="rotate(${i * 90})"/>`).join('')}<g stroke="${tag ? '#111' : '#fff'}" stroke-linecap="round"><path d="M0 0V-15" stroke-width="4" transform="rotate(${a})"/><path d="M0 0V-23" stroke-width="3" transform="rotate(90)"/></g><path class="sek" d="M0 5V-25" stroke="${F.orange}" stroke-width="1.500"/><circle r="2.500" fill="${F.orange}"/></svg><b style="margin-top:3px">${o}</b></div>`; }).join('')}</div>`, live: (el, t) => el.querySelectorAll('.sek').forEach(s => s.setAttribute('transform', `rotate(${(120 + t * 6) % 360})`)) }] },
      { p: '„Morgen frei“ für dein Bundesland', neu: 1, d: 5.4, tint: F.gruen, st: () => [{ at: 0, k: 'mf', s: [N ? 210 : 220, 44], h: `<div class="reihe pille" style="justify-content:center">${ic('haus', 19, F.gruen)}<b>Morgen frei</b></div>`, licht: F.gruen }, { at: 1.7, k: 'fl', s: [N ? 344 : 400, 172], r: 34, h: `<div style="padding:18px 20px;display:grid;gap:7px"><b style="font-size:15px;margin-bottom:3px">Freie Tage</b>${[[F.gruen, 'Tag der Arbeit', '', 'Fr 01.05. · morgen'], [F.gruen, 'Christi Himmelfahrt', '', 'Do 14.05. · in 14 Tagen'], [F.orange, 'Brückentag möglich', '4 Tage frei', 'Fr 15.05.']].map(([c, a, b, d]) => `<div class="kachel" style="display:flex;gap:9px;padding:8px 12px;align-items:center;font-size:12.500px;border-radius:10px;white-space:nowrap"><i style="width:8px;height:8px;border-radius:8px;flex:none;background:${c}"></i><span class="f"><b>${a}</b>${b && !N ? ` <span class="m">${b}</span>` : ''}</span><span class="m z" style="font-size:11.500px">${N ? d.replace(' · in 14 Tagen', '') : d}</span></div>`).join('')}</div>` }] },
    ] },

  { k: 'apps', t: 'Apps und Werkzeuge', sub: 'Kleine Helfer für jeden Tag, alle an einem Ort.', tint: F.cyan, l: L.apps,
    sz: [
      { p: 'Startseite mit deinen wichtigsten Knöpfen', d: 4.6, st: () => [{ at: 0, ...uebersicht() }] },
      { p: 'KI-Chat: fragen, rechnen, Text erkennen', d: 5.4, tint: F.lila, st: () => [{ at: 0, k: 'ki', s: [N ? 344 : 420, 150], r: 36, h: `<div style="padding:18px 20px;display:flex;flex-direction:column;gap:10px"><div style="align-self:flex-end;background:${F.lila};border-radius:16px 16px 5px 16px;padding:8px 13px;font-weight:600">Was sind 18 % von 240 €?</div><div style="display:flex;gap:10px;align-items:flex-start"><span style="margin-top:7px">${ic('funke', 20, F.lila)}</span><div class="kachel" style="padding:9px 13px;border-radius:16px 16px 16px 5px;min-width:60px;min-height:52px;width:${N ? 262 : 300}px"><span class="aw"></span></div></div></div>`, live: (el, t) => txt(el, '.aw', '43,20 €. Mit den 240 € zusammen sind das 283,20 €.'.slice(0, Math.max(0, Math.floor((t - .7) * 26)))) }] },
      { p: 'GitHub-Lauf als Pille mit Ring', d: 5.4, tint: F.orange, st: () => [{ at: 0, k: 'ci', s: B(N ? 320 : 340), h: ban(`<span style="position:relative;width:44px;height:44px;display:grid;place-items:center;flex:none">${ringSvg('#FFB340', .3, 44, 18)}${ic('zweig', 19, '#FFB340', 2.2)}</span>`, 'CI · website', '<span class="wz">2 von 6 Jobs fertig</span>', `<b class="zt z m">1:20</b>`), live: (el, t) => { setBogen(el, .3 + t * .22); txt(el, '.zt', uhrzeit(80 + t)); txt(el, '.wz', `${Math.min(6, 2 + Math.floor(t * 1.5))} von 6 Jobs fertig`); } }, { at: 3.1, k: 'cig', s: B(N ? 320 : 340), h: ban(app('haken', F.gruen), 'CI grün · website', 'CI · main · Neue Startseite'), licht: F.gruen }] },
      { p: 'CPU, Speicher, GPU und Netzwerk', d: 5, st: () => [{ at: 0, k: 'sys', s: N ? [344, 186] : [500, 132], r: 34, h: `<div style="display:grid;grid-template-columns:repeat(${N ? 2 : 4},1fr);gap:9px;height:100%;padding:16px">${[['CPU', '23 %', F.cyan, 3], ['Speicher', '61 %', F.lila, 5], ['GPU', '12 %', F.gruen, 8], ['Netzwerk', '48 MB/s', F.orange, 13]].map(([t, v, c, q]) => { const p = [...Array(13)].map((_, i) => `${i * 8.4} ${(22 - 9 * Math.sin(i * .9 + q) - 5 * Math.sin(i * 2.3 + q * 2) - 4).toFixed(1)}`).join('L'); return `<div class="kachel" style="padding:9px 12px 0;overflow:hidden;position:relative"><div class="m" style="font-size:11.500px">${t}</div><b class="z" style="font-size:16px">${v}</b><svg viewBox="0 0 100 34" preserveAspectRatio="none" style="position:absolute;left:0;right:0;bottom:0;width:100%;height:${N ? 28 : 42}px"><path d="M${p}L100 34L0 34Z" fill="${c}" opacity=".2"/><path d="M${p}" fill="none" stroke="${c}" stroke-width="2" vector-effect="non-scaling-stroke"/></svg></div>`; }).join('')}</div>` }] },
    ] },

  { k: 'feste', t: 'Jahreszeiten und Feste', neu: 1, sub: 'Die Insel feiert mit. Christliche, muslimische und jüdische Feiertage wählst du einzeln aus.', tint: F.cyan, l: L.feste,
    sz: [
      { p: 'Winter mit Schneedecke', d: 5.6, fx: ['schnee'], st: () => [{ at: 0, k: 'schnee', s: [N ? 180 : 230, 44], h: `<div class="reihe pille">${ic('flocke', 18, F.cyan)}<b class="f z">−2°</b><span class="m">Schnee</span></div>` }] },
      { p: 'Weihnachten mit Lichterkette', d: 5.6, tint: F.rot, l: ['#8E1F2C', '#0F6B3C', '#5A2A12'], fx: ['lichter'], katzen: [{ r: 'getigert', z: 'niko' }, { r: 'weiss', z: 'niko' }], st: () => [{ at: 0, k: 'xmas', s: [N ? 214 : 250, 44], h: `<div class="reihe pille" style="justify-content:center">${ic('geschenk', 19, F.gruen)}<b>Frohe Weihnachten</b></div>` }] },
      { p: 'Silvester mit Feuerwerk', d: 8.6, tint: F.gelb, l: ['#231A5C', '#4A1A4A', '#0A2450'], st: () => [{ at: 0, k: 'cd', s: [N ? 200 : 220, 44], fx: [], h: `<div class="reihe pille"><b class="f">Noch</b><b class="zahl z" style="font-size:20px;color:${F.gelb}">3</b></div>`, live: (el, t) => txt(el, '.zahl', String(Math.max(1, 3 - Math.floor(t)))) }, { at: 3, k: 'neu', s: B(N ? 300 : 320), fx: ['feuer'], h: `<div class="reihe" style="justify-content:center"><b style="font-size:19px;letter-spacing:-.01em;background:linear-gradient(90deg,#FFD60A,#FF9F0A,#FF6482,#BF5AF2);-webkit-background-clip:text;background-clip:text;color:transparent">Frohes neues Jahr!</b></div>`, licht: F.gelb }] },
      { p: 'Halloween mit Fledermäusen', d: 5.6, tint: F.orange, l: ['#7A3A00', '#4B1670', '#1E1030'], fx: ['fleder'], katzen: [{ r: 'schwarz', z: 'hexe', c: F.orange }, { r: 'smoking', z: 'hexe', c: F.lila }], st: () => [{ at: 0, k: 'hall', s: [N ? 200 : 230, 44], h: `<div class="reihe pille" style="justify-content:center">${ic('kuerbis', 24)}<b style="color:#FFB340">Buh!</b></div>` }] },
      { p: 'Geburtstage mit Ballons', d: 5.8, tint: F.pink, l: ['#A8285A', '#6A2CB0', '#0B6FA8'], fx: ['party'], katzen: [{ r: 'glueck', z: 'party', c: F.lila }, { r: 'siam', z: 'party', c: F.cyan }], st: () => [{ at: 0, k: 'geb', s: B(N ? 306 : 330), h: ban(app('torte', '#FF375F'), 'Alles Gute zum Geburtstag!', 'Hab einen schönen Tag', ''), licht: F.pink }] },
    ] },

  { k: 'katzen', t: 'Und dann … die Katzen', sub: 'Sie sitzen neben der Insel, schlafen ein, spielen und wippen zur Musik. Tipp eine an.', tint: F.gelb, l: L.katzen,
    sz: [
      { p: 'Fell, Augen, Muster oder ein eigenes Foto', d: 7, auftritt: 1, st: () => [{ at: 0, dunkel: 1, k: 'punkt', s: [16, 16], h: '', y: 14, puls: 1, katzen: [] }, { at: 1.5, dunkel: 0, ...Z.wort('Miau!', N ? 110 : 130), licht: F.gelb, fx: ['konfetti'], katzen: ['smoking', 'getigert', 'siam', 'glueck'].map(r => ({ r })) }] },
      { p: 'Kostüme von Krone bis Kopfhörer', d: 5.4, st: () => [{ at: 0, ...Z.wort('Miau!', N ? 110 : 130), katzen: [{ r: 'smoking', z: 'party', c: F.lila }, { r: 'getigert', z: 'krone' }, { r: 'siam', z: 'schleife', c: '#FF375F' }, { r: 'glueck', z: 'brille', c: F.cyan }] }] },
      { p: 'Wippen im Takt der Musik', d: 6, takt: 1, st: () => [{ at: 0, ...Z.musikPille(), katzen: ['smoking', 'getigert', 'siam', 'glueck'].map((r, i) => ({ r, z: 'kopfhoerer', c: [F.rot, F.gelb, F.cyan, F.gruen][i] })) }] },
    ] },

  { k: 'ende', t: 'Los geht’s', sub: 'Laden, starten, fertig. Die Einführung findest du später in den Einstellungen unter Allgemein.', tint: F.gruen, l: L.ende,
    ziel: 1, sz: [{ d: 9, st: () => [{ at: 0, k: 'los', s: [N ? 196 : 210, 44], h: `<div class="reihe pille" style="justify-content:center">${ic('haken', 19, F.gruen, 3)}<b>Bereit für dich</b></div>`, licht: F.gruen }, { at: 3.4, ...Z.uhr(N ? 150 : 200), sats: satz(['timer', 'fokus', 'down']), katzen: N ? [] : [{ r: 'getigert', z: 'krone' }] }] }] },
];

/* Die Bildstreifen fürs Büro erst holen, wenn die Seite steht */
addEventListener('load', () => setTimeout(() => FOLIEN.find(f => f.k === 'buero').sz.forEach(z => z.st()), 900));
