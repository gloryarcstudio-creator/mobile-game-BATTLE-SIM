// The fighters' models for the Unity game, made finer from the prototype's own (see model-kit.js).
//   node tools/unity/export-models.js <prototype index.html> <out dir> [type,type,...]
// Writes <type>.bytes for each fighter (format: see Runtime/FighterModel.cs). THREE_PATH: a local three.min.js r128.
const {chromium} = require('playwright'), fs = require('fs'), path = require('path'), {thin, spare} = require('./thin.js');
const [,, proto, outDir, only] = process.argv, THREE_PATH = process.env.THREE_PATH, JOBS = +process.env.JOBS || 3;
function patched(src = proto){
  let h = fs.readFileSync(src, 'utf8'); const sub = (a, b) => { if(!h.includes(a)) throw new Error('not in the prototype: ' + a.slice(0, 60)); h = h.replace(a, () => b); };
  sub('if(TPL[k]) return TPL[k];', 'if(TPL[k] && !window.__raw) return TPL[k];');
  sub('bake(root, PIVOTS[rigOf(type)], VC_MAT); return TPL[k] = root;', 'if(window.__raw) return root; bake(root, PIVOTS[rigOf(type)], VC_MAT); return TPL[k] = root;');
  sub('function buildHumanoid(type, team){', 'function tagged(tag, ...a){ const m = part(...a); m.userData.tag = tag; return m; }\nfunction buildHumanoid(type, team){');
  sub('else part(body,GEO.box,type === \'treant\'', 'else tagged(\'torso\',body,GEO.box,type === \'treant\'');
  sub('if(type !== \'ghost\') part(body,GEO.box,C.dark', 'if(type !== \'ghost\') tagged(\'belt\',body,GEO.box,C.dark');
  sub('const head = part(body,GEO.ico,skin,.21*', 'const head = tagged(\'head\',body,GEO.ico,skin,.21*');
  sub('part(head,GEO.box,0x222222,.12,.12,.08,-.35,.1,.92); part(head,GEO.box,0x222222,.12,.12,.08,.35,.1,.92);', 'tagged(\'eye\',head,GEO.box,0x222222,.12,.12,.08,-.35,.1,.92); tagged(\'eye\',head,GEO.box,0x222222,.12,.12,.08,.35,.1,.92);');
  sub('for(const sd of [-1, 1]) part(body,GEO.ico,SHELL,.085,.075,.05,.1*sd,1.2,.17);', 'for(let k = -2; k <= 2; k++) part(body,GEO.ico,k ? 0xfff1d6 : 0xffc94a,k ? .035 : .055,k ? .035 : .055,.03,.075*k,1.2 + .022*k*k,.19);'); // the siren: a string of pearls
  sub('part(torso,GEO.box,C.main,.5,.5,.5,0,1.15,-.3); // banner knot on the back', 'part(torso,GEO.cyl,0xd8b98a,.2,1.05,.2,0,1.24,-.45).rotation.z = Math.PI/2; for(const s of [-1, 1]) part(torso,GEO.cyl,C.light,.215,.1,.215,.3*s,1.24,-.45).rotation.z = Math.PI/2; // a rolled mat on the back');
  sub('part(hp,GEO.box,FUR2,.15,.7,.6,.68*sd,-.05,.2);', 'const er = part(hp,GEO.ico,FUR2,.1,.44,.36,.68*sd,-.08,.12); er.rotation.set(.15, .35*sd, .12*sd);'); // a mammoth's ear
  // the tails of the two great beasts were turned into the body; a hanging one with a tuft, on a bone of its own
  sub('const tail = pivot(body,0,2.1,-1.3); tail.rotation.x = -.8; part(tail,GEO.box,FUR2,.15,.8,.15,0,-.35,0);', "const tail = pivot(body,0,2.2,-1.3,'tail'); tail.rotation.x = .42; part(tail,GEO.cyl,FUR2,.075,.85,.075,0,-.42,0); part(tail,GEO.ico,0x3b2b24,.13,.24,.13,0,-.92,0);");
  sub('const tail = pivot(body,0,2.45,-1.4); tail.rotation.x = -.8; part(tail,GEO.box,FUR2,.15,.7,.15,0,-.3,0);', "const tail = pivot(body,0,2.55,-1.36,'tail'); tail.rotation.x = .4; part(tail,GEO.cyl,FUR2,.085,.85,.085,0,-.42,0); part(tail,GEO.ico,0x7d8a96,.15,.27,.15,0,-.94,0);");
  sub('window.__game = {', 'window.__mdl = {THEMES, MAPS, part, pivot, ruinParts, look:k => { T = THEMES[k]; themeKeyNow = k; return T; }, GEO, TEAM_COL, PIVOTS, rigOf, DEFS, template, raw:(t, k) => { window.__raw = true; try { return template(t, k); } finally { window.__raw = false; } }};\nwindow.__game = {');
  return h;
}
// two functions of one name: the later silently takes the place of the first, and the fighters of the first are no longer made
function once(f){ const seen = new Set(); for(const [, n] of fs.readFileSync(path.join(__dirname, f), 'utf8').matchAll(/^  function ([A-Za-z0-9_]+)\(/gm)){ if(seen.has(n)) throw new Error(f + ' has two functions named ' + n); seen.add(n); } }
async function open(browser, html){
  const p = await browser.newPage(); p.on('pageerror', e => console.error('page:', e.message));
  await p.route('**/three.min.js', r => r.fulfill({path:THREE_PATH, contentType:'text/javascript'})); await p.route('**/fonts.g*/**', r => r.abort());
  await p.route('http://proto.local/', r => r.fulfill({body:html, contentType:'text/html; charset=utf-8'})); await p.goto('http://proto.local/');
  await p.waitForFunction(() => window.__mdl, null, {timeout:15000}); for(const f of ['model-kit.js', 'prop-kit.js']){ once(f); await p.addScriptTag({path:path.join(__dirname, f)}); } return p;
}
module.exports = {patched, open, meshBytes, crowd};
if(require.main === module) (async () => {
  const b = await chromium.launch({args:['--use-gl=swiftshader', '--enable-unsafe-swiftshader']}), html = patched(), first = await open(b, html);
  const types = only ? only.split(',') : await first.evaluate(() => ModelKit.types()), queue = types.slice(), pages = [first]; while(pages.length < Math.min(JOBS, types.length)) pages.push(await open(b, html));
  fs.mkdirSync(outDir, {recursive:true}); let tris = 0, low = 0, verts = 0, bytes = 0, done = 0;
  const err = []; await Promise.all(pages.map(async p => { for(let t; (t = queue.shift());){ let m; try { const fine = JSON.parse(await p.evaluate(t => JSON.stringify(ModelKit.build(t, 0)), t)); fine.mesh = spare(fine.mesh); fine.tris = fine.mesh.i.length/3; m = [fine, crowd(fine, t)]; } catch(e){ err.push(t); console.error(t, e.message.split('\n').slice(0, 3).join(' | ')); continue; }
    if(process.env.JSON_OUT) fs.writeFileSync(path.join(process.env.JSON_OUT, t + '.json'), JSON.stringify(m[+process.env.LOD || 0]));
    const d = pack(m[0], m[1]); fs.writeFileSync(path.join(outDir, t + '.bytes'), d); bytes += d.length; tris += m[0].tris; low += m[1].tris; verts = Math.max(verts, m[0].mesh.b0.length); done++; } }));
  if(err.length) process.exitCode = 1; console.log(done + ' of ' + types.length + ' models, ' + Math.round(tris/done) + ' triangles each on average (' + Math.round(low/done) + ' from afar), at most ' + verts + ' vertices, ' + Math.round(bytes/1024) + ' KB'); await b.close();
})();
/* The file, little-endian, gzipped. Mirrored in x, since Unity's space is left-handed: positions and turns come ready to use.
   'BSM1', scale f32, bones u8: name (u8 length, ascii), parent i8, flags u8 (1: hidden at rest, 2: has a fixed offset), place, turn (Euler XYZ, in the
   prototype's own hand: Motion works in it), size (f32 x 3 each), then the offset's place, quaternion and size; then two meshes, the fine and the plain:
   palette u8: r g b, army colour (0 none, 1 main, 2 dark, 3 light), surface (0 cloth, 1 metal, 2 glow); corner and size of the box f32 x 6;
   vertices u16, then their columns of bytes: x, y, z (0..4095: low, high), normal (i8 x 3), palette, shade (0..248), first and second bone, the first
   bone's share; indices u32, then each one's step from the last (u16: a column of low bytes, a column of high ones). */
/* the same fighter for a crowd, of a quarter of the triangles: see thin.js. Bowstrings and the links of a whip (gustlash), a weathervane (chimer) and the crests of the sky folk keep their shape */
function crowd(fine, type){
  const bones = name => new Set(fine.bones.flatMap((b, i) => name.test(b.name) ? [i] : [])), [head = -1] = bones(/^(headB|headP|crewH)$/), crew = bones(/^crewH$/).size > 0; /* an engine has a man on it, who needs his share */
  const want = Math.round(Math.max(1000, crew ? Math.min(2300, fine.tris*.42) : Math.min(1900, fine.tris*.28)));
  const mesh = thin(fine.mesh, want, bones(/^(eyes|gaze|brow|mouth|grin|goog|smile)/), head, bones({gustlash:/^((wrist|elbow)R|crest)$/, chimer:/^bloom$/, harpy:/^crest$/, storm:/^crest$/, zarnica:/^crest$/, cloudmaid:/^crest$/}[type] || /^(nock|string)$/));
  return Object.assign({}, fine, {mesh, tris:mesh.i.length/3});
}
function pack(fine, plain){
  const out = [], u8 = v => out.push(Buffer.from([v & 255])), f32 = (...a) => { const b = Buffer.alloc(a.length*4); a.forEach((v, i) => b.writeFloatLE(v, i*4)); out.push(b); };
  out.push(Buffer.from('BSM1')); f32(fine.scale); u8(fine.bones.length);
  for(const b of fine.bones){ u8(b.name.length); out.push(Buffer.from(b.name, 'ascii')); u8(b.parent); u8((b.hidden ? 1 : 0) | (b.pre ? 2 : 0)); f32(...b.pos, ...b.rot, ...b.scl); if(b.pre) f32(...b.pre.pos, ...b.pre.rot, ...b.pre.scl); }
  for(const {mesh:m} of [fine, plain]) out.push(meshBytes(m));
  return require('zlib').gzipSync(Buffer.concat(out), {level:9});
}
function meshBytes(m){ const out = [], u8 = v => out.push(Buffer.from([v & 255])), f32 = (...a) => { const b = Buffer.alloc(a.length*4); a.forEach((v, i) => b.writeFloatLE(v, i*4)); out.push(b); };
    const pal = [], key = new Map(), n = m.b0.length, ix = new Uint8Array(n); if(n > 65535) throw new Error('too many vertices');
    for(let i = 0; i < n; i++){ const k = m.c[i] + ':' + m.t[i] + ':' + m.k[i]; if(!key.has(k)){ key.set(k, pal.length); pal.push([m.c[i] >> 16 & 255, m.c[i] >> 8 & 255, m.c[i] & 255, m.t[i], m.k[i]]); } ix[i] = key.get(k); } if(pal.length > 255) throw new Error('too many colours');
    u8(pal.length); for(const p of pal) out.push(Buffer.from(p));
    const lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9]; for(let i = 0; i < n*3; i++){ const v = m.p[i]; lo[i % 3] = Math.min(lo[i % 3], v); hi[i % 3] = Math.max(hi[i % 3], v); } const ext = hi.map((v, a) => Math.max(1e-4, v - lo[a])); f32(...lo, ...ext);
    const vb = Buffer.alloc(2 + n*14 + 4 + m.i.length*2); vb.writeUInt16LE(n, 0); // byte planes, one column after another: they squeeze far better than whole vertices
    for(let i = 0; i < n; i++){ let o = 2 + i; const put = v => { vb[o] = v; o += n; };
      for(let a = 0; a < 3; a++){ const v = Math.round((m.p[i*3 + a] - lo[a])/ext[a]*4095); put(v & 255); put(v >> 8); }
      for(let a = 0; a < 3; a++) put(Math.max(-127, Math.min(127, Math.round(m.n[i*3 + a]*31)*4)) & 255);
      put(ix[i]); put(Math.round(m.a[i]*31)*8); put(m.b0[i]); put(m.b1[i]); put(Math.round(m.w[i]*255)); }
    let o = 2 + n*14; vb.writeUInt32LE(m.i.length, o); o += 4; const L = m.i.length; for(let k = 0; k < L; k++){ const d = m.i[k] - (k ? m.i[k - 1] : 0) + 65536 & 65535; vb[o + k] = d & 255; vb[o + L + k] = d >> 8; } out.push(vb);
  return Buffer.concat(out); }
