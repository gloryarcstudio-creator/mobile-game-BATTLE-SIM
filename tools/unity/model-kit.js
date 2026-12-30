/* Runs inside the prototype's page (see export-models.js). Takes a fighter as the prototype builds it (a tree of boxes, balls,
   cones and cylinders on named pivots) and makes the finer model the Unity game draws: bevelled boxes, round balls, shaped
   limbs with knees and elbows, tapered trunks, faces, boots, hands, robes with a flared hem, and baked soft shadows (AO).
   One skinned mesh per fighter: every vertex hangs on one bone, or on two round a knee or an elbow. */
window.ModelKit = (() => {
  const {GEO, TEAM_COL, PIVOTS, rigOf, DEFS, raw} = window.__mdl;
  const V = (x, y, z) => new THREE.Vector3(x, y, z);
  const kindOf = new Map(Object.entries(GEO).map(([k, g]) => [g, k]));
  const FACET = {gem:1, ice:1, paper:1}; // these folk keep their hard edges

  let LOD = 0; // 1: the plainer model for a crowd seen from afar

  /* ---- shapes: each returns {p:[...xyz], n:[...xyz], i:[...]} in metres, centred like the prototype's own ---- */
  const S = () => ({p:[], n:[], i:[], c:null});
  function push(s, p, n){ s.p.push(p[0], p[1], p[2]); s.n.push(n[0], n[1], n[2]); return s.p.length/3 - 1; }
  function box(w, h, d, b){ // a bevelled box: flat faces keep flat normals, the bevels blend between them (24 vertices, 44 triangles)
    if(LOD && Math.max(w, h, d) < .62) return plainBox(w, h, d);
    const s = S(), H = [w/2, h/2, d/2], id = {};
    b = Math.min(b, .32*Math.min(w, h, d));
    for(let a = 0; a < 3; a++) for(const sg of [-1, 1]) for(const u of [-1, 1]) for(const v of [-1, 1]){
      const p = [0, 0, 0], n = [0, 0, 0], A = (a + 1) % 3, B = (a + 2) % 3;
      p[a] = sg*H[a]; p[A] = u*(H[A] - b); p[B] = v*(H[B] - b); n[a] = sg;
      const c = [0, 0, 0]; c[a] = sg; c[A] = u; c[B] = v; id[a + ':' + c.join()] = push(s, p, n);
    }
    const at = (a, c) => id[a + ':' + c.join()];
    const tri = (A, B, C, out) => { // wind it so that it faces out
      const g = k => V(s.p[k*3], s.p[k*3 + 1], s.p[k*3 + 2]), a = g(A), n = g(B).sub(a).cross(g(C).sub(a));
      n.dot(V(...out)) >= 0 ? s.i.push(A, B, C) : s.i.push(A, C, B); };
    for(let a = 0; a < 3; a++) for(const sg of [-1, 1]){
      const A = (a + 1) % 3, B = (a + 2) % 3, q = (u, v) => { const c = [0, 0, 0]; c[a] = sg; c[A] = u; c[B] = v; return at(a, c); }, o = [0, 0, 0]; o[a] = sg;
      tri(q(-1, -1), q(1, -1), q(1, 1), o); tri(q(-1, -1), q(1, 1), q(-1, 1), o);
    }
    for(let a = 0; a < 3; a++){ // twelve edges: along axis a, between the faces of the other two
      const A = (a + 1) % 3, B = (a + 2) % 3;
      for(const u of [-1, 1]) for(const v of [-1, 1]){ const c0 = [0, 0, 0], c1 = [0, 0, 0]; c0[a] = -1; c1[a] = 1; c0[A] = c1[A] = u; c0[B] = c1[B] = v; const o = [0, 0, 0]; o[A] = u; o[B] = v;
        tri(at(A, c0), at(A, c1), at(B, c1), o); tri(at(A, c0), at(B, c1), at(B, c0), o); } }
    for(const x of [-1, 1]) for(const y of [-1, 1]) for(const z of [-1, 1]){ const c = [x, y, z]; tri(at(0, c), at(1, c), at(2, c), c); }
    return s;
  }
  function plainBox(w, h, d){ return fromGeo(GEO.box, w, h, d, true); }
  function fromGeo(g, sx, sy, sz, flat){ // the prototype's own shape, scaled; flat or its own normals
    const q = flat && g.index ? g.toNonIndexed() : g.clone(); q.scale(sx, sy, sz); if(flat){ q.deleteAttribute('normal'); } q.computeVertexNormals();
    const s = S(); s.p = Array.from(q.attributes.position.array); s.n = Array.from(q.attributes.normal.array); s.i = q.index ? Array.from(q.index.array) : s.p.map((_, i) => i).slice(0, s.p.length/3); return s;
  }
  const balls = {};
  function ball(rx, ry, rz, detail, shape){ if(LOD) detail = Math.max(rx, ry, rz) > .17 ? Math.max(1, detail - 1) : 0;
    const key = detail; if(!balls[key]){ // a round ball of welded triangles
      const g = new THREE.IcosahedronGeometry(1, detail === 3 ? 3 : detail), P = g.attributes.position, m = new Map(), v = [], ix = [];
      for(let i = 0; i < P.count; i++){ const k = [P.getX(i), P.getY(i), P.getZ(i)].map(x => Math.round(x*1e4)).join(); if(!m.has(k)){ m.set(k, v.length); v.push([P.getX(i), P.getY(i), P.getZ(i)]); } ix.push(m.get(k)); }
      balls[key] = {v, ix}; }
    const {v, ix} = balls[key], s = S();
    for(const q of v){ let [x, y, z] = q; let nx = x/rx, ny = y/ry, nz = z/rz; const l = Math.hypot(nx, ny, nz) || 1; let p = [x*rx, y*ry, z*rz]; if(shape) p = shape(p, q); push(s, p, [nx/l, ny/l, nz/l]); }
    s.i = ix.slice(); if(shape) smooth(s); return s;
  }
  function smooth(s){ // normals from the triangles, for shapes that were bent
    const n = new Float64Array(s.p.length), a = V(), b = V(), c = V();
    for(let k = 0; k < s.i.length; k += 3){ const [i, j, l] = [s.i[k], s.i[k + 1], s.i[k + 2]]; a.fromArray(s.p, i*3); b.fromArray(s.p, j*3).sub(a); c.fromArray(s.p, l*3).sub(a); b.cross(c); for(const t of [i, j, l]){ n[t*3] += b.x; n[t*3 + 1] += b.y; n[t*3 + 2] += b.z; } }
    for(let k = 0; k < n.length; k += 3){ const l = Math.hypot(n[k], n[k + 1], n[k + 2]) || 1; s.n[k] = n[k]/l; s.n[k + 1] = n[k + 1]/l; s.n[k + 2] = n[k + 2]/l; }
    return s;
  }
  /* a turned shape: rings [y, r, hard?] from the bottom up; a hard ring splits its normals; capped at both ends */
  function turned(rings, seg, sx = 1, sz = 1, facet){ if(LOD){ seg = Math.max(5, Math.round(seg*.5)); if(rings.length === 4) rings = [[rings[0][0], 1, 1], [rings[3][0], 1, 1]].map((r, k) => k && rings[3][1] < .05 ? [r[0], rings[3][1]] : r); }
    const s = S(), R = rings.length, slopes = [];
    for(let k = 0; k < R - 1; k++){ const dy = rings[k + 1][0] - rings[k][0], dr = rings[k + 1][1] - rings[k][1], l = Math.hypot(dy, dr) || 1; slopes.push([dy/l, -dr/l]); }
    const ring = (y, r, nr, ny) => { const f = s.p.length/3; for(let j = 0; j < seg; j++){ const a = j/seg*Math.PI*2, x = Math.sin(a), z = Math.cos(a), nx = x*nr/sx, nz = z*nr/sz, l = Math.hypot(nx, ny, nz) || 1; push(s, [x*r*sx, y, z*r*sz], [nx/l, ny/l, nz/l]); } return f; };
    let low = [];
    for(let k = 0; k < R - 1; k++){ const [n0, m0] = slopes[k], pv = slopes[k - 1], nx = slopes[k + 1];
      const av = (a, b) => { const x = a[0] + b[0], y = a[1] + b[1], l = Math.hypot(x, y) || 1; return [x/l, y/l]; };
      const nb = pv && !rings[k][2] ? av(pv, slopes[k]) : slopes[k], nt = nx && !rings[k + 1][2] ? av(slopes[k], nx) : slopes[k];
      const a = pv && !rings[k][2] && low.length ? low[k] : ring(rings[k][0], rings[k][1], nb[0], nb[1]), b = ring(rings[k + 1][0], rings[k + 1][1], nt[0], nt[1]); low[k + 1] = b;
      for(let j = 0; j < seg; j++){ const q = (j + 1) % seg; if(rings[k][1] > 1e-4) s.i.push(a + j, a + q, b + q); if(rings[k + 1][1] > 1e-4) s.i.push(a + j, b + q, b + j); } }
    for(const [k, dir] of [[0, -1], [R - 1, 1]]) if(rings[k][1] > 1e-3){ const f = ring(rings[k][0], rings[k][1], 0, dir), c = push(s, [0, rings[k][0], 0], [0, dir, 0]); for(let j = 0; j < seg; j++){ const q = (j + 1) % seg; dir > 0 ? s.i.push(c, f + j, f + q) : s.i.push(c, f + q, f + j); } }
    return facet ? hard(s) : s;
  }
  function hard(s){ // every triangle on its own, with its own flat normal
    const o = S(), a = V(), b = V(), c = V();
    for(let k = 0; k < s.i.length; k += 3){ const t = [s.i[k], s.i[k + 1], s.i[k + 2]].map(i => [s.p[i*3], s.p[i*3 + 1], s.p[i*3 + 2]]); a.fromArray(t[0]); b.fromArray(t[1]).sub(a); c.fromArray(t[2]).sub(a); b.cross(c); if(b.lengthSq() < 1e-14) continue; b.normalize(); for(const p of t) o.i.push(push(o, p, [b.x, b.y, b.z])); }
    return o;
  }
  /* a lofted shape: rounded-rectangle slices [y, half-width, half-depth, dx, dz, round 0..1] from the bottom up */
  function loft(slices, seg = 12, caps = true){ if(LOD){ seg = Math.max(5, Math.round(seg*.5)); if(slices.length > 5) slices = slices.filter((_, k) => k % 2 === 0 || k === slices.length - 1); }
    const s = S(), n = slices.length;
    for(const [y, w, d, dx = 0, dz = 0, rd = .55] of slices) for(let j = 0; j < seg; j++){ const a = (j + .5)/seg*Math.PI*2, x = Math.sin(a), z = Math.cos(a), e = 1/(rd*2 + (1 - rd)*5), k = Math.pow(Math.pow(Math.abs(x), 1/e) + Math.pow(Math.abs(z), 1/e), -e); push(s, [dx + x*k*w, y, dz + z*k*d], [0, 0, 0]); }
    for(let k = 0; k < n - 1; k++) for(let j = 0; j < seg; j++){ const q = (j + 1) % seg, a = k*seg, b = a + seg; s.i.push(a + j, a + q, b + q, a + j, b + q, b + j); }
    if(caps) for(const [k, up] of [[0, false], [n - 1, true]]){ const [y, , , dx = 0, dz = 0] = slices[k], c = push(s, [dx, y, dz], [0, 0, 0]); for(let j = 0; j < seg; j++){ const q = (j + 1) % seg, f = k*seg; up ? s.i.push(c, f + j, f + q) : s.i.push(c, f + q, f + j); } }
    return smooth(s);
  }
  const cubes = {};
  function pillow(w, h, d, e = 3.4){ // a plump block for beasts' bodies: a box blown up like a cushion
    const big = Math.max(w, h, d), N = LOD ? 2 : big > 1.8 ? 6 : big > 1.2 ? 5 : 4; let cube = cubes[N]; if(!cube){ const v = [], ix = [], m = new Map(), id = q => { const k = q.map(x => Math.round(x*1e3)).join(); if(!m.has(k)){ m.set(k, v.length); v.push(q); } return m.get(k); };
      for(let a = 0; a < 3; a++) for(const sg of [-1, 1]) for(let i = 0; i < N; i++) for(let j = 0; j < N; j++){ const q = (u, t) => { const c = [0, 0, 0]; c[a] = sg; c[(a + 1) % 3] = Math.tan((u/N*2 - 1)*.7854); c[(a + 2) % 3] = Math.tan((t/N*2 - 1)*.7854); return id(c); }; const A = q(i, j), B = q(i + 1, j), C = q(i + 1, j + 1), D = q(i, j + 1); sg > 0 ? ix.push(A, B, C, A, C, D) : ix.push(A, C, B, A, D, C); }
      cube = cubes[N] = {v, ix}; }
    const s = S(); for(const q of cube.v){ const l = Math.pow(Math.pow(Math.abs(q[0]), e) + Math.pow(Math.abs(q[1]), e) + Math.pow(Math.abs(q[2]), e), -1/e); push(s, [q[0]*l*w/2*1.04, q[1]*l*h/2*1.04, q[2]*l*d/2*1.04], [0, 0, 0]); }
    s.i = cube.ix.slice(); return smooth(s); }
  function merge(...a){ const o = S(); for(const s of a){ const f = o.p.length/3; for(const v of s.p) o.p.push(v); for(const v of s.n) o.n.push(v); for(const i of s.i) o.i.push(i + f); } return o; }
  function moved(s, x, y, z, rx = 0, ry = 0, rz = 0){ const m = new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(rx, ry, rz)), v = V(); for(let k = 0; k < s.p.length; k += 3){ v.fromArray(s.p, k).applyMatrix4(m); s.p[k] = v.x + x; s.p[k + 1] = v.y + y; s.p[k + 2] = v.z + z; v.fromArray(s.n, k).applyMatrix4(m); s.n[k] = v.x; s.n[k + 1] = v.y; s.n[k + 2] = v.z; } return s; }

  /* ---- the finer version of one of the prototype's parts, w x h x d metres (radii for the round ones) ---- */
  function axis(s, L){ // turned about y: lay it along axis L (its u, v on the next two)
    if(L === 1){ for(const a of [s.p, s.n]) for(let k = 0; k < a.length; k += 3){ const x = a[k], z = a[k + 2]; a[k] = z; a[k + 2] = x; } for(let k = 0; k < s.i.length; k += 3){ const t = s.i[k]; s.i[k] = s.i[k + 1]; s.i[k + 1] = t; } return s; }
    for(const a of [s.p, s.n]) for(let k = 0; k < a.length; k += 3){ const [x, y, z] = [a[k], a[k + 1], a[k + 2]]; const q = [0, 0, 0]; q[L] = y; q[(L + 1) % 3] = x; q[(L + 2) % 3] = z; a[k] = q[0]; a[k + 1] = q[1]; a[k + 2] = q[2]; }
    const c = V(), n = V(), a = V(), b = V(); a.fromArray(s.p, s.i[0]*3); b.fromArray(s.p, s.i[1]*3).sub(a); c.fromArray(s.p, s.i[2]*3).sub(a); n.fromArray(s.n, s.i[0]*3); if(b.cross(c).dot(n) < 0) for(let k = 0; k < s.i.length; k += 3){ const t = s.i[k]; s.i[k] = s.i[k + 1]; s.i[k + 1] = t; }
    return s; }
  function blade(D, L, end){ // a blade: a ridge down the middle, keen edges, a point at the far end (end: 1 or -1; 2: no point, another piece goes on)
    const A = (L + 1) % 3, B = (L + 2) % 3, wide = D[A] >= D[B] ? A : B, thin = wide === A ? B : A, h = D[L]/2, w = D[wide]/2*1.12, t = Math.max(.018, D[thin]/2), dir = end < 0 ? -1 : 1, s = S();
    const at = (l, a, b) => { const q = [0, 0, 0]; q[L] = l*dir; q[wide] = a; q[thin] = b; return q; }, tip = end === 2 ? 0 : Math.min(h*.55, w*2.2);
    const rs = [[-h, w*.86], [h - tip, w]].map(([l, k]) => [at(l, k, 0), at(l, 0, t), at(l, -k, 0), at(l, 0, -t)]), pt = tip ? at(h, 0, 0) : null, q = (a, b, c) => { const f = s.p.length/3; for(const p of [a, b, c]) push(s, p, [0, 0, 0]); s.i.push(f, f + 1, f + 2); };
    for(let j = 0; j < 4; j++){ const m = (j + 1) % 4; q(rs[0][j], rs[0][m], rs[1][m]); q(rs[0][j], rs[1][m], rs[1][j]); if(pt) q(rs[1][j], rs[1][m], pt); } q(rs[0][0], rs[0][2], rs[0][1]); q(rs[0][0], rs[0][3], rs[0][2]); if(!pt){ q(rs[1][0], rs[1][1], rs[1][2]); q(rs[1][0], rs[1][2], rs[1][3]); }
    const c = V(), a = V(), b = V(); for(let k = 0; k < s.i.length; k += 3){ a.fromArray(s.p, s.i[k]*3); b.fromArray(s.p, s.i[k + 1]*3); c.fromArray(s.p, s.i[k + 2]*3); const n = b.clone().sub(a).cross(c.clone().sub(a)), m = a.add(b).add(c); m.setComponent(L, m.getComponent(L)*.02); if(n.dot(m) < 0){ const z = s.i[k]; s.i[k] = s.i[k + 1]; s.i[k + 1] = z; } }
    return hard(s); }
  function refine(kind, g, sx, sy, sz, facet, o = {}){
    const mx = Math.max(sx, sy, sz), mn = Math.min(sx, sy, sz);
    if(kind === 'box'){ if(mx < .05) return plainBox(sx, sy, sz);
      if(o.beast && mn > .16) return pillow(sx, sy, sz);
      const L = sx === mx ? 0 : sy === mx ? 1 : 2, D = [sx, sy, sz], u = D[(L + 1) % 3], v = D[(L + 2) % 3], lo = Math.min(u, v), hi = Math.max(u, v);
      if(o.beast && !facet && !o.blade && lo > .07 && lo > hi*.6) return pillow(sx, sy, sz, 2.9); // a leg, a snout
      if(!facet && mx > .34 && mx > hi*5 && hi < .13 && lo > hi*.7) return axis(turned([[-mx/2, .8], [-mx/2 + .02, 1.08], [mx/2 - .02, 1.08], [mx/2, .8]], 8, u*.54, v*.54), L); // a shaft is round
      if(o.blade && mx > .3 && mx > hi*2.6 && hi < .26 && lo < .1) return blade(D, L, o.blade); return box(sx, sy, sz, facet ? .012 : mn > .3 ? .075 : mn > .12 ? .04 : .022); }
    if(kind === 'ico' || kind === 'ico1'){ if(facet) return fromGeo(g, sx, sy, sz, true); return ball(sx, sy, sz, mx > .42 ? 3 : mx > .11 ? 2 : mx > .035 ? 1 : 0); }
    if(kind === 'cyl' || kind === 'cyl10' || kind === 'wheel'){ const r = Math.max(sx, sz), seg = facet ? 7 : r > .5 ? 26 : r > .3 ? 18 : r > .1 ? 14 : r > .035 ? 8 : 6, b = Math.min(.035, sy*.3, r*.35);
      return turned(sy < .02 ? [[-sy/2, 1], [sy/2, 1]] : [[-sy/2, 1 - b/r], [-sy/2 + b, 1], [sy/2 - b, 1], [sy/2, 1 - b/r]], seg, sx, sz, facet); }
    if(kind === 'cone'){ const r = Math.max(sx, sz), seg = facet ? 6 : r > .3 ? 18 : r > .1 ? 12 : r > .04 ? 8 : 6;
      if(!facet && r >= .4 && sy >= .95) return turned([[-sy/2, .86, 1], [-sy/2, 1], [-sy/2 + .05, 1.0], [-sy/2 + .14, .9], [-sy*.2, .7], [sy*.08, .56], [sy*.3, .42], [sy/2, .2]], seg, sx, sz); // a robe: a flared hem, drawn in at the waist
      if(!facet && o.hat) return turned([[-sy/2, .97], [-sy/2 + .02, 1.05], [-sy*.3, 1.0], [-sy*.06, .9], [sy*.16, .7], [sy*.32, .44], [sy*.44, .2], [sy/2, 0]], seg, sx, sz); // a cap: full round the skull
      return turned(r < .05 || facet ? [[-sy/2, 1, 1], [sy/2, 0]] : [[-sy/2, .9], [-sy/2 + Math.min(.03, sy*.1), 1], [sy*.32, .24], [sy*.45, .09], [sy/2, 0]], seg, sx, sz, facet); }
    if(kind === 'bow' || kind === 'hook' || kind === 'coil'){ const q = g.parameters, t = new THREE.TorusGeometry(q.radius, q.tube*(kind === 'bow' ? 1.25 : 1.1), LOD ? 4 : 6, LOD ? 8 : kind === 'coil' ? 20 : 16, q.arc); return fromGeo(t, sx, sy, sz, false); }
    return fromGeo(g, sx, sy, sz, true); // dodecahedra, folded paper and shapes made for one fighter keep their facets
  }

  /* ---- what a surface is: 0 cloth and skin, 1 metal, 2 glowing ---- */
  const METALS = new Set([0xc9d0d8, 0x59606b, 0x3d3f45, 0x4c4f57, 0xc9ced6, 0x9aa2aa, 0xdde4ea, 0x5a5e66, 0x6d6f78, 0x6a6e76, 0x9098a0, 0xaab4be, 0x6e5230, 0xc8964a, 0xf2c94c, 0xf2b632, 0xf2c230, 0xc9d2e3, 0xf2c14e, 0xe6b63c, 0xc9a050, 0xa08040, 0xb8bec8, 0x4a4a52, 0x8a8f98]);
  const GLOWS = new Set([0xff8a2a, 0xffe08a, 0xffb02e, 0xff7a20, 0xffc04a, 0xff5a10, 0xff5a1a, 0xffa03a, 0xffe27a, 0x7ff0ff, 0x7fe9ff, 0xffc24a, 0x9dffcf, 0x6ee07a, 0xffe25a, 0x9ef07a]);

  const lum = c => { const r = (c >> 16 & 255)/255, g = (c >> 8 & 255)/255, b = (c & 255)/255; return .3*r + .59*g + .11*b; };
  const mul = (c, k) => { const f = v => Math.max(0, Math.min(255, Math.round(v*k))); return f(c >> 16 & 255) << 16 | f(c >> 8 & 255) << 8 | f(c & 255); };
  const mix = (a, b, t) => { const f = s => Math.round((a >> s & 255)*(1 - t) + (b >> s & 255)*t); return f(16) << 16 | f(8) << 8 | f(0); };

  /* ---- a fighter ---- */
  function build(type, lod = 0){ LOD = lod;
    const roots = [0, 1].map(t => raw(type, t)), rig = rigOf(type), names = PIVOTS[rig], race = (DEFS[type] || {}).race || 'human', facet = !!FACET[race] && type !== 'mammoth';
    const scale = roots[0].scale.x; for(const r of roots){ r.scale.set(1, 1, 1); r.position.set(0, 0, 0); r.rotation.set(0, 0, 0); r.updateMatrixWorld(true); }
    const lists = roots.map(r => { const a = []; r.traverse(o => { if(o.isMesh) a.push(o); }); return a; });
    /* the head grows a little and turns on a bone of its own */
    const bones = [{name:'root', parent:-1, node:roots[0]}], of = new Map([[roots[0], 0]]);
    const add = (name, node, parent, at) => { bones.push({name, parent, node, at}); return bones.length - 1; };
    roots[0].traverse(o => { if(o !== roots[0] && o.name && (names.includes(o.name) || o.name === 'tail')){ let p = o.parent; while(!of.has(p)) p = p.parent; of.set(o, add(o.name, o, of.get(p))); } });
    const by = n => bones.findIndex(b => b.name === n), W = {}; // W: bend a limb: {bone, low, y}
    const parts = [];
    const human = rig === 'human';
    const heads = lists[0].filter(m => m.userData.tag === 'head'), head = heads[0], HEAD = human ? 1.3 : 1;
    let headW = null, headB = -1;
    if(head){ const p = V().setFromMatrixPosition(head.matrixWorld), r = V().setFromMatrixScale(head.matrixWorld); headW = {p, r, neck:p.y - r.y*.9}; let o = head.parent; while(!of.has(o)) o = o.parent; headB = add('headB', null, of.get(o), V(p.x, headW.neck, p.z)); }
    for(const sd of ['L', 'R']){ // knees and elbows
      const l = by('leg' + sd), a = by('arm' + sd);
      const shin = l > 0 && human ? bones[l].node.children.find(o => o.isMesh) : null; if(shin && shin.scale.y > .1){ const k = shin.scale.y*.5; W[l] = {low:add('knee' + sd, null, l, V(0, -k, .0)), y:-k}; }
      if(a > 0 && human){ W[a] = {low:add('elbow' + sd, null, a, V(0, -.27, 0)), y:-.27}; W[a].hand = add('wrist' + sd, null, W[a].low, V(0, -.28, 0)); } }
    if(GAITS[type]) for(let i = 0; i < 4; i++){ // four-legged ones: a knee in each foreleg, a hock in each hind one
      const l = by('leg' + i), H = V().setFromMatrixPosition(bones[l].node.matrixWorld).y, q = GAITS[type][i < 2 ? 'fore' : 'hind'], j = q.find(r => r[5] === 'joint'); W[l] = {H, y:j[0]*H - H, soft:.2*H}; W[l].low = add('shin' + i, null, l, V(0, W[l].y, j[3]*H)); }
    const inv = new Map(); for(const [n, i] of of) inv.set(i, new THREE.Matrix4().copy(n.matrixWorld).invert());
    lists[0].forEach((m, k) => {
      const kind = kindOf.get(m.geometry), tag = m.userData.tag; let o = m.parent; while(!of.has(o)) o = o.parent; let bone = of.get(o);
      const M = new THREE.Matrix4().multiplyMatrices(inv.get(bone), m.matrixWorld); // in the space of its bone
      const X = V(), Y = V(), Z = V(); M.extractBasis(X, Y, Z); const sx = X.length(), sy = Y.length(), sz = Z.length();
      const R = new THREE.Matrix4().makeBasis(X.divideScalar(sx || 1), Y.divideScalar(sy || 1), Z.divideScalar(sz || 1)).setPosition(V().setFromMatrixPosition(M));
      const c0 = m.material.color.getHex(), c1 = lists[1][k].material.color.getHex(); let inHead = false;
      { let q = m; while(q){ if(q === head){ inHead = true; break; } q = q.parent; } }
      parts.push({kind, geo:m.geometry, sx, sy, sz, R, bone, c0, c1, tag, inHead, own:o, first:m.parent === o && o.children.filter(z => z.isMesh).indexOf(m)});
    });
    /* what a hand holds turns with the wrist, all of it together */
    if(human && type !== 'harpy' && type !== 'owl') for(const sd of ['L', 'R']){ const a = by('arm' + sd), mine = parts.filter(p => p.bone === a && p.first !== 0 && p.first !== 1), at = p => { const c = V().setFromMatrixPosition(p.R); return {y:c.y, r:Math.hypot(c.x, c.z), z:Math.max(p.sx, p.sy, p.sz)}; }, long = mine.some(p => at(p).z > .5 && at(p).y > -1.2);
      for(const p of mine){ const q = at(p); p.held = long ? !(q.y > -.5 && q.y < .18 && q.r < .15 && q.z < .4) : q.y < -.6 || q.r > .15 && q.y < -.3; } }
    if(head) for(const p of parts) if(p.inHead === true && p.kind === 'cone' && p.sx > headW.r.x*.8 && p.sz > headW.r.z*.8){ const c = V().setFromMatrixPosition(p.R), up = V().setFromMatrixColumn(p.R, 1); p.hat = Math.hypot(c.x - headW.p.x, c.z - headW.p.z) < headW.r.x*.3 && c.y > headW.p.y && up.y > .9; }
    /* the eyes hang on a bone of their own, so that they can blink: those the face draws (see face), else each pair of small things that look forward from the head */
    let eyesB = -1; const eyesAt = (parent, y, z) => { if(eyesB < 0) eyesB = add('eyes', null, parent, V(0, y, z)); };
    if(!head || !drawnEyes(race, type)) lookOut(type, parts, BEASTEYES[type] ? null : head, BEASTEYES[type] ? null : headW, bones);
    const covered = head && parts.some(p => p.inHead && p.tag !== 'head' && Math.min(p.sx, p.sz)*(p.kind === 'box' ? .5 : 1) > headW.r.x*.88 && V().setFromMatrixPosition(p.R).y > headW.p.y + headW.r.y*.25 && p.sy > headW.r.y*.18);
    /* hats, manes and hoods hung on the trunk beside the head move with it too */
    if(head) for(const p of parts) if(!p.inHead && p.bone === bones[headB].parent && !p.tag){ const c = V().setFromMatrixPosition(p.R); if(c.y > headW.p.y - headW.r.y*.35 && Math.hypot(c.x, c.z) < .34 && c.y < headW.p.y + .8 && p.sy < .8 && human && type !== 'bomber') p.inHead = 2; }
    const out = {type, rig, race, scale, bones, mesh:{p:[], n:[], c:[], t:[], b0:[], b1:[], w:[], k:[], i:[]}, tris:0};
    const teamOf = (a, b) => { for(const k of ['main', 'dark', 'light']) if(a === TEAM_COL[0][k] && b === TEAM_COL[1][k]) return {main:1, dark:2, light:3}[k]; return 0; };
    const emit = (s, R, bone, c0, c1, o = {}) => { // o: bend, vcol(i,p)->colour, metal/glow
      const m = out.mesh, f = m.p.length/3, v = V(), n = V(), N = new THREE.Matrix3().getNormalMatrix(R), t = o.team !== undefined ? o.team : teamOf(c0, c1), kd = o.k !== undefined ? o.k : METALS.has(c0) ? 1 : GLOWS.has(c0) ? 2 : 0;
      for(let k = 0; k < s.p.length; k += 3){ v.fromArray(s.p, k).applyMatrix4(R); n.fromArray(s.n, k).applyMatrix3(N).normalize();
        if(o.head){ v.sub(o.head.c).multiplyScalar(HEAD).add(o.head.c); }
        let b0 = bone, b1 = bone, w = 1; const L = W[bone];
        if(L && o.bend === 'hand') b0 = b1 = L.hand; else if(L && o.bend === 'low') b0 = b1 = L.low; else if(L && o.bend !== 'top'){ const u = Math.max(0, Math.min(1, (v.y - L.y)/(L.soft || .09) + .5)); b1 = L.low; w = u; if(w === 0){ b0 = L.low; w = 1; } }
        if(o.head) b0 = b1 = headB;
        if(o.eye && eyesB >= 0) b0 = b1 = eyesB;
        m.p.push(v.x, v.y, v.z); m.n.push(n.x, n.y, n.z); m.b0.push(b0); m.b1.push(b1); m.w.push(w); m.c.push(o.vcol ? o.vcol(k/3, s) : c0); m.t.push(t); m.k.push(kd); }
      for(const i of s.i) m.i.push(i + f); };
    const ctx = {eyesAt, covered, type, rig, race, facet, parts, emit, W, bones, by, head:headW && {c:V(headW.p.x, headW.neck, headW.p.z)}, headW, headB, human};
    if(CLOTHED.has(type)) drape(ctx);
    if(GAITS[type]) fourLegs(ctx);
    for(const p of parts){ if(Math.max(p.sx, p.sy, p.sz) < .012 || p.skip) continue;
      const o = {head:p.inHead ? ctx.head : null, eye:p.eye}; let s = null;
      if(p.eye) p.inHead ? eyesAt(headB, (p.eye.y - headW.neck)*HEAD, (p.eye.z - headW.p.z)*HEAD) : eyesAt(p.bone, p.eye.y, p.eye.z);
      if(human && p.tag !== 'head') s = shaped(p, ctx, o); else if(p.tag === 'head') s = face(p, ctx, o);
      if(s === false) continue;
      if(!s && p.eye && !human && p.kind === 'box') s = ball(p.sx*.58, p.sy*.58, p.sz*.58, p.sx > .1 ? 2 : 1); // a beast's eyes are round
      if(!s){ s = refine(p.kind, p.geo, p.sx, p.sy, p.sz, facet, {beast:!human && /beast|rider/.test(rig) && race !== 'paper' && race !== 'jelly', hat:p.inHead && human && p.hat, blade:METALS.has(p.c0) || p.c0 === 0xe8ecf2 ? bladeEnd(p, parts) : 0}); if(W[p.bone] && !p.inHead){ const c = V().setFromMatrixPosition(p.R); o.bend = p.held ? 'hand' : o.bend || (c.y < W[p.bone].y - .02 || (p.R.elements && Math.abs(c.z) > .3) ? 'low' : 'top'); } }
      emit(s, p.R, p.bone, p.c0, p.c1, o); }
    if(human) extras(ctx);
    /* into the space of the whole model, standing in its rest pose */
    rest(out, of); inOrder(out); shade(out); for(const b of bones) delete b.node; out.tris = out.mesh.i.length/3; return out;
  }

  /* ---- a saddle cloth: the prototype's boxes stood half inside the round bodies; this one lies over the back and hangs down the sides ---- */
  const CLOTHED = new Set(['beast', 'mammoth', 'stag', 'basilisk', 'griffin', 'rider', 'steppe', 'dragon', 'drakeling', 'hound']);
  function drape(x){
    const {parts, bones, emit} = x, at = p => V().setFromMatrixPosition(p.R), T = k => p => p.c0 === TEAM_COL[0][k] && p.c1 === TEAM_COL[1][k], body = p => bones[p.bone].name === 'body', main = T('main'), light = T('light');
    const lead = parts.filter(p => body(p) && main(p) && p.kind === 'box' && Math.abs(at(p).x) < .01 && p.sz < p.sx*1.6).sort((a, b) => b.sx*b.sz - a.sx*a.sz)[0]; if(!lead) throw new Error('no cloth on ' + x.type);
    const zc = at(lead).z, group = parts.filter(p => body(p) && p.kind === 'box' && (main(p) || light(p)) && Math.abs(at(p).z - zc) < .035), hem = group.find(light), len = Math.max(...group.map(p => p.sz)), low = Math.min(...group.map(p => at(p).y - p.sy/2)); for(const p of group) p.skip = true;
    const hide = parts.filter(p => body(p) && p.c0 === p.c1 && /box|ico/.test(p.kind) && Math.min(p.sx, p.sy, p.sz) > (x.type === 'hound' ? .1 : .15) && Math.abs(at(p).x) < .02).map(p => { const s = refine(p.kind, p.geo, p.sx, p.sy, p.sz, false, {beast:x.race !== 'paper'}), v = V(); for(let k = 0; k < s.p.length; k += 3){ v.fromArray(s.p, k).applyMatrix4(p.R); s.p[k] = v.x; s.p[k + 1] = v.y; s.p[k + 2] = v.z; } return s; });
    const K = LOD ? 3 : 7, N = LOD ? 2 : 6, big = len/1.4, over = .015 + .038*big, band = Math.max(.045, .13*big), rows = [];
    for(let i = 0; i <= N; i++){ const z = zc + (i/N - .5)*len, cut = []; // where this slice of the body ends
      for(const zz of [z, z - len/N*.6, z + len/N*.6]) for(const s of hide) for(let k = 0; k < s.i.length; k += 3){ const q = [0, 1, 2].map(j => { const a = s.i[k + j]*3; return [s.p[a], s.p[a + 1], s.p[a + 2] - zz]; }); for(let j = 0; j < 3; j++){ const a = q[j], b = q[(j + 1) % 3]; if(a[2] > 0 !== b[2] > 0){ const t = a[2]/(a[2] - b[2]); cut.push([Math.abs(a[0] + (b[0] - a[0])*t), a[1] + (b[1] - a[1])*t]); } } }
      if(!cut.length) throw new Error('nothing under the cloth of ' + x.type); const top = Math.max(...cut.map(c => c[1])); cut.push([0, top]); cut.sort((a, b) => a[0] - b[0] || b[1] - a[1]);
      const line = []; for(const c of cut){ while(line.length > 1){ const [a, b] = line.slice(-2); if((b[0] - a[0])*(c[1] - a[1]) - (b[1] - a[1])*(c[0] - a[0]) >= 0) line.pop(); else break; } line.push(c); } // taut over the back
      const way = [[0, top]]; for(const c of line.slice(1)){ if(c[1] <= low){ const a = way[way.length - 1], t = (a[1] - low)/(a[1] - c[1] || 1); way.push([a[0] + (c[0] - a[0])*t, low]); break; } way.push(c); } const e = way[way.length - 1]; if(e[1] > low) way.push([e[0] + .03*big, low]); // and straight down from the widest place
      const L = way.slice(1).reduce((s, c, j) => s + Math.hypot(c[0] - way[j][0], c[1] - way[j][1]), 0), on = d => { for(let j = 1; j < way.length; j++){ const a = way[j - 1], b = way[j], l = Math.hypot(b[0] - a[0], b[1] - a[1]); if(d <= l || j === way.length - 1){ const t = l ? Math.min(1, d/l) : 0; return [a[0] + (b[0] - a[0])*t, a[1] + (b[1] - a[1])*t, l ? -(b[1] - a[1])/l : 0, l ? (b[0] - a[0])/l : 1]; } d -= l; } };
      const side = []; for(let j = 0; j <= K; j++) side.push(on((L - band)*j/K)); side.push(on(L)); side[0][2] = 0; side[0][3] = 1; rows.push({z, side}); }
    const sheet = (from, to, out) => { const s = S(), cols = [], m = new THREE.Matrix4(); for(let j = from; j <= to; j++) cols.push(j); // from, to: columns, 0 on the spine, to either side
      const pt = (i, j, o) => { const {z, side} = rows[i], q = side[Math.abs(j)], sg = j < 0 ? -1 : 1; return [sg*(q[0] + q[2]*o), q[1] + q[3]*o, z]; }, R = [[0, -.05*big - .01], ...rows.map((_, i) => [i, out]), [N, -.05*big - .01]], C = [[from, -.05*big - .01], ...cols.map(j => [j, out]), [to, -.05*big - .01]];
      for(const [i, a] of R) for(const [j, b] of C) push(s, pt(i, j, Math.min(a, b)), [0, 0, 0]); const w = C.length; for(let i = 0; i + 1 < R.length; i++) for(let j = 0; j + 1 < w; j++){ const a = i*w + j; s.i.push(a, a + w, a + 1, a + 1, a + w, a + w + 1); }
      emit(smooth(s), m, lead.bone, ...(Math.max(-from, to) > K && hem ? [hem.c0, hem.c1] : [lead.c0, lead.c1]), {}); };
    sheet(-K, K, over); for(const sg of [-1, 1]) sg > 0 ? sheet(K, K + 1, over*1.35) : sheet(-K - 1, -K, over*1.35);
  }

  /* ---- beasts' legs: the prototype's were a block on a block; these have a shoulder or a haunch, a joint, a slim shin and a hoof or a paw ----
     slices from the ground up, all in shares of the leg's height: [height, half-width, half-depth, forward, colour (0 the thigh's, 1 the shin's, 2 the hoof's), 'joint'] */
  const HORSE = {
    fore:[[0, .078, .1, .022, 2], [.03, .082, .104, .022, 2], [.115, .058, .072, .008, 2], [.1, .055, .064, .008, 1], [.17, .062, .07, 0, 1], [.25, .049, .054, 0, 1], [.37, .05, .056, 0, 1], [.46, .064, .07, .006, 1, 'joint'], [.55, .061, .069, .004, 1], [.53, .064, .072, .004, 0], [.68, .078, .1, 0, 0], [.86, .105, .152, -.01, 0], [1.02, .112, .175, -.02, 0], [1.14, .08, .13, -.02, 0]],
    hind:[[0, .076, .098, -.02, 2], [.03, .08, .102, -.02, 2], [.115, .056, .07, -.036, 2], [.1, .053, .063, -.036, 1], [.17, .06, .068, -.046, 1], [.27, .048, .055, -.062, 1], [.4, .052, .062, -.08, 1], [.49, .062, .08, -.088, 1, 'joint'], [.57, .061, .084, -.074, 1], [.55, .064, .087, -.076, 0], [.68, .085, .132, -.03, 0], [.84, .118, .19, .012, 0], [1.0, .132, .215, .03, 0], [1.15, .095, .15, .03, 0]]};
  const like = (g, w, d, foot) => { const f = r => r.map(q => { const z = q[4] === 2 && foot ? foot : [1, 1, 0]; return [q[0], q[1]*w*z[0], q[2]*d*z[1], q[3] + z[2], q[4], q[5]]; }); return {fore:f(g.fore), hind:f(g.hind)}; };
  const POST = { // heavy ones: pillars that still taper to an ankle
    fore:[[0, .2, .225, .03, 2], [.03, .212, .238, .03, 2], [.1, .2, .222, .022, 2], [.15, .168, .18, .01, 2], [.125, .162, .172, .01, 0], [.24, .152, .16, 0, 0], [.36, .16, .168, 0, 0], [.45, .172, .182, .008, 0, 'joint'], [.56, .176, .192, .004, 0], [.72, .2, .23, 0, 0], [.9, .222, .27, -.01, 0], [1.06, .2, .25, -.01, 0]],
    hind:[[0, .2, .225, .01, 2], [.03, .212, .238, .01, 2], [.1, .2, .222, 0, 2], [.15, .168, .18, -.014, 2], [.125, .162, .172, -.012, 0], [.24, .15, .16, -.032, 0], [.34, .156, .17, -.05, 0], [.44, .168, .19, -.056, 0, 'joint'], [.55, .182, .212, -.03, 0], [.7, .212, .262, .006, 0], [.88, .236, .3, .02, 0], [1.06, .21, .265, .02, 0]]};
  const GAITS = {rider:HORSE, steppe:HORSE, stag:like(HORSE, .82, .84), hound:like(HORSE, 1.35, 1.2, [1.02, 1.25, .05]), beast:POST, mammoth:like(POST, 1.12, 1.08), basilisk:{...like(POST, 1.34, 1.36, [1.12, 1.25, .06]), lean:.34}}; // lean: the thighs of a lizard come out of its sides
  function fourLegs(x){
    const at = p => V().setFromMatrixPosition(p.R).y;
    for(let n = 0; n < 4; n++){ const b = x.by('leg' + n), L = x.W[b], mine = x.parts.filter(p => p.bone === b && p.kind !== 'cone' && Math.min(p.sx, p.sy, p.sz) > .04).sort((p, q) => at(q) - at(p)); for(const p of mine) p.skip = true;
      const paint = [mine[0], mine.length > 2 ? mine[1] : mine[0], mine[mine.length - 1]], all = GAITS[x.type][n < 2 ? 'fore' : 'hind'], rows = LOD ? all.filter((r, i) => i % 2 === 0 || i === all.length - 1 || all[i - 1][4] !== r[4] || all[i + 1][4] !== r[4]) : all, seg = LOD ? 5 : 10, s = S();
      const lean = (GAITS[x.type].lean || 0)*(n % 2 ? -1 : 1);
      for(const [h, w, d, dz] of rows) for(let j = 0; j < seg; j++){ const a = (j + .5)/seg*Math.PI*2, sx = Math.sin(a), sz = Math.cos(a), e = 1/2.5, k = Math.pow(Math.pow(Math.abs(sx), 1/e) + Math.pow(Math.abs(sz), 1/e), -e); push(s, [(sx*k*w + lean*Math.max(0, h - .5))*L.H, h*L.H - L.H, (dz + sz*k*d)*L.H], [0, 0, 0]); }
      const bands = [[], [], []]; for(let k = 0; k + 1 < rows.length; k++){ if(rows[k][4] !== rows[k + 1][4]) continue; for(let j = 0; j < seg; j++){ const q = (j + 1) % seg, a = k*seg, c = a + seg; bands[rows[k][4]].push(a + j, a + q, c + q, a + j, c + q, c + j); } }
      const sole = push(s, [0, -L.H, rows[0][3]*L.H], [0, 0, 0]); for(let j = 0; j < seg; j++) bands[2].push(sole, (j + 1) % seg, j);
      const e = rows.length - 1, top = push(s, [lean*(rows[e][0] - .5)*L.H, (rows[e][0] + .05)*L.H - L.H, rows[e][3]*L.H], [0, 0, 0]); for(let j = 0; j < seg; j++) bands[0].push(top, e*seg + j, e*seg + (j + 1) % seg);
      s.i = bands.flat(); smooth(s);
      bands.forEach((ix, c) => { if(!ix.length) return; const m = new Map(), o = S(); for(const i of ix){ if(!m.has(i)) m.set(i, push(o, s.p.slice(i*3, i*3 + 3), s.n.slice(i*3, i*3 + 3))); o.i.push(m.get(i)); } const q = paint[c]; x.emit(o, new THREE.Matrix4(), b, q.c0, q.c1, {}); }); }
  }

  function bladeEnd(p, parts){ // where a blade's point goes: away from the grip, unless another piece carries on from there
    const D = [p.sx, p.sy, p.sz], L = D.indexOf(Math.max(...D)), e = [1, -1].map(k => { const v = [0, 0, 0]; v[L] = k*D[L]/2; return V(...v).applyMatrix4(p.R); });
    const near = e.map(v => parts.some(q => q !== p && q.own === p.own && V().setFromMatrixPosition(q.R).distanceTo(v) < Math.max(q.sx, q.sy, q.sz)*.5 + .06)); return near[0] && near[1] ? 2 : near[0] ? -1 : 1; }
  /* ---- people's bodies: trunk, limbs, belt ---- */
  const BARE = {undead:1, giant:1, lizard:1, wild:1, flora:1, jelly:1, gear:1, shroom:1, ice:1, sand:0, drake:1, gem:1};
  function shaped(p, x, o){
    const {type, race} = x, nm = x.bones[p.bone].name;
    if((nm === 'legL' || nm === 'legR') && p.first === 0 && p.kind === 'box'){ // a leg: thigh, knee, shin and a boot
      if(p.sy < .1) return false;
      const h = p.sy, w = p.sx/2, d = p.sz/2, thin = race === 'undead' && race !== 'wild', bare = BARE[race] || type === 'treant' || type === 'ginger' || type === 'harpy' || type === 'owl';
      const L = thin ? [[-h/2 + .03, w*.45, d*.4], [-h*.32, w*.42, d*.38], [-h*.08, w*.42, d*.4], [-.02, w*.62, d*.6], [.03, w*.62, d*.6], [h*.12, w*.42, d*.4], [h/2, w*.6, d*.6]]
        : [[-h/2 + .04, w*.8, d*.78], [-h*.28, w*.88, d*.86], [-h*.12, w*.86, d*.86], [0, w*.92, d*.94], [h*.14, w*1.0, d*1.0], [h*.36, w*1.1, d*1.06], [h/2, w*1.06, d*1.0]];
      const boot = bare ? mul(p.c0, .82) : race === 'elf' ? 0x5f7a3a : race === 'demon' || race === 'orc' ? 0x3a2a24 : race === 'dwarf' ? 0x4a3020 : 0x4b3626;
      const bw = w*(thin ? .8 : 1.12), fh = Math.min(.13, h*.24), foot = moved(box(bw*2, fh, d*3.0, .04), 0, -h/2 + fh/2, d*.42), cuff = bare ? null : moved(turned([[-.13, .86], [-.02, 1.0], [.03, 1.1], [.05, 1.02]], 12, w*1.12, d*1.1), 0, -h/2 + fh + .13, 0);
      x.emit(foot, p.R, p.bone, boot, boot, {bend:'low', team:0}); if(cuff && !thin) x.emit(cuff, p.R, p.bone, mul(boot, 1.12), mul(boot, 1.12), {bend:'low', team:0});
      return loft(L, 10, false);
    }
    if((nm === 'armL' || nm === 'armR') && p.first === 0 && p.kind === 'box'){ // an arm: shoulder, elbow and a forearm
      const h = p.sy, thin = race === 'undead' && type !== 'necro' && type !== 'reaper' && type !== 'plague', big = race === 'orc' || race === 'giant' || race === 'ice' ? 1.25 : race === 'elf' || race === 'fae' || race === 'star' ? .88 : 1, w = p.sx/2*big, d = p.sz/2*big;
      if(p.sy < .1) return false;
      return loft(thin ? [[-h/2, w*.5, d*.5], [-h*.12, w*.42, d*.42], [-.02, w*.62, d*.6], [.03, w*.62, d*.6], [h*.2, w*.44, d*.44], [h/2, w*.95, d*.95]]
        : [[-h/2 - .01, w*.8, d*.8], [-h*.36, w*.92, d*.92], [-h*.16, w*1.0, d*1.02], [-.01, w*.92, d*.96], [h*.14, w*1.02, d*1.06], [h*.34, w*1.22, d*1.2], [h*.47, w*1.18, d*1.14], [h/2 + .03, w*.7, d*.7]], 10);
    }
    if((nm === 'armL' || nm === 'armR') && p.first === 1 && p.kind === 'ico' && p.sx < .1){ // a hand: a mitten of a fist with a thumb
      const r = race === 'undead' ? .078 : race === 'orc' || race === 'giant' ? .125 : race === 'elf' || race === 'fae' ? .092 : .105, sd = nm === 'armL' ? 1 : -1; o.bend = 'low';
      if(!LOD) x.emit(moved(ball(r*.42, r*.62, r*.42, 1), sd*r*.55, .02, r*.62), p.R, p.bone, p.c0, p.c1, {bend:'low'});
      return ball(r*.92, r*1.08, r*.98, 2);
    }
    if(p.tag === 'torso'){ // a trunk: broad at the chest, drawn in at the waist
      const w = p.sx/2, h = p.sy, d = p.sz/2, thin = race === 'undead';
      if(thin) return loft([[-h/2, w*.8, d*.8], [-h*.3, w*.6, d*.62], [-h*.05, w*.95, d*1.0], [h*.25, w*1.12, d*1.12], [h*.42, w*1.1, d*1.02], [h/2 + .02, w*.6, d*.7]], 14);
      if(x.facet) return loft([[-h/2, w*.9, d*.9, 0, 0, .1], [-h*.2, w*.86, d*.9, 0, 0, .1], [h*.3, w*1.08, d*1.08, 0, 0, .1], [h/2, w*.8, d*.8, 0, 0, .1]], 12);
      return loft([[-h/2 - .02, w*.94, d*.96], [-h*.3, w*.86, d*.9], [-h*.1, w*.88, d*.96, 0, .005], [h*.16, w*1.06, d*1.12, 0, .01], [h*.36, w*1.12, d*1.06], [h*.47, w*.98, d*.88], [h/2 + .035, w*.56, d*.6]], 16);
    }
    if(p.tag === 'belt'){ x.belt = p; const s = loft([[-p.sy/2, p.sx*.47, p.sz*.49], [-p.sy*.3, p.sx*.5, p.sz*.53], [p.sy*.3, p.sx*.49, p.sz*.52], [p.sy/2, p.sx*.46, p.sz*.48]], 16);
      if(race !== 'undead' && race !== 'jelly' && race !== 'candy' && race !== 'shroom') x.emit(moved(box(.12, p.sy*1.05, .05, .015), 0, 0, p.sz*.52), p.R, p.bone, 0xf2c94c, 0xf2c94c, {team:0, k:1}); return s; }
    if(LOD && Math.max(p.sx, p.sy, p.sz) < .045) return false;
    if(p.tag === 'eye'){ return false; } // the face draws its own
    if(p.inHead && p.kind === 'box' && METALS.has(p.c0) && x.headW && p.sx > x.headW.r.x*1.7 && p.sz > x.headW.r.z*1.7 && race === 'human'){ // a steel cap: a dome with a rolled rim
      const w = p.sx*.5, h = p.sy, d = p.sz*.5; return turned([[-h*.5, 1.1], [-h*.42, 1.17], [-h*.3, 1.15], [-h*.24, 1.02], [h*.1, .98], [h*.36, .8], [h*.56, .5], [h*.66, .12], [h*.74, .1], [h*.8, .02]], 18, w, d); }
    return null;
  }
  /* ---- faces ---- */
  const drawnEyes = (race, type) => !['gear', 'candy', 'jelly', 'paper', 'lizard', 'shroom', 'goblin', 'wild'].includes(race) && type !== 'owl';
  const BEASTEYES = {dragon:[0xffd23a, 0x1a0e0a], drakeling:[0xffd23a, 0x1a0e0a], wasp:[0x24222a], beetle:[0xf2b630], kraken:[0xfff6e0, 0x1c1420], cicada:[0xd8322a], beast:[0xffffff, 0x111111], sprayer:[0xe8e0b0], tort:[0x2a1a1a]};
  function lookOut(type, parts, head, headW, bones){ // pairs of small round or square things, one on each side, that sit on the front of a head (or of a beast's own)
    const at = p => V().setFromMatrixPosition(p.R), got = []; for(const p of parts){ if(p.tag || head && p.inHead !== true) continue; const c = at(p), big = Math.max(p.sx, p.sy, p.sz); if(c.x < (headW ? Math.min(.05, headW.r.x*.2) : .02) || big > (headW ? headW.r.x*.62 : .21)) continue;
      const round = p.kind.startsWith('cyl'), tall = round ? p.sz : p.sy, dark = lum(p.c0) < .2; if(headW && ((dark ? c.y < headW.p.y - headW.r.y*1.4 || c.z < .1 : c.y < headW.p.y - headW.r.y*.15 || c.z < headW.p.z + headW.r.z*.45) || c.y > headW.p.y + headW.r.y*.75 || p.sx > tall*2.1)) continue;
      const twin = parts.find(q => q !== p && q.bone === p.bone && q.c0 === p.c0 && q.c0 === p.c1 && Math.abs(q.sx - p.sx) < 1e-4 && at(q).distanceTo(V(-c.x, c.y, c.z)) < .012); if(twin) got.push([p, twin, c]); }
    if(!headW){ const own = BEASTEYES[type], mine = got.filter(([p]) => own ? own.includes(p.c0) && p.kind !== 'cone' : lum(p.c0) < .2), f = mine.sort((a, b) => own ? b[0].sx*b[0].sy - a[0].sx*a[0].sy : b[2].z - a[2].z)[0]; if(!f) return; // a beast: the colours named for it, else about its foremost dark pair
      for(let i = got.length - 1; i >= 0; i--) if(got[i][0].bone !== f[0].bone || own && !mine.includes(got[i]) || Math.hypot(got[i][2].x - f[2].x, got[i][2].y - f[2].y) > .06) got.splice(i, 1); }
    if(!got.length) return; const y = got.reduce((s, g) => s + g[2].y, 0)/got.length, z = got.reduce((s, g) => s + g[2].z, 0)/got.length; for(const [p, q] of got) p.eye = q.eye = {y, z}; if(window.__eyes) window.__eyes.push(got.map(([p, , c]) => p.kind + ' ' + p.c0.toString(16) + ' ' + p.sx.toFixed(3) + 'x' + p.sy.toFixed(3) + ' @' + c.toArray().map(v => v.toFixed(2)).join()).join(' | ')); }
  const OWNFACE = {lizard:1, goblin:1, wild:1, candy:1, paper:1, jelly:1, gear:1, shroom:1, gem:0};
  function face(p, x, o){
    const {race, type} = x, r = p.sx, h = p.sy, hd = {head:x.head, bend:null}, R = p.R; o.head = x.head;
    const at = (s, X, Y, Z, c, k = {}, rx = 0, ry = 0, rz = 0) => k.fine && LOD ? 0 : x.emit(moved(s, X*r, Y*h, Z*r, rx, ry, rz), R, p.bone, c, c, Object.assign({}, hd, {team:0}, k));
    const eyes = drawnEyes(race, type); if(eyes) x.eyesAt(x.headB, (V().setFromMatrixPosition(R).y + .07*h - x.headW.neck)*(x.human ? 1.3 : 1), r*.9*(x.human ? 1.3 : 1));
    const lit = race === 'demon' || race === 'undead' || race === 'ice' || race === 'sand' || race === 'sky' || race === 'star';
    if(eyes && !lit) for(const sd of [-1, 1]){ at(ball(r*.15, h*.2, r*.07, 1), .36*sd, .06, .9, 0x1d1a22, {eye:1}, 0, .36*sd); at(ball(r*.05, h*.06, r*.03, 0), .33*sd, .15, .985, 0xffffff, {k:2, fine:1, eye:1}); // dark eyes with a glint
      if(race === 'human' || race === 'dwarf' || race === 'orc' || race === 'elf' || race === 'giant'){ at(box(r*.36, h*.09, r*.12, .01), .37*sd, .36, .88, race === 'orc' ? 0x3f5a2a : race === 'elf' ? 0xc9a45a : race === 'giant' ? mul(p.c0, .7) : race === 'dwarf' ? 0x8a4a20 : 0x4a3222, {}, 0, .36*sd, race === 'orc' ? -.28*sd : -.06*sd); } }
    if(eyes && lit) for(const sd of [-1, 1]) at(ball(r*.15, h*.17, r*.06, 1), .36*sd, .08, .9, race === 'undead' ? 0x1c1a20 : 0x222222, {eye:1}, 0, .36*sd);
    if(race === 'human' || race === 'elf' || race === 'fae' || race === 'star'){ at(ball(r*.12, h*.13, r*.13, 1), 0, -.12, .98, mul(p.c0, .94), {fine:1}); at(box(r*.34, h*.05, r*.05, .004), 0, -.46, .86, mul(p.c0, .62), {fine:1}, .35); }
    if(race === 'orc'){ at(ball(r*.16, h*.12, r*.12, 1), 0, -.1, .98, mul(p.c0, .9)); }
    if((OWNFACE[race] && race !== 'shroom') || type === 'treant') return ball(r, h, r, 2);
    return ball(r, h, r, 2, ([a, b, c], q) => { const j = q[1] < 0 ? 1 + q[1]*.16 : 1, f = q[2] > 0 && q[1] < .2 ? 1 + .05*q[2] : 1; if(x.covered && q[1] > .35) b = h*(.35 + (q[1] - .35)*.55); return [a*j, b, c*j*f]; }); // a jaw a little narrower than the brow
  }
  const teamOf2 = k => [TEAM_COL[0][k], TEAM_COL[1][k]];
  const TUNIC = {human:1, elf:1, dwarf:1, orc:1, goblin:1, sea:1, sky:1, star:1, demon:1, sand:1, drake:1, fae:1, ice:1};
  function extras(x){ // a neck, a collar, a tunic's skirt
    const {race, type, headW, parts, emit} = x; if(!headW) return; const t = parts.find(p => p.tag === 'torso'), hd = parts.find(p => p.tag === 'head');
    if(!t || !hd || type === 'ghost') return; const top = V().setFromMatrixPosition(t.R).y + t.sy/2, r = race === 'undead' ? .06 : Math.min(.13, t.sx*.17), I = new THREE.Matrix4(), body = t.bone;
    const lo = top - .04, hi = headW.neck + .06; if(hi - lo > .02) emit(moved(turned([[lo, 1.25], [(lo + hi)/2, 1.0], [hi, 1.0]], 10, r, r), 0, 0, 0), I, body, mul(hd.c0, .93), mul(hd.c0, .93), {team:0});
    if(TUNIC[race] && x.belt && t.c0 !== t.c1 && type !== 'walker'){ const b = V().setFromMatrixPosition(x.belt.R).y, w = x.belt.sx*.5, d = x.belt.sz*.5, len = race === 'dwarf' || race === 'goblin' ? .13 : .2, dk = teamOf2('main');
      emit(loft([[b - len, w*1.16, d*1.42], [b - len + .012, w*1.2, d*1.48], [b - len*.45, w*1.06, d*1.2], [b, w*.94, d*.98]], 16, true), I, body, dk[0], dk[1]);
      emit(loft([[b - len - .012, w*1.2, d*1.47], [b - len + .028, w*1.2, d*1.48]], 16, false), I, body, TEAM_COL[0].light, TEAM_COL[1].light); }
    if(t.c0 !== t.c1 && race !== 'undead' && race !== 'orc' && race !== 'giant' && !x.facet) emit(moved(turned([[-.035, 1.0], [-.01, 1.16], [.03, 1.12], [.05, .95]], 14, t.sx*.3, t.sz*.42), 0, top - .01, 0), I, body, TEAM_COL[0].dark, TEAM_COL[1].dark); // a rolled collar in the army's dark colour
  }

  /* ---- rest pose: every vertex into the model's space ---- */
  function rest(out, of){
    const mats = out.bones.map(() => new THREE.Matrix4()); out.bones.forEach((b, i) => { if(b.node) mats[i].copy(b.node.matrixWorld); else mats[i].copy(mats[b.parent]).multiply(new THREE.Matrix4().makeTranslation(b.at.x, b.at.y, b.at.z)); });
    const m = out.mesh, own = out.bones.map((b, i) => { while(!out.bones[i].node) i = out.bones[i].parent; return i; }), v = V(), N = mats.map(q => new THREE.Matrix3().getNormalMatrix(q));
    for(let i = 0; i < m.b0.length; i++){ const k = own[m.b0[i]]; v.fromArray(m.p, i*3).applyMatrix4(mats[k]).toArray(m.p, i*3); v.fromArray(m.n, i*3).applyMatrix3(N[k]).normalize().toArray(m.n, i*3); }
    /* bones as Unity needs them: a fixed offset from the parent bone, then the pivot's own place, turn and size */
    out.bones = out.bones.map((b, i) => { const q = {name:b.name, parent:b.parent, node:b.node}; if(i === 0) return Object.assign(q, {pos:[0, 0, 0], rot:[0, 0, 0], scl:[1, 1, 1]});
      if(!b.node) return Object.assign(q, {pos:b.at.toArray(), rot:[0, 0, 0], scl:[1, 1, 1]});
      let par = b.parent; const n = b.node; // a pivot in the hand hangs on the wrist's bone
      const el = out.bones.findIndex(z => z.name === out.bones[par].name.replace('arm', 'wrist') && z.name.startsWith('wrist')), low = el > 0 && el !== par && out.bones[par].name.startsWith('arm') ? el : -1;
      const pre = new THREE.Matrix4().copy(mats[low > 0 ? low : par]).invert().multiply(n.parent.matrixWorld), pp = V(), pq = new THREE.Quaternion(), ps = V(); pre.decompose(pp, pq, ps); const idn = pp.length() < 1e-6 && Math.abs(pq.w) > 1 - 1e-7 && Math.abs(ps.x - 1) < 1e-5;
      if(low > 0) q.parent = low; if(!idn) q.pre = {pos:pp.toArray(), rot:pq.toArray(), scl:ps.toArray()};
      return Object.assign(q, {pos:n.position.toArray(), rot:[n.rotation.x, n.rotation.y, n.rotation.z], scl:n.scale.toArray(), hidden:!n.visible}); });
  }
  function inOrder(out){ // every bone after its parent
    const B = out.bones, ord = [], put = i => { if(ord.includes(i)) return; if(B[i].parent >= 0) put(B[i].parent); ord.push(i); }; const used = new Set([...out.mesh.b0, ...out.mesh.b1, ...B.map(b => b.parent)]); B.forEach((b, i) => { if(!b.name.startsWith('wrist') || used.has(i)) put(i); }); // an empty hand needs no wrist
    const at = ord.reduce((m, o, n) => (m[o] = n, m), []); out.bones = ord.map(i => Object.assign(B[i], {parent:B[i].parent < 0 ? -1 : at[B[i].parent]})); for(const k of ['b0', 'b1']) out.mesh[k] = out.mesh[k].map(i => at[i]); }
  /* ---- soft shadows baked into the vertices: how much of the sky each one sees past the rest of the body ---- */
  function shade(out, FAR = .55){
    const m = out.mesh, T = m.i.length/3, tri = new Float32Array(T*9), cen = new Float32Array(T*4);
    for(let t = 0; t < T; t++){ let x = 0, y = 0, z = 0; for(let k = 0; k < 3; k++){ const i = m.i[t*3 + k]*3; for(let a = 0; a < 3; a++) tri[t*9 + k*3 + a] = m.p[i + a]; x += m.p[i]/3; y += m.p[i + 1]/3; z += m.p[i + 2]/3; } let r = 0; for(let k = 0; k < 3; k++) r = Math.max(r, Math.hypot(tri[t*9 + k*3] - x, tri[t*9 + k*3 + 1] - y, tri[t*9 + k*3 + 2] - z)); cen.set([x, y, z, r], t*4); }
    const D = [], G = Math.PI*(3 - Math.sqrt(5)), ND = 22; for(let k = 0; k < ND; k++){ const u = (k + .5)/ND, r = Math.sqrt(u), a = k*G; D.push([r*Math.cos(a), r*Math.sin(a), Math.sqrt(1 - u)]); }
    const n = m.p.length/3, ao = new Float32Array(n), seen = new Map();
    for(let i = 0; i < n; i++){ const px = m.p[i*3], py = m.p[i*3 + 1], pz = m.p[i*3 + 2], nx = m.n[i*3], ny = m.n[i*3 + 1], nz = m.n[i*3 + 2], key = [px, py, pz, nx, ny, nz].map(v => Math.round(v*200)).join(); if(seen.has(key)){ ao[i] = seen.get(key); continue; }
      const ox = px + nx*.012, oy = py + ny*.012, oz = pz + nz*.012, near = []; for(let t = 0; t < T; t++){ const dx = cen[t*4] - ox, dy = cen[t*4 + 1] - oy, dz = cen[t*4 + 2] - oz, r = cen[t*4 + 3] + FAR; if(dx*dx + dy*dy + dz*dz < r*r && dx*nx + dy*ny + dz*nz > -cen[t*4 + 3]) near.push(t*9); }
      let ax = Math.abs(nx) > .8 ? 0 : 1, ay = ax ? 0 : 1, tx = ay*nz, ty = -ax*nz, tz = ax*ny - ay*nx; { const l = Math.hypot(tx, ty, tz); tx /= l; ty /= l; tz /= l; } const bx = ny*tz - nz*ty, by = nz*tx - nx*tz, bz = nx*ty - ny*tx; let hit = 0;
      for(const [a, b, c] of D){ const dx = tx*a + bx*b + nx*c, dy = ty*a + by*b + ny*c, dz = tz*a + bz*b + nz*c; let best = FAR;
        for(const t of near){ const x0 = tri[t], y0 = tri[t + 1], z0 = tri[t + 2], e1x = tri[t + 3] - x0, e1y = tri[t + 4] - y0, e1z = tri[t + 5] - z0, e2x = tri[t + 6] - x0, e2y = tri[t + 7] - y0, e2z = tri[t + 8] - z0;
          const hx = dy*e2z - dz*e2y, hy = dz*e2x - dx*e2z, hz = dx*e2y - dy*e2x, det = e1x*hx + e1y*hy + e1z*hz; if(det > -1e-9 && det < 1e-9) continue; const f = 1/det, sx = ox - x0, sy = oy - y0, sz = oz - z0, u = f*(sx*hx + sy*hy + sz*hz); if(u < 0 || u > 1) continue;
          const qx = sy*e1z - sz*e1y, qy = sz*e1x - sx*e1z, qz = sx*e1y - sy*e1x, w = f*(dx*qx + dy*qy + dz*qz); if(w < 0 || u + w > 1) continue; const d = f*(e2x*qx + e2y*qy + e2z*qz); if(d > .004 && d < best) best = d; }
        hit += 1 - best/FAR; if(dy < 0){ const g = -oy/dy; if(g > 0 && g < FAR) hit += .5*(1 - g/FAR); } }
      ao[i] = Math.max(0, Math.min(1, 1 - 1.15*hit/ND)); seen.set(key, ao[i]); }
    m.a = Array.from(ao);
  }
  /* ---- things that stand on the field: trees, stones, ruins, far scenery. One mesh in the space of its group ----
     look: {trunk, leaves}: a trunk in its colour gets a flared root, crowns in its colours grow lumpy, lit from above. far: how far the soft shadows reach. */
  function prop(g, {look = {}, lod = 0, far = 1.1, round = 2, shaded = true} = {}){ LOD = lod; g.updateMatrixWorld(true);
    const m = {p:[], n:[], c:[], t:[], k:[], b0:[], b1:[], w:[], i:[]}, inv = new THREE.Matrix4().copy(g.matrixWorld).invert(), leaves = new Set(look.leaves || []), list = []; g.traverse(o => { if(o.isMesh) list.push(o); });
    list.forEach((o, nth) => { const M = new THREE.Matrix4().multiplyMatrices(inv, o.matrixWorld), X = V(), Y = V(), Z = V(); M.extractBasis(X, Y, Z); let sx = X.length(), sy = Y.length(), sz = Z.length(); if(Math.max(sx, sy, sz) < .012) return;
      const R = new THREE.Matrix4().makeBasis(X.divideScalar(sx || 1), Y.divideScalar(sy || 1), Z.divideScalar(sz || 1)).setPosition(V().setFromMatrixPosition(M)), kind = kindOf.get(o.geometry), c = o.material.color.getHex(), mx = Math.max(sx, sy, sz); let s, tint = null;
      const crown = (kind === 'ico' || kind === 'ico1') && mx > .42 && (leaves.has(c) || o.userData.leaf), glow = o.material.emissive && o.material.emissive.getHex() > 0x303030;
      if(crown){ const a = nth*2.4; s = ball(sx, sy, sz, Math.min(round, mx > .7 ? 2 : 1), ([x, y, z], q) => { const k = 1 + .09*Math.sin(q[0]*5.1 + a)*Math.sin(q[1]*4.7 + a*1.7) + .07*Math.sin(q[2]*6.3 - a) - (q[1] < -.3 ? .12*(-.3 - q[1]) : 0); return [x*k, y*k, z*k]; });
        const N = new THREE.Matrix3().getNormalMatrix(R), v = V(); tint = i => { v.fromArray(s.n, i*3).applyMatrix3(N); const u = Math.round(Math.max(0, Math.min(1, v.y*.5 + .5))*5)/5; return u > .5 ? mix(c, 0xfff6c0, (u - .5)*.42) : mul(c, .74 + .52*u); }; } // darker below, sunlit above
      else if(kind === 'cyl' && look.trunk === c && sy > sx*3){ s = turned([[-sy/2, 1.55], [-sy/2 + sy*.05, 1.22], [-sy/2 + sy*.16, 1.02], [0, .9], [sy/2, .72]], sx > .15 ? 10 : 7, sx, sz); }
      else { if(kind === 'ico' || kind === 'ico1'){ s = ball(sx, sy, sz, Math.min(round, mx > .5 ? 2 : mx > .16 ? 1 : 0)); } else if(kind === 'cone') s = turned([[-sy/2, 1], [sy*.36, .16], [sy*.47, .07], [sy/2, 0]], mx > 3 ? 12 : mx > .3 ? 10 : 6, sx, sz, mx > 3); else if(kind) s = refine(kind, o.geometry, sx, sy, sz, false, {}); else s = fromGeo(o.geometry, sx, sy, sz, true); }
      const f = m.p.length/3, v = V(), n = V(), N = new THREE.Matrix3().getNormalMatrix(R), kd = o.userData.kind !== undefined ? o.userData.kind : glow || GLOWS.has(c) ? 2 : METALS.has(c) && o.userData.metal ? 1 : 0;
      for(let k = 0; k < s.p.length; k += 3){ v.fromArray(s.p, k).applyMatrix4(R); n.fromArray(s.n, k).applyMatrix3(N).normalize(); m.p.push(v.x, v.y, v.z); m.n.push(n.x, n.y, n.z); m.c.push(tint ? tint(k/3) : c); m.t.push(0); m.k.push(kd); m.b0.push(0); m.b1.push(0); m.w.push(1); }
      for(const i of s.i) m.i.push(i + f); });
    const out = {mesh:m, tris:m.i.length/3}; if(shaded) shade(out, far); else m.a = m.b0.map(() => 1); return out; }
  return {build, prop, types:() => Object.keys(DEFS)};
})();
