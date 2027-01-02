#!/usr/bin/env node
// Exports what the prototype's race war («Битва рас», RaceWar) is made from into unity/Assets/BattleSim/Resources/BattleSim/racewar.json
// (the races in order, their power and hard counters, difficulties, homelands, maps and the rival battle plans), and RaceWar.army for
// every race on a few seeds into unity/Assets/BattleSim/Tests/EditMode/racewar-reference.json, so the C# generator can be checked.
// Usage: node tools/unity/export-race.js <prototype index.html> <local three.min.js r128> <source version, e.g. v367>
const fs = require('fs'), path = require('path'), vm = require('vm');
const { chromium } = require('playwright');
const [html, three, version] = process.argv.slice(2);
if(!html || !three || !version){ console.error('usage: export-race.js <index.html> <three.min.js> <version>'); process.exit(1); }
(async () => {
  const src = fs.readFileSync(html, 'utf8');
  const constOf = (name, from = 0) => { const a = src.indexOf('const ' + name + ' = ', from); let i = src.indexOf('=', a) + 1, depth = 0, j = i;
    for(; j < src.length; j++){ const ch = src[j]; if('[{('.includes(ch)) depth++; else if(']})'.includes(ch)){ depth--; if(!depth){ j++; break; } } }
    return vm.runInNewContext('(' + src.slice(i, j) + ')', {}); };
  const rival = constOf('RIVAL_ARCH'), pair = constOf('PAIR', src.indexOf('const RaceWar = (() => {'));
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  const seeds = [1, 99991, 2147483648, 4000000007];
  const out = await p.evaluate(seeds => {
    const R = __game.race, fights = [];
    for(const foe of R.LIST) for(const seed of seeds){ const me = R.LIST[(R.LIST.indexOf(foe) + 1 + seed % 7) % R.LIST.length], diff = seed % 3;
      const map = R.MAP_POOL[(seed >>> 3) % R.MAP_POOL.length], v = R.valueOf(me, foe, diff), w = R.army(foe, seed, map, v);
      fights.push({me, foe, seed, diff, map, budget: v, value: w.value, name: w.name, foes: w.foes}); }
    const values = R.LIST.map(me => R.LIST.map(foe => [0, 1, 2].map(k => R.valueOf(me, foe, k))));
    return {data: {list: R.LIST, budget: R.BUDGET, power: R.POWER, diff: R.DIFF, home: R.HOME, mapPool: R.MAP_POOL}, fights, values};
  }, seeds);
  await b.close();
  const R = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim');
  fs.writeFileSync(path.join(R, 'Resources', 'BattleSim', 'racewar.json'), JSON.stringify(Object.assign({source: version}, out.data, {pair, rival})) + '\n');
  fs.writeFileSync(path.join(R, 'Tests', 'EditMode', 'racewar-reference.json'), `{\n "source": ${JSON.stringify(version)},\n "values": ${JSON.stringify(out.values)},\n "fights": [\n  ${out.fights.map(g => JSON.stringify(g)).join(',\n  ')}\n ]\n}\n`);
  console.log(`exported the race war (${out.data.list.length} races, ${rival.length} rival plans) and ${out.fights.length} reference fights from ${version}`);
})();
