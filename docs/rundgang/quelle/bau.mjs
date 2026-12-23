// Baut die Einführung aus den vier Teilen zu einer einzigen Seite zusammen: node docs/rundgang/quelle/bau.mjs
import fs from 'fs';
const hier = f => new URL(f, import.meta.url), lies = f => fs.readFileSync(hier(f), 'utf8').replace(/\r\n/g, '\n').trim();
let seite = lies('rahmen.html');
for (const [marke, datei] of [['/*STIL*/', 'stil.css'], ['/*SZENEN*/', 'szenen.js'], ['/*MOTOR*/', 'motor.js']]) {
  if (seite.split(marke).length !== 2) throw Error(marke + ' muss genau einmal in rahmen.html stehen');
  seite = seite.replace(marke, () => lies(datei));
}
fs.writeFileSync(hier('../index.html'), seite + '\n');
console.log('docs/rundgang/index.html:', seite.length, 'Zeichen');
