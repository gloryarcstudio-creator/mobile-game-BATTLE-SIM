// The fighters' portraits for the cards and the codex: each model at ease, lit by the game's own light, seen from the chest up.
//   node tools/unity/export-portraits.js <models json dir> <poses.json from: preview <poses.json> standing> <out .bytes> [sheet.json]
// (needs playwright and THREE_PATH: three.min.js r128; the models json dir is what export-models.js writes with JSON=<dir>)
// Every picture is kept in two parts, so that it can wear any army's colours: what does not change, and how much of the army's main, dark and
// light colour each pixel holds (all in linear light, before the tone curve, as square roots of c / Top). Core/Portraits.cs puts them together.
const {chromium} = require('playwright'), fs = require('fs'), path = require('path'), zlib = require('zlib'); const [,, dir, poses, out] = process.argv;
const SIZE = 160, OVER = 4, TOP = 2.5;

/* in the page */
function shoot([fr, px, TOP]){
  const [type,,,,,,,, B] = fr.u[0], m = models[type], o = meshFor(0, type, 0), flat = []; for(let k = 0; k < m.bones.length; k++) flat.push(B.slice(k*9, k*9 + 9)); pose(m, flat, o.bones); skin(o, m); o.mesh.scale.setScalar(m.scale); o.mesh.rotation.y = 0; o.mesh.visible = true; disc.visible = false; scene.background = null;
  if(!window.shot){ window.shot = mkMat(); shot.fragmentShader = shot.fragmentShader.replace(/gl_FragColor=.*$/s, `gl_FragColor=vec4(sqrt(clamp(c/${TOP.toFixed(2)},0.,1.)),1.);}`); window.rt = new THREE.WebGLRenderTarget(px, px); Object.assign(sun.shadow.camera, {left:-3.5, right:3.5, top:3.5, bottom:-3.5}); sun.shadow.camera.updateProjectionMatrix(); }
  o.mesh.material = shot; o.mesh.updateMatrixWorld(true); const q = m.mesh, P = o.mesh.geometry.attributes.position.array, C = o.mesh.geometry.attributes.col, name = m.bones.map(b => b.name), TURN = name.includes('headB') ? .34 : .62, TILT = name.includes('headB') ? .14 : .36;
  // where to look: his head and trunk, whatever he holds may be cut off; a beast or an engine is seen whole but for the tip of a lance or a tail
  const man = q.b0.includes(name.indexOf('headB')) && name.includes('legL') /* the cake has no head: seen whole */, main = man ? ['headB', 'hat', 'body', 'armL', 'armR', 'elbowL', 'elbowR'] : null, dirv = new THREE.Vector3(Math.sin(TURN)*Math.cos(TILT), Math.sin(TILT), Math.cos(TURN)*Math.cos(TILT)).normalize();
  const c = new THREE.PerspectiveCamera(20, 1, .1, 200), box = keep => { const xs = [], ys = []; const right = new THREE.Vector3(Math.cos(TURN), 0, -Math.sin(TURN)), up = new THREE.Vector3().crossVectors(dirv, right); for(let j = 0, i = 0; j < q.b0.length; j++, i += 3){ if(keep && !keep.has(q.b0[j])) continue; const v = new THREE.Vector3(P[i], P[i+1], P[i+2]).multiplyScalar(m.scale), x = v.dot(right), y = v.dot(up); xs.push(x); ys.push(y); } xs.sort((a, b) => a - b); ys.sort((a, b) => a - b); const e = man ? 0 : .025, lo = v => v[Math.floor((v.length - 1)*e)], hi = v => v[Math.ceil((v.length - 1)*(1 - e))], r = [lo(xs), lo(ys), hi(xs), hi(ys)]; return {r, right, up}; };
  const all = box(null); let {r} = man ? box(new Set(name.map((n, i) => main.includes(n) ? i : -1).filter(i => i >= 0))) : all, side, cx, cy;
  if(man){ const h = box(new Set([name.indexOf('headB'), name.indexOf('hat')])).r, tall = r[3] - all.r[1]; side = Math.max(tall*.74, (h[2] - h[0])*1.12); cx = ((h[0] + h[2])/2 + (r[0] + r[2])/2)/2; cy = h[3] + side*.05 - side/2; } else { side = Math.max(r[2] - r[0], r[3] - r[1])*1.1; cx = (r[0] + r[2])/2; cy = (r[1] + r[3])/2; }
  const at = all.right.clone().multiplyScalar(cx).addScaledVector(all.up, cy), far = side/2/Math.tan(10*Math.PI/180); c.position.copy(at).addScaledVector(dirv, far + side*.15); c.lookAt(at); c.updateMatrixWorld(true);
  const read = paint => { for(let j = 0; j < q.b0.length; j++){ const v = paint(q.t[j], q.c[j]); C.array[j*3] = v[0]; C.array[j*3+1] = v[1]; C.array[j*3+2] = v[2]; } C.needsUpdate = true; R.setRenderTarget(rt); R.setClearColor(0, 0); R.clear(); R.render(scene, c); const u = new Uint8Array(px*px*4); R.readRenderTargetPixels(rt, 0, 0, px, px, u); let s = ''; for(let i = 0; i < u.length; i += 32768) s += String.fromCharCode.apply(null, u.subarray(i, i + 32768)); return btoa(s); };
  const res = [read((t, x) => t && t < 4 ? [0, 0, 0] : [(x >> 16 & 255)/255, (x >> 8 & 255)/255, (x & 255)/255]), read(t => [t === 1 ? 1 : 0, t === 2 ? 1 : 0, t === 3 ? 1 : 0]), read(() => [0, 0, 0])]; R.setRenderTarget(null); o.key = ''; return res;
}

