// The game's icon: a dwarf of the blue army before an orc of the red one, on a sky with rays. Made from the game's own models, by the game's own light.
//   preview <poses.json> posed '[["thunder",0,0.27,0.12,0.9,-0.25,0],["brute",1,-0.38,0,-0.1,0.3,0]]'
//   node tools/unity/export-icon.js <poses.json> <models json dir> unity/Assets/BattleSim/Editor/Icon      (needs playwright and THREE_PATH: three.min.js r128)
// Writes Icon.png (whole, no see-through corners: iPhone and old Androids) and IconBack.png + IconFront.png (the two layers of today's Android, which cuts its own shape out of them:
// of their 108 parts only the 72 in the middle are seen, and only the 66 in the middle are never cut).
const {chromium} = require('playwright'), fs = require('fs'), path = require('path'); const [,, poses, dir, out] = process.argv, N = 1536, CAM = {at:[.1, 1.42, 5], to:[.1, 1.44, 0], fov:29};

/* in the page: the figures on black and on white tell how much of each pixel is theirs */
function paint([shots, N]){
  const load = s => new Promise(r => { const i = new Image(); i.onload = () => r(i); i.src = 'data:image/png;base64,' + s; }), canvas = n => { const c = document.createElement('canvas'); c.width = c.height = n; return c; };
  const pix = i => { const c = canvas(N), g = c.getContext('2d'); g.drawImage(i, 0, 0, N, N); return g.getImageData(0, 0, N, N); }, front = canvas(N), f = front.getContext('2d');
  const figure = (b, w) => { const B = pix(b), W = pix(w), fig = canvas(N), fg = fig.getContext('2d'), o = fg.createImageData(N, N);
    for(let k = 0; k < o.data.length; k += 4){ const a = 1 - Math.max(0, Math.min(1, ((W.data[k] - B.data[k]) + (W.data[k+1] - B.data[k+1]) + (W.data[k+2] - B.data[k+2]))/765)); for(let c = 0; c < 3; c++) o.data[k+c] = a > .01 ? Math.min(255, B.data[k+c]/a) : 0; o.data[k+3] = a*255; }
    fg.putImageData(o, 0, 0); const dark = canvas(N), d = dark.getContext('2d'); d.drawImage(fig, 0, 0); d.globalCompositeOperation = 'source-in'; d.fillStyle = '#14204a'; d.fillRect(0, 0, N, N);
    f.shadowColor = 'rgba(10,25,70,.45)'; f.shadowBlur = N*.02; f.shadowOffsetY = N*.008; f.drawImage(dark, 0, 0); f.shadowColor = 'transparent'; for(let i = 0; i < 48; i++) f.drawImage(dark, Math.cos(i/48*Math.PI*2)*N*.0055, Math.sin(i/48*Math.PI*2)*N*.0055); f.drawImage(fig, 0, 0); };
  return Promise.all(shots.map(load)).then(all => { for(let k = 0; k < all.length; k += 2) figure(all[k], all[k + 1]); // each with a dark line round him, the one behind first
    const back = canvas(N), g = back.getContext('2d'), sky = g.createRadialGradient(N*.5, N*.5, 0, N*.5, N*.5, N*.72); for(const [t, c] of [[0, '#fff6c9'], [.28, '#9fe6ff'], [.62, '#3aa5f2'], [1, '#1b5fc4']]) sky.addColorStop(t, c); g.fillStyle = sky; g.fillRect(0, 0, N, N);
    g.fillStyle = 'rgba(255,255,255,.2)'; for(let i = 0; i < 14; i++){ const a = (i + .25)/14*Math.PI*2, h = Math.PI/28; g.beginPath(); g.moveTo(N/2, N/2); g.lineTo(N/2 + Math.cos(a - h)*N, N/2 + Math.sin(a - h)*N); g.lineTo(N/2 + Math.cos(a + h)*N, N/2 + Math.sin(a + h)*N); g.fill(); }
    const cut = (layers, part, n) => { const c = canvas(n), q = c.getContext('2d'); q.imageSmoothingQuality = 'high'; for(const l of layers) q.drawImage(l, N*(1 - part)/2, N*(1 - part)/2, N*part, N*part, 0, 0, n, n); return c.toDataURL('image/png').split(',')[1]; };
    return {Icon:cut([back, front], 70/108, 1024), IconBack:cut([back], 1, 512), IconFront:cut([front], 1, 512)};
  });
}
(async () => {
  const d = JSON.parse(fs.readFileSync(poses)), b = await chromium.launch({args:['--use-gl=swiftshader', '--enable-unsafe-swiftshader']}), p = await b.newPage({viewport:{width:N/2, height:N/2}, deviceScaleFactor:2}); p.on('pageerror', e => console.log('page:', e.message));
  await p.route('http://v/**', r => r.fulfill(r.request().url().endsWith('.js') ? {path:process.env.THREE_PATH, contentType:'text/javascript'} : {path:path.join(__dirname, 'preview/stage.html'), contentType:'text/html'})); await p.goto('http://v/');
  const M = {}, shots = []; for(const u of d.frames[0].u) M[u[0]] = JSON.parse(fs.readFileSync(path.join(dir, u[0] + '.json')));
  for(const k in M){ const m = M[k], w = m.bones.findIndex(b => b.name === 'wristR'), under = i => { while(i > w) i = m.bones[i].parent; return i === w; }, I = m.mesh.i, keep = []; for(let t = 0; t < I.length; t += 3) if(!under(m.mesh.b0[I[t]])) keep.push(I[t], I[t+1], I[t+2]); m.mesh.i = keep; } // a picture this small has no room for weapons
  await p.evaluate(([M, n]) => { setup(M, n, n, 2); document.querySelector('canvas').style.transform = 'scaleX(-1)'; }, [M, N/2]); // Unity's space is left-handed
  for(const u of d.frames[0].u.slice().reverse()) for(const c of [0, 0xffffff]){ await p.evaluate(([f, cam, c]) => { disc.visible = false; scene.background = new THREE.Color(c); draw(f, cam); }, [{u:[u], a:[]}, CAM, c]); shots.push((await p.screenshot()).toString('base64')); }
  const all = await p.evaluate(paint, [shots, N]); fs.mkdirSync(out, {recursive:true});
  for(const [k, n] of [['Icon', 1024], ['IconBack', 512]]){ const q = await b.newPage({viewport:{width:n, height:n}}); await q.setContent(`<body style="margin:0"><img style="display:block" src="data:image/png;base64,${all[k]}">`); all[k] = (await q.screenshot()).toString('base64'); await q.close(); } // the App Store takes no icon that could be seen through
  for(const k in all) fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(all[k], 'base64')); await b.close(); console.log(Object.keys(all).join(', '));
})();
