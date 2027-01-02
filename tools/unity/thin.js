// The figure for a crowd, made out of the fine one: corners are folded into their neighbours, the least seen first, until `want` triangles are left.
// A corner only ever moves onto another one, so colours, bones and the soft shading of the fine figure stay as they were drawn.
//   thin(mesh, want, face) -> mesh; face: numbers of the bones that carry eyes, brows and the mouth, which are kept longest;
//   head: the head's bone: a skull under a helmet or hair is pushed in, never seen through it
// mesh: of the same columns: p n (x3), c t k a b0 b1 w, i
/* leaves out what nobody can see: a triangle from which every look outward meets something else on the same bone near by (hair under a helmet, a shirt under a breastplate) */
function bare(T, P, B, seen = () => false, strict = false, near = .3){ // seen: what one can look through; strict: for the fine figure, which is looked at closely
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], cross = (a, b) => [a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0]], dot = (a, b) => a[0]*b[0] + a[1]*b[1] + a[2]*b[2], unit = a => { const l = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0]/l, a[1]/l, a[2]/l]; }, on = new Map();
  for(const t of T){ const b = B[t.v[0]]; if(B[t.v[1]] !== b || B[t.v[2]] !== b) continue; const [x, y, z] = t.v.map(v => P[v]); t.one = true; t.o = x; t.e = sub(y, x); t.f = sub(z, x); t.m = [0, 1, 2].map(k => (x[k] + y[k] + z[k])/3); t.r = Math.max(...[x, y, z].map(q => Math.hypot(...sub(q, t.m)))); if(!on.has(b)) on.set(b, []); if(!seen(t)) on.get(b).push(t); }
  const meets = (o, d, L, near) => { for(const t of L){ const e = t.e, f = t.f, px = d[1]*f[2] - d[2]*f[1], py = d[2]*f[0] - d[0]*f[2], pz = d[0]*f[1] - d[1]*f[0], q = e[0]*px + e[1]*py + e[2]*pz; if(q < 1e-12 && q > -1e-12) continue; const sx = o[0] - t.o[0], sy = o[1] - t.o[1], sz = o[2] - t.o[2], u = (sx*px + sy*py + sz*pz)/q; if(u < 0 || u > 1) continue;
    const rx = sy*e[2] - sz*e[1], ry = sz*e[0] - sx*e[2], rz = sx*e[1] - sy*e[0], v = (d[0]*rx + d[1]*ry + d[2]*rz)/q; if(v < 0 || u + v > 1) continue; const w = (f[0]*rx + f[1]*ry + f[2]*rz)/q; if(w > 0 && w < near) return true; } return false; };
  const open = new Set(); let L, from, ways; const left = T.filter(t => { if(!t.one){ for(const v of t.v) open.add(v); return true; } const n = unit(cross(t.e, t.f)), a = unit(Math.abs(n[1]) < .9 ? cross(n, [0, 1, 0]) : cross(n, [1, 0, 0])), b = cross(n, a); L = on.get(B[t.v[0]]).filter(q => { const x = q.m[0] - t.m[0], y = q.m[1] - t.m[1], z = q.m[2] - t.m[2], r = near + q.r + t.r; return q !== t && x*x + y*y + z*z < r*r; });
    from = [t.m, ...t.v.map(v => P[v].map((x, k) => x*(strict ? .97 : .9) + t.m[k]*(strict ? .03 : .1)))].map(p => p.map((x, k) => x + n[k]*.002)); ways = [n]; for(let k = 0; k < (strict ? 24 : 8); k++){ const u = k*Math.PI/4, c = k > 15 ? 5 : k > 7 ? 2.6 : k % 2 ? 1.5 : .8; ways.push(unit(n.map((x, j) => x + c*(Math.cos(u)*a[j] + Math.sin(u)*b[j])))); }
    t.v.forEach((v, j) => { if(!open.has(v) && !ways.every(d => meets(from[j + 1], d, L, near))) open.add(v); }); /* corners that are seen */
    if(!ways.every(d => from.every(o => meets(o, d, L, near)))) return true; /* and from its back too: some sheets are seen from either side */ const back = p => p.map((x, k) => x - n[k]*.004), all = on.get(B[t.v[0]]).filter(q => q !== t); return !ways.every(d => meets(back(t.m.map((x, k) => x + n[k]*.002)), d.map(x => -x), all, 1.5)); });
  return [left, open];
}
/* with fewer corners a hem, a stripe or a strap cuts the corner and sinks into the cloth it lies on: it is lifted back to the top.
   layers() tells which part is on top at a place of the fine figure, raised() lifts it */
