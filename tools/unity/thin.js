// The figure for a crowd, made out of the fine one: corners are folded into their neighbours, the least seen first, until `want` triangles are left.
// A corner only ever moves onto another one, so colours, bones and the soft shading of the fine figure stay as they were drawn.
//   thin(mesh, want, face) -> mesh; face: numbers of the bones that carry eyes, brows and the mouth, which are kept longest;
//   head: the head's bone: the skull under a helmet or hair, where no light comes, is left out
// mesh: of the same columns: p n (x3), c t k a b0 b1 w, i
function thin(m, want, face = new Set(), head = -1){
  const N = m.b0.length, near = new Map(), at = new Int32Array(N), P = [], B = []; // one place for all corners that stand together
  for(let i = 0; i < N; i++){ const q = [m.p[i*3], m.p[i*3 + 1], m.p[i*3 + 2]], lead = m.w[i] >= .5 ? m.b0[i] : m.b1[i], key = q.map(v => Math.round(v*2500)).join() + ':' + lead; let v = near.get(key); if(v === undefined){ near.set(key, v = P.length); P.push(q); B.push(lead); } at[i] = v; }
  const V = P.length, look = i => m.c[i]*64 + m.t[i]*8 + (m.k[i] & 7) + m.k[i]*1e10, sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], cross = (a, b) => [a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0]], dot = (a, b) => a[0]*b[0] + a[1]*b[1] + a[2]*b[2], len = a => Math.hypot(a[0], a[1], a[2]);
  let T = []; for(let k = 0; k < m.i.length; k += 3){ const c = [m.i[k], m.i[k + 1], m.i[k + 2]], v = c.map(i => at[i]); if(v[0] !== v[1] && v[1] !== v[2] && v[0] !== v[2] && !(c.every(i => m.a[i] < .07) && v.every(q => B[q] === head))) T.push({c, v, on:true}); }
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
  const root = Int32Array.from({length:V}, (_, i) => i), find = i => { while(root[i] !== i) i = root[i] = root[root[i]]; return i; }; for(const t of T){ root[find(t.v[1])] = find(t.v[0]); root[find(t.v[2])] = find(t.v[0]); }
  const parts = new Map(); T.forEach((t, k) => { const r = find(t.v[0]); let q = parts.get(r); if(!q) parts.set(r, q = {k:[], lo:[9, 9, 9], hi:[-9, -9, -9]}); q.k.push(k); for(const v of t.v) for(let a = 0; a < 3; a++){ q.lo[a] = Math.min(q.lo[a], P[v][a]); q.hi[a] = Math.max(q.hi[a], P[v][a]); } });
  const part = P.map((_, v) => parts.get(find(v))); for(const q of parts.values()) q.left = q.k.length;
  let left = T.length; const drop = q => { for(const k of q.k) if(T[k].on){ T[k].on = false; left--; for(const v of T[k].v) of[v].delete(k); } };
  const size = q => { const e = sub(q.hi, q.lo).sort((a, b) => b - a); return Math.sqrt(e[0]*Math.max(e[1], e[0]*.12)); }; for(const q of parts.values()) q.size = size(q);
  for(const q of parts.values()){ const lead = B[T[q.k[0]].v[0]], eye = q.eye = face.has(lead); if(q.size < (eye ? .012 : .028)){ drop(q); continue; }
    const much = Math.max(1, Math.min(4, .4/q.size))*(eye ? 8 : 1), all = new Set(); for(const k of q.k) for(const v of T[k].v) all.add(v); for(const v of all) for(let k = 0; k < 10; k++) Q[v][k] *= much; } /* small things would melt before the big ones: they count for more */
  /* fold a into b */
  const held = (v, u) => B[v] === B[u] || wedges[u].some(i => m.w[i] > 0 && m.w[i] < 1 && (m.b0[i] === B[v] || m.b1[i] === B[v])) || wedges[v].some(i => m.w[i] > 0 && m.w[i] < 1 && (m.b0[i] === B[u] || m.b1[i] === B[u])); /* a corner alone on its bone would be torn out of the skin */
  const may = (a, b) => { const A = [...of[a]]; let shared = 0; for(const k of A){ const t = T[k]; if(t.v.includes(b)){ shared++; continue; } const v = t.v.map(x => x === a ? b : x), n = normal(...v), l = len(n); if(l < 1e-10 || dot(n, t.n)/l < .35) return false; if(B[a] !== B[b] && v.some((x, j) => !held(x, v[(j + 1) % 3]) && !held(x, v[(j + 2) % 3]))) return false; } if(!shared) return false; let common = 0; const ring = new Set(); for(const k of A) for(const v of T[k].v) ring.add(v); const seen = new Set(); for(const k of of[b]) for(const v of T[k].v) if(v !== a && v !== b && ring.has(v) && !seen.has(v)){ seen.add(v); common++; } return common <= shared; };
  const cost = (a, b) => { const q = Q[a]; return Math.max(0, miss(q, P[b])) + (B[a] !== B[b] ? 4e-5 : 0) + 1e-7*len(sub(P[a], P[b])); };
  const heap = [], stamp = new Int32Array(V), push = e => { let i = heap.length; heap.push(e); while(i){ const p = i - 1 >> 1; if(heap[p][0] <= e[0]) break; heap[i] = heap[p]; i = p; } heap[i] = e; }, pop = () => { const top = heap[0], e = heap.pop(); if(heap.length){ let i = 0; for(;;){ let c = i*2 + 1; if(c >= heap.length) break; if(c + 1 < heap.length && heap[c + 1][0] < heap[c][0]) c++; if(heap[c][0] >= e[0]) break; heap[i] = heap[c]; i = c; } heap[i] = e; } return top; };
  const offer = a => { const r = new Set(); for(const k of of[a]) for(const v of T[k].v) if(v !== a) r.add(v); for(const b of r) push([cost(a, b), a, b, stamp[a], stamp[b]]); return r; }; for(let v = 0; v < V; v++) offer(v);
  while(left > want && heap.length){ const [far, a, b, sa, sb] = pop(); if(face.has(B[a]) && (far > 6e-6 || part[a].left < 9)) continue; /* a face is not given up */ if(sa !== stamp[a] || sb !== stamp[b] || !of[a].size || !of[b].size || !may(a, b)) continue;
    for(const k of [...of[a]]){ const t = T[k]; if(t.v.includes(b)){ t.on = false; left--; part[b].left--; for(const v of t.v) of[v].delete(k); continue; } const j = t.v.indexOf(a), was = t.c[j]; t.v[j] = b; of[a].delete(k); of[b].add(k); const n = normal(...t.v), l = len(n); t.n = n.map(v => v/l);
      let best = -1, mark = -9; for(const i of wedges[b]){ const s = (look(i) === look(was) ? 4 : 0) + m.n[i*3]*t.n[0] + m.n[i*3 + 1]*t.n[1] + m.n[i*3 + 2]*t.n[2]; if(s > mark){ mark = s; best = i; } }
      if(mark > 3) t.c[j] = best; else { t.c[j] = was; (t.moved = t.moved || [])[j] = best; } }
    for(let k = 0; k < 10; k++) Q[b][k] += Q[a][k]; stamp[a]++; stamp[b]++; for(const v of offer(b)) push([cost(v, b), v, b, stamp[v], stamp[b]]); }
  if(left > want) for(const q of [...parts.values()].sort((a, b) => a.size - b.size)){ if(left <= want || q.size > .16) break; if(!q.eye) drop(q); }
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
module.exports = {thin};
