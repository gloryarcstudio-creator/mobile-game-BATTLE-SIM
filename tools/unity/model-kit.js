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
      if(o.soft && mn > .045 && mx > .14 && mx < mn*9) return pillow(sx, sy, sz, 3);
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
    if(type === 'kraken') for(let i = 0; i < 8; i++) add('tip' + i, null, i < 4 ? by('leg' + i) : by('body'), V()); // where each arm begins to curl (set in arms)
    const inv = new Map(); for(const [n, i] of of) inv.set(i, new THREE.Matrix4().copy(n.matrixWorld).invert());
    lists[0].forEach((m, k) => {
      const kind = kindOf.get(m.geometry), tag = m.userData.tag; let o = m.parent; while(!of.has(o)) o = o.parent; let bone = of.get(o);
      const M = new THREE.Matrix4().multiplyMatrices(inv.get(bone), m.matrixWorld); // in the space of its bone
      const X = V(), Y = V(), Z = V(); M.extractBasis(X, Y, Z); const sx = X.length(), sy = Y.length(), sz = Z.length();
      const R = new THREE.Matrix4().makeBasis(X.divideScalar(sx || 1), Y.divideScalar(sy || 1), Z.divideScalar(sz || 1)).setPosition(V().setFromMatrixPosition(M));
      const c0 = m.material.color.getHex(), c1 = lists[1][k].material.color.getHex(); let inHead = false;
      { let q = m; while(q){ if(q === head){ inHead = true; break; } q = q.parent; } }
      parts.push({kind, geo:m.geometry, sx, sy, sz, R, bone, c0, c1, tag, inHead, own:o, par:m.parent, first:m.parent === o && o.children.filter(z => z.isMesh).indexOf(m)});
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
        if(o.skin) [b0, b1, w] = o.skin(k/3);
        m.p.push(v.x, v.y, v.z); m.n.push(n.x, n.y, n.z); m.b0.push(b0); m.b1.push(b1); m.w.push(w); m.c.push(o.vcol ? o.vcol(k/3, s) : c0); m.t.push(t); m.k.push(kd); }
      for(const i of s.i) m.i.push(i + f); };
    const ctx = {add, eyesAt, covered, type, rig, race, facet, parts, emit, W, bones, by, head:headW && {c:V(headW.p.x, headW.neck, headW.p.z)}, headW, headB, human};
    if(CLOTHED.has(type)) drape(ctx);
    if(GAITS[type]) fourLegs(ctx);
    if(PLUMED[type]) plumes(ctx); if(LEATHER[type]) leather(ctx); if(CRAWLERS[type]) crawl(ctx); if(type === 'kraken') arms(ctx);
    if(human) forge(ctx); if(type === 'hammer' || type === 'rider') heavy(ctx); if(head) beard(ctx); if(human) clothe(ctx); if(type === 'catapult' || type === 'ballista') cart(ctx); if(type === 'shield' || type === 'warden') board(ctx); if(type === 'angler' || type === 'frostmason') smock(ctx); if(human){ mantle(ctx); hood(ctx); crest(ctx); } if(type === 'pinata') fringes(ctx); if(type === 'angler') warm(ctx);
    for(const p of parts){ if(Math.max(p.sx, p.sy, p.sz) < .012 || p.skip) continue;
      const o = {head:p.inHead ? ctx.head : null, eye:p.eye}; let s = null;
      if(p.eye) p.inHead ? eyesAt(headB, (p.eye.y - headW.neck)*HEAD, (p.eye.z - headW.p.z)*HEAD) : eyesAt(p.bone, p.eye.y, p.eye.z);
      if(human && p.tag !== 'head') s = shaped(p, ctx, o); else if(p.tag === 'head') s = face(p, ctx, o);
      if(s === false) continue;
      if(!s && p.eye && !human && p.kind === 'box') s = ball(p.sx*.58, p.sy*.58, p.sz*.58, p.sx > .1 ? 2 : 1); // a beast's eyes are round
      if(!s){ s = refine(p.kind, p.geo, p.sx, p.sy, p.sz, facet && !(p.kind === 'cone' && p.sy > .9 && type === 'icewitch'), {beast:!human && /beast|rider/.test(rig) && race !== 'paper' && race !== 'jelly', soft:/^(griffin|dragon|drakeling)$/.test(type), hat:p.inHead && human && p.hat, blade:METALS.has(p.c0) || p.c0 === 0xe8ecf2 ? bladeEnd(p, parts) : 0}); if(W[p.bone] && !p.inHead){ const c = V().setFromMatrixPosition(p.R); o.bend = p.held ? 'hand' : o.bend || (c.y < W[p.bone].y - .02 || (p.R.elements && Math.abs(c.z) > .3) ? 'low' : 'top'); } }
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

  /* ---- things swept along a line ---- */
  function outward(s, face){ // turns the triangles so that they face out of a closed shape, or towards face
    const a = V(), b = V(), c = V(), m = V(); let v = 0, n = s.p.length/3; for(let k = 0; k < s.p.length; k += 3) m.x += s.p[k]/n, m.y += s.p[k + 1]/n, m.z += s.p[k + 2]/n;
    for(let k = 0; k < s.i.length; k += 3){ a.fromArray(s.p, s.i[k]*3).sub(m); b.fromArray(s.p, s.i[k + 1]*3).sub(m); c.fromArray(s.p, s.i[k + 2]*3).sub(m); v += face ? b.sub(a).cross(c.sub(a)).dot(face) : a.dot(b.cross(c)); }
    if(v < 0) for(let k = 0; k < s.i.length; k += 3){ const t = s.i[k + 1]; s.i[k + 1] = s.i[k + 2]; s.i[k + 2] = t; } return v < 0; }
  function banded(rows, seg, colours, put, closed = true, face){ // rows: [colour, ...]; put(row, j) -> a corner; one mesh for each colour, their edges sharp, the light smooth
    const s = S(), w = closed ? seg : seg + 1, bands = new Map(), from = []; rows.forEach((q, k) => { for(let j = 0; j < w; j++){ push(s, put(q, j, k), [0, 0, 0]); from.push(k); } });
    for(let k = 0; k + 1 < rows.length; k++){ const c = rows[k][0]; if(c !== rows[k + 1][0]) continue; if(!bands.has(c)) bands.set(c, []); const ix = bands.get(c); for(let j = 0; j < seg; j++){ const q = closed ? (j + 1) % seg : j + 1, a = k*w, b = a + w; ix.push(a + j, a + q, b + q, a + j, b + q, b + j); } }
    s.i = [...bands.values()].flat(); if(outward(s, face)) for(const ix of bands.values()) for(let k = 0; k < ix.length; k += 3){ const t = ix[k + 1]; ix[k + 1] = ix[k + 2]; ix[k + 2] = t; } smooth(s); return [...bands].map(([c, ix]) => { const m = new Map(), o = S(), at = []; for(const i of ix){ if(!m.has(i)){ m.set(i, push(o, s.p.slice(i*3, i*3 + 3), s.n.slice(i*3, i*3 + 3))); at.push(from[i]); } o.i.push(m.get(i)); } return {s:o, c:colours[c], at}; }); }
  function tube(line, seg, colours){ // line: [x, y, z, radius, colour]; round, closed at both ends
    if(LOD){ seg = Math.max(4, Math.round(seg*.6)); line = line.filter((q, k) => k % 2 === 0 || k === line.length - 1 || line[k + 1][4] !== q[4] || line[k - 1][4] !== q[4]); }
    const P = line.map(q => V(q[0], q[1], q[2])), off = (k, d) => { let j = k + d; while(P[j] && P[j].distanceToSquared(P[k]) < 1e-10) j += d; return P[j] || P[k]; }, dir = P.map((q, k) => V().copy(off(k, 1)).sub(off(k, -1)).normalize()); let u = Math.abs(dir[0].y) < .9 ? V(0, 1, 0) : V(1, 0, 0); const fr = dir.map(d => { u = u.clone().sub(d.clone().multiplyScalar(u.dot(d))).normalize(); return [u, V().copy(d).cross(u)]; });
    const cap = (k, sg) => { const q = line[k]; return {k, r:.01, o:sg*q[3]*.45, c:q[4] || 0}; }, rows = [cap(0, -1), ...line.map((q, k) => ({k, r:q[3], o:0, c:q[4] || 0})), cap(line.length - 1, 1)].map(q => [q.c, q]);
    return banded(rows, seg, colours, ([, q], j) => { const a = -j/seg*Math.PI*2, [x, y] = fr[q.k], v = P[q.k].clone().addScaledVector(dir[q.k], q.o).addScaledVector(x, Math.cos(a)*q.r).addScaledVector(y, Math.sin(a)*q.r); return [v.x, v.y, v.z]; }).map(b => (b.at = b.at.map(k => rows[k][1].k), b)); }
  const I4 = () => new THREE.Matrix4(), spline = (pts, n) => { const c = new THREE.CatmullRomCurve3(pts.map(q => V(...q))); return Array.from({length:n + 1}, (_, k) => c.getPoint(k/n)); };
  const ends = p => { const D = [p.sx, p.sy, p.sz], L = D.indexOf(Math.max(...D)); return [1, -1].map(k => { const v = [0, 0, 0]; v[L] = k*D[L]/2; return V(...v).applyMatrix4(p.R); }); };

  /* ---- wings: the prototype's feathers were boards; these are feathers, with short ones laid over their roots and a rounded arm in front ---- */
  const PLUMED = {griffin:['wingL', 'wingR'], storm:['hook', 'maul'], gustlash:['hook', 'maul'], cloudmaid:['hook', 'maul'], zarnica:['hook', 'maul'], harpy:['armL', 'armR'], owl:['armL', 'armR'], cicada:['wingL', 'wingR', 1], mosquito:['wingL', 'wingR', 1], wasp:['wingL', 'wingR', 1]};
  function plumes(x){
    const [a, b, glassy] = PLUMED[x.type];
    for(const side of [a, b]){ const bone = x.by(side), mine = x.parts.filter(p => p.bone === bone && p.kind === 'box' && Math.min(p.sx, p.sy, p.sz) < .13), long = mine.filter(p => { const d = [p.sx, p.sy, p.sz].sort((m, n) => n - m); return d[0] > .3 && d[1] > .12 && d[2] < .09 && d[0] > d[1]*1.4; }); if(!long.length) throw new Error('no feathers on ' + x.type);
      const wide = Math.max(...long.map(p => Math.max(p.sx, p.sy, p.sz)));
      long.forEach((p, n) => { const D = [p.sx, p.sy, p.sz], L = D.indexOf(Math.max(...D)), T = D.indexOf(Math.min(...D)), W = 3 - L - T, [e0, e1] = ends(p), far = side.startsWith('arm') ? q => Math.hypot(q.x, q.z) : q => q.length(), [root, tip] = far(e0) < far(e1) ? [e0, e1] : [e1, e0], len = D[L], w = D[W]*(glassy ? .62 : .6), t = Math.max(.008, D[T]*(glassy ? .5 : .42));
        const ax = tip.clone().sub(root).normalize(), up = V().setFromMatrixColumn(p.R, T), across = V().copy(ax).cross(up).normalize(); up.copy(across).cross(ax); const M = I4().makeBasis(ax, up, across).setPosition(root);
        const marks = []; if(!glassy) for(const q of mine) if(q !== p && !long.includes(q)){ const c = V().setFromMatrixPosition(q.R).sub(root), l = c.dot(ax); if(Math.abs(c.dot(up)) < .02 && Math.abs(c.dot(across)) < .02 && l > 0 && l < len*1.08){ const h = Math.max(...[0, 1, 2].map(k => Math.abs(V().setFromMatrixColumn(q.R, k).dot(ax))*[q.sx, q.sy, q.sz][k]))/2; marks.push([Math.max(.02, (l - h)/len), l + h > len*.96 ? 2 : (l + h)/len, q]); q.skip = true; } }
        p.skip = true; const one = (len, w, t, c0, c1, marks, lift, few) => { const cs = [{c0, c1}, ...marks.map(m => ({c0:m[2].c0, c1:m[2].c1}))], at = q => { const i = marks.findIndex(m => q > m[0] && q < m[1]); return i + 1; };
          const cuts = marks.flatMap(m => m.slice(0, 2)).filter(q => q < 1), us = [...new Set([...(LOD ? [0, .35, .7, .9, 1] : few ? [0, .2, .5, .78, .93, 1] : [0, .08, .2, .36, .52, .68, .8, .9, .96, 1]), ...cuts])].sort((m, n) => m - n), rows = []; us.forEach(u => { const before = at(u - 1e-4), after = at(u + 1e-4); if(u > 0) rows.push([before, u]); if(u < 1 && (u === 0 || after !== before)) rows.push([after, u]); });
          const f = glassy ? u => u < .62 ? .25 + .75*Math.sin(u/.62*Math.PI/2) : Math.sqrt(Math.max(.0004, 1 - Math.pow((u - .62)/.385, 2))) : u => u < .72 ? .6 + .4*Math.sin(u/.72*Math.PI/2) : Math.sqrt(Math.max(.0004, 1 - Math.pow((u - .72)/.285, 2.4)));
          for(const sg of [1, -1]) for(const q of banded(rows, LOD ? 2 : 4, cs, ([, u], j) => { const v = (j/(LOD ? 2 : 4)*2 - 1)*sg, h = f(u); return [u*len, sg*(t*(1 - v*v)*(1 - u*.6) + .002) + lift - (glassy ? 0 : .07*len*u*u), v*w*h + (glassy ? 0 : .1*w*Math.sin(u*2.4))]; }, false, V(0, sg, 0))) x.emit(q.s, M, bone, q.c.c0, q.c.c1, {k:glassy ? 0 : undefined}); };
        one(len*(glassy ? 1.04 : 1.06), w, t, p.c0, p.c1, marks, 0); if(!glassy && !LOD){ const c = mix(p.c0, marks.length ? marks[0][2].c0 : 0xffffff, n % 2 ? .3 : .16); one(len*.5, w*1.02, t*2.6, c, c, [], 0, 1); }
        if(!glassy && len === wide && !side.startsWith('arm')){ const g = w*.42, line = [0, .12, .3, .46, .58].map((u, k) => { const v = V(u*len, .01 + g*.2*Math.sin(u*3), -w*.55*Math.sin(Math.min(1, u*3)*1.57)).applyMatrix4(M); return [v.x, v.y, v.z, g*[.8, 1, .92, .66, .3][k]]; }); const c = mix(p.c0, 0x000000, .1); for(const q of tube(line, 7, [{c0:c, c1:c}])) x.emit(q.s, I4(), bone, q.c.c0, q.c.c1, {}); } }); }
  }
  /* wings of skin: one sheet drawn between the fingers, its edge cut in bows */
  const LEATHER = {dragon:['wingL', 'wingR'], drakeling:['wingL', 'wingR'], imp:['hook', 'maul']};
  function leather(x){
    for(const side of LEATHER[x.type]){ const bone = x.by(side), mine = x.parts.filter(p => p.bone === bone), sg = side === 'wingL' || side === 'hook' ? -1 : 1; let fingers, skin = mine.find(p => p.kind === 'cone' && p.sz < .3 && Math.min(p.sx, p.sz) < .03);
      if(x.type === 'imp'){ const arm = mine.find(p => p.kind === 'box'), [e0, e1] = ends(arm), tip = e0.length() > e1.length() ? e0 : e1, o = V(); fingers = [[o, tip], [tip, V(tip.x*1.25, tip.y - .42, tip.z - .02)], [tip, V(tip.x*.72, tip.y - .66, tip.z - .02)], [o, V(tip.x*.12, -.3, 0)]].map(q => ({root:q[0], tip:q[1], c:arm})); }
      else fingers = mine.filter(p => p.kind === 'box').map(p => { const [e0, e1] = ends(p); return {root:V(), tip:e0.length() > e1.length() ? e0 : e1, c:p}; });
      for(const p of mine) p.skip = true; const big = fingers[0].tip.length(), M = LOD ? 2 : 4, K = LOD ? 2 : 5, sheet = [];
      for(let n = 0; n + 1 < fingers.length; n++){ const A = fingers[n], B = fingers[n + 1], bat = x.type === 'imp'; if(bat && n === 0) continue;
        const pt = (u, v) => { const a = A.root.clone().lerp(A.tip, v), b = B.root.clone().lerp(B.tip, v), q = a.lerp(b, u), bow = Math.sin(Math.PI*u)*v*v*.2; const mid = A.root.clone().lerp(B.root, u); q.lerp(mid, bow); if(!bat) q.y -= Math.sin(Math.PI*u)*v*(1 - v*.5)*.07*big; return q; };
        for(const face of [1, -1]){ const s = S(); for(let i = 0; i <= K; i++) for(let j = 0; j <= M; j++){ const q = pt(i/K, j/M); push(s, [q.x, q.y + (bat ? 0 : face*.004), q.z + (bat ? -face*.004 : 0)], [0, 0, 0]); } for(let i = 0; i < K; i++) for(let j = 0; j < M; j++){ const a = i*(M + 1) + j, b = a + M + 1, t = [a, b, b + 1, a, b + 1, a + 1]; s.i.push(...(face*sg*(bat ? -1 : 1) > 0 ? t : [t[0], t[2], t[1], t[3], t[5], t[4]])); }
          outward(s, bat ? V(0, 0, -face) : V(0, face, 0)); smooth(s); x.emit(s, I4(), bone, face > 0 ? skin.c0 : mul(skin.c0, .82), face > 0 ? skin.c1 : mul(skin.c1, .82), {}); } }
      fingers.forEach((f, n) => { const g = big*(n ? .014 : .026), a = f.root, b = f.tip, len = a.distanceTo(b); if(len < .05) return; const line = [0, .3, .6, .85, 1, 1.07].map((u, k) => { const v = a.clone().lerp(b, u); v.y += Math.sin(Math.min(1, u)*Math.PI)*len*.03 - (k === 5 ? len*.03 : 0); return [v.x, v.y, v.z, g*[1.25, 1.05, .95, .8, .62, .12][k]]; }); for(const q of tube(line, n ? 5 : 7, [f.c])) x.emit(q.s, I4(), bone, q.c.c0, q.c.c1, {}); }); }
  }
  /* insects' legs: up from the body to a high knee and down to the ground, thinner all the way */
  const CRAWLERS = {ant:1, queen:1, beetle:1.25, cicada:1.2, sprayer:1.2, wasp:1, mosquito:1};
  function crawl(x){
    const thin = p => p.kind === 'box' && Math.max(p.sx, p.sy, p.sz) > .15 && [p.sx, p.sy, p.sz].sort((a, b) => a - b)[1] < .1, groups = new Map(); for(const p of x.parts){ const n = x.bones[p.bone].name, middle = n === 'body' && p.par !== x.bones[p.bone].node; if(!(n.startsWith('leg') || (/wing/.test(n) && !PLUMED[x.type]) || middle) || !thin(p)) continue; if(!groups.has(p.par)) groups.set(p.par, []); groups.get(p.par).push(p); }
    for(const g of groups.values()){ const thigh = g[0], shin = g[1], bone = thigh.bone, r = [thigh.sx, thigh.sy, thigh.sz].sort((a, b) => a - b)[1]*.5*CRAWLERS[x.type]; let [a, b] = ends(thigh); if(!shin){ if(a.y < b.y) [a, b] = [b, a]; const out = b.clone().sub(a), knee = a.clone().addScaledVector(out, .42); knee.x += Math.sign(out.x || a.x)*out.length()*.2; knee.y += out.length()*.1; draw([a, knee, b], r*1.5, thigh, bone); continue; }
      const [c, d] = ends(shin), foot = c.y < d.y ? c : d, top = c.y < d.y ? d : c; if(a.distanceTo(top) < b.distanceTo(top)) [a, b] = [b, a]; const out = V(b.x - a.x, 0, b.z - a.z), w = out.length(), hip = a, h = b.y - foot.y; const knee = b.clone().addScaledVector(out, .3); knee.y += h*.28; hip.addScaledVector(out, -.4); const toe = foot.clone().addScaledVector(out, .75); draw([hip, knee, toe], r*1.35, thigh, bone, shin);
      for(const p of g) p.skip = true; const near = x.parts.filter(p => p.bone === bone && !p.skip && V().setFromMatrixPosition(p.R).distanceTo(foot) < .16); for(const p of near) p.skip = true; }
    function draw([a, k, t], r, p, bone, shin){ p.skip = true; const q = shin || p, up = V().copy(k).sub(a), line = [[a, 1], [a.clone().addScaledVector(up, .35).add(V(0, r*.7, 0)), 1.35], [a.clone().addScaledVector(up, .75).add(V(0, r*.6, 0)), 1.05], [k, 1.15], [k.clone().lerp(t, .12), .9], [k.clone().lerp(t, .5).add(V(-(t.x - k.x)*.06, 0, 0)), .68], [k.clone().lerp(t, .86), .5], [k.clone().lerp(t, .93), .62], [V(t.x + Math.sign(t.x - k.x || 1)*r*1.6, t.y + r*.3, t.z + r*.4), .3]].map(([v, f], n) => [v.x, v.y, v.z, r*f, n > 3 ? 1 : 0]);
      line.splice(4, 0, [...line[3].slice(0, 4), 1]); for(const c of tube(line, 6, [p, q])) x.emit(c.s, I4(), bone, c.c.c0, c.c.c1, {}); }
  }
  /* the kraken's arms: thick at the body, down to the ground and curling up at the end, with suckers; the far half hangs on a bone of its own */
  function arms(x){
    const groups = new Map(); for(const p of x.parts){ const n = x.bones[p.bone].name; if(n === 'headP' || (n === 'body' && p.par === x.bones[p.bone].node)) continue; if(!groups.has(p.par)) groups.set(p.par, []); groups.get(p.par).push(p); }
    let spare = 4; for(const g of groups.values()){ const n = x.bones[g[0].bone].name, i = n.startsWith('leg') ? +n[3] : spare++, tip = x.by('tip' + i), bone = g[0].bone, stem = g.find(p => p.kind === 'cyl'), end = g.find(p => p.kind === 'cone'), balls = g.filter(p => p.kind === 'ico'); if(!stem || !end) throw new Error('an odd arm'); for(const p of g) p.skip = true;
      const M = g[0].R.clone().multiply(new THREE.Matrix4().makeRotationX(-2.2)).setPosition(0, 0, 0), o = V().setFromMatrixPosition(stem.R).sub(V(0, -.25, .34).applyMatrix4(M)), back = i > 3, wave = [.1, -.08, .05, -.1, .12, -.12, .1, -.1][i], low = back ? -.55 : -.62;
      const line = spline([[0, .12, -.1], [0, .02, .3], [wave*.6, low*.62, .66], [wave*1.6, low, 1.05], [wave, low + .06, 1.36], [-wave, low + .3, 1.5], [-wave*1.6, low + .46, 1.36], [-wave*1.2, low + .4, 1.24]], LOD ? 8 : 15), N = line.length - 1, cut = Math.round(N*.45), rad = k => .2*Math.pow(1 - k/N, .8) + .028;
      const put = q => q.clone().applyMatrix4(M).add(o), pts = line.map(put), L = pts.map((q, k) => [q.x, q.y, q.z, rad(k), k >= Math.round(N*.62) ? 1 : 0]); L.splice(Math.round(N*.62), 0, [...L[Math.round(N*.62)].slice(0, 4), 0]); x.bones[tip].at.copy(pts[cut]);
      const share = z => Math.max(0, Math.min(1, (z - cut)/3 + .5)), keep = LOD ? L.filter((q, k) => k % 2 === 0 || k === L.length - 1 || L[k + 1][4] !== q[4] || L[k - 1][4] !== q[4]) : L, cutAt = Math.round(N*.62);
      for(const c of tube(L, 9, [stem, end])) x.emit(c.s, I4(), bone, c.c.c0, c.c.c1, {skin:k => { const q = L.indexOf(keep[c.at[k]]), t = share(q > cutAt ? q - 1 : q); return t >= 1 ? [tip, tip, 1] : t <= 0 ? [bone, bone, 1] : [tip, bone, t]; }});
      if(!LOD) for(let k = 4; k < N - 1; k += 2){ const d = pts[k + 1].clone().sub(pts[k - 1]).normalize(), side = V(1, 0, 0).applyMatrix4(M), under = d.clone().cross(side).normalize(), r = rad(k); for(const sd of [-.55, .55]){ const v = pts[k].clone().addScaledVector(under, r*.72*(k > N*.6 ? 1 : 1)).addScaledVector(side, r*sd), t = share(k); x.emit(moved(ball(r*.34, r*.34, r*.34, 0), v.x, v.y, v.z), I4(), bone, balls[0].c0, balls[0].c1, {skin:() => t >= .5 ? [tip, tip, 1] : [bone, bone, 1]}); } } }
  }
  /* ---- clothes: the prototype hung boards on the trunk; here aprons bend round it, straps run all the way round and cloaks hang in folds from a bone of their own ---- */
  function trunk(x){ // how far out the clothes reach at a height y, looking along the angle a (0: ahead)
    const t = x.parts.find(p => p.tag === 'torso'), belt = x.parts.find(p => p.tag === 'belt'), robe = x.parts.find(p => p.kind === 'cone' && !p.inHead && p.sy >= .95 && Math.max(p.sx, p.sz) >= .4), at = p => V().setFromMatrixPosition(p.R), L = []; if(!t && !robe) return null;
    if(t){ const w = t.sx/2, h = t.sy, d = t.sz/2, y = at(t).y; if(TUNIC[x.race] && belt && t.c0 !== t.c1 && x.type !== 'walker' && !robe){ const b = at(belt).y, bw = belt.sx*.5, bd = belt.sz*.5, len = x.race === 'dwarf' || x.race === 'goblin' ? .13 : .2; L.push([b - len - .012, bw*1.2, bd*1.48], [b - len*.45, bw*1.06, bd*1.2], [Math.max(b, y - h/2), bw*.94, bd*.98]); } else L.push([y - h/2 - .02, w*.94, d*.96]);
      L.push([y - h*.3, w*.86, d*.9], [y - h*.1, w*.88, d*.965], [y + h*.16, w*1.06, d*1.13], [y + h*.36, w*1.12, d*1.06], [y + h*.47, w*.98, d*.88], [y + h/2 + .035, w*.56, d*.6]); }
    const vest = t && x.parts.find(p => p.kind === 'box' && !p.tag && p.bone === t.bone && !p.inHead && Math.abs(p.sx/t.sx - 1) < .1 && p.sz > t.sz && p.sz < t.sz*1.3 && p.sy > .5), hem = vest && x.parts.find(p => p.kind === 'cyl' && p.bone === t.bone && p.c0 === vest.c0 && p.sx > .3 && p.sy > .4); let gown = null;
    if(hem){ vest.skip = hem.skip = true; const y = at(hem).y, lo = y - hem.sy/2, hi = at(vest).y + vest.sy/2, w = t.sx/2, d = t.sz/2; gown = [[lo, hem.sx*1.08, hem.sz*1.1], [lo + .05, hem.sx*1.1, hem.sz*1.12], [y, hem.sx, hem.sz], [y + hem.sy*.36, hem.sx*.92, hem.sz*.9], [hi - .5, w*1.04, d*1.16], [hi - .34, w*.98, d*1.1], [hi - .14, w*1.12, d*1.22], [hi, w*1.16, d*1.18]]; const top = L.filter(q => q[0] > hi + .02); L.length = 0; L.push(...gown, ...top); } // a gown: a vest and a round skirt become one piece, drawn in at the waist
    const q = robe && at(robe).y, h = robe && robe.sy, C = !robe ? [] : x.facet ? [[-h/2, 1], [h/2, 0]] : [[-h/2, 1], [-h/2 + .05, 1], [-h/2 + .14, .9], [-h*.2, .7], [h*.08, .56], [h*.3, .42], [h/2, .2]];
    const cut = (R, y) => { if(!R.length || y < R[0][0] || y > R[R.length - 1][0]) return null; let k = 0; while(k < R.length - 2 && y > R[k + 1][0]) k++; const u = (y - R[k][0])/((R[k + 1][0] - R[k][0]) || 1); return R[k].map((v, i) => v + (R[k + 1][i] - v)*u); };
    const out = (y, a) => { const sn = Math.abs(Math.sin(a)), cs = Math.abs(Math.cos(a)); let r = 0; const c = cut(L, y); if(c) r = Math.pow(Math.pow(sn/c[1], 3.35) + Math.pow(cs/c[2], 3.35), -1/3.35); const e = robe && cut(C, y - q); if(e && e[1] > .01) r = Math.max(r, e[1]/Math.hypot(sn/robe.sx, cs/robe.sz)); let more = 0; for(const q of shells) if(y > q.lo && y < q.hi) more = Math.max(more, q.off); return r + more; }, shells = [];
    const lo = Math.min(L.length ? L[0][0] : 9, robe ? q - h/2 : 9), hi = Math.max(L.length ? L[L.length - 1][0] : -9, robe ? q + h/2 : -9);
    const lay = (dx, Y, off, back) => { const y = Math.max(lo + .002, Math.min(hi - .03, Y)); let a = 0, len = 0, r = out(y, 0), px = 0, pz = r; const N = 40; for(let k = 1; k <= N && len < Math.abs(dx); k++){ const b = k/N*Math.PI, q = out(y, b), X = Math.sin(b)*q, Z = Math.cos(b)*q, l = Math.hypot(X - px, Z - pz), u = Math.min(1, (Math.abs(dx) - len)/l); a = (k - 1 + u)/N*Math.PI; len += l; px = X; pz = Z; } a *= Math.sign(dx) || 1; r = out(y, a) + off; return {p:V(Math.sin(a)*r, Math.min(Y, y), Math.cos(a)*r*(back ? -1 : 1)), a}; }; // dx metres round the body from its middle
    const sash = belt && t ? at(belt).y - .04 : lo; return {t, robe, shells, sash, gown:gown && {L:gown, p:vest}, out, lay, lo, hi, bone:(t || robe).bone, front:y => out(y, 0)}; }
  function sheet(rows, cols, pt){ const s = S(); for(let i = 0; i <= rows; i++) for(let j = 0; j <= cols; j++){ const q = pt(i, j); push(s, [q.x, q.y, q.z], [0, 0, 0]); } for(let i = 0; i < rows; i++) for(let j = 0; j < cols; j++){ const a = i*(cols + 1) + j, b = a + cols + 1; s.i.push(a, b, b + 1, a, b + 1, a + 1); } return s; }
  function clothe(x){
    const {race, type} = x, T = x.facet || race === 'undead' && type !== 'blackknight' || type === 'walker' || type === 'pendulum' || type === 'bamboo' || type === 'burdock' ? null : trunk(x); masks(x); hair(x); scarf(x); if(type === 'plague') coat(x); if(!T) return; x.gown = T.gown || T.robe; if(T.gown){ const b = x.parts.find(p => p.tag === 'belt'); if(b){ b.sx *= 1.12; b.sz *= 1.2; } } if(T.gown) x.emit(loft(T.gown.L, 18), I4(), T.bone, T.gown.p.c0, T.gown.p.c1, {}); const at = p => V().setFromMatrixPosition(p.R), D = p => [p.sx, p.sy, p.sz], col = (p, k) => V().setFromMatrixColumn(p.R, k), straps = [], done = [];
    /* belts, ropes and breastplates that go all the way round: the prototype's were boxes with the trunk inside */
    if(T.t && type !== 'pinata') for(const p of x.parts.filter(p => !p.tag && !p.skip && p.kind === 'box' && p.bone === T.bone && p.inHead !== true && Math.abs(at(p).x) < .03 && Math.abs(col(p, 1).y) > .98 && p.sx > T.t.sx*.8 && p.sx < T.t.sx*1.5 && p.sz > T.t.sz*.85).sort((a, b) => b.sy - a.sy)){
      const c = at(p), h = p.sy, y0 = c.y - h/2, y1 = c.y + h/2, plate = h > .22, off = plate ? .032 : .02, k = LOD ? 3 : plate ? 8 : 4, L = [], seen = y => { const q = Math.max(T.lo + .01, Math.min(T.hi - .1, y)); return [T.out(q, Math.PI/2), T.out(q, 0)]; };
      for(let i = 0; i <= k; i++){ const u = i/k, y = y0 + h*u, [w, d] = seen(y), over = Math.max(0, y - (T.hi - .12))/Math.max(.05, y1 - T.hi + .12), rim = i === 0 || i === k ? plate ? .008 : -.004 : off + (plate ? 0 : .01*Math.sin(u*Math.PI)); const within = y < T.hi ? [T.out(y, Math.PI/2) + .016, T.out(y, 0) + .016] : [0, 0]; L.push([y, Math.max(within[0], (w + rim)*(1 - .42*Math.pow(over, 1.6))), Math.max(within[1], (d + rim)*(1 - .3*Math.pow(over, 1.6))), 0, plate ? .012*Math.sin(u*Math.PI) : 0]); }
      p.skip = true; if(plate && y1 > T.hi - .15) x.shelled = 1; T.shells.push({lo:y0, hi:y1, off:off + .004}); x.emit(loft(L, 20, plate), I4(), T.bone, p.c0, p.c1, {}); }
    for(const p of x.parts){ if(p.tag || p.skip || p.kind !== 'box' || p.bone !== T.bone || p.inHead === true) continue; const d = D(p), c = at(p), n = [0, 1, 2].find(k => Math.abs(col(p, k).z) > .94); if(n === undefined) continue; const [i, j] = [0, 1, 2].filter(k => k !== n), L = d[i] > d[j] ? i : j, W = i + j - L, dir = col(p, L), tilt = Math.min(Math.abs(dir.x), Math.abs(dir.y)), deep = d[n] > T.front(c.y)*1.6, near = Math.abs(c.z - T.front(c.y)) < .16;
      if(tilt > .3 && d[L] > .47 && d[L] > d[W]*3.4 && (deep || near && d[n] < .07) && c.y > T.lo && c.y < T.hi){ straps.push([p, c, dir, d[W]*(deep ? .8 : 1)]); p.skip = true; continue; }
      if(near && d[n] < .15 && tilt < .2 && d[L] >= .19 && d[W] >= .03 && c.y > T.lo && c.y < T.hi + .02) done.push({p, c, w:Math.abs(dir.x) > .9 ? d[L] : d[W], h:Math.abs(dir.x) > .9 ? d[W] : d[L], thick:d[n], face:c.z + d[n]/2}); }
    /* aprons, plates and emblems, the ones beneath first */
    done.sort((a, b) => a.face - b.face); done.forEach((q, k) => { const under = done.slice(0, k).filter(o => Math.abs(o.c.x - q.c.x) < (o.w + q.w)/2 && Math.abs(o.c.y - q.c.y) < (o.h + q.h)/2); q.off = Math.max(.012, Math.min(.034, q.thick*.45)) + (under.length ? Math.max(...under.map(o => o.off)) : 0); });
    for(const q of done){ const {p, c, w, h, off} = q; p.skip = true; const big = w > .25 && h > .25, n = LOD ? [2, 3] : [Math.max(3, Math.min(8, Math.round(h/.08) + 2)), Math.max(3, Math.min(10, Math.round(w/.07) + 2))];
      const edge = (k, N) => k === 0 ? -1 : k === N ? 1 : (LOD ? 0 : -1 + 2*(k - 1)/(N - 2)*.94 + .06), y0 = c.y - h/2, y1 = Math.min(T.hi - .05, c.y + h/2), s = sheet(n[0], n[1], (i, j) => { const v = edge(i, n[0]), u = edge(j, n[1]), rim = Math.abs(u) === 1 || Math.abs(v) === 1, round = big ? 1 - .1*Math.pow(Math.abs(v), 6) : 1; return T.lay(c.x + u*w/2*round, (y0 + y1)/2 + v*(y1 - y0)/2*(big ? 1 - .06*Math.pow(Math.abs(u), 6) : 1), rim ? -.004 : off).p; });
      outward(s, V(0, 0, 1)); smooth(s); x.emit(s, I4(), T.bone, p.c0, p.c1, {}); }
    for(const q of straps) strap(...q);
    for(const p of x.parts){ if(p.skip || p.tag || p.bone !== T.bone || p.inHead === true || Math.max(...D(p)) > .3) continue; const c = at(p), q = done.filter(o => Math.abs(c.x - o.c.x) < o.w/2 && Math.abs(c.y - o.c.y) < o.h/2 && Math.abs(c.z - o.face) < .09).pop(); if(!q) continue; const l = T.lay(c.x, c.y, q.off + Math.max(0, c.z - q.face)); p.R = I4().makeRotationY(l.a).multiply(p.R).setPosition(l.p); if(p.inHead === 2) p.inHead = false; } // buttons and rivets go with what they sat on
    function strap(p, c, dir, w){ const over = q => done.reduce((m, o) => q.z > 0 && Math.abs(q.x - o.c.x) < o.w/2 + .05 && Math.abs(q.y - o.c.y) < o.h/2 + .05 ? Math.max(m, o.off) : m, 0), m = V(-dir.y, dir.x, 0).normalize(), N = LOD ? 10 : 30, off = .017, rows = w > .15 && !LOD ? [[-.5, -.004], [-.44, off + .006], [-.22, off + .01], [0, off + .012], [.22, off + .01], [.44, off + .006], [.5, -.004]] : [[-.5, -.004], [-.4, off], [.4, off], [.5, -.004]], pt = (k, e) => { const a = k/N*Math.PI*2, o = V(c.x, c.y, 0).addScaledVector(m, rows[e][0]*w), g = V(dir.x, dir.y, 0).normalize().multiplyScalar(Math.cos(a)).add(V(0, 0, Math.sin(a))), inside = t => { const q = o.clone().addScaledVector(g, t); return q.y > T.sash && q.y < T.hi && Math.hypot(q.x, q.z) < T.out(q.y, Math.atan2(q.x, q.z)); }; let b = 1.4; while(b > .04 && !inside(b)) b -= .03; let t = b; b += .03; for(let z = 0; z < 7; z++){ const v = (t + b)/2; inside(v) ? t = v : b = v; } const at = o.clone().addScaledVector(g, t); return o.addScaledVector(g, t + rows[e][1] + over(at)); };
      const s = sheet(N, rows.length - 1, pt); let v = 0; const a = V(), b = V(), d = V(); for(let k = 0; k < s.i.length; k += 3){ a.fromArray(s.p, s.i[k]*3); b.fromArray(s.p, s.i[k + 1]*3); d.fromArray(s.p, s.i[k + 2]*3); v += a.sub(c).dot(b.clone().sub(c).cross(d.sub(c))); } if(v < 0) for(let k = 0; k < s.i.length; k += 3){ const z = s.i[k]; s.i[k] = s.i[k + 1]; s.i[k + 1] = z; } smooth(s); x.emit(s, I4(), T.bone, p.c0, p.c1, {}); }
    /* a cloak */
    const flat = p => !p.tag && !p.skip && p.kind === 'box' && p.bone === T.bone && p.inHead !== true && p.sz < .1 && Math.abs(col(p, 2).z) > .9 && at(p).z < -.1, cape = x.parts.filter(p => flat(p) && p.sx > .4 && p.sy > .6 && Math.abs(at(p).x) < .05).sort((a, b) => b.sy - a.sy)[0]; if(!cape) return;
    const c = at(cape), H = cape.sy, W = cape.sx, top = Math.min(T.hi - .045, c.y + H/2), low = c.y - H/2*col(cape, 1).y, torn = race === 'undead', bands = []; cape.skip = true;
    for(const p of x.parts){ if(!flat(p)) continue; const q = at(p); if(p.sx > W*.8 && p.sy < .15 && q.y > low - .1 && q.y < top + .08){ p.skip = true; if(q.y < c.y) bands.push(p); } else if(torn && p.c0 === cape.c0 && q.y < low + .1) p.skip = true; }
    const bone = x.cape = x.by('cape') > 0 ? x.by('cape') : x.add('cape', null, T.bone, V(0, top, -T.out(top, Math.PI) - .02)), cols = LOD ? 4 : 14, rows = LOD ? 3 : 9, lean = Math.max(.1, -(col(cape, 1).z)*H*-1), neck = Math.min(W*.46, T.out(top - .06, Math.PI/2)*.92);
    const pt = (u, v) => { const f = Math.pow(v, .8), fold = Math.sin(u*Math.PI*3)*.03*(.15 + f) + Math.cos(u*Math.PI*1.7 + 1)*.012*f, wide = neck + (W*.56 - neck)*Math.min(1, v*1.6), X = u*wide, y = top - v*(top - low) + (torn && v === 1 ? Math.abs(Math.sin(u*9.5))*.13 : 0) - (1 - v)*(1 - v)*.05*u*u, back = -T.out(Math.max(T.lo, Math.min(T.hi - .05, y)), Math.PI - .001), shoulder = Math.pow(Math.abs(u), 2.5)*(1 - v)*(1 - v); const board = c.z + col(cape, 1).z/col(cape, 1).y*(y - c.y); return V(X, y, Math.min(back - .025, board + .02, back*(1 - v) + (back - lean*.9 - .04)*v) + fold - .012 + shoulder*Math.abs(back)*.95 + Math.pow(Math.abs(u), 2)*.05*v); };
    const hem = bands.length ? 1 - Math.min(.2, (bands[0].sy + .02)/(top - low)) : .93, edge = bands.length ? [bands[0].c0, bands[0].c1] : cape.c0 === cape.c1 ? [mul(cape.c0, .8), mul(cape.c1, .8)] : [TEAM_COL[0].dark, TEAM_COL[1].dark], lining = cape.c0 === cape.c1 ? [mul(cape.c0, .7), mul(cape.c1, .7)] : [TEAM_COL[0].dark, TEAM_COL[1].dark];
    for(const [v0, v1, n, cc] of [[0, hem, rows, [cape.c0, cape.c1]], [hem, 1, 1, edge]]) for(const face of [-1, 1]){ const vs = [], s = sheet(n, cols, (i, j) => { const v = v0 + (v1 - v0)*i/n, q = pt(j/cols*2 - 1, v); vs.push(v); q.z += face*.007; return q; }); outward(s, V(0, 0, face)); smooth(s); const k = face < 0 ? cc : lining; x.emit(s, I4(), T.bone, k[0], k[1], {skin:i => { const w = Math.min(1, vs[i]*2.5); return w <= 0 ? [T.bone, T.bone, 1] : [bone, T.bone, w]; }}); }
    if(!LOD) for(const sg of [-1, 1]) x.emit(moved(ball(.045, .045, .03, 1), sg*neck*.8, top - .05, T.out(top - .05, .9)*.75), I4(), T.bone, 0xf2c94c, 0xf2c94c, {team:0, k:1}); // its clasps
  }
  function coat(x){ // the plague doctor's: a long coat with a flared, notched skirt and a short cape over the shoulders
    const t = x.parts.find(p => p.tag === 'torso'), at = p => V().setFromMatrixPosition(p.R), own = x.parts.filter(p => p.bone === t.bone && p.kind === 'box' && !p.tag && p.inHead !== true), main = own.find(p => p.sy > .7), cape = own.find(p => p.sx > .6 && p.sy < .2); if(!main || !cape) return; const c = at(main), y1 = c.y + main.sy/2, y0 = .36, w = t.sx*.62, d = t.sz*.85, n = LOD ? 9 : 24;
    for(const p of own) if(p.c0 === main.c0 || p === cape) p.skip = true; for(const p of x.parts) if(p.tag === 'belt') p.skip = true; const s = loft([[y0, w*1.32, d*1.75, 0, -.02, .8], [y0 + .12, w*1.26, d*1.62, 0, -.02, .8], [.62, w*1.1, d*1.3, 0, -.01, .75], [.8, w*.98, d*1.08, 0, 0, .7], [1.0, w*1.02, d*1.1], [1.2, w*1.1, d*1.15], [y1, w*.8, d*.85]], n, false); for(let j = 0; j < Math.min(n, s.p.length/3); j++) s.p[j*3 + 1] += (j % 4 < 2 ? .05 : -.02); smooth(s); x.emit(s, I4(), t.bone, main.c0, main.c1, {});
    x.emit(moved(turned([[-.16, 1.12], [-.13, 1.16], [-.02, 1.0], [.06, .68], [.1, .42]], 18, w*1.25, d*1.55), 0, y1 + .02, -.01), I4(), t.bone, cape.c0, cape.c1, {}); }
  function scarf(x){ const t = x.parts.find(p => p.tag === 'torso'); if(!t || x.race === 'paper') return; const top = V().setFromMatrixPosition(t.R).y + t.sy/2; for(const p of x.parts){ if(p.tag || p.skip || p.kind !== 'box' || p.bone !== t.bone || p.inHead === true) continue; const c = V().setFromMatrixPosition(p.R); if(Math.abs(c.x) > .02 || p.sy < .08 || p.sy > .2 || p.sx < .38 || p.sx > .6 || p.sz < .28 || p.sz > .42 || c.y < top - .06 || Math.abs(V().setFromMatrixColumn(p.R, 1).y) < .98) continue;
      p.skip = true; const h = p.sy*.62, s = turned([[-h, .8], [-h*.8, 1.04], [-h*.2, 1.12], [h*.15, 1.02], [h*.35, 1.06], [h*.8, .98], [h, .78]], 18, p.sx*.42, p.sz*.5); x.emit(moved(s, 0, Math.min(c.y, top + .05), .01, .06), I4(), t.bone, p.c0, p.c1, {}); } } // wound round the neck
  /* ---- weapons, forged in the space of the grip: y runs along the weapon, z is the way it cuts ---- */
  const STEEL = 0xc9d0d8, IRON = 0x59606b, DARKWOOD = 0x6b4630, OAK = 0x9b6a43, BRASS = 0xd9a441;
  const ARMS = {
    brawler:t => t.sword(.1, .98, .062, {guard:.15}), knight:t => t.sword(.15, 1.3, .072, {guard:.19, steel:0xc9d2e3, brass:0xf2c94c, big:1}), windup:t => t.sword(.15, 1.14, .058, {guard:.15, steel:0xaab4be, brass:0xc8964a}),
    skeleton:t => t.sword(.09, .86, .058, {guard:.13, steel:0xa39a8e, brass:0x4a3f36, grip:0x2e2a26, worn:1}), blackknight:t => t.sword(.28, 1.32, .1, {guard:.22, steel:0x5a6068, brass:0x56606a, grip:0x3a2a22, big:1, rune:0x6dffa8, barbs:1}), headhunter:t => t.sword(.13, .66, .05, {guard:.07, grip:0x4a3a2a, steel:0xc8ccd2, hook:1}),
    dancer:t => t.sword(.17, .92, .046, {guard:.1, steel:0xe4edf4, brass:0xd8b74a, grip:0x3b3b44, curve:.2, kind:'sabre'}), whirl:t => t.sword(.17, 1.12, .058, {guard:.13, brass:0xc9a050, curve:.22, kind:'scimitar'}), genie:t => t.sword(.15, 1.1, .062, {guard:.14, steel:0xe8eef4, brass:0xf2c94c, grip:0x6a4a2a, curve:.2, kind:'scimitar'}), scale:t => t.sword(.21, 1.12, .09, {guard:.15, brass:0xd9a640, curve:.08, kind:'falchion'}),
    duster:t => t.sword(.14, .62, .05, {guard:.09, steel:0xe8eef4, brass:0xc9a04a, grip:0x5a3f2a, curve:.12, kind:'scimitar'}), chameleon:t => t.sword(.12, .58, .046, {guard:.1, brass:0x3a3a3a}), changeling:t => t.sword(.14, .58, .045, {guard:.08, grip:0x3a2a22, brass:0x59606b, curve:.07, kind:'sabre'}), snaketooth:t => t.sword(.12, .56, .045, {guard:.07, grip:0x3a2a22, steel:0xc8ccd2, brass:0x59606b, curve:.1, kind:'sabre'}), sharper:t => t.sword(.1, .4, .04, {guard:.07, grip:0x4a3020, steel:0x9098a0, brass:0x59606b}), goblin:t => t.sword(.09, .47, .045, {guard:.06, grip:0x5a3a22, steel:0x9a8a7a, brass:0x5a3a22, worn:1}),
    spear:t => t.spear(-.7, 1.6, .08, .46, {cloth:1}), houndsman:t => t.spear(-.4, 1.04, .075, .4, {wings:1}), remora:t => t.spear(-.3, .5, .05, .26, {wood:0x8a6236, steel:0xc8ccd2, wings:1}),
    chief:t => t.axe(-.28, 1.16, .95, .46, .3, {spike:1, bands:1, wood:OAK}), axer:t => t.axe(-.12, .5, .37, .28, .15, {wood:OAK}), warden:t => t.axe(-.1, .62, .5, .3, .19, {spike:1, wood:OAK}), headsman:t => t.axe(-.2, 1.34, 1.08, .52, .37, {spike:1, bands:1, wood:DARKWOOD}), lumber:t => t.axe(-.2, 1.42, 1.24, .46, .27, {spike:1, wood:0x7a5232, iron:0x9aa2aa, steel:0xdde4ea, thick:.055}), alpha:t => t.axe(-.15, 1.16, 1.0, .44, .26, {wood:OAK, iron:0x8a8f98, steel:0xa8adb6, thick:.085, stone:1}), duelist:t => t.cleaver(),
    shield:t => t.mace(0, .62, .125, {n:6}), smith:t => t.hammer(-.1, .72, .19, .115, {wood:OAK}), miner:t => t.pick(-.17, .76, .46), imp:t => t.fork(-.2, .86, .15, .26, {wood:0x2e2424, steel:0x4a4048}), triton:t => t.fork(-.62, 1.1, .17, .46, {wood:0xc9a54a, steel:0xe0bf62, big:1}), reaper:t => t.scythe(-.55, 1.45)
  };
  function forge(x){
    const make = ARMS[x.type]; if(!make) return; for(const name of ['armR', 'armL', 'hook']){
      const b = x.by(name); if(b < 0) continue; let mine = x.parts.filter(p => p.bone === b && !p.inHead && !p.tag), F = I4();
      if(name !== 'hook'){ if(name === 'armL' && !/^(dancer|whirl|snaketooth)$/.test(x.type)) continue; const top = p => { let q = p.par; if(q === p.own) return null; while(q.parent !== p.own) q = q.parent; return q; }, groups = new Map(); for(const p of mine){ const g = top(p); if(g) groups.set(g, (groups.get(g) || []).concat(p)); } if(!groups.size) continue; let best = null, most = -1; for(const [g, l] of groups){ const m = Math.max(...l.map(p => Math.max(p.sx, p.sy, p.sz) + Math.abs(V().setFromMatrixPosition(p.R).y)*.01)); if(m > most) most = m, best = g; }
        mine = groups.get(best); F = new THREE.Matrix4().copy(mine[0].own.matrixWorld).invert().multiply(mine[0].par.matrixWorld); const q = V(), X = V(), Y = V(), Z = V(); F.extractBasis(X, Y, Z); q.setFromMatrixPosition(F); F = new THREE.Matrix4().makeBasis(X.normalize(), Y.normalize(), Z.normalize()).setPosition(q); }
      else if(!/^(axer)$/.test(x.type)) continue;
      for(const p of mine) p.skip = true; make(tools(x, b, F)); }
  }
  function heavy(x){ // a maul and a lance have bones of their own
    const maul = x.type === 'hammer', b = x.by(maul ? 'maul' : 'lance'); if(b < 0) return; const F = maul ? new THREE.Matrix4().makeRotationX(Math.PI).multiply(new THREE.Matrix4().makeRotationY(Math.PI/2)) : new THREE.Matrix4().makeRotationX(Math.PI/2), team = c => c === TEAM_COL[0].main || c === TEAM_COL[0].light || c === TEAM_COL[0].dark; for(const p of x.parts) if(p.bone === b && (maul || !team(p.c0))) p.skip = true; const T = tools(x, b, F);
    if(maul) T.hammer(-.14, 1.12, .33, .19, {wood:OAK, cloth:1}); else { T.spear(-.62, 1.8, .07, .34, {lance:1}); } }
  function tools(x, bone, F){
    const put = (s, c, k = {}) => Array.isArray(c) ? x.emit(s, F, bone, c[0], c[1], Object.assign({bend:'hand'}, k)) : x.emit(s, F, bone, c, c, Object.assign({bend:'hand', team:0}, k)), M = {k:1}, seg = LOD ? 5 : 10;
    const rod = (y0, y1, r, c, k = {}) => put(moved(turned([[-.5, .8], [-.5 + .02, 1.05], [0, .94], [.5 - .02, 1.05], [.5, .8]].map(([y, q]) => [y*(y1 - y0), q]), LOD ? 5 : 9, r, r), 0, (y0 + y1)/2, 0), c, k), ring = (y, r, c, h = .04, k = M) => put(moved(turned([[-h/2, .9], [-h/4, 1.08], [h/4, 1.08], [h/2, .9]], seg, r, r), 0, y, 0), c, k);
    const pip = (px, y, z, r, c, k = M) => put(moved(ball(r, r, r, LOD ? 0 : 1), px, y, z), c, k), line = (pts, c, k = {}, n = 7) => { for(const q of tube(pts, LOD ? 4 : n, [{c0:Array.isArray(c) ? c[0] : c, c1:Array.isArray(c) ? c[1] : c}])) put(q.s, c, k); };
    /* a flat, keen thing: rows [y, back, face from, face to, edge, half thickness]; flats in one colour, the ground edges in a brighter one */
    function keen(rows, c, bright, both = true){ const flat = S(), edge = S(), quad = (o, a, b, d, e) => { const f = o.p.length/3; for(const q of [a, b, d, e]) push(o, q, [0, 0, 0]); o.i.push(f, f + 1, f + 2, f, f + 2, f + 3); };
      for(let i = 0; i < rows.length - 1; i++){ const [y0, a0, b0, c0, d0, t0] = rows[i], [y1, a1, b1, c1, d1, t1] = rows[i + 1]; for(const sg of [1, -1]){ const o = (q0, q1, r0, r1, u0, u1, v0, v1) => sg > 0 ? [[u0, y0, q0], [u1, y1, q1], [v1, y1, r1], [v0, y0, r0]] : [[-v0, y0, r0], [-v1, y1, r1], [-u1, y1, q1], [-u0, y0, q0]]; quad(flat, ...o(b0, b1, c0, c1, t0, t1, t0, t1)); quad(edge, ...o(c0, c1, d0, d1, t0, t1, 0, 0)); quad(both ? edge : flat, ...o(a0, a1, b0, b1, both ? 0 : t0*.8, both ? 0 : t1*.8, t0, t1)); if(!both && sg > 0) quad(flat, [-t0*.8, y0, a0], [-t1*.8, y1, a1], [t1*.8, y1, a1], [t0*.8, y0, a0]); } }
      { const [y, a, , , d, t] = rows[0]; quad(flat, [0, y, a], [t, y, (a + d)/2], [0, y, d], [-t, y, (a + d)/2]); } const fixed = s => { const A = V(), B = V(), C = V(), m = V(); const h = hard(s); return h; }; put(fixed(flat), c, M); put(fixed(edge), bright, M); }
    const light = c => { const q = new THREE.Color(c); return q.lerp(new THREE.Color(0xffffff), .42).getHex(); };
    const T = {
      sword(y0, y1, w, o = {}){ const c = o.steel || STEEL, L = y1 - y0, n = LOD ? 4 : 9, rows = [], kind = o.kind || 'sword', t = o.big ? .024 : .019, brass = o.brass || BRASS, gy = y0 - .02;
        for(let i = 0; i <= n; i++){ const u = i/n, y = y0 + L*u, z = -(o.curve || 0)*u*u + (o.curve || 0)*.3*Math.sin(u*Math.PI), tip = Math.max(0, (u - (kind === 'falchion' ? .72 : .84))/(kind === 'falchion' ? .28 : .16)); let q = w*(1 - .16*u); if(kind === 'scimitar') q = w*(.82 + .55*Math.sin(Math.min(1, u*1.12)*Math.PI*.72)); if(kind === 'falchion') q = w*(.72 + .5*u); if(kind === 'sabre') q = w*(1 - .22*u); const cut = 1 - tip*tip*(kind === 'sword' ? .97 : .98); let f = q*cut, k = q*cut; if(kind !== 'sword'){ f = q*(1 - Math.pow(tip, 1.6)*(kind === 'falchion' ? 1.7 : 1.0)); k = q*(kind === 'falchion' ? 1 : 1 - tip*.9); if(kind === 'falchion'){ f = q*(1 - tip*.1); k = q*(1 - Math.pow(tip, 1.3)*1.85); } } const worn = o.worn && i > 1 && i < n - 1 && !LOD ? (i % 3 === 0 ? .72 : i % 3 === 1 ? 1.04 : .92) : 1; const a = z - k, d = z + f*worn, m = (a + d)/2, h = (d - a)/2; rows.push([y, a, m - h*(kind === 'sword' ? .42 : .8), m + h*.42, d, t*(1 - tip*.85)]); }
        keen(rows, c, light(c), kind === 'sword' || kind === 'sabre');
        const g = o.guard || .12, B = brass; if(kind === 'sword' || kind === 'falchion') line([[0, gy + (o.big ? .05 : .03), -g, .02], [0, gy, -g*.6, .024], [0, gy - .005, 0, .036], [0, gy, g*.6, .024], [0, gy + (o.big ? .05 : .03), g, .02]], B, M); else { line([[0, gy + .05, -g*.9, .016], [0, gy, -g*.5, .022], [0, gy, 0, .034], [0, gy, g*.55, .022], [0, gy - .04, g*.85, .016]], B, M); if(!LOD && kind === 'sabre') line([[0, gy, g*.55, .013], [0, gy - .1, g*.75, .013], [0, gy - .2, g*.35, .013]], B, M); }
        for(const sg of [-1, 1]) if(!LOD && kind !== 'sabre') pip(0, gy + (o.big ? .05 : .03)*(kind === 'scimitar' ? (sg < 0 ? 1.7 : -1.3) : 1), sg*g*(kind === 'scimitar' ? .88 : 1), .027, B); const low = gy - (o.big ? .24 : .19); rod(low, gy, .032, o.grip || DARKWOOD); if(!LOD) for(let i = 1; i < 4; i++) ring(low + (gy - low)*i/4, .033, light(o.grip || DARKWOOD), .018, {}); pip(0, low - .02, 0, o.big ? .058 : .045, B);
        if(o.rune) for(const sg of [-1, 1]) put(moved(box(.006, L*.6, .022, .002), sg*.023, y0 + L*.42, 0), o.rune); if(o.barbs && !LOD) for(const u of [.22, .5]) for(const sg of [-1, 1]) line([[0, y0 + L*u - .04, sg*w*.8, .022], [0, y0 + L*u + .05, sg*w*1.75, .003]], c, M, 5); if(o.hook) line([[0, y1 - .12, .02, .024], [0, y1 - .02, .09, .02], [0, y1 - .09, .17, .004]], c, M, 5); },
      spear(y0, y1, w, len, o = {}){ const c = o.steel || STEEL; if(o.lance){ put(moved(turned([[-1.21, .8], [-1.19, 1.05], [-.62, 1.0], [-.5, 1.25], [.2, 1.0], [1.24, .62]], LOD ? 5 : 10, .042, .042), 0, (y0 + y1)/2, 0), OAK); put(moved(turned([[-.1, 1], [-.08, 1.06], [0, .62], [.12, .3]], LOD ? 7 : 16, .13, .13), 0, .14, 0), IRON, M); } else rod(y0, y1 + .03, .03, o.wood || OAK); ring(y0 + .02, .034, IRON, .06); const rows = [], n = LOD ? 3 : 7; for(let i = 0; i <= n; i++){ const u = i/n, q = w*(u < .3 ? .42 + .58*Math.sin(u/.3*Math.PI/2) : Math.pow(1 - (u - .3)/.7, .8)); rows.push([y1 + .04 + len*u, -q, -q*.38, q*.38, q, .03*(1 - u*.9)]); } keen(rows, c, light(c)); put(moved(turned([[-.09, .72], [-.05, .95], [.05, 1.05], [.08, .8]], seg, .042, .042), 0, y1 + .01, 0), IRON, M);
        if(o.wings) line([[0, y1 - .02, -w*1.7, .008], [0, y1 - .05, -w*.7, .022], [0, y1 - .05, w*.7, .022], [0, y1 - .02, w*1.7, .008]], IRON, M, 6); if(o.cloth){ const C0 = TEAM_COL[0], C1 = TEAM_COL[1]; put(moved(turned([[-.16, .5], [-.13, 1], [-.02, .74], [.03, .4]], LOD ? 5 : 12, .085, .085), 0, y1 - .08, 0), [C0.main, C1.main]); put(moved(turned([[-.025, .9], [0, 1.1], [.025, .9]], seg, .046, .046), 0, y1 - .05, 0), [C0.light, C1.light]); } },
      haft(y0, y1, o, r = .034){ rod(y0, y1, r, o.wood || OAK); ring(y0 + .02, r*1.12, o.iron || IRON, .05); if(!LOD) for(const k of [.1, .16, .22]) ring(y0 + k + .05, r*1.03, 0x4a3426, .025, {}); },
      axe(y0, y1, y, L, h, o = {}){ const c = o.iron || IRON, e = o.steel || STEEL, t = o.thick || .04; T.haft(y0, y1, o, o.thick > .05 ? .042 : .034); if(!o.stone) put(moved(box(t*2.1, h*.72, .1, .018), 0, y, 0), c, M); else for(const k of [-.09, 0, .09]) ring(y + k, .058, 0xe8e2d2, .04, {});
        const n = LOD ? 3 : o.bands ? 5 : 7, m = LOD ? 4 : 8, at = (u, v) => { const q = h*(.36 + .64*Math.pow(u, 1.7)), bow = 1 - v*v; return [y + v*q - (v < 0 ? .1*h*u*u*-v : 0), .02 + (L - .02)*u*(.8 + .2*bow)]; };
        const S1 = (u0, u1, col) => { const s = S(); for(const sg of [1, -1]) for(let i = 0; i < n; i++) for(let j = 0; j < m; j++){ const P = (a, b) => { const u = u0 + (u1 - u0)*a/n, v = b/m*2 - 1, [Y, Z] = at(u, v); return [sg*t*Math.pow(1 - u, .55)*(1 - .7*Math.pow(Math.abs(v), 5)), Y, Z]; }, f = s.p.length/3, q = [P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j)]; if(sg > 0) q.reverse(); for(const a of q) push(s, a, [0, 0, 0]); s.i.push(f, f + 1, f + 2, f, f + 2, f + 3); } put(o.stone ? hard(s) : weld(s), col, M); }; S1(0, .8, c); S1(.8, 1, e);
        if(!LOD && !o.stone) for(const sg of [-1, 1]) for(const j of [-1, 1]) line([[0, y + sg*h*.355, .03, t*.8], [0, y + sg*h*.36, L*.3, t*.5]], c, M, 5); if(o.spike) line([[0, y, -.03, .045], [0, y, -.12, .036], [0, y - .02, -.24, .004]], c, M, 6); if(o.bands) for(const k of [-.62, .62]) ring(y + h*k, .042, BRASS, .045); if(!o.stone) put(moved(turned([[-.03, 1], [.02, .9], [.05, .3]], seg, .04, .04), 0, y1, 0), c, M); },
      cleaver(){ rod(-.04, .37, .04, 0x5a3a22); ring(-.03, .048, 0x59606b, .05); ring(.35, .05, 0x59606b, .06); const c = 0xb8bec6; keen([[.35, -.1, -.09, .14, .22, .026], [.42, -.11, -.1, .2, .3, .028], [.6, -.11, -.1, .22, .33, .028], [.78, -.11, -.1, .2, .31, .026], [.87, -.09, -.08, .12, .22, .022]], c, light(c), false); if(!LOD) for(const sg of [-1, 1]) put(moved(turned([[-.004, 1], [.004, .9]], 10, .035, .035), sg*.027, .77, -.02, 0, 0, Math.PI/2), 0x3a3a40); },
      mace(y0, y, r, o = {}){ rod(y0 - .02, y, .032, DARKWOOD); ring(y0, .042, IRON, .05); if(!LOD) for(const k of [.06, .12, .18]) ring(y0 + k, .036, 0x4a3426, .025, {}); ring(y - r*1.15, .05, BRASS, .045); put(moved(turned([[-r*1.1, .3], [-r*.7, .62], [0, .72], [r*.7, .62], [r*1.1, .3], [r*1.35, .05]], LOD ? 6 : 14, r, r), 0, y, 0), 0x8a929c, M); const n = LOD ? 4 : o.n; for(let j = 0; j < n; j++){ const a = j/n*Math.PI*2, s = S(), P = [[-r*.95, .5], [-r*.35, 1.2], [r*.35, 1.2], [r*.95, .5]]; const prof = box(.032, r*1.5, r*.62, .012); for(let k = 0; k < prof.p.length; k += 3) prof.p[k + 1] *= prof.p[k + 2] > 0 ? .55 : 1.1; put(moved(moved(prof, 0, 0, r*.92), 0, y, 0, 0, a), STEEL, M); } pip(0, y + r*1.3, 0, .034, BRASS); },
      hammer(y0, y, a, h, o = {}){ T.haft(y0, y + .1, o, .036); put(moved(box(a*1.15, h*1.5, h*1.5, .03), 0, y, 0), IRON, M); for(const sg of [-1, 1]){ put(moved(turned([[-.05, .8], [-.02, 1.05], [.05, 1.1], [.075, .95]], LOD ? 6 : 8, h*.98, h*.98), sg*a*.82, y, 0, 0, 0, -sg*Math.PI/2), 0x8a929c, M); } for(const sg of [-1, 1]) put(moved(box(.035, h*1.62, h*1.62, .02), sg*a*.34, y, 0), BRASS, M); put(moved(box(.07, .05, .07, .012), 0, y + h*.85, 0), o.wood); if(o.cloth){ const C = k => [TEAM_COL[0][k], TEAM_COL[1][k]]; put(moved(box(a*.42, h*1.72, h*1.72, .03), 0, y, 0), C('main')); rod(-.1, .14, .05, C('main')); } },
      pick(y0, y, a){ T.haft(y0, y + .09, {}, .038); put(moved(box(.15, .13, .13, .025), 0, y, 0), IRON, M); for(const sg of [-1, 1]) line([[sg*.05, y, 0, .056], [sg*a*.45, y - .01, 0, .05], [sg*a*.75, y - .06, 0, .036], [sg*a, y - .15, 0, .006]], sg < 0 ? IRON : 0x6a7280, M, 6); ring(y - .1, .05, BRASS, .035); },
      fork(y0, y, w, len, o){ rod(y0, y, o.big ? .034 : .028, o.wood, o.big ? M : {}); ring(y0 + .02, .04, o.steel, .05); ring(y - .04, .046, o.steel, .06); line([[-w, y + len*.35, 0, .024], [-w*.8, y + .06, 0, .03], [0, y, 0, .036], [w*.8, y + .06, 0, .03], [w, y + len*.35, 0, .024]], o.steel, M, 7); for(const sg of [-1, 0, 1]){ const top = y + len*(sg ? .95 : 1.15); line([[sg*w, y + (sg ? len*.3 : 0), 0, .024], [sg*w*1.02, top - .12, 0, .02]], o.steel, M, 6); put(moved(turned([[-.1, .25], [-.085, 1], [.02, .5], [.1, .02]], LOD ? 4 : 6, .05, .028), sg*w*1.02, top - .03, 0), o.steel, M); } if(o.big && !LOD) for(const k of [.12, .24, .36]) ring(y - k, .038, 0xb08a34, .03); },
      scythe(y0, y1){ line([[0, y0, -.05, .034], [0, y0 + .5, .02, .036], [0, y0 + 1.2, -.01, .036], [0, y1, .0, .038]], 0x3a2e26, {}, 8); if(!LOD) line([[0, y0 + .62, .0, .024], [0, y0 + .64, .14, .024]], 0x3a2e26, {}, 6); ring(y1 - .04, .05, IRON, .1); const n = LOD ? 4 : 10, s = S(), e = S(), quad = (o, q) => { const f = o.p.length/3; for(const a of q) push(o, a, [0, 0, 0]); o.i.push(f, f + 1, f + 2, f, f + 2, f + 3); }, P = (u, v, sg) => { const a = u*1.25, R = .86, w = .17*Math.pow(1 - u, .6) + .004, cz = Math.sin(a)*R, cy = y1 + .02 - (1 - Math.cos(a))*R*.95 - v*w; return [sg*.02*(1 - v*v*.95)*(1 - u*.7), cy, cz - .02]; };
        for(const sg of [1, -1]) for(let i = 0; i < n; i++) for(const [o, v0, v1] of [[s, 0, .7], [e, .7, 1]]){ const q = [P(i/n, v0, sg), P((i + 1)/n, v0, sg), P((i + 1)/n, v1, sg), P(i/n, v1, sg)]; if(sg < 0) q.reverse(); quad(o, q); } put(hard(s), 0x7a828a, M); put(hard(e), 0xd6dde4, M); }
    }; return T;
  }
  function weld(s){ const o = S(), at = new Map(); for(const i of s.i){ const q = s.p.slice(i*3, i*3 + 3), k = q.map(v => Math.round(v*1e4)).join(); if(!at.has(k)) at.set(k, push(o, q, [0, 0, 0])); o.i.push(at.get(k)); } smooth(o); return o; } // corners in one place become one, so that the light runs over them
  /* ---- the engines: a cart of beams on spoked wheels that turn, a throwing arm with a bowl, a great bow ---- */
  function hoop(r0, r1, w, seg){ const s = S(), quad = (a, b, c, d, n) => { const f = s.p.length/3; for(const [k, q] of [a, b, c, d].entries()) push(s, q, n(k)); s.i.push(f, f + 1, f + 2, f, f + 2, f + 3); }, P = (r, a, x) => [x, Math.cos(a)*r, Math.sin(a)*r]; // a ring about the x axis, square in section
    for(let j = 0; j < seg; j++){ const a = j/seg*Math.PI*2, b = (j + 1)/seg*Math.PI*2, N = (q, k) => [0, Math.cos(q)*k, Math.sin(q)*k]; quad(P(r1, a, -w/2), P(r1, b, -w/2), P(r1, b, w/2), P(r1, a, w/2), k => N(k === 1 || k === 2 ? b : a, 1)); quad(P(r0, a, w/2), P(r0, b, w/2), P(r0, b, -w/2), P(r0, a, -w/2), k => N(k === 1 || k === 2 ? b : a, -1)); quad(P(r1, a, w/2), P(r1, b, w/2), P(r0, b, w/2), P(r0, a, w/2), () => [1, 0, 0]); quad(P(r0, a, -w/2), P(r0, b, -w/2), P(r1, b, -w/2), P(r1, a, -w/2), () => [-1, 0, 0]); }
    const A = V(), B = V(), C = V(), n = V(); for(let k = 0; k < s.i.length; k += 3){ A.fromArray(s.p, s.i[k]*3); B.fromArray(s.p, s.i[k + 1]*3).sub(A); C.fromArray(s.p, s.i[k + 2]*3).sub(A); n.fromArray(s.n, s.i[k]*3); if(B.cross(C).dot(n) < 0){ const z = s.i[k]; s.i[k] = s.i[k + 1]; s.i[k + 1] = z; } } return s; }
  function cart(x){
    const {emit, parts} = x, B = x.by('body'), A = x.by('arm'), cat = x.type === 'catapult', at = p => V().setFromMatrixPosition(p.R), WOOD = 0x9b6a43, DARK = 0x6b4630, ROPE = 0xd8c08a, IRON = 0x59606b, T0 = TEAM_COL[0], T1 = TEAM_COL[1];
    const put = (s, c, bone = B, k = {}) => emit(s, I4(), bone, c, c, Object.assign({team:0}, k)), team = (s, n, bone = B) => emit(s, I4(), bone, T0[n], T1[n]), bar = (a, b, w, h, c, bone = B) => { const d = V(...b).sub(V(...a)), l = d.length(), q = new THREE.Matrix4().lookAt(V(0, 0, 0), d.clone().negate(), Math.abs(d.y) > l*.98 ? V(0, 0, 1) : V(0, 1, 0)); const s = box(w, h, l, .02), v = V(), m = q.setPosition((a[0] + b[0])/2, (a[1] + b[1])/2, (a[2] + b[2])/2); emit(s, m, bone, c, c, {team:0}); };
    const rod = (a, b, r, c, bone = B, seg = 8, k = {}) => { for(const q of tube([[...a, r], [...b, r]], seg, [{c0:c, c1:c}])) emit(q.s, I4(), bone, c, c, Object.assign({team:0}, k)); };
    const wheels = parts.filter(p => p.kind === 'wheel'), pole = parts.find(p => p.bone === B && p.kind === 'box' && p.sy > 1.3), W = wheels[0].sx, hx = Math.abs(at(wheels[0]).x), hz = Math.abs(at(wheels[0]).z), Y = W;
    for(const p of parts) if((p.bone === B && p !== pole) || p.bone === A) p.skip = true;
    wheels.forEach((p, i) => { const c = at(p), b = x.add('wheel' + i, null, B, c.clone()), go = (s, col, k = {}) => emit(moved(s, c.x, c.y, c.z), I4(), b, col, col, Object.assign({team:0}, k)), sg = Math.sign(c.x);
      go(hoop(W*.76, W*.95, .13, LOD ? 9 : 20), DARK); if(!LOD) go(hoop(W*.94, W, .11, 20), IRON, {k:1}); const n = LOD ? 4 : 8; for(let j = 0; j < (LOD ? 2 : 4); j++) go(moved(box(.055, W*1.6, .07, .01), 0, 0, 0, j/(LOD ? 2 : 4)*Math.PI), WOOD);
      go(moved(turned([[-.12, .8], [-.1, 1], [.1, 1], [.13, .7]], LOD ? 6 : 12, .11, .11), 0, 0, 0, 0, 0, -Math.PI/2*sg), DARK); go(moved(turned([[0, 1], [.05, .8], [.08, .2]], 8, .07, .07), sg*.12, 0, 0, 0, 0, -Math.PI/2*sg), 0xc9d0d8, {k:1}); });
    for(const z of [-hz, hz]) rod([-hx + .02, Y, z], [hx - .02, Y, z], .05, DARK);
    const bx = hx - .24, L = hz + .38, y = Y + .16; for(const sg of [-1, 1]) bar([sg*bx, y, -L], [sg*bx, y, L], .13, .2, WOOD); for(const z of [-L + .16, 0, L - .16]) bar([-bx - .1, y - .02, z], [bx + .1, y - .02, z], .14, .15, DARK);
    /* painted planks and side boards carry the army's colour */
    const n = LOD ? 1 : 5, wd = (bx*2 + .16)/n; for(let i = 0; i < n; i++) team(moved(box(wd - (LOD ? 0 : .018), .05, L*2 - (i % 2 ? .1 : .02), .012), -bx - .08 + wd*(i + .5), y + .125, 0), i % 2 ? 'dark' : 'main');
    for(const sg of [-1, 1]){ team(moved(box(.05, .24, L*1.7, .02), sg*(bx + .12), y + .25, 0), 'main'); team(moved(box(.07, .05, L*1.74, .015), sg*(bx + .12), y + .38, 0), 'light'); if(!LOD) for(const z of [-L*.6, 0, L*.6]) put(moved(ball(.035, .035, .035, 1), sg*(bx + .15), y + .24, z), 0xf2c94c, B, {k:1}); }
    const deck = y + .15; if(cat){ const pv = x.bones[A].node.position, top = 1.62, pz = .25;
      for(const sg of [-1, 1]){ const X = sg*(bx - .02); bar([X, deck - .1, pz + .12], [X, top, pz], .13, .15, WOOD); bar([X, deck, pz - .72], [X, top - .28, pz - .03], .09, .1, DARK); bar([X, deck, pz + .62], [X, top - .4, pz + .05], .08, .09, DARK); if(!LOD) put(moved(turned([[-.05, 1], [-.03, 1.12], [.03, 1.12], [.05, 1]], 10, .1, .11), X, top - .24, pz), ROPE); }
      bar([-bx - .12, top + .02, pz], [bx + .12, top + .02, pz], .15, .15, DARK); { const s = turned([[-.24, .9], [-.21, 1.1], [.21, 1.1], [.24, .9]], LOD ? 7 : 14, .13, .13); put(moved(s, 0, top + .02, pz, 0, 0, Math.PI/2), ROPE); } // the padded beam that stops the arm
      { const s = turned([[-bx + .06, .85], [-bx + .1, 1], [-.16, 1], [-.1, .8], [.1, .8], [.16, 1], [bx - .1, 1], [bx - .06, .85]], LOD ? 7 : 14, .13, .13); put(moved(s, pv.x, pv.y, pv.z, 0, 0, Math.PI/2), ROPE); } // twisted ropes
      for(const q of tube([[0, 0, .12, .1], [0, 0, -.5, .095], [0, 0, -1.2, .08], [0, .01, -1.72, .068]], LOD ? 6 : 10, [{c0:WOOD, c1:WOOD}])) put(q.s, WOOD, A); if(!LOD) for(const z of [-.32, -.8, -1.3]) put(moved(turned([[-.05, 1], [-.03, 1.15], [.03, 1.15], [.05, 1]], 10, .095, .095), 0, 0, z, Math.PI/2), ROPE, A);
      put(moved(turned([[-.14, .45], [-.1, .75], [0, .96], [.08, 1.06], [.1, 1.06], [.1, .9], [.02, .78], [-.06, .4], [-.07, .02]], LOD ? 8 : 16, .27, .27), 0, .09, -1.9), DARK, A); // the bowl
      for(const sg of [-1, 1]){ const c = V(sg*(bx - .12), deck + .13, -.62); put(moved(turned([[-.13, .8], [-.11, .9], [.1, 1.05], [.13, 1.02], [.13, .85], [.08, .8]], LOD ? 7 : 12, .19, .19), c.x, c.y, c.z), ROPE); if(!LOD) [[0, .16, 0], [.09, .12, .07], [-.08, .12, .06], [.02, .12, -.1]].forEach(([a, b, d], i) => put(moved(ball(.095, .085, .09, 1), c.x + a, c.y + b, c.z + d), i % 2 ? 0x6f6b72 : 0x85818a)); } } // two baskets of stones
    else { const pv = x.bones[A].node.position, h = pv.y - .12; bar([0, deck - .1, 0], [0, h, 0], .2, .2, WOOD); for(const [a, b] of [[.42, 0], [-.42, 0], [0, .5], [0, -.5]]) bar([a, deck, b], [a*.2, h - .12, b*.2], .08, .08, DARK); { const s = turned([[-.06, 1], [-.04, 1.1], [.04, 1.1], [.06, 1]], LOD ? 7 : 14, .19, .19); put(moved(s, 0, h - .02, 0), IRON, B, {k:1}); }
      put(moved(box(.22, .13, 2.3, .03), 0, -.02, .1), WOOD, A); for(const sg of [-1, 1]) put(moved(box(.05, .07, 2.1, .015), sg*.085, .07, .05), DARK, A); // the stock with its groove
      put(moved(box(.34, .22, .24, .04), 0, 0, .74), DARK, A); for(const z of [.2, -.55]) put(moved(box(.27, .16, .08, .02), 0, 0, z), IRON, A, {k:1});
      for(const sg of [-1, 1]){ const line = [[sg*.12, .06, .78, .075], [sg*.36, .06, .9, .07], [sg*.62, .06, .88, .058], [sg*.84, .06, .74, .046], [sg*.98, .06, .54, .034], [sg*1.04, .06, .5, .03]]; for(const q of tube(line, LOD ? 5 : 9, [{c0:DARK, c1:DARK}])) put(q.s, DARK, A); if(!LOD) for(const k of [1, 3]) put(moved(ball(line[k][3]*1.25, line[k][3]*1.3, .04, 1), line[k][0], .06, line[k][2], 0, sg*(k === 1 ? .1 : .9) + Math.PI/2), ROPE, A); put(moved(ball(.06, .06, .06, 1), sg*1.03, .06, .5), 0xc9d0d8, A, {k:1}); rod([sg*1.02, .06, .5], [0, .085, -.5], .016, 0xe8dcc0, A, 5); }
      for(const sg of [-1, 1]){ const rows = LOD ? 2 : 6, cols = LOD ? 2 : 5, f = (u, v) => { const X = sg*(.13 + u*.42), y = -.36 + v*(.6 - .12*u*u) + (1 - v)*.1*u*u; return V(X, y, .98 - .2*u*u); }; for(const face of [1, -1]){ const s = sheet(rows, cols, (i, j) => { const q = f(j/cols, i/rows); q.z += face*.02; return q; }); outward(s, V(0, 0, face)); smooth(s); emit(s, I4(), A, face > 0 ? T0.main : T0.dark, face > 0 ? T1.main : T1.dark); } const edge = [[0, 0], [.5, 0], [1, 0], [1, .5], [1, 1], [.5, 1], [0, 1]].map(([u, v]) => { const q = f(u, v); return [q.x, q.y, q.z, .026]; }); for(const q of tube(edge, LOD ? 4 : 6, [{c0:T0.light, c1:T1.light}])) team(q.s, 'light', A); if(!LOD) { const q = f(.52, .5); put(moved(ball(.07, .07, .035, 1), q.x, q.y, q.z + .025), 0xf2c94c, A, {k:1}); } } // two shields for the crew
      { const s = hoop(.13, .17, .04, LOD ? 7 : 14); for(const sg of [-1, 1]){ put(moved(hoop(.13, .17, .04, LOD ? 7 : 14), sg*.2, -.02, -.86), DARK, A); for(let j = 0; j < (LOD ? 1 : 3); j++) put(moved(box(.03, .3, .035, .008), sg*.2, -.02, -.86, j/3*Math.PI), WOOD, A); } rod([-.24, -.02, -.86], [.24, -.02, -.86], .04, IRON, A, 7, {k:1}); } } // the winch
  }
  /* a shield bent like a real one, with a rim all round, instead of a flat board */
  function board(x){ // it stands upright before the fist when the arm is held out, its face to the foe
    const b = x.by('armL'), P = V(), mine = x.parts.filter(p => p.bone === b && p.first !== 0 && p.first !== 1), main = mine.filter(p => p.c0 === TEAM_COL[0].main).sort((p, q) => q.sx*q.sy*q.sz - p.sx*p.sy*p.sz)[0], tower = x.type === 'warden', w = main.sx/2*1.06, h = (tower ? main.sz : main.sy)/2*1.04, bow = .14, k = {bend:'hand'}, [IR0, IR1] = tower ? [0x59606b, 0x59606b] : [TEAM_COL[0].light, TEAM_COL[1].light], G = 0xd9a441; for(const p of mine) p.skip = true;
    const arm = tower ? 1.35 : 1.1, tilt = tower ? .06 : .12, M = new THREE.Matrix4().makeRotationX(arm - tilt), N = V(0, 0, 1).applyMatrix4(M), U = V(0, 1, 0).applyMatrix4(M); M.setPosition(P.x + (tower ? .1 : .04), P.y - .55 + N.y*.13 - U.y*(tower ? .16 : .1), P.z + N.z*.13 - U.z*(tower ? .16 : .1)); const put = (s, c0, c1, o = {}) => x.emit(s, M, b, c0, c1, Object.assign({}, k, o));
    const f = (u, v, up = 0) => { const low = !tower && v < 0; return V(u*w*(low ? 1 - .34*Math.pow(-v, 2.4) : 1), v*h*(1 + (low ? .14*(1 - u*u) : tower ? .07*(1 - u*u) : 0)), -bow*u*u - .04*v*v + up); }, n = LOD ? 3 : tower ? 7 : 9;
    for(const sd of [1, -1]){ const s = sheet(n, n, (i, j) => f(j/n*2 - 1, i/n*2 - 1, sd > 0 ? .022 : -.018)); outward(s, V(0, 0, sd)); smooth(s); put(s, sd > 0 ? TEAM_COL[0].main : 0x6b4630, sd > 0 ? TEAM_COL[1].main : 0x6b4630); }
    const m = LOD ? 2 : 6, line = []; for(const [a, e] of [[[-1, -1], [1, -1]], [[1, -1], [1, 1]], [[1, 1], [-1, 1]], [[-1, 1], [-1, -1]]]) for(let i = 0; i < m; i++){ const t = i/m, q = f(a[0] + (e[0] - a[0])*t, a[1] + (e[1] - a[1])*t); line.push([q.x, q.y, q.z, .036]); } line.push([...line[0]]); for(const q of tube(line, LOD ? 4 : 7, [{c0:IR0, c1:IR1}])) put(q.s, IR0, IR1);
    const strip = (pts, r, c0, c1) => { for(const q of tube(pts.map(([u, v]) => { const t = f(u, v, .028); return [t.x, t.y, t.z, r]; }), LOD ? 4 : 6, [{c0, c1}])) put(q.s, c0, c1); };
    if(tower){ for(const v of [-.6, .6]) strip([-.92, -.45, 0, .45, .92].map(u => [u, v]), .026, G, G); strip([[0, -.42], [.55, 0], [0, .42], [-.55, 0], [0, -.42]], .02, G, G); } else { strip([-.9, -.5, 0, .5, .92].map(v => [0, v]), .03, IR0, IR1); strip([-.95, -.5, 0, .5, .95].map(u => [u, .2]), .03, IR0, IR1); }
    const q = f(0, tower ? 0 : .2, .04); put(moved(ball(.12, .06, .12, 2), q.x, q.y, q.z, Math.PI/2), 0xf2b632, 0xf2b632, {team:0, k:1});
  }
  /* a short cape over the shoulders of those who wear a robe; the prototype's was a block across the neck */
  function mantle(x){
    const at = q => V().setFromMatrixPosition(q.R), b = x.by('body'), p = x.parts.find(q => q.bone === b && !q.tag && !q.skip && q.kind === 'box' && Math.abs(q.sx - .44) < .01 && q.sy < .2 && Math.abs(q.sz - .3) < .01); if(!p || !x.parts.some(q => q.bone === b && q.kind === 'cone' && q.sy > .9)) return; const y = at(p).y - 1.22; p.skip = true;
    const big = x.facet ? .025 : 0, L = [[1.1, .43 + big], [1.12, .465 + big], [1.2, .46 + big], [1.31, .44 + big], [1.395 + big, .35 + big], [1.43 + big, .2], [1.45, .15], [1.5, .165]], n = LOD ? 9 : 26, m = L.length, s = sheet(m - 1, n, (i, j) => { const a = j/n*Math.PI*2, [h, q] = L[i], w = i < 4 ? 1 + .035*Math.sin(a*7)*(1 - i/4) : 1; return V(Math.sin(a)*q*w, h + y + (i < 3 ? -.05*Math.cos(a)*Math.cos(a) : 0), Math.cos(a)*q*(q > .22 ? .68 : .9)*w); }); outward(s); smooth(s); x.emit(s, I4(), b, p.c0, p.c1, {});
    const hem = []; for(let j = 0; j <= n; j++){ const a = j/n*Math.PI*2, q = (.462 + big)*(1 + .035*Math.sin(a*7)); hem.push([Math.sin(a)*q, 1.115 + y - .05*Math.cos(a)*Math.cos(a), Math.cos(a)*q*.68, .018]); } for(const q of tube(hem, LOD ? 3 : 5, [{c0:TEAM_COL[0].light, c1:TEAM_COL[1].light}])) x.emit(q.s, I4(), b, TEAM_COL[0].light, TEAM_COL[1].light, {});
    if(!LOD) x.emit(moved(ball(.042, .042, .025, 1), 0, 1.36 + y, .27), I4(), b, 0xf2c94c, 0xf2c94c, {team:0, k:1});
  }
  const headAt = x => { const hd = x.parts.find(p => p.tag === 'head'); if(!hd) return null; const c = V().setFromMatrixPosition(hd.R); return {hd, c, rel:p => { const v = V().setFromMatrixPosition(p.R).sub(c); return [v.x/hd.sx, v.y/hd.sy, v.z/hd.sz]; }, put:(s, c0, c1 = c0, k = {}) => { for(let i = 0; i < s.p.length; i += 3){ s.p[i] = c.x + s.p[i]*hd.sx; s.p[i + 1] = c.y + s.p[i + 1]*hd.sy; s.p[i + 2] = c.z + s.p[i + 2]*hd.sz; } smooth(s); x.emit(s, I4(), hd.bone, c0, c1, Object.assign({head:x.head}, c0 === c1 ? {team:0} : {}, k)); }}; }; // shapes on a head, in its own measure
  /* a hood or a headcloth: open round the face, falling to the shoulders */
  function hood(x){
    const h = headAt(x); if(!h) return; const own = x.parts.filter(p => p.inHead === true && p.kind === 'box' && !p.tag && !p.skip && p.sy > h.hd.sy*.85 && (() => { const [a, b, d] = h.rel(p); return Math.abs(b) < .3 && (d < -.5 && p.sx > h.hd.sx || Math.abs(a) > .8 && p.sz > h.hd.sz*.9); })()); if(own.length !== 3) return; const {c0, c1} = own[0]; for(const p of own) p.skip = true; x.hooded = true;
    const L = [[1.15, 0, 0], [1.1, .4, 0], [.93, .72, 0], [.72, .94, 0], [.5, 1.07, .55], [.25, 1.15, .86], [0, 1.18, .97], [-.4, 1.15, .95], [-.8, 1.0, .74], [-1.05, .84, .6], [-1.25, .6, .55]], m = L.length - 1, n = LOD ? 9 : 24, f = (i, u, k = 1) => { const [y, R, o] = L[i], a = o + (Math.PI*2 - o*2)*u, w = 1 + (y < -.3 ? .03*Math.sin(a*8) : 0); return V(Math.sin(a)*R*w*k, y*(k < 1 ? .97 : 1), Math.cos(a)*R*w*k - .07); };
    for(const k of [1, .93]){ const s = sheet(m, n, (i, j) => f(i, j/n, k)); outward(s, V(0, 0, 0)); fix(s, k < 1 ? -1 : 1); h.put(s, c0, c1); }
    const edge = []; for(let i = m; i > 3; i--) edge.push(f(i, 0, .97)); edge.push(V(0, .66, .9)); for(let i = 4; i <= m; i++) edge.push(f(i, 1, .97)); for(const q of tube(edge.map(q => [q.x, q.y, q.z, .07]), LOD ? 4 : 6, [{c0:TEAM_COL[0].light, c1:TEAM_COL[1].light}])) h.put(q.s, TEAM_COL[0].light, TEAM_COL[1].light);
  }
  function fix(s, sg){ const A = V(), B = V(), C = V(), M = V(); for(let i = 0; i < s.i.length; i += 3){ A.fromArray(s.p, s.i[i]*3); B.fromArray(s.p, s.i[i + 1]*3); C.fromArray(s.p, s.i[i + 2]*3); M.copy(A).add(B).add(C); if(B.sub(A).cross(C.sub(A)).dot(M)*sg < 0){ const z = s.i[i]; s.i[i] = s.i[i + 1]; s.i[i + 1] = z; } } } // a shell about the middle: faces out (1) or in (-1)
  /* the sand people's comb of hair: locks swept back, not three boards */
  function crest(x){
    const h = headAt(x); if(!h) return; const own = x.parts.filter(p => p.inHead === true && p.kind === 'box' && !p.tag && !p.skip && p.c0 === 0xc98b4e && h.rel(p)[1] > .7); if(own.length !== 3) return; const c = own[0].c0; for(const p of own) p.skip = true; if(x.hooded || x.type === 'duster') return; const far = x.type === 'sunpriest' ? 1.05 : 2.1;
    const lock = (f, a, len, r) => { const d = V(Math.sin(a)*Math.cos(f*.6), Math.cos(f)*Math.cos(a), -Math.sin(f)).normalize(), l = []; for(const [t, k] of LOD ? [[-.1, 1], [.5, .8], [1, .1]] : [[-.12, .9], [.2, 1.05], [.5, .85], [.8, .5], [1, .1]]) l.push([d.x*(.92 + t*len), d.y*(.92 + t*len*(1 - t*.25)), d.z*(.92 + t*len*.6) - t*t*len*.75, r*k]); for(const q of tube(l, LOD ? 4 : 7, [{c0:c, c1:c}])) h.put(q.s, c); };
    const N = LOD ? 4 : 7; for(let i = 0; i < N; i++){ const u = i/(N - 1); lock(-.55 + u*far, 0, .62 - .18*u, .19 - .03*u); } if(!LOD) for(const sg of [-1, 1]) for(let i = 0; i < (far > 2 ? 5 : 3); i++) lock(-.4 + i*.42, sg*.26, .4 - .04*i, .15);
  }
  /* the pinata's paper: rows of fringe round a plump body */
  function fringes(x){
    const at = q => V().setFromMatrixPosition(q.R), b = x.by('body'), own = x.parts.filter(p => p.bone === b && !p.tag && p.kind === 'box' && p.inHead !== true), bands = own.filter(p => p.sx > .5).sort((p, q) => at(p).y - at(q).y), sash = own.find(p => p.sy > .5 && p.sz < .1); for(const p of own) p.skip = true; for(const p of x.parts) if(p.tag === 'torso') p.skip = true;
    const W = y => { const t = (y - 1.08)/.34; return [.335 - .055*t*t, .255 - .05*t*t]; }, P = (a, w, d) => { const e = 2/2.9, s = Math.sin(a), c = Math.cos(a); return [Math.sign(s)*Math.pow(Math.abs(s), e)*w, Math.sign(c)*Math.pow(Math.abs(c), e)*d]; }, n = LOD ? 14 : 44;
    bands.forEach((p, k) => { const y = at(p).y, L = LOD ? [[y + .075, -.02], [y - .1, .03]] : [[y + .075, -.03], [y + .05, .0], [y - .02, .014], [y - .1, .036]], m = L.length - 1; const s = sheet(m, n, (i, j) => { const a = j/n*Math.PI*2, [h, o] = L[i], [w, d] = W(h), cut = i === m && j % 2 ? .035 : 0, q = P(a, w + o, d + o); return V(q[0], h + cut, q[1]); }); outward(s); smooth(s); x.emit(s, I4(), b, p.c0, p.c1, {team:0}); });
    x.emit(turned([[1.35, .22], [1.4, .235], [1.44, .16], [1.45, .02]], 18, 1, .8), I4(), b, bands[4].c0, bands[4].c0, {team:0}); x.emit(moved(turned([[-.07, .3], [-.04, .8], [.02, 1], [.05, .95]], 18, .28, .21), 0, .82, 0), I4(), b, TEAM_COL[0].dark, TEAM_COL[1].dark, {});
    if(sash){ const m = LOD ? 4 : 12, s = sheet(m, 2, (i, j) => { const t = i/m, X = -.2 + .42*t + (j - 1)*.045, Y = 1.36 - .56*t + (j - 1)*.035, [w, d] = W(Y), e = Math.pow(Math.max(0, 1 - Math.pow(Math.min(1, Math.abs(X)/w), 2.9)), 1/2.9); return V(X, Y, d*e + (j === 1 ? .06 : .045)); }); outward(s, V(0, 0, 1)); smooth(s); x.emit(s, I4(), b, sash.c0, sash.c1, {}); }
  }
  /* the angler's fur hat and tall boots */
  function warm(x){
    const h = headAt(x), at = q => V().setFromMatrixPosition(q.R), own = x.parts.filter(p => p.inHead === true && !p.tag && (p.c0 === 0x6e5138 || p.c0 === 0x8a6a4a || p.c0 === 0x4a3a2a)); if(!h || own.length < 4) return; for(const p of own) p.skip = true; const FUR = 0x8a6a4a, HIDE = 0x6e5138;
    h.put(turned([[.28, 1.1], [.45, 1.19], [.75, 1.13], [1.0, .86], [1.14, .5], [1.18, .02]], LOD ? 10 : 24, 1, 1), HIDE); const n = LOD ? 6 : 18; // the crown
    for(const [o, sg] of [[1.32, 1], [1.12, -1]]){ const s = sheet(LOD ? 2 : 5, n, (i, j) => { const u = j/n*2 - 1, v = i/(LOD ? 2 : 5)*2 - 1, a = u*1.05, R = (sg > 0 ? o - .13*v*v - .1*Math.pow(Math.abs(u), 6) : o); return V(Math.sin(a)*R, .52 + v*.27*(1 - .25*u*u) + .06, Math.cos(a)*R); }); outward(s, V(0, 0, 0)); fix(s, sg); h.put(s, FUR); } // the turned-up brim
    for(const sg of [-1, 1]){ h.put(moved(ball(.2, .52, .46, LOD ? 1 : 2), sg*1.13, -.02, -.12, 0, 0, sg*.08), HIDE); h.put(moved(ball(.12, .4, .34, LOD ? 1 : 2), sg*1.23, -.04, -.08, 0, 0, sg*.08), FUR); if(!LOD) for(const q of tube([[sg*1.12, -.45, 0, .035], [sg*1.08, -.75, .1, .035], [sg*1.1, -.95, .12, .05]], 5, [{c0:0x4a3a2a, c1:0x4a3a2a}])) h.put(q.s, 0x4a3a2a); }
    for(const p of x.parts) if(p.c0 === 0x9a7448 && p.kind === 'box' && (p.bone === x.by('armL') || p.bone === x.by('armR'))){ const q = at(p), P = x.bones[p.bone].node.position; p.skip = true; const m = new THREE.Matrix4().makeTranslation(0, 0, 0), put = (s, c) => x.emit(moved(s, 0, -.22, 0), m, p.bone, c, c, {team:0}); put(turned([[-.24, .108], [-.1, .112], [.05, .118], [.16, .128], [.25, .122], [.31, .08], [.33, .01]], 14), p.c0); put(turned([[-.28, .1], [-.26, .13], [-.2, .134], [-.17, .11]], 14), 0xeee4d0); }
    for(const p of x.parts) if(p.c0 === 0x8c8c94 && p.kind === 'box'){ const q = at(p); p.skip = true; x.emit(moved(loft([[-.2, .1, .13, 0, .01], [-.12, .105, .13, 0, .0], [.0, .1, .115], [.14, .115, .125], [.17, .128, .14], [.21, .128, .14], [.215, .11, .12]], 14), q.x, q.y, q.z), I4(), p.bone, 0x6b6f7c, 0x6b6f7c, {team:0}); }
  }
  /* a fur coat and a mason's smock: one soft piece with a trimmed hem */
  function smock(x){
    const at = p => V().setFromMatrixPosition(p.R), B = x.by('body'), own = x.parts.filter(p => p.bone === B && p.kind === 'box' && !p.tag && p.inHead !== true), main = own.find(p => p.sy > .9), c = at(main), y0 = c.y - main.sy/2, y1 = c.y + main.sy/2, w = main.sx/2, d = main.sz/2, fur = x.type === 'angler', L = [[y0, w*1.16, d*1.3], [y0 + .1, w*1.18, d*1.32], [.72, w*.98, d*1.06], [.82, w*.94, d*1.0], [1.0, w*1.0, d*1.08], [1.2, w*1.06, d*1.1], [y1 - .1, w*.98, d*.95], [y1, w*.66, d*.7]]; main.skip = true;
    const out = y => { let k = 0; while(k < L.length - 2 && y > L[k + 1][0]) k++; const u = Math.max(0, Math.min(1, (y - L[k][0])/(L[k + 1][0] - L[k][0]))); return [1, 2].map(i => L[k][i] + (L[k + 1][i] - L[k][i])*u); }; x.emit(loft(L, 18), I4(), B, main.c0, main.c1, {});
    const trim = fur ? 0xeee4d0 : 0xe4f7ff; x.emit(loft([[y0 - .03, w*1.12, d*1.26], [y0 - .01, w*1.25, d*1.4], [y0 + .07, w*1.25, d*1.4], [y0 + .1, w*1.14, d*1.28]], 18), I4(), B, trim, trim, {team:0});
    for(const p of own){ if(p === main || p.skip) continue; const q = at(p); if(p.sx > .4 && p.sz > .3){ p.skip = true; const h = p.sy/2, [a, b] = out(q.y); if(q.y > 1.3) x.emit(moved(turned([[-h*1.1, .92], [-h*.8, 1.12], [0, 1.16], [h*.6, 1.04], [h, .8]], 18, w*(q.y > 1.4 ? .74 : fur ? 1.0 : 1.1), d*(q.y > 1.4 ? .88 : fur ? 1.06 : 1.14)), 0, q.y, .01), I4(), B, p.c0, p.c1, {}); else x.emit(loft([[q.y - h, a + .004, b + .004], [q.y - h*.7, a + .022, b + .022], [q.y + h*.7, a + .022, b + .022], [q.y + h, a + .004, b + .004]], 18, false), I4(), B, p.c0, p.c1, {}); }
      else if(p.sz < .1 && q.z > .1 && Math.abs(q.x) + p.sx/2 < w*1.05){ p.skip = true; const n = LOD ? 2 : 6, s = sheet(n, n, (i, j) => { const u = j/n*2 - 1, v = i/n*2 - 1, X = q.x + u*p.sx/2, Y = q.y + v*p.sy/2, [a, b] = out(Y), e = Math.pow(Math.max(0, 1 - Math.pow(Math.min(1, Math.abs(X)/a), 3.35)), 1/3.35); return V(X, Y, b*e + (Math.abs(u) === 1 || Math.abs(v) === 1 ? .0 : .02)); }); outward(s, V(0, 0, 1)); smooth(s); x.emit(s, I4(), B, p.c0, p.c1, {}); } }
    for(const p of x.parts) if(p.tag === 'belt'){ const q = at(p), [a, b] = out(q.y); p.sx = (a + .03)*2; p.sz = (b + .025)*2; }
    const ice = x.parts.find(p => p.c0 === 0x9fd0ea && p.bone === x.by('armL') && p.sx > .3); if(ice){ const q = at(ice); ice.skip = true; for(const [w, h, d, a, b, c, t, col] of [[.3, .24, .28, 0, -.03, .02, .15, 0x9fd8f2], [.2, .14, .19, .03, .14, .0, .7, 0xc9f0ff], [.1, .1, .1, -.13, .13, .08, .3, 0xe4f9ff]]) x.emit(moved(box(w, h, d, .035), q.x + a, q.y + b, q.z + c, .06, t, -.05), I4(), ice.bone, col, col, {team:0, k:1}); } // rough blocks of ice, not a cube
  }
  /* scarves, veils and masks lie on the face */
  const MASKS = {hooker:[2.5, 1.35, 1.1], bee:[1.25, 1.15, 1.17], changeling:[1.12, 1, 1.06], duster:[1.7, 1.1, 1.1]};
  function masks(x){ const k = MASKS[x.type]; const hd = x.parts.find(p => p.tag === 'head'); if(!k || !hd) return; const c = V().setFromMatrixPosition(hd.R), r = V(hd.sx, hd.sy, hd.sz); for(const p of x.parts){ if(p.tag || p.inHead !== true || p.kind !== 'box' || p.sz > .12 || p.sy < .09 || p.sx < .12) continue; const q = V().setFromMatrixPosition(p.R); if(q.z < c.z + r.z*.55) continue; p.skip = true; const n = LOD ? [2, 5] : [6, 12], X = (q.x - c.x)/r.x, w = p.sx/r.x*k[0]/2, h = p.sy/r.y*k[1]/2, Y = (q.y - c.y)/r.y;
      const s = sheet(n[0], n[1], (i, j) => { const u = j/n[1]*2 - 1, v = i/n[0]*2 - 1, rim = Math.abs(u) === 1 || Math.abs(v) === 1, a = X + u*w, y = Math.max(-.97, Math.min(.97, Y + v*h)), R = Math.sqrt(1 - y*y*.8)*(rim ? .97 : k[2] + (x.type === 'hooker' ? .035*Math.sin(v*7 + a*2) : 0)); return V(c.x + Math.sin(a)*R*r.x, c.y + y*r.y*1.02, c.z + Math.cos(a)*R*r.z); }); outward(s, V(0, 0, 1)); smooth(s); x.emit(s, I4(), hd.bone, p.c0, p.c1, {head:x.head}); } }
  /* hair, for those whom the prototype left bald under their hats: [colour, how far down the neck, tail] */
  const HAIR = {brawler:[0x6b4226, .5], shield:[0x4a2f1e, .55], archer:[0xb8642c, .6], healer:[0x7a4a28, 1.25], bomber:[0x3a2a22, .45], drummer:[0xd9a441, 1.35], hooker:[0x33271f, .6], hammer:[0x8a5a3b, .5], spear:[0x5a3a22, .5], chief:[0xe4ddd0, .95], bee:[0xc98a3c, .55], netter:[0x3f2c1e, .6], banner:[0xc9853a, .7], falcon:[0x9a5a2a, .75], houndsman:[0x5a3a22, .6], storm:[0x3e4260, .55], cloudmaid:[0xaeb9cf, 1.3], gustlash:[0x8d99b5, .7], zarnica:[0xe7d9a0, 1.2], ranger:[0xeedb9a, 1.35], dancer:[0xdfe4ee, .75], dawn:[0xf6d36a, 1.5], hawkeye:[0xb8643a, .8], harpist:[0xe9e6f2, 1.5], siren:[0xe8607a, 1.6], harpy:[0x3e4260, 1.2]};
  function hair(x){ const k = HAIR[x.type]; const hd = x.parts.find(p => p.tag === 'head'); if(!k || !hd) return; for(const p of x.parts) if(p.inHead === true && p.kind === 'box' && !p.tag && p.c0 === k[0] && p.sy > hd.sy*.6 && Math.abs(V().setFromMatrixColumn(p.R, 1).y) > .95) p.skip = true; const c = V().setFromMatrixPosition(hd.R), r = V(hd.sx, hd.sy, hd.sz), n = LOD ? 10 : 30, m = LOD ? 3 : 7, cap = x.covered && x.type !== 'hammer' ? 1.12 : 0, steel = x.type === 'shield' || x.type === 'spear' || x.type === 'banner' || x.type === 'chief', s = S();
    const line = a => { const f = Math.abs(a); const L = [[0, .56], [.7, .54], [1.0, .3], [1.25, -.12], [1.45, -.2], [1.7, -.12], [1.95, -.1 - k[1]*.45], [2.3, -.1 - k[1]*.8], [3.2, -k[1] - .05]]; let i = 0; while(i < L.length - 2 && f > L[i + 1][0]) i++; const u = (f - L[i][0])/(L[i + 1][0] - L[i][0]), e = u*u*(3 - 2*u); return L[i][1] + (L[i + 1][1] - L[i][1])*e + (f < .8 ? .07*Math.sin(a*2 + .6) : 0); }; // the hairline: over the brow, down before the ears, up behind them and down to the neck
    for(let i = 0; i <= m + 1; i++) for(let j = 0; j < n; j++){ const a = j/n*Math.PI*2 - Math.PI, lo = line(a) + (LOD ? 0 : (j % 2 ? .05 : -.05)), hi = cap ? x.type === 'shield' ? .1 : steel ? .12 : .42 : 1, u = Math.min(1, i/m), last = i === m + 1; let y = cap ? Math.min(hi, hi + (lo - hi)*u) : Math.cos(Math.acos(1) + (Math.acos(Math.max(-1, lo)) - 0)*u); if(!cap && lo < -1) y = 1 + (lo - 1)*u; const base = Math.sqrt(Math.max(0, 1 - Math.pow(Math.max(-.75, Math.min(1, y)), 2))), lock = LOD ? 1 : 1 + (j % 2 ? .018 : -.012)*u, R = (last ? base*.9 : (base*(x.type === 'hammer' ? 1.01 : x.type === 'shield' ? 1.03 : 1.07) + (cap ? (i ? .02 : -.05) : .02*u))*lock); push(s, [c.x + Math.sin(a)*R*r.x, c.y + (cap ? y : y*1.07)*r.y, c.z + (Math.cos(a)*R - (y < -.6 ? .05 : 0))*r.z], [0, 0, 0]); }
    for(let i = 0; i <= m; i++) for(let j = 0; j < n; j++){ const q = (j + 1) % n, a = i*n, b = a + n; s.i.push(a + j, b + j, b + q, a + j, b + q, a + q); } let v = 0; const A = V(), B = V(), C = V(); for(let i = 0; i < s.i.length; i += 3){ A.fromArray(s.p, s.i[i]*3).sub(c); B.fromArray(s.p, s.i[i + 1]*3).sub(c); C.fromArray(s.p, s.i[i + 2]*3).sub(c); v += A.dot(B.cross(C)); } if(v < 0) for(let i = 0; i < s.i.length; i += 3){ const z = s.i[i]; s.i[i] = s.i[i + 1]; s.i[i + 1] = z; }
    smooth(s); x.emit(s, I4(), hd.bone, k[0], k[0], {head:x.head, team:0}); }
  /* beards: the prototype's were a board and a spike; this one grows round the jaw in locks, down to a point or to two plaits */
  function beard(x){
    const hd = x.parts.find(p => p.tag === 'head'); if(!hd || !x.human) return; const c = V().setFromMatrixPosition(hd.R), rel = p => { const v = V().setFromMatrixPosition(p.R).sub(c); return [v.x/hd.sx, v.y/hd.sy, v.z/hd.sz]; };
    const big = x.parts.find(p => { if(p.inHead !== true || p.kind !== 'box') return false; const [a, b, d] = rel(p), w = p.sx/hd.sx, h = p.sy/hd.sy; return Math.abs(a) < .01 && b < -.45 && b > (x.type === 'hurler' ? -1.4 : -1.05) && d > .5 && w > (x.type === 'hurler' ? .9 : 1.1) && w < 1.45 && h > .7 && h < 1.3; }); if(!big) return;
    const same = x.parts.filter(p => p !== big && p.inHead === true && p.c0 === big.c0 && rel(p)[1] < .05), tails = same.filter(p => rel(p)[1] < rel(big)[1] - .3), two = tails.filter(p => Math.abs(rel(p)[0]) > .1), one = tails.find(p => p.kind === 'cone' && Math.abs(rel(p)[0]) < .1), tashes = same.filter(p => !tails.includes(p) && p.kind === 'box' && p.sy/hd.sy < .25);
    big.skip = true; const low = one ? rel(one)[1] - one.sy/hd.sy*.5 : rel(big)[1] - big.sy/hd.sy*.5 - (tails.length ? .08 : .35), put = (s, col = big, hang) => { for(let k = 0; k < s.p.length; k += 3){ s.p[k] = c.x + s.p[k]*hd.sx; s.p[k + 1] = c.y + s.p[k + 1]*hd.sy; s.p[k + 2] = c.z + s.p[k + 2]*hd.sz; } smooth(s); x.emit(s, I4(), hd.bone, col.c0, col.c1, {head:x.head}); };
    if(one) one.skip = true; const seg = LOD ? 8 : 22, rows = LOD ? [0, .3, .7, 1] : [0, .1, .24, .4, .56, .72, .86, .95, 1], s = S(), top = -.1, blunt = tails.length && !one ? .55 : .1;
    for(const u of rows){ const y = top + (low - top)*u, jaw = Math.max(0, 1 - Math.pow(Math.max(0, -y - .1)/1.25, 2)), t = Math.max(0, Math.min(1, (-y - .55)/(-low - .55))), w = (1.05*(1 - Math.pow(t, 1.7)*(1 - blunt)))*(u === 0 ? .96 : 1), d = (.62 - .3*t)*(u === 1 ? .5 : 1), dz = .42 + .2*t; for(let j = 0; j < seg; j++){ const a = j/seg*Math.PI*2, sx = Math.sin(a), cz = Math.cos(a), lock = LOD ? 1 : 1 + (j % 2 ? -.045 : .045)*(.4 + u), up = u < .3 ? (1 - u/.3)*.42*Math.pow(Math.abs(sx), 3) : 0; push(s, [sx*w*(u === 1 ? .6 : 1)*lock, y + up + (LOD || u < .6 ? 0 : (j % 2 ? .05 : -.05)*u), dz + cz*d*lock], [0, 0, 0]); } }
    for(let k = 0; k + 1 < rows.length; k++) for(let j = 0; j < seg; j++){ const q = (j + 1) % seg, a = k*seg, b = a + seg; s.i.push(a + j, b + q, a + q, a + j, b + j, b + q); } const f = (rows.length - 1)*seg, m = push(s, [0, low - .06, .62], [0, 0, 0]), n = push(s, [0, top, .42], [0, 0, 0]); for(let j = 0; j < seg; j++){ const q = (j + 1) % seg; s.i.push(m, f + q, f + j, n, j, q); } outward(s); put(s);
    for(const p of two){ p.skip = true; const [a, b] = rel(p), h = p.sy/hd.sy, y0 = b + h*.5 + .1, y1 = b - h*.5, N = LOD ? 2 : 5; for(let k = 0; k < N; k++){ const u = k/(N - 1), r = .19*(1 - .5*u); put(moved(ball(r*1.05, (y0 - y1)/N*.68, r, 1), a + (k % 2 ? .035 : -.035), y0 + (y1 - y0)*u, .9 + .05*Math.sin(u*3))); } }
    for(const p of tashes){ p.skip = true; } if(!LOD || tashes.length) for(const sg of [-1, 1]){ const t = moved(ball(.34, .13, .17, LOD ? 0 : 2, q => [q[0], q[1] - Math.pow(Math.max(0, q[0]*sg + .1), 2)*.55, q[2] - Math.pow(Math.max(0, q[0]*sg + .1), 2)*.6]), .26*sg, -.24, 1.02, 0, 0, -.12*sg); put(t, {c0:mul(big.c0, 1.12), c1:mul(big.c1, 1.12)}); }
  }

  function bladeEnd(p, parts){ // where a blade's point goes: away from the grip, unless another piece carries on from there
    const D = [p.sx, p.sy, p.sz], L = D.indexOf(Math.max(...D)), e = [1, -1].map(k => { const v = [0, 0, 0]; v[L] = k*D[L]/2; return V(...v).applyMatrix4(p.R); });
    const near = e.map(v => parts.some(q => q !== p && q.own === p.own && V().setFromMatrixPosition(q.R).distanceTo(v) < Math.max(q.sx, q.sy, q.sz)*.5 + .06)); return near[0] && near[1] ? 2 : near[0] ? -1 : 1; }
  /* ---- people's bodies: trunk, limbs, belt ---- */
  const BARE = {undead:1, giant:1, lizard:1, wild:1, flora:1, jelly:1, gear:1, shroom:1, ice:1, sand:0, drake:1, gem:1};
  const TROUSERS = {human:[0x5b5f6b, 0x8a7656, 0x6a5a48, 0x4f5560], dwarf:[0x6b5a48, 0x59554f], goblin:[0x6e5a40, 0x57503f], orc:[0x5e4a38, 0x4e443c], elf:[0x8c8468, 0x6c7358], sky:[0x5d6680, 0x77809a], sea:[0x2f5f6b], sand:[0xb99a66]}; // the army's colour stays on the coat and the hat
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
      if(TROUSERS[race] && p.c0 === TEAM_COL[0].dark){ const c = type === 'chief' ? 0x5a4a3e : TROUSERS[race][[...type].reduce((n, q) => n*7 + q.charCodeAt(0), 3) % TROUSERS[race].length]; x.emit(loft(L, 10, false), p.R, p.bone, c, c, {team:0}); return false; }
      return loft(L, 10, false);
    }
    if((nm === 'armL' || nm === 'armR') && p.first === 0 && p.kind === 'box'){ // an arm: shoulder, elbow and a forearm
      const h = p.sy, thin = race === 'undead' && type !== 'necro' && type !== 'reaper' && type !== 'plague', big = race === 'orc' || race === 'giant' || race === 'ice' ? 1.25 : race === 'elf' || race === 'fae' || race === 'star' ? .88 : 1, w = p.sx/2*big, d = p.sz/2*big;
      if(p.sy < .1) return false;
      if(!LOD && !thin && p.c0 === TEAM_COL[0].main && p.c1 === TEAM_COL[1].main) x.emit(moved(loft([[-.036, w*.9, d*.9], [-.024, w*1.12, d*1.12], [.02, w*1.16, d*1.16], [.034, w*.94, d*.94]], 10, false), 0, -h*.4, 0), p.R, p.bone, TEAM_COL[0].light, TEAM_COL[1].light, {bend:'low'}); // a turned-up cuff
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
      if(x.shelled) return loft([[-h/2 - .02, w*.94, d*.96], [-h*.3, w*.86, d*.9], [-h*.1, w*.88, d*.96, 0, .005], [h*.16, w*.98, d*1.02], [h*.36, w*.84, d*.8], [h/2, w*.5, d*.5]], 16); // under a breastplate
      return loft([[-h/2 - .02, w*.94, d*.96], [-h*.3, w*.86, d*.9], [-h*.1, w*.88, d*.96, 0, .005], [h*.16, w*1.06, d*1.12, 0, .01], [h*.36, w*1.12, d*1.06], [h*.47, w*.98, d*.88], [h/2 + .035, w*.56, d*.6]], 16);
    }
    if(p.tag === 'belt'){ x.belt = p; const s = loft([[-p.sy/2, p.sx*.47, p.sz*.49], [-p.sy*.3, p.sx*.5, p.sz*.53], [p.sy*.3, p.sx*.49, p.sz*.52], [p.sy/2, p.sx*.46, p.sz*.48]], 16);
      if(race !== 'undead' && race !== 'jelly' && race !== 'candy' && race !== 'shroom') x.emit(moved(box(.12, p.sy*1.05, .05, .015), 0, 0, p.sz*.52), p.R, p.bone, 0xf2c94c, 0xf2c94c, {team:0, k:1}); return s; }
    if((nm === 'armL' || nm === 'armR') && p.kind === 'box' && !p.held && !x.facet && race !== 'gear' && Math.min(p.sx, p.sy, p.sz) > .1 && Math.max(p.sx, p.sy, p.sz) < .5 && Math.abs(V().setFromMatrixPosition(p.R).y) < .14){ // a guard on the shoulder: a round plate with a rim
      const w = p.sx*.62, h = p.sy, d = p.sz*.62; o.bend = 'top'; return turned([[-h*.55, 1.0], [-h*.5, 1.1], [-h*.28, 1.1], [-h*.2, 1.0], [h*.12, .95], [h*.42, .74], [h*.62, .4], [h*.68, .02]], LOD ? 8 : 16, w, d); }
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
      if(race === 'human' || race === 'dwarf' || race === 'orc' || race === 'elf' || race === 'giant'){ at(box(r*.36, h*.09, r*.12, .01), .37*sd, .36, .88, race === 'orc' ? 0x3f5a2a : race === 'elf' ? 0xc9a45a : race === 'giant' ? mul(p.c0, .7) : race === 'dwarf' ? 0x8a4a20 : HAIR[type] ? mul(HAIR[type][0], .72) : 0x4a3222, {}, 0, .36*sd, race === 'orc' ? -.28*sd : -.06*sd); } }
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
    if(!t || !hd || type === 'ghost') return; const top = V().setFromMatrixPosition(t.R).y + t.sy/2, r = race === 'undead' ? .06 : race === 'giant' ? t.sx*.2 : Math.min(.13, t.sx*.17), I = new THREE.Matrix4(), body = t.bone;
    const lo = top - .04, hi = headW.neck + .06; if(hi - lo > .02) emit(moved(turned(race === 'giant' ? [[lo - .05, 1.9], [lo + (hi - lo)*.22, 1.35], [lo + (hi - lo)*.6, 1.08], [hi, 1.0]] : [[lo, 1.25], [(lo + hi)/2, 1.0], [hi, 1.0]], race === 'giant' ? 16 : 10, r, r), 0, 0, 0), I, body, mul(hd.c0, .93), mul(hd.c0, .93), {team:0});
    if(TUNIC[race] && x.belt && t.c0 !== t.c1 && type !== 'walker' && !x.gown){ const b = V().setFromMatrixPosition(x.belt.R).y, w = x.belt.sx*.5, d = x.belt.sz*.5, len = race === 'dwarf' || race === 'goblin' ? .13 : .2, dk = teamOf2('main');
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