const facing = (t, P) => { const [x, y, z] = t.v.map(v => P[v]), e = [y[0] - x[0], y[1] - x[1], y[2] - x[2]], f = [z[0] - x[0], z[1] - x[1], z[2] - x[2]], n = [e[1]*f[2] - e[2]*f[1], e[2]*f[0] - e[0]*f[2], e[0]*f[1] - e[1]*f[0]], l = Math.hypot(...n) || 1; t.o = x; t.e = e; t.f = f; t.n = n.map(v => v/l); t.s = l/2; t.m = [0, 1, 2].map(k => (x[k] + y[k] + z[k])/3); t.r = Math.max(...[x, y, z].map(p => Math.hypot(p[0] - t.m[0], p[1] - t.m[1], p[2] - t.m[2]))); };
const under = (o, n, u, most) => { const q = u.n[0]*n[0] + u.n[1]*n[1] + u.n[2]*n[2], w = ((u.o[0] - o[0])*u.n[0] + (u.o[1] - o[1])*u.n[1] + (u.o[2] - o[2])*u.n[2])/q; if(!(w > 0 && w < most)) return 0; const h = [0, 1, 2].map(k => o[k] + n[k]*w - u.o[k]), E = u.e, F = u.f, ee = E[0]*E[0] + E[1]*E[1] + E[2]*E[2], ff = F[0]*F[0] + F[1]*F[1] + F[2]*F[2], ef = E[0]*F[0] + E[1]*F[1] + E[2]*F[2], he = h[0]*E[0] + h[1]*E[1] + h[2]*E[2], hf = h[0]*F[0] + h[1]*F[1] + h[2]*F[2], d = ee*ff - ef*ef; if(d < 1e-14) return 0; const a = (he*ff - hf*ef)/d, b = (hf*ee - he*ef)/d; return a >= 0 && b >= 0 && a + b <= 1 ? w : 0; }; /* how deep a point lies under a triangle that faces the same way */
const close = (t, u, near) => { if(u.q === t.q || u.n[0]*t.n[0] + u.n[1]*t.n[1] + u.n[2]*t.n[2] < .5) return false; const x = u.m[0] - t.m[0], y = u.m[1] - t.m[1], z = u.m[2] - t.m[2], r = u.r + t.r + near; return x*x + y*y + z*z < r*r; };
function groups(T, V){ const root = Int32Array.from({length:V}, (_, i) => i), find = i => { while(root[i] !== i) i = root[i] = root[root[i]]; return i; }; for(const t of T){ root[find(t.v[1])] = find(t.v[0]); root[find(t.v[2])] = find(t.v[0]); } return root.map((_, i) => find(i)); } /* what hangs together */
function grid(T, P, near, C = .07){ const at = new Map(), cell = x => Math.floor(x/C); for(const t of T){ const lo = [0, 1, 2].map(k => cell(Math.min(...t.v.map(v => P[v][k])) - near)), hi = [0, 1, 2].map(k => cell(Math.max(...t.v.map(v => P[v][k])) + near)); for(let x = lo[0]; x <= hi[0]; x++) for(let y = lo[1]; y <= hi[1]; y++) for(let z = lo[2]; z <= hi[2]; z++){ const k = (x*4096 + y)*4096 + z, q = at.get(k); if(q) q.push(t); else at.set(k, [t]); } } return p => at.get((cell(p[0])*4096 + cell(p[1]))*4096 + cell(p[2])) || []; } /* the triangles round a point */
function layers(T, P, part){ const fine = T.map(t => ({v:t.v})); for(const t of fine){ facing(t, P); t.q = part(t.v[0]); } const round = grid(fine, P, .05);
  const all = new Map(), lies = new Map(); for(const t of fine){ all.set(t.q, (all.get(t.q) || 0) + t.s); const o = [0, 1, 2].map(k => t.m[k] - t.n[k]*.045); if(round(o).some(u => close(t, u, .05) && under(o, t.n, u, .044))) lies.set(t.q, (lies.get(t.q) || 0) + t.s); } const thinOn = q => (lies.get(q) || 0) > .3*all.get(q); /* a part that lies on others with a good deal of itself: the underside of a hem counts as not lying */
  const over = (o, n) => { let top = -9, who = -1; for(const u of round(o)) if(u.n[0]*n[0] + u.n[1]*n[1] + u.n[2]*n[2] > .5){ const w = under([0, 1, 2].map(k => o[k] - n[k]*.05), n, u, .1); if(w > top && w > 0){ top = w; who = u.q; } } return who; };
  return Object.assign((o, n, q) => thinOn(q) && over(o, n) === q, {thinOn, over, size:q => all.get(q) || 0}); }
