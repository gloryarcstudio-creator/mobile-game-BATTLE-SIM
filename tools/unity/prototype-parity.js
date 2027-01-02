#!/usr/bin/env node
// Runs every scenario of parity-scenarios.json in the HTML prototype's own simulate() and writes down its blue win share
// and mean battle time, which the C# battle (BattleParityTests) must match within a tolerance.
// Usage: node tools/unity/prototype-parity.js <prototype index.html> <local three.min.js r128> [runs=200]
// (cdnjs may be blocked: three r128 comes from `npm pack three@0.128.0`). Needs playwright.
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [html, three, runsArg] = process.argv.slice(2);
if(!html || !three){ console.error('usage: prototype-parity.js <index.html> <three.min.js> [runs]'); process.exit(1); }
const runs = +runsArg || 200;
const file = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim', 'Tests', 'EditMode', 'parity-scenarios.json');
const doc = JSON.parse(fs.readFileSync(file, 'utf8'));
(async () => {
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  await p.evaluate(() => __game.startLevel(0)); // a built world: some fields draw while they simulate (the ice mason's walls)
  for(const sc of doc.scenarios){
    const setup = sc.groups.flatMap(([type, team, n, z0, hold, boost]) => Array.from({length: n}, (_, i) => [type, team, -9 + (i % 10)*2, (z0 + Math.floor(i/10)*2)*(team === 0 ? 1 : -1), boost || 1, hold ? 1 : 0])) // hold: the order «Стоять»; boost: the rush's health multiplier
    await p.evaluate(m => __game.loadMap('meadow', m), sc.map || 'island'); // the field ('island' unless the scenario names one)
    // the rush's gifts (sc.boons) strengthen the blue side's types; simulate() has no hook for them, so the shared definitions are scaled
    // for the run, and the red side must not field those types
    const [w, t] = await p.evaluate(([s, N, boons]) => {
      const D = __game.DEFS, B = __game.rush.BOONS, saved = {};
      if(boons) for(const type of new Set(s.filter(a => a[1] === 0).map(a => a[0]))){
        let dm = 1, hm = 1, he = 1, du = 1, au = 1;
        for(const k in boons){ const b = B[k], c = boons[k]; if(!b.types || !b.types.includes(type)) continue; dm += (b.dmg || 0)*c; hm += (b.hp || 0)*c; he += (b.heal || 0)*c; du += (b.dur || 0)*c; au += (b.aura || 0)*c; }
        if(s.some(a => a[1] === 1 && a[0] === type) && (dm !== 1 || hm !== 1 || he !== 1 || du !== 1 || au !== 1)) throw new Error('a gift on a type the red side fields too: ' + type);
        saved[type] = Object.assign({}, D[type]); const d = D[type];
        if(d.dmg) d.dmg *= dm; if(d.heal) d.heal *= he; if(d.dur) d.dur *= du; if(d.aura) d.aura *= au; d.hp *= hm;
      }
      let w = 0, t = 0; for(let i = 0; i < N; i++){ const r = __game.simulate(s, 150); if(r.winner === 0) w++; t += r.time; }
      for(const type in saved) Object.assign(D[type], saved[type]);
      return [w/N, t/N]; }, [setup, runs, sc.boons || null]);
    sc.prototype = {blueWins: +w.toFixed(3), time: +t.toFixed(1), runs};
    console.log(sc.name, sc.prototype);
  }
  await b.close();
  fs.writeFileSync(file, JSON.stringify(doc, null, 1).replace(/\[\s+("[a-z]+"|-?[\d.]+),\s+(-?[\d.]+),\s+(-?[\d.]+),\s+(-?[\d.]+)\s+\]/g, '[$1, $2, $3, $4]') + '\n');
})();
