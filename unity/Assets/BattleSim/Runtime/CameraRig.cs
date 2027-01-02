using System.Collections.Generic;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>
    /// The camera: over the whole set-up ground while placing, close to the fight in battle (it walks round to the side from which everyone is seen
    /// nearest, keeps every living fighter in sight and comes nearer as they close in), low and near for the winners, circling slowly behind the menu. A drag, the wheel, a pinch or two fingers turned take it over until «Следить».
    /// </summary>
    sealed class CameraRig
    {
        const float NearZoom = .45f, FarZoom = 1.7f;
        readonly List<(double x, double y, double z)> points = new List<(double, double, double)>();
        Vector3 at, slide; Quaternion turn; bool placed; float zoom = 1, spin, side, shake, pinch, twist; Vector2 last, from, held; bool sliding; Battle seen; float aside; int shown;
        /// <summary>The trees of this field: for the winners and for the last blow the camera comes down among them and steps aside from one that would hide them.</summary>
        public IReadOnlyList<(double x, double z, double h, double r)> Woods;
        /// <summary>The player has moved it.</summary>
        public bool Taken => zoom != 1 || spin != 0 || slide != Vector3.zero;

        static bool Tall => Screen.height > Screen.width;
        static float Fov => Tall ? 50 : 40;

        public void Reset() { zoom = 1; spin = 0; slide = Vector3.zero; }
        /// <summary>A heavy blow: how hard, 0 to 1.</summary>
        public void Shake(float how) { shake = Mathf.Max(shake, Mathf.Clamp01(how)); }

        /// <summary>Behind the menu: round the island.</summary>
        public void Circle(Camera cam, float dt)
        {
            float a = Time.time * 3 * Mathf.Deg2Rad, r = Tall ? 58 : 44; var p = new Vector3(Mathf.Sin(a) * r, Tall ? 26 : 19, Mathf.Cos(a) * r);
            Go(cam, p, Quaternion.LookRotation(new Vector3(0, -3, 0) - p), dt, 1.5f);
        }

        /// <summary>Behind the menu: near the two small armies, from the side, blue at the left, swaying a little. across, at: where on the screen they are to stand, from the left and from the top. x, z: what is in the middle; far: how much is to be seen to either side of it; from, sway: from which side, in degrees. On a wide screen with a list in the middle: round the whole field.</summary>
        public void Stage(Camera cam, float across, float at, float dt, float x, float z, float far, float from = 270, float sway = 24)
        {
            if (!Tall && across > .45f) { Circle(cam, dt); return; } cam.fieldOfView = Fov;
            float a = (from + sway * Mathf.Sin(Time.time * .13f)) * Mathf.Deg2Rad, half = Mathf.Tan(Fov * .5f * Mathf.Deg2Rad), share = Mathf.Min(across, 1 - across) * 2, r = (far + (Tall ? .5f : 1.5f)) / (half * Mathf.Max(.4f, cam.aspect * share)); var p = new Vector3(x + Mathf.Sin(a) * r, r * .19f + 1, z + Mathf.Cos(a) * r);
            float down = Mathf.Atan2(p.y - .9f, r) + Mathf.Atan((1 - 2 * at) * half); a += Mathf.Atan((1 - 2 * across) * half * cam.aspect); // turned aside, so that they stand off the middle
            Go(cam, p, Quaternion.LookRotation(new Vector3(-Mathf.Sin(a) * Mathf.Cos(down), -Mathf.Sin(down), -Mathf.Cos(a) * Mathf.Cos(down))), dt, Tall ? 14 : 4);
        }

        /// <summary>While placing: both zones, clear of the cards below. low: where the cards begin, as a part of the screen's height from the top.</summary>
        public void Zones(Camera cam, Field f, float low, float dt)
        {
            points.Clear(); foreach (var z in f.Zones) foreach (double x in new[] { z.X0 - .6, z.X1 + .6 }) { points.Add((x, 0, z.Z0 - .6)); points.Add((x, 0, z.Z1 + .6)); points.Add((x, 1.7, z.Z0)); }
            seen = null; float pitch = Tall ? 58 : 42, foot = Mathf.Clamp(low * 2 - 1, .1f, .95f); side = Tall ? 0 : (float)Framing.Side(points, pitch, Fov, cam.aspect, .97, .66, foot, 12, f.Tall(), 90); Look(cam, points, pitch, .97f, Tall ? .72f : .66f, foot, 12, dt, 4); // a wide screen shows the field from the side, as the battle will
        }

        static bool Near(Fighter a, Fighter b, double d) => (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z) < d * d;
        /// <summary>In battle: everyone alive. At the end the winners stand below the result's window (under: how far down the screen it reaches), if there is room; on a wide screen beside it (across: where, from the left).</summary>
        public void Fight(Camera cam, Battle b, bool over, float under, float across, float dt)
        {
            points.Clear(); int left = 0; Fighter mid = null; double room = Tall ? 6 : 2.6; if (over) // the winners may be far apart: the thickest of them are shown
            {
                int most = -1; foreach (var u in b.Fighters) { if (u.Dead || u.Removed || u.Y < -1) continue; int n = 0; foreach (var o in b.Fighters) if (!o.Dead && !o.Removed && Near(o, u, room)) n++; if (n > most) { most = n; mid = u; } }
            }
            foreach (var u in b.Fighters)
            {
                if (u.Dead || u.Removed || u.Y < -1 || mid != null && !Near(mid, u, room)) continue; left++; double r = u.Def.Radius + .7, y = Mathf.Min((float)u.Y, 4);
                points.Add((u.X - r, 0, u.Z)); points.Add((u.X + r, y + 1.9, u.Z)); points.Add((u.X, 0, u.Z + r));
            }
            if (left == 0) { points.Add((-4, 0, -4)); points.Add((4, 1.7, 4)); }
            float pitch = over ? Tall ? 34 : 27 : Tall ? 46 : 36; bool below = over && under < .8f && across == .5f;
            if (b != seen) { seen = b; side = (float)Framing.Side(points, Tall ? 46 : 36, Fov, Mathf.Max(.3f, cam.aspect), .9, .8, .74, 13, Battle.Map.Tall(), Tall ? 60 : 90, Tall ? 0 : side); } // once a battle: it does not wander about later
            Look(cam, points, pitch, .9f, below ? .96f - under * 2 : over ? .35f : .8f, below ? .92f : .74f, over ? 9 : 13, dt, over ? 1.1f : 1.7f, over ? across : .5f, over ? 2 + Mathf.RoundToInt(across * 20) : 0);
        }

        /// <summary>Close to one place: round metres about it, never nearer than nearest.</summary>
        public void Near(Camera cam, double x, double y, double z, double round, float nearest, float quick, float dt, bool still = false)
        {
            points.Clear(); points.Add((x - round, y, z)); points.Add((x + round, y, z)); points.Add((x, y, z - round)); points.Add((x, y, z + round)); points.Add((x, y + 2.4, z));
            Look(cam, points, Tall ? 40 : 31, .9f, .6f, .6f, nearest, dt, quick, .5f, still ? 1 : 0);
        }

        void Look(Camera cam, IReadOnlyList<(double x, double y, double z)> who, float pitch, float wide, float top, float bottom, float nearest, float dt, float quick, float across = .5f, int shot = 0)
        {
            float fov = Fov; cam.fieldOfView = fov; if (shot != shown) { shown = shot; aside = shot == 0 ? 0 : (float)Framing.Aside(who, pitch, fov, Mathf.Max(.3f, cam.aspect), wide, top, bottom, nearest, across, side, Woods); } // once for each shot, and again when the window of the result moves them aside
            float round = side + aside + spin; var (x, y, z) = Framing.Fit(who, pitch, fov, Mathf.Max(.3f, cam.aspect), wide * Mathf.Min(across, 1 - across) * 2, top, bottom, nearest, round);
            var q = Quaternion.Euler(0, round, 0) * Quaternion.LookRotation(new Vector3(0, -Mathf.Sin(pitch * Mathf.Deg2Rad), -Mathf.Cos(pitch * Mathf.Deg2Rad))); var p = new Vector3((float)x, (float)y, (float)z);
            float far = p.y / Mathf.Sin(pitch * Mathf.Deg2Rad); p -= q * Vector3.forward * far * (zoom - 1); // nearer or farther by the player's hand
            if (across != .5f) p += q * Vector3.right * ((1 - 2 * across) * Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * cam.aspect * far * zoom); // off the middle
            Go(cam, p + slide, q, dt, quick);
        }

        void Go(Camera cam, Vector3 p, Quaternion q, float dt, float quick)
        {
            float k = placed ? 1 - Mathf.Exp(-quick * dt) : 1; placed = true; at = Vector3.Lerp(at, p, k); turn = Quaternion.Slerp(turn, q, k);
            var jolt = Vector3.zero; if (shake > 0) { float s = shake * shake * .5f, t = Time.time * 34; jolt = new Vector3(Mathf.PerlinNoise(t, 0) - .5f, Mathf.PerlinNoise(0, t) - .5f, 0) * s; shake = Mathf.Max(0, shake - dt * 2.4f); }
            cam.transform.SetPositionAndRotation(at + turn * jolt, turn);
        }

        /// <summary>The player's hand in battle, from OnGUI: a drag slides, the wheel comes nearer, two fingers pinch.</summary>
        public void Hand(Event e, Camera cam)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount >= 2)
            {
                var line = Input.GetTouch(1).position - Input.GetTouch(0).position; float d = line.magnitude;
                if (pinch > 0 && d > 1 && e.type == EventType.Repaint) { zoom = Mathf.Clamp(zoom * pinch / d, NearZoom, FarZoom); float by = Vector2.SignedAngle(held, line); twist += by; if (Mathf.Abs(twist) > 10) spin = Mathf.Repeat(spin + by + 180, 360) - 180; } // a pinch is never quite straight
                if (e.type == EventType.Repaint) { pinch = d; held = line; } last = e.mousePosition; return;
            }
            pinch = twist = 0;
#endif
            if (e.type == EventType.ScrollWheel) { zoom = Mathf.Clamp(zoom * (1 + e.delta.y * .04f), NearZoom, FarZoom); e.Use(); }
            else if (e.type == EventType.MouseDown) { last = from = e.mousePosition; sliding = false; }
            else if (e.type == EventType.MouseDrag)
            {
                if (e.button == 1) { spin = Mathf.Repeat(spin + (e.mousePosition.x - last.x) * .3f + 180, 360) - 180; last = e.mousePosition; e.Use(); return; } // the other button of a mouse
                if (!sliding && Vector2.Distance(from, e.mousePosition) < 11 * Ui.U) return; if (!sliding) { sliding = true; last = e.mousePosition; return; } // a touch, not a drag yet
                var d = e.mousePosition - last; last = e.mousePosition; float m = 2 * at.y / Mathf.Max(.2f, -(turn * Vector3.forward).y) * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2) / Screen.height; // metres to a pixel
                var across = turn * Vector3.right; across.y = 0; across = across.normalized; slide += (-across * d.x + Vector3.Cross(across, Vector3.up) * d.y) * m; slide = Vector3.ClampMagnitude(slide, 26); e.Use();
            }
        }
    }
}
