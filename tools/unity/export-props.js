// The scenery for the Unity game, made finer from the prototype's own (see prop() in model-kit.js).
//   node tools/unity/export-props.js <prototype index.html> <out dir> [look,look,...]
// Writes <look>.bytes: 'BSP1', count u8, then each thing: name (u8 length, ascii) and a mesh as in the fighters' models, all gzipped.
// Things: tree0.. (standing at 0, about 1 across), patch0.. (ground cover, 4 m round), far (in its place behind the red side), ruin0..; common.bytes: stones and bushes.
const {chromium} = require('playwright'), fs = require('fs'), path = require('path'), {patched, open, meshBytes} = require('./export-models.js');
const [,, proto, outDir, only] = process.argv;
function make(id){ // runs in the page
  const {THEMES, part, pivot, ruinParts, GEO, look} = window.__mdl, T = look(id), true_ = Math.random; let h = 7; for(const ch of id) h = Math.imul(h ^ ch.charCodeAt(0), 16777619) >>> 0;
  const dice = n => { let a = (h + n*7919) >>> 0; Math.random = () => { a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0)/4294967296; }; };
  const rand = (a, b) => a + Math.random()*(b - a), leaf = () => T.leaves[Math.random()*T.leaves.length | 0], out = [], put = (name, build, o) => { const g = new THREE.Group(); build(g); const m = ModelKit.prop(g, Object.assign({look:T}, o)); if(!m.tris) return;
    if((id === 'jelly' || id === 'crystal') && !name.startsWith('patch')) m.mesh.k.forEach((k, i) => { const c = m.mesh.c[i], r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255; if(!k && (id === 'jelly' ? Math.max(r, g, b) - Math.min(r, g, b) > 70 : b > g + 45 && b > r + 10)) m.mesh.k[i] = id === 'jelly' ? 5 : 6; }); // jelly hills and crystal spires let light through
    out.push([name, m]); };
  const plainTree = (t, k) => { const s = 1; // a leafy tree: a trunk with a fork, a crown of three to five big clumps
    if(k % 3 === 2){ // a poplar-like slender one
      part(t, GEO.cyl, T.trunk, .2*s, 1.7*s, .2*s, 0, .85*s, 0); const w = rand(.85, 1); [[1.75, .95], [2.65, .86], [3.45, .62]].forEach(([y, r]) => part(t, GEO.ico, leaf(), r*w, r*.92, r*w, rand(-.1, .1), y, rand(-.1, .1)).rotation.y = rand(0, 3)); return; }
    part(t, GEO.cyl, T.trunk, .23*s, 2.1*s, .23*s, 0, 1.05*s, 0); for(const sd of [-1, 1]) part(t, GEO.cyl, T.trunk, .1, .95, .1, sd*.3, 1.75, .05*sd).rotation.z = -sd*.75;
    const n = 4 + k % 2; for(let i = 0; i < n; i++){ const a = i/n*6.283 + rand(-.3, .3); part(t, GEO.ico, leaf(), rand(.8, 1.05), rand(.68, .85), rand(.8, 1.05), Math.cos(a)*.72, rand(2.05, 2.5), Math.sin(a)*.72).rotation.y = rand(0, 3); }
    part(t, GEO.ico, leaf(), 1.02, .86, 1.02, 0, 3.0, 0); };
  const cactus = (t, k) => { t.rotation.y = 0; if(k % 3 === 2){ for(let i = 0; i < 4; i++) part(t, GEO.ico, leaf(), rand(.45, .7), rand(.35, .5), rand(.45, .7), rand(-.5, .5), .25, rand(-.5, .5)); return; }
    const g = T.leaves[2], h = rand(2, 2.7); const pole = (x, y, r, L) => { const m = part(t, GEO.cyl, g, r, L, r, x, y, 0); const q = part(t, GEO.ico, g, r, r*.9, r, x, y + L/2, 0); q.userData.leaf = 0; return m; };
    pole(0, h/2, .36, h); part(t, GEO.ico, 0xf07a8e, .17, .13, .17, 0, h + .3, 0); for(const sd of k % 2 ? [-1, 1] : [1]){ const y = rand(.35, .55)*h; part(t, GEO.cyl, g, .18, .6, .18, sd*.48, y, 0).rotation.z = Math.PI/2; pole(sd*.74, y + .36, .19, .8); part(t, GEO.ico, 0xf07a8e, .1, .08, .1, sd*.74, y + .94, 0); part(t, GEO.ico, g, .19, .19, .19, sd*.74, y, 0); }
    part(t, GEO.dode, T.rock, .4, .28, .34, -.6, .1, .45).rotation.y = rand(0, 3); };
  for(let k = 0; k < 6; k++){ dice(k); const own = PropKit.make(id, k, T); if(own){ out.push(['tree' + k, own]); continue; } put('tree' + k, t => T.tree ? T.tree(t, 1) : T.deco === 'cactus' ? cactus(t, k) : plainTree(t, k)); }
  for(let k = 0; k < 5; k++){ dice(50 + k); const own = PropKit.patch(id, k); if(own) out.push(['patch' + k, own]); else if(T.ground) put('patch' + k, g => T.ground(g, {x:0, z:0, r:4}), {round:0, lod:1, far:.3}); }
  dice(90); const own = PropKit.far(id, T); if(own) out.push(['far', own]); else if(T.extra){ put('far', g => T.extra(g), {round:2, lod:0, far:5}); }
  for(let k = 0; k < 2; k++){ dice(100 + k); put('ruin' + k, g => ruinParts(g), {far:.8, round:1}); }
  Math.random = true_; return JSON.stringify(out);
}
if(require.main === module) (async () => {
  const b = await chromium.launch({args:['--use-gl=swiftshader', '--enable-unsafe-swiftshader']}), html = patched(proto), pages = [await open(b, html)]; const ids = only ? only.split(',') : await pages[0].evaluate(() => Object.keys(window.__mdl.THEMES)); while(pages.length < Math.min(3, ids.length)) pages.push(await open(b, html));
  fs.mkdirSync(outDir, {recursive:true}); const queue = ids.slice(); let bytes = 0;
  await Promise.all(pages.map(async p => { for(let id; (id = queue.shift());){ let list; try { list = JSON.parse(await p.evaluate(`(${make})(${JSON.stringify(id)})`)); } catch(e){ console.error(id, e.message.split('\n').slice(0, 3).join(' | ')); process.exitCode = 1; continue; }
    const d = [Buffer.from('BSP1'), Buffer.from([list.length])]; for(const [name, m] of list) d.push(Buffer.from([name.length]), Buffer.from(name, 'ascii'), meshBytes(m.mesh)); const z = require('zlib').gzipSync(Buffer.concat(d), {level:9}); fs.writeFileSync(path.join(outDir, id + '.bytes'), z); bytes += z.length;
    console.log(id + ': ' + list.map(([n, m]) => n + ' ' + m.tris).join(', ')); } }));
  console.log(ids.length + ' looks, ' + Math.round(bytes/1024) + ' KB'); await b.close();
})();
