#!/usr/bin/env node
// Exports the prototype's battle fields (MAPS with their Russian names and sandbox themes) into
// unity/Assets/BattleSim/Resources/BattleSim/maps.json, read from the running page (some fields are built by code).
// Usage: node tools/unity/export-maps.js <prototype index.html> <local three.min.js r128> <source version, e.g. v367>
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [html, three, version] = process.argv.slice(2);
if(!html || !three || !version){ console.error('usage: export-maps.js <index.html> <three.min.js> <version>'); process.exit(1); }
(async () => {
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  // the names and sandbox themes are one-line constants inside the page's closure: read them from the source
  const src = fs.readFileSync(html, 'utf8'), one = n => { const a = src.indexOf('const ' + n + ' = '); return src.slice(a, src.indexOf(';', a) + 1); };
  const {MAP_NAMES, SB_MAPS} = require('vm').runInNewContext(one('MAP_NAMES') + one('SB_MAPS') + '({MAP_NAMES, SB_MAPS})', {});
  const raw = await p.evaluate(ids => ids.map(id => JSON.parse(JSON.stringify(__game.MAPS[id], (k, v) => typeof v === 'number' ? +v.toFixed(6) : v))), Object.keys(SB_MAPS));
  const maps = Object.keys(SB_MAPS).map((id, i) => Object.assign({id, name: MAP_NAMES[id], theme: SB_MAPS[id]}, raw[i]));
  await b.close();
  // one field per line keeps diffs readable
  const out = `{\n "source": ${JSON.stringify(version)},\n "maps": [\n  ${maps.map(m => JSON.stringify(m)).join(',\n  ')}\n ]\n}\n`;
  fs.writeFileSync(path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim', 'Resources', 'BattleSim', 'maps.json'), out);
  console.log(`exported ${maps.length} fields from ${version}`);
})();