/** The picture at its own size: alpha, three colours, three shares of the army's colours; rows from the bottom up. */
function small(raw){
  const [a, b, k] = raw.map(s => Buffer.from(s, 'base64')), n = SIZE, W = n*OVER, lin = v => { v /= 255; return v*v; }, ch = Array.from({length:7}, () => new Float64Array(n*n));
  for(let y = 0; y < W; y++) for(let x = 0; x < W; x++){ const i = (y*W + x)*4, o = (y/OVER | 0)*n + (x/OVER | 0); if(!a[i+3]) continue; ch[0][o]++; for(let c = 0; c < 3; c++){ ch[1+c][o] += lin(a[i+c]); ch[4+c][o] += Math.max(0, lin(b[i+c]) - lin(k[i+c])); } }
  let bare = []; for(let o = 0; o < n*n; o++){ const s = ch[0][o]; if(!s){ bare.push(o); continue; } for(let c = 1; c < 7; c++) ch[c][o] /= s; ch[0][o] = s/(OVER*OVER); }
  const got = ch[0].map(v => v > 0 ? 1 : 0); for(let pass = 0; pass < 3; pass++){ const now = []; for(const o of bare){ let s = 0, sum = [0, 0, 0, 0, 0, 0, 0]; const x = o % n, y = o/n | 0; for(let dy = -1; dy <= 1; dy++) for(let dx = -1; dx <= 1; dx++){ const X = x + dx, Y = y + dy; if(X < 0 || Y < 0 || X >= n || Y >= n || !got[Y*n + X]) continue; s++; for(let c = 1; c < 7; c++) sum[c] += ch[c][Y*n + X]; } if(s) now.push([o, sum.map(v => v/s)]); } for(const [o, v] of now){ got[o] = 1; for(let c = 1; c < 7; c++) ch[c][o] = v[c]; } bare = bare.filter(o => !got[o]); } // the colour runs on a little past the edge: no dark rim when it is drawn smaller
  return ch.map((p, c) => Uint8Array.from(p, v => Math.max(0, Math.min(255, Math.round((c ? Math.sqrt(v) : v)*255)))));
}
/** Each byte less what its neighbours foretell. */
function less(p){ const n = SIZE, r = Buffer.alloc(n*n); for(let y = 0; y < n; y++) for(let x = 0; x < n; x++){ const l = x ? p[y*n+x-1] : 0, u = y ? p[(y-1)*n+x] : 0, d = x && y ? p[(y-1)*n+x-1] : 0, g = d >= Math.max(l, u) ? Math.min(l, u) : d <= Math.min(l, u) ? Math.max(l, u) : l + u - d; r[y*n+x] = p[y*n+x] - g & 255; } return r; }

(async () => {
  const d = JSON.parse(fs.readFileSync(poses)), hands = 3, done = []; let next = 0; const browser = await chromium.launch({args:['--use-gl=swiftshader', '--enable-unsafe-swiftshader']});
  await Promise.all(Array.from({length:hands}, async () => {
    const p = await browser.newPage({viewport:{width:64, height:64}}); p.on('pageerror', e => console.log('page:', e.message)); p.on('console', m => m.type() === 'error' && console.log(m.text().slice(0, 600)));
    await p.route('http://v/**', r => r.fulfill(r.request().url().endsWith('.js') ? {path:process.env.THREE_PATH, contentType:'text/javascript'} : {path:path.join(__dirname, 'preview/stage.html'), contentType:'text/html'})); await p.goto('http://v/'); let first = true;
    while(next < d.frames.length){ const i = next++, id = d.frames[i].u[0][0], model = JSON.parse(fs.readFileSync(path.join(dir, id + '.json')));
      if(first){ await p.evaluate(M => setup(M, 64, 64, 1), {[id]:model}); first = false; } else await p.evaluate(([id, m]) => { delete models[Object.keys(models)[0]]; models[id] = m; m.rest = m.bones.map(() => new THREE.Matrix4()); pose(m, m.bones.map(b => [...b.pos, ...b.rot, ...b.scl]), m.rest); m.inv = m.rest.map(q => q.clone().invert()); }, [id, model]);
      done[i] = {id, data:zlib.deflateRawSync(Buffer.concat(small(await p.evaluate(shoot, [d.frames[i], SIZE*OVER, TOP])).map(less)), {level:9})}; }
  })); await browser.close();
  const head = [Buffer.from('BSPT'), Buffer.from([1, SIZE & 255, SIZE >> 8, done.length & 255, done.length >> 8])]; for(const {id, data} of done){ const b = Buffer.alloc(1 + id.length + 4); b[0] = id.length; b.write(id, 1); b.writeUInt32LE(data.length, 1 + id.length); head.push(b); }
  const all = Buffer.concat([...head, ...done.map(q => q.data)]); fs.writeFileSync(out, all); console.log(`${done.length} portraits, ${all.length >> 10} KB`);
})();
