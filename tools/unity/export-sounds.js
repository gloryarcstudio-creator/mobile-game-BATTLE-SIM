#!/usr/bin/env node
// Exports the prototype's sounds (SFX.LIB) and its two tunes (SONG) as numbers into
// unity/Assets/BattleSim/Resources/BattleSim/sounds.json; Core/Synth.cs turns the numbers into waves.
// Usage: node tools/unity/export-sounds.js <prototype index.html> <source version, e.g. v367>
// A tone is ["sine", from Hz, to Hz, seconds, peak, delay]; a noise is ["lowpass", from Hz, q, seconds, peak, to Hz].
const fs = require('fs'), path = require('path');
const [html, version] = process.argv.slice(2);
if(!html || !version){ console.error('usage: export-sounds.js <index.html> <version>'); process.exit(1); }
const src = fs.readFileSync(html, 'utf8');
const cut = (from, to) => { const a = src.indexOf(from); if(a < 0) throw Error('no ' + from); const b = src.indexOf(to, a); if(b < 0) throw Error('no end of ' + from); return src.slice(a + from.length, b); };
const lib = '{' + cut('  const LIB = {', '\n  };\n') + '\n}', song = '{' + cut('  const SONG = {', '\n  };\n') + '\n}';
const windOn = +/WIND_ON = ([\d.]+)/.exec(src)[1], mus = +/const MUS = ([\d.]+)/.exec(src)[1];
let calls = [], rolls = 0;
const round = v => +(+v).toFixed(4);
const tone = (type, f0, f1, dur, peak, delay) => calls.push([type, round(f0), round(f1), dur, round(peak), round(delay || 0)]);
const nz = (type, f0, q, dur, peak, f1) => calls.push([type, round(f0), q, dur, round(peak), round(f1 || f0)]);
const LIB = new Function('tone', 'nz', 'R', 'WIND_ON', `return ${lib};`)(tone, nz, () => (rolls++, 1), windOn);
const sounds = {}, fixed = [];
for(const name in LIB){
  if(name === 'gust') continue; // built by hand in the prototype, with straight ramps: Core/Synth.cs has it by hand too
  calls = []; rolls = 0; LIB[name]();
  sounds[name] = calls; if(!rolls) fixed.push(name); // `fixed` sounds always play at the same pitch
}
const SONG = new Function(`return ${song};`)();
for(const k in SONG) SONG[k].phrases = SONG[k].phrases.map(p => p || SONG[k].phrases[0]);
const out = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim', 'Resources', 'BattleSim', 'sounds.json');
const lines = Object.entries(sounds).map(([k, v]) => JSON.stringify(k) + ':' + JSON.stringify(v)).join(',\n');
fs.writeFileSync(out, `{"source":${JSON.stringify(version)},"gustSeconds":${windOn},"musicLevel":${mus},"fixed":${JSON.stringify(fixed)},\n"sounds":{\n${lines}\n},\n"songs":${JSON.stringify(SONG)}}\n`);
console.log(`exported ${Object.keys(sounds).length} sounds (+ gust), ${fixed.length} of fixed pitch, ${Object.keys(SONG).length} tunes from ${version}`);
