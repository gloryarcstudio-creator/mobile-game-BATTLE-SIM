// Smoke test: opens index.html in headless Chromium, enters every level in portrait and landscape,
// also today's daily challenge (-1) and the rush (-2); places a small army, runs a few seconds of battle and fails on any page
// or console error, or when the placement panel or the gold chip is still showing during the battle.
// Usage: npm test   (set THREE_PATH=/path/to/three.min.js r128 to serve three.js locally when the CDN is unreachable)
const {chromium} = require('playwright');
const path = require('path');

const PAGE = 'file://' + path.resolve(__dirname, '..', 'index.html');

(async () => {
  const browser = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  const errors = [];
  for(const [W, H, tag] of [[390, 844, 'portrait'], [844, 390, 'landscape']]){
    const page = await browser.newPage({viewport: {width: W, height: H}});
    page.on('pageerror', e => errors.push(`${tag}: ${e.message}`));
    page.on('console', m => { if(m.type() === 'error') errors.push(`${tag}: ${m.text()}`); });
    if(process.env.THREE_PATH) await page.route('**/three.min.js', r => r.fulfill({path: process.env.THREE_PATH, contentType: 'application/javascript'}));
    await page.route('https://fonts.**', r => r.abort());
    await page.goto(PAGE);
    await page.waitForFunction(() => window.__game, null, {timeout: 20000});
    const n = await page.evaluate(() => __game.LEVELS.length);
    for(const i of [...Array(n).keys(), -1, -2]){
      const info = await page.evaluate(i => {
        const G = __game; G.startLevel(i);
        const L = G.state.level, z = G.MAPS[L.map].zones[0];
        for(const [t, f] of [['shield', .3], ['brawler', .6]]){
          const zz = z.z0 + (z.z1 - z.z0)*f;
          for(let x = z.x0 + 1; x < z.x1 - 1; x += 1.6) G.place(t, 0, x, zz);
        }
        if(L.sandbox) for(const [t, x, zz] of G.F('archer', 0, -8, 6, 6)) G.place(t, 1, x, zz);
        G.startBattle();
        return L.name;
      }, i);
      await page.waitForTimeout(2500);
      const mode = await page.evaluate(() => __game.state.mode);
      const shown = await page.evaluate(() => ['info', 'budget', 'placeUI'].filter(id => !document.getElementById(id).hidden));
      if(mode === 'battle' && shown.length) errors.push(`${tag} ${info}: still shown in battle: ${shown.join(', ')}`);
      console.log(`${tag} ${i} ${info}: ${mode}`);
      await page.evaluate(() => __game.startLevel(0));
    }
    await page.close();
  }
  await browser.close();
  if(errors.length){ console.error('ERRORS:\n' + errors.join('\n')); process.exit(1); }
  console.log('OK: no errors');
})().catch(e => { console.error(e); process.exit(1); });
