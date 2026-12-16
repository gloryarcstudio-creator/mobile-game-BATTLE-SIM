#!/usr/bin/env node
// Writes the prototype's rush waves (Rush.army) and gift offers (Rush.offerFor) for a set of seeds into
// unity/Assets/BattleSim/Tests/EditMode/rush-reference.json, so the C# Rush can be checked wave by wave.
// Usage: node tools/unity/export-rush.js <prototype index.html> <local three.min.js r128> <source version, e.g. v367>
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [html, three, version] = process.argv.slice(2);
if(!html || !three || !version){ console.error('usage: export-rush.js <index.html> <three.min.js> <version>'); process.exit(1); }
(async () => {
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  const seeds = [1, 7, 12345, 2147483647, 2147483648, 3000000000, 4294967295];
  const ref = await p.evaluate(seeds => {
    const R = __game.rush, waves = [];
    for(const seed of seeds) for(let n = 1; n <= 24; n++){
      const w = R.army(n, seed);
      waves.push({seed, n, value: w.value, boost: w.boost, boss: w.boss, fort: !!w.fort, title: w.title, foes: w.foes});
    }
    return {waves, offers: []};
  }, seeds);
  for(const all of [false, true]){ // a new player (level 1 open) and one with every level open: the gifts depend on the cards
    await p.evaluate(all => localStorage.setItem('isl-v2', JSON.stringify({stars: {}, all})), all);
    await p.reload(); await p.waitForFunction(() => window.__game, null, {timeout: 60000});
    ref.offers.push(...await p.evaluate(seeds => { const R = __game.rush, have = R.cards(), o = [];
      for(const seed of seeds) for(let n = 2; n <= 12; n++) for(const kept of [0, 3]) o.push({seed, n, kept, have, offer: R.offerFor(seed, n, kept)});
      return o; }, seeds));
  }
  await b.close();
  const out = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim', 'Tests', 'EditMode', 'rush-reference.json');
  fs.writeFileSync(out, `{\n "source": ${JSON.stringify(version)},\n "waves": [\n  ${ref.waves.map(g => JSON.stringify(g)).join(',\n  ')}\n ],\n "offers": [\n  ${ref.offers.map(g => JSON.stringify(g)).join(',\n  ')}\n ]\n}\n`);
  console.log(`exported ${ref.waves.length} rush waves and ${ref.offers.length} offers from ${version}`);
})();
