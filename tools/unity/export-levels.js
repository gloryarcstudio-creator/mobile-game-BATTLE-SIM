#!/usr/bin/env node
// Exports the prototype's campaign (LEVELS: the levels and the field challenges, the sandbox last) into
// unity/Assets/BattleSim/Resources/BattleSim/levels.json. Each level's enemy() is run on the page, so the file holds the enemy
// army as placed: [type, x, z, hold] (always the red side). Read from the running page.
// Usage: node tools/unity/export-levels.js <prototype index.html> <local three.min.js r128> <source version, e.g. v367>
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [html, three, version] = process.argv.slice(2);
if(!html || !three || !version){ console.error('usage: export-levels.js <index.html> <three.min.js> <version>'); process.exit(1); }
(async () => {
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  const levels = await p.evaluate(() => __game.LEVELS.map(L => {
    const o = {name: L.name, map: L.map, theme: L.theme, budget: L.budget === Infinity ? -1 : L.budget, stars: L.stars || [0, 0], color: L.color, hint: L.hint};
    if(L.unlock) o.unlock = L.unlock;
    if(L.ban) { o.ban = L.ban; o.banNote = L.banNote; }
    if(L.bonus) o.bonus = true;
    if(L.sandbox) o.sandbox = true;
    if(L.maps) o.maps = true;
    o.enemy = L.enemy().map(([t, x, z, m, h]) => { if(m && m !== 1) throw new Error(L.name + ': a boosted enemy'); return [t, +x.toFixed(4), +z.toFixed(4), h ? 1 : 0]; });
    return o;
  }));
  await b.close();
  // one level per line keeps diffs readable
  const out = `{\n "source": ${JSON.stringify(version)},\n "levels": [\n  ${levels.map(l => JSON.stringify(l)).join(',\n  ')}\n ]\n}\n`;
  fs.writeFileSync(path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim', 'Resources', 'BattleSim', 'levels.json'), out);
  console.log(`exported ${levels.length} levels from ${version}`);
})();
