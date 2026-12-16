#!/usr/bin/env node
// Exports what the prototype's daily challenge (Daily) is made from into unity/Assets/BattleSim/Resources/BattleSim/daily.json
// (the armies, modifiers, row tables and the themes in their order), and Daily.gen(day) for a run of days into
// unity/Assets/BattleSim/Tests/EditMode/daily-reference.json, so the C# generator can be checked day by day.
// Usage: node tools/unity/export-daily.js <prototype index.html> <local three.min.js r128> <source version, e.g. v367>
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [html, three, version] = process.argv.slice(2);
if(!html || !three || !version){ console.error('usage: export-daily.js <index.html> <three.min.js> <version>'); process.exit(1); }
(async () => {
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  // the row tables and the daily's roster are one-line constants inside the Daily closure: read them from the source
  const src = fs.readFileSync(html, 'utf8'), at = src.indexOf('const Daily = (() => {'), one = n => { const a = src.indexOf('const ' + n + ' = ', at); return src.slice(a + 6 + n.length + 3, src.indexOf(';', a)); };
  const vm = require('vm'), ev = s => vm.runInNewContext('(' + s + ')', {});
  const tables = {front: ev(one('FRONT')), sp: ev(one('SP')), cols: ev(one('COLS')), pool: ev(one('POOL')), spice: ev(one('SPICE'))};
  const dOut = [...one('D_ORDER').matchAll(/t !== '([a-z]+)'/g)].map(m => m[1]); // the types the daily leaves out
  const page = await p.evaluate(() => { const D = __game.daily, T = __game.THEMES;
    return {themes: Object.keys(T).map(k => ({id: k, noDaily: !!T[k].noDaily})), arch: D.ARCH, mods: D.MODS, raid: D.RAID, extraNew: D.EXTRA_NEW}; });
  const days = []; for(let d = new Date(2026, 10, 15); d <= new Date(2027, 2, 31); d.setDate(d.getDate() + 1)) days.push(`${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`);
  const ref = await p.evaluate(ds => ds.map(d => __game.daily.gen(d)), days);
  await b.close();
  const data = Object.assign({source: version, dailyOut: dOut}, tables, page);
  const R = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim');
  fs.writeFileSync(path.join(R, 'Resources', 'BattleSim', 'daily.json'), JSON.stringify(data) + '\n');
  fs.writeFileSync(path.join(R, 'Tests', 'EditMode', 'daily-reference.json'), `{\n "source": ${JSON.stringify(version)},\n "days": [\n  ${ref.map(g => JSON.stringify(g)).join(',\n  ')}\n ]\n}\n`);
  console.log(`exported the daily (${dOut.length} types left out) and ${ref.length} reference days from ${version}`);
})();
