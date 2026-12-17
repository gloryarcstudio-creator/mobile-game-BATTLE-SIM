#!/usr/bin/env node
// Exports the prototype's codex (buildCodex) into unity/Assets/BattleSim/Resources/BattleSim/codex.json: for every fighter its stat line,
// its tip, whom it beats and whom it fears (TIP_USES read both ways plus the codex's EXTRA, as buildCodex does).
// Usage: node tools/unity/export-codex.js <prototype index.html> <local three.min.js r128> <source version, e.g. v367>
const fs = require('fs'), path = require('path'), vm = require('vm');
const { chromium } = require('playwright');
const [html, three, version] = process.argv.slice(2);
if(!html || !three || !version){ console.error('usage: export-codex.js <index.html> <three.min.js> <version>'); process.exit(1); }
(async () => {
  const src = fs.readFileSync(html, 'utf8');
  const constOf = (name, from = 0) => { const a = src.indexOf('const ' + name + ' = ', from); if(a < 0) throw new Error('no ' + name); let i = src.indexOf('=', a) + 1, depth = 0, j = i;
    for(; j < src.length; j++){ const ch = src[j]; if('[{('.includes(ch)) depth++; else if(']})'.includes(ch)){ depth--; if(!depth){ j++; break; } } }
    return vm.runInNewContext('(' + src.slice(i, j) + ')', {}); };
  const TIP_USES = constOf('TIP_USES'), EXTRA = constOf('EXTRA', src.indexOf('function buildCodex(){'));
  const b = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const p = await b.newPage({viewport: {width: 800, height: 600}});
  await p.route('**/three.min.js', r => r.fulfill({path: three, contentType: 'application/javascript'}));
  await p.route(/fonts\.(googleapis|gstatic)/, r => r.abort());
  await p.goto('file://' + path.resolve(html));
  await p.waitForFunction(() => window.__game, null, {timeout: 60000});
  const page = await p.evaluate(() => {
    document.getElementById('codexBtn').click();
    return {cards: [...document.querySelectorAll('#codexList .cx')].map(c => ({name: c.querySelector('.nm b').textContent, stat: c.querySelector('.st').textContent, tip: c.querySelector('.tp').textContent.replace(/^💡 /, '')}))};
  });
  await b.close();
  const R = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim');
  const gd = JSON.parse(fs.readFileSync(path.join(R, 'Resources', 'BattleSim', 'game-data.json'), 'utf8'));
  const ORDER = gd.order, DEFS = Object.fromEntries(gd.units.map(u => [u.id, u]));
  const races = ['people', ...gd.races.map(r => r.id).filter(r => r !== 'people')];
  const shown = races.flatMap(r => ORDER.filter(k => (DEFS[k].race || 'people') === r)); // the codex's order: the people first, then each race
  if(shown.length !== page.cards.length) throw new Error(`${shown.length} fighters but ${page.cards.length} codex cards`);
  const beats0 = k => ORDER.filter(o => (TIP_USES[o] || []).includes(k)), fears0 = k => (TIP_USES[k] || []).filter(o => DEFS[o]);
  const beats = k => [...new Set([...beats0(k), ...(EXTRA[k] || [])])].filter(o => !fears0(k).includes(o)), fears = k => fears0(k).filter(o => !beats0(k).includes(o));
  const out = {source: version, fighters: {}};
  shown.forEach((k, i) => { const c = page.cards[i]; if(c.name !== DEFS[k].name) throw new Error(`card ${i}: ${c.name} is not ${DEFS[k].name}`);
    out.fighters[k] = {stat: c.stat, tip: c.tip, beats: beats(k).filter(o => DEFS[o]), fears: fears(k)}; });
  fs.writeFileSync(path.join(R, 'Resources', 'BattleSim', 'codex.json'), JSON.stringify(out) + '\n');
  console.log(`exported the codex: ${shown.length} fighters from ${version}`);
})();