/* and the other way round: a skull that would show through a helmet, a shirt through a vest. Corners that nobody saw in the fine figure go inward until what was on top there is on top again */
function sunk(T, P, part, top, open, may){ for(const t of T){ facing(t, P); t.q = part(t.v[0]); }
  for(let go = 0; go < 4; go++){ const down = new Map(), round = grid(T, P, .05);
    for(const t of T){ if(t.v.every(v => open.has(v)) || top.thinOn(t.q) || !may(t)) continue; const n = t.n, [x, y, z] = t.v.map(v => P[v]), at = (a, b, c) => [0, 1, 2].map(k => x[k]*a + y[k]*b + z[k]*c); let out = false;
      for(const o of [t.m, at(.5, .5, 0), at(0, .5, .5), at(.5, 0, .5), at(.8, .1, .1), at(.1, .8, .1), at(.1, .1, .8)]){ const q = top.over(o, n); if(q < 0 || q === t.q || top.size(q) > top.size(t.q)*1.5) continue; if(!round(o).some(u => u.q === q && close(t, u, .05) && under(o, n, u, .06))){ out = true; break; } }
      if(out) for(const v of t.v) if(!open.has(v)) down.set(v, n); }
    if(!down.size) break; for(const [v, n] of down) P[v] = P[v].map((x, k) => x - n[k]*.012); for(const t of T) facing(t, P); }
}
function raised(T, P, part, top){ for(const t of T){ facing(t, P); t.q = part(t.v[0]); }
  const gone = new Map(); for(let go = 0; go < 4; go++){ const up = new Map(), round = grid(T, P, .035);
    for(const t of T){ const n = t.n; let far = 0; const [x, y, z] = t.v.map(v => P[v]), at = (a, b, c) => [0, 1, 2].map(k => x[k]*a + y[k]*b + z[k]*c);
      for(const o of [t.m, at(.5, .5, 0), at(0, .5, .5), at(.5, 0, .5), at(.8, .1, .1), at(.1, .8, .1), at(.1, .1, .8)]) { let w = 0; for(const u of round(o)) if(top.size(u.q) > top.size(t.q)*1.3 && close(t, u, .035)) w = Math.max(w, under(o, n, u, .035)); if(w > far && top(o, n, t.q)) far = w; }
      if(far > 1e-4) for(const v of t.v){ const k = up.get(v); if(!k || k[0] < far) up.set(v, [far, n]); } }
    if(!up.size) break; for(const [v, [far, n]] of up) { const was = gone.get(v) || 0, by = Math.min(far + .003, .04 - was); gone.set(v, was + by); P[v] = P[v].map((x, k) => x + n[k]*by); } for(const t of T) facing(t, P); }
}
function thin(m, want, face = new Set(), head = -1, dear = new Set()){ /* dear: bones of thin things that matter, such as a bowstring and the arrow on it */
  const N = m.b0.length, near = new Map(), at = new Int32Array(N), P = [], B = []; // one place for all corners that stand together
  for(let i = 0; i < N; i++){ const q = [m.p[i*3], m.p[i*3 + 1], m.p[i*3 + 2]], lead = m.w[i] >= .5 ? m.b0[i] : m.b1[i], key = q.map(v => Math.round(v*2500)).join() + ':' + lead; let v = near.get(key); if(v === undefined){ near.set(key, v = P.length); P.push(q); B.push(lead); } at[i] = v; }
  const V = P.length, look = i => m.c[i]*64 + m.t[i]*8 + (m.k[i] & 7) + m.k[i]*1e10, sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], cross = (a, b) => [a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0]], dot = (a, b) => a[0]*b[0] + a[1]*b[1] + a[2]*b[2], len = a => Math.hypot(a[0], a[1], a[2]);
  let T = []; for(let k = 0; k < m.i.length; k += 3){ const c = [m.i[k], m.i[k + 1], m.i[k + 2]], v = c.map(i => at[i]); if(v[0] !== v[1] && v[1] !== v[2] && v[0] !== v[2]) T.push({c, v, on:true}); }
  { /* a pinhole, as at the top of a cap turned on a lathe, would grow with the folding: it is drawn together */
    const open = new Map(); for(const t of T) for(let j = 0; j < 3; j++){ const a = t.v[j], b = t.v[(j + 1) % 3], k = Math.min(a, b)*V + Math.max(a, b); open.set(k, (open.get(k) || 0) + 1); }
    const rims = [...open].filter(([, n]) => n === 1).map(([k]) => ({v:[Math.floor(k/V), k % V, k % V]})), rim = groups(rims, V), box = new Map(); for(const q of rims) for(const v of q.v){ let b = box.get(rim[v]); if(!b) box.set(rim[v], b = {lo:[9, 9, 9], hi:[-9, -9, -9], n:new Set()}); b.n.add(v); for(let k = 0; k < 3; k++){ b.lo[k] = Math.min(b.lo[k], P[v][k]); b.hi[k] = Math.max(b.hi[k], P[v][k]); } }
    const to = new Map(); for(const b of box.values()) if(Math.max(...b.hi.map((x, k) => x - b.lo[k])) < .035){ const [a, ...rest] = b.n; for(const v of rest) if(B[v] === B[a]) to.set(v, a); }
    if(to.size){ for(let i = 0; i < N; i++) if(to.has(at[i])) at[i] = to.get(at[i]); for(const t of T) t.v = t.v.map(v => to.has(v) ? to.get(v) : v); T = T.filter(t => t.v[0] !== t.v[1] && t.v[1] !== t.v[2] && t.v[0] !== t.v[2]); } }
  const whole = groups(T, V), top = layers(T, P, v => whole[v]);
  const all = T.length; let open; [T, open] = bare(T, P, B, t => t.c.some(i => m.k[i] === 5 || m.k[i] === 7)); if(process.env.TELL) console.log("hidden", all - T.length);
  const wedges = Array.from({length:V}, () => []); for(let i = 0; i < N; i++) wedges[at[i]].push(i);
  const of = Array.from({length:V}, () => new Set()); T.forEach((t, k) => t.v.forEach(v => of[v].add(k)));
  /* how far a place may go from the planes it lies in: the faces round it, and walls that stand on open edges and where one colour meets another */
  const Q = Array.from({length:V}, () => new Float64Array(10)), plane = (q, n, d, w) => { q[0] += w*n[0]*n[0]; q[1] += w*n[0]*n[1]; q[2] += w*n[0]*n[2]; q[3] += w*n[0]*d; q[4] += w*n[1]*n[1]; q[5] += w*n[1]*n[2]; q[6] += w*n[1]*d; q[7] += w*n[2]*n[2]; q[8] += w*n[2]*d; q[9] += w*d*d; };
  const miss = (q, p) => { const [x, y, z] = p; return q[0]*x*x + 2*q[1]*x*y + 2*q[2]*x*z + 2*q[3]*x + q[4]*y*y + 2*q[5]*y*z + 2*q[6]*y + q[7]*z*z + 2*q[8]*z + q[9]; };
  const normal = (a, b, c) => cross(sub(P[b], P[a]), sub(P[c], P[a])), edges = new Map(), E = (a, b) => a < b ? a*V + b : b*V + a;
  T.forEach((t, k) => { const n = normal(...t.v), l = len(n); t.n = l > 1e-12 ? n.map(v => v/l) : [0, 0, 0]; for(const v of t.v) plane(Q[v], t.n, -dot(t.n, P[t.v[0]]), l/2); for(let j = 0; j < 3; j++){ const key = E(t.v[j], t.v[(j + 1) % 3]); if(!edges.has(key)) edges.set(key, []); edges.get(key).push(k); } });
  const lum = c => .3*(c >> 16 & 255) + .59*(c >> 8 & 255) + .11*(c & 255), apart = (a, b) => m.c[a] === m.c[b] && m.t[a] === m.t[b] && m.k[a] === m.k[b] ? 0 : Math.min(1, .25 + (Math.abs((m.c[a] >> 16 & 255) - (m.c[b] >> 16 & 255)) + Math.abs((m.c[a] >> 8 & 255) - (m.c[b] >> 8 & 255)) + Math.abs((m.c[a] & 255) - (m.c[b] & 255)))/240);
  for(const [key, L] of edges){ const a = Math.floor(key/V), b = key % V, d = sub(P[b], P[a]), l = len(d); let w = 0; if(L.length === 1 || L.length === 2 && dot(T[L[0]].n, T[L[1]].n) < -.9) w = 4; else { const s = T[L[0]], t = T[L[1]]; w = .5*apart(s.c[0], t.c[0]); } if(!w || l < 1e-9) continue; for(const k of L){ const n = cross(d, T[k].n), q = len(n); if(q < 1e-12) continue; const u = n.map(v => v/q), e = -dot(u, P[a]); plane(Q[a], u, e, w*l*l); plane(Q[b], u, e, w*l*l); } }
  /* parts that hang together; a speck goes as a whole */
  const root = groups(T, V), find = i => root[i];
  const parts = new Map(); T.forEach((t, k) => { const r = find(t.v[0]); let q = parts.get(r); if(!q) parts.set(r, q = {k:[], lo:[9, 9, 9], hi:[-9, -9, -9]}); q.k.push(k); for(const v of t.v) for(let a = 0; a < 3; a++){ q.lo[a] = Math.min(q.lo[a], P[v][a]); q.hi[a] = Math.max(q.hi[a], P[v][a]); } });
  const part = P.map((_, v) => parts.get(find(v))); for(const q of parts.values()){ q.left = q.k.length; q.dear = q.k.some(k => T[k].v.some(v => dear.has(B[v]))); }
  let left = T.length; const drop = q => { for(const k of q.k) if(T[k].on){ T[k].on = false; left--; for(const v of T[k].v) of[v].delete(k); } };
  const size = q => { const e = sub(q.hi, q.lo).sort((a, b) => b - a); return Math.sqrt(e[0]*Math.max(e[1], e[0]*.12)); }; for(const q of parts.values()) q.size = size(q);
  for(const q of parts.values()){ const lead = B[T[q.k[0]].v[0]], eye = q.eye = face.has(lead); if(q.size < (eye ? .012 : .028)){ drop(q); continue; }
    const much = Math.max(1, Math.min(4, .4/q.size))*(eye ? 8 : top.thinOn(whole[T[q.k[0]].v[0]]) ? 3 : 1), all = new Set(); for(const k of q.k) for(const v of T[k].v) all.add(v); for(const v of all) for(let k = 0; k < 10; k++) Q[v][k] *= much; } /* small things would melt before the big ones: they count for more */
  /* fold a into b */
  const held = (v, u) => B[v] === B[u] || wedges[u].some(i => m.w[i] > 0 && m.w[i] < 1 && (m.b0[i] === B[v] || m.b1[i] === B[v])) || wedges[v].some(i => m.w[i] > 0 && m.w[i] < 1 && (m.b0[i] === B[u] || m.b1[i] === B[u])); /* a corner alone on its bone would be torn out of the skin */
  const may = (a, b) => { if(open.has(a) && !open.has(b)) return false; /* what lies on top of something would sink into it */ const A = [...of[a]]; let shared = 0; for(const k of A){ const t = T[k]; if(t.v.includes(b)){ shared++; continue; } const v = t.v.map(x => x === a ? b : x), n = normal(...v), l = len(n); if(l < 1e-10 || dot(n, t.n)/l < .35) return false; if(B[a] !== B[b] && v.some((x, j) => !held(x, v[(j + 1) % 3]) && !held(x, v[(j + 2) % 3]))) return false; } if(!shared) return false; let common = 0; const ring = new Set(); for(const k of A) for(const v of T[k].v) ring.add(v); const seen = new Set(); for(const k of of[b]) for(const v of T[k].v) if(v !== a && v !== b && ring.has(v) && !seen.has(v)){ seen.add(v); common++; } return common <= shared; };
  const cost = (a, b) => { const q = Q[a]; return Math.max(0, miss(q, P[b])) + (B[a] !== B[b] ? 4e-5 : 0) + 1e-7*len(sub(P[a], P[b])); };
  const heap = [], stamp = new Int32Array(V), push = e => { let i = heap.length; heap.push(e); while(i){ const p = i - 1 >> 1; if(heap[p][0] <= e[0]) break; heap[i] = heap[p]; i = p; } heap[i] = e; }, pop = () => { const top = heap[0], e = heap.pop(); if(heap.length){ let i = 0; for(;;){ let c = i*2 + 1; if(c >= heap.length) break; if(c + 1 < heap.length && heap[c + 1][0] < heap[c][0]) c++; if(heap[c][0] >= e[0]) break; heap[i] = heap[c]; i = c; } heap[i] = e; } return top; };
  const offer = a => { const r = new Set(); for(const k of of[a]) for(const v of T[k].v) if(v !== a) r.add(v); for(const b of r) push([cost(a, b), a, b, stamp[a], stamp[b]]); return r; }; for(let v = 0; v < V; v++) offer(v);
  while(left > want && heap.length){ const [far, a, b, sa, sb] = pop(); if(face.has(B[a]) && (far > 6e-6 || part[a].left < 9)) continue; /* a face is not given up */ if(part[a].dear && part[a].left < 9) continue; if(sa !== stamp[a] || sb !== stamp[b] || !of[a].size || !of[b].size || !may(a, b)) continue;
    for(const k of [...of[a]]){ const t = T[k]; if(t.v.includes(b)){ t.on = false; left--; part[b].left--; for(const v of t.v) of[v].delete(k); continue; } const j = t.v.indexOf(a), was = t.c[j]; t.v[j] = b; of[a].delete(k); of[b].add(k); const n = normal(...t.v), l = len(n); t.n = n.map(v => v/l);
      let best = -1, mark = -9; for(const i of wedges[b]){ const s = (look(i) === look(was) ? 4 : 0) + m.n[i*3]*t.n[0] + m.n[i*3 + 1]*t.n[1] + m.n[i*3 + 2]*t.n[2]; if(s > mark){ mark = s; best = i; } }
      if(mark > 3) t.c[j] = best; else { t.c[j] = was; (t.moved = t.moved || [])[j] = best; } }
    for(let k = 0; k < 10; k++) Q[b][k] += Q[a][k]; stamp[a]++; stamp[b]++; for(const v of offer(b)) push([cost(v, b), v, b, stamp[v], stamp[b]]); }
  const shows = q => (q.dear ? 4 : 1)*q.size*(m.k[T[q.k[0]].c[0]] === 2 ? 2.5 : top.thinOn(whole[T[q.k[0]].v[0]]) ? 1.6 : 1); /* what glows or is drawn on something is seen from further away */
  if(left > want*1.12) for(const q of [...parts.values()].sort((a, b) => shows(a) - shows(b))){ if(left <= want*1.12 || shows(q) > .16) break; if(!q.eye) drop(q); }
  sunk(T.filter(t => t.on), P, v => whole[v], top, open, t => t.v.every(v => B[v] === head)); raised(T.filter(t => t.on), P, v => whole[v], top);
  /* put down what is left: the look of a corner is its own, its place and bones are those of where it went */
  const out = {p:[], n:[], c:[], t:[], k:[], a:[], b0:[], b1:[], w:[], i:[]}, have = new Map();
  for(const t of T) if(t.on) t.v.forEach((v, j) => { const own = t.c[j], stand = at[own] === v ? own : (t.moved && t.moved[j] >= 0 && at[t.moved[j]] === v ? t.moved[j] : wedges[v][0]); let n = [m.n[stand*3], m.n[stand*3 + 1], m.n[stand*3 + 2]], flat = dot(n, t.n) < .25; if(flat) n = t.n;
    const key = own + ':' + stand + (flat ? ':' + n.map(x => Math.round(x*50)).join() : ''); let i = have.get(key); if(i === undefined){ have.set(key, i = out.b0.length); out.p.push(...P[v]); out.n.push(...n); out.c.push(m.c[own]); out.t.push(m.t[own]); out.k.push(m.k[own]); out.a.push(m.a[stand]); out.b0.push(m.b0[stand]); out.b1.push(m.b1[stand]); out.w.push(m.w[stand]); } out.i.push(i); });
  /* a tip left alone on its bone goes with its neighbours */
  const met = (v, u) => out.b0[v] === out.b0[u] || out.w[u] < 1 && out.b1[u] === out.b0[v] || out.w[v] < 1 && out.b1[v] === out.b0[u], spot = v => out.p.slice(v*3, v*3 + 3).join() + ':' + out.b0[v], kept = new Set(), friend = new Map();
  for(let k = 0; k < out.i.length; k += 3) for(let j = 0; j < 3; j++){ const v = out.i[k + j], u = out.i[k + (j + 1) % 3], w = out.i[k + (j + 2) % 3]; if(met(v, u) || met(v, w)) kept.add(spot(v)); else if(!friend.has(spot(v))) friend.set(spot(v), [out.b0[u], out.b1[u], out.w[u]]); }
  const spots = out.b0.map((_, v) => spot(v)); spots.forEach((q, v) => { if(!kept.has(q) && friend.has(q)) [out.b0[v], out.b1[v], out.w[v]] = friend.get(q); });
  return out;
}
/* numbers of the triangles that are seen from any of 26 sides */
function looked(T, P, W = 420){
  const out = new Set(), mid = [0, 1, 2].map(k => { let lo = 9, hi = -9; for(const p of P){ lo = Math.min(lo, p[k]); hi = Math.max(hi, p[k]); } return (lo + hi)/2; }), r = Math.max(...P.map(p => Math.hypot(p[0] - mid[0], p[1] - mid[1], p[2] - mid[2]))), X = new Float64Array(P.length), Y = X.slice(), D = X.slice();
  for(const [e, n] of [[.1, 8], [.6, 6], [1.2, 4], [-.3, 6], [-.9, 2]]) for(let k = 0; k < n; k++){ const a = k*2*Math.PI/n + e*3, ca = Math.cos(a), sa = Math.sin(a), ce = Math.cos(e), se = Math.sin(e), Z = new Float64Array(W*W).fill(-99), I = new Int32Array(W*W).fill(-1);
    P.forEach((p, v) => { const x = p[0] - mid[0], y = p[1] - mid[1], z = p[2] - mid[2], f = x*sa + z*ca; X[v] = ((x*ca - z*sa)/r + 1)/2*W; Y[v] = ((y*ce - f*se)/r + 1)/2*W; D[v] = f*ce + y*se; });
    T.forEach((t, i) => { const [p, q, s] = t.v, d = (X[q] - X[p])*(Y[s] - Y[p]) - (X[s] - X[p])*(Y[q] - Y[p]); if(Math.abs(d) < 1e-9) return; const y1 = Math.max(Y[p], Y[q], Y[s]), x1 = Math.max(X[p], X[q], X[s]);
      for(let v = Math.max(0, Math.ceil(Math.min(Y[p], Y[q], Y[s]) - .5)); v < W && v + .5 <= y1; v++) for(let u = Math.max(0, Math.ceil(Math.min(X[p], X[q], X[s]) - .5)); u < W && u + .5 <= x1; u++){ const px = u + .5 - X[p], py = v + .5 - Y[p], g = (px*(Y[s] - Y[p]) - (X[s] - X[p])*py)/d, h = ((X[q] - X[p])*py - px*(Y[q] - Y[p]))/d; if(g < 0 || h < 0 || g + h > 1) continue; const w = D[p]*(1 - g - h) + D[q]*g + D[s]*h; if(w > Z[v*W + u]){ Z[v*W + u] = w; I[v*W + u] = i; } } });
    for(const i of I) if(i >= 0) out.add(i); }
  return out;
}
/* the fine figure without what nobody ever sees: only what hangs wholly on one bone, and so do the things over it */
function spare(m){
  const N = m.b0.length, P = [], B = []; for(let i = 0; i < N; i++){ P.push([m.p[i*3], m.p[i*3 + 1], m.p[i*3 + 2]]); B.push(m.w[i] > .999 || m.b0[i] === m.b1[i] ? m.b0[i] : m.w[i] < .001 ? m.b1[i] : -1 - i); }
  const T = []; for(let k = 0; k < m.i.length; k += 3){ const v = [m.i[k], m.i[k + 1], m.i[k + 2]]; T.push({v, c:v}); } const shows = looked(T, P), free = new Set(bare(T, P, B, t => t.c.some(i => m.k[i] === 5 || m.k[i] === 7), true)[0]), keep = T.filter((t, i) => free.has(t) || shows.has(i));
  const to = new Int32Array(N).fill(-1), out = {p:[], n:[], c:[], t:[], k:[], a:[], b0:[], b1:[], w:[], i:[]}; for(const t of keep) for(const v of t.v){ if(to[v] < 0){ to[v] = out.b0.length; out.p.push(...P[v]); out.n.push(m.n[v*3], m.n[v*3 + 1], m.n[v*3 + 2]); for(const q of ['c', 't', 'k', 'a', 'b0', 'b1', 'w']) out[q].push(m[q][v]); } out.i.push(to[v]); }
  return out;
}
module.exports = {thin, spare};
