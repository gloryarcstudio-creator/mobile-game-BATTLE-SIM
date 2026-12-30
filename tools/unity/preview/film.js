// node film.js <poses.json> <models json dir> <out .png dir or file> <w> <h> <dpr> "<camera json>" [frame,frame,... | all]   (needs playwright; THREE_PATH: three.min.js r128)
const {chromium} = require('playwright'), fs = require('fs'), path = require('path'); const [,, poses, dir, out, W, H, dpr, camera, pick = 'all'] = process.argv;
(async () => { const d = JSON.parse(fs.readFileSync(poses)), cam = JSON.parse(camera), b = await chromium.launch({args:['--use-gl=swiftshader', '--enable-unsafe-swiftshader']}), p = await b.newPage({viewport:{width:+W, height:+H}, deviceScaleFactor:+dpr});
  p.on('pageerror', e => console.log('page:', e.message)); p.on('console', m => m.type() === 'error' && console.log(m.text().slice(0, 600)));
  await p.route('http://v/**', r => r.fulfill(r.request().url().endsWith('.js') ? {path:process.env.THREE_PATH, contentType:'text/javascript'} : {path:path.join(__dirname, 'stage.html'), contentType:'text/html'})); await p.goto('http://v/');
  const M = {}; for(const f of d.frames) for(const u of f.u) if(!M[u[0]]) M[u[0]] = JSON.parse(fs.readFileSync(path.join(dir, u[0] + '.json')));
  await p.evaluate(([M, W, H, d]) => setup(M, W, H, d), [M, +W, +H, +dpr]); const list = pick === 'all' ? d.frames.map((_, i) => i) : pick.split(',').map(Number); if(list.length > 1) fs.mkdirSync(out, {recursive:true});
  for(const i of list){ const c = cam.path ? cam.path[Math.min(cam.path.length - 1, i)] : cam; await p.evaluate(([f, c]) => draw(f, c), [d.frames[i], c]); await p.screenshot({path:list.length > 1 ? path.join(out, String(i).padStart(4, '0') + '.png') : out}); }
  await b.close(); })();
