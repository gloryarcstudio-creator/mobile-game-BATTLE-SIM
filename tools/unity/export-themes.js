#!/usr/bin/env node
// Exports the prototype's looks (THEMES: sky, grass, cliffs, water, leaves, rocks) into unity/Assets/BattleSim/Resources/BattleSim/themes.json.
// Usage: node tools/unity/export-themes.js <prototype index.html> <local three.min.js r128> <source version, e.g. v367>
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [html, three, version] = process.argv.slice(2);
if(!html || !three || !version){ console.error('usage: export-themes.js <index.html> <three.min.js> <version>'); process.exit(1); }
(async () => {
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  const themes = await p.evaluate(() => { const T = __game.THEMES, o = {};
    const hx = v => typeof v === 'number' ? '#' + v.toString(16).padStart(6, '0') : v;
    for(const k in T){ const t = T[k]; o[k] = {skyTop: hx(t.skyTop), skyBot: hx(t.skyBot), grass: hx(t.grass), grass2: hx(t.grass2), cliff: hx(t.cliff), water: hx(t.water), rock: hx(t.rock), trunk: hx(t.trunk), leaves: (t.leaves || []).map(hx)}; }
    return o; });
  await b.close();
  // the made-up worlds do not stand on a lawn here: card, sugar, custard, stone (see Scenery.Floors.cs)
  const OWN = {candy:['#fcd2e2', '#f6bcd4'], jelly:['#f0dc78', '#e6cc62'], crystal:['#b7b2d8', '#a49ccb'], paper:['#d9bd92', '#cfb083'], clockwork:['#c4b29a', '#b3a086'], junk:['#b29a66', '#a38956'], fae:['#72cdb0', '#5fbd9f']}; for(const k in OWN) if(themes[k]) [themes[k].grass, themes[k].grass2] = OWN[k];
  const out = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim', 'Resources', 'BattleSim', 'themes.json');
  fs.writeFileSync(out, JSON.stringify({source: version, themes}) + '\n');
  console.log(`exported ${Object.keys(themes).length} looks from ${version}`);
})();
