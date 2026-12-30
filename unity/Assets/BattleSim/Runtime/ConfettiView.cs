using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Draws the Confetti over the place the camera looks at.</summary>
    sealed class ConfettiView
    {
        readonly Confetti air = new Confetti(); readonly LiveMesh mesh = new LiveMesh("Confetti"); bool shown;

        /// <summary>The point of the ground in the middle of the picture, and how far off it is.</summary>
        static Vector3 Middle(Transform eye, out float far) { var f = eye.forward; far = f.y < -.05f ? Mathf.Min(60, -eye.position.y / f.y) : 30; return eye.position + f * far; }

        public void Burst(string style, int army, Camera cam)
        {
            Middle(cam.transform, out float far); var side = cam.transform.right; side.y = 0; side = side.normalized;
            air.Burst(style, army, Mathf.Min(far, 30) * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect * .8f, side.x, side.z);
        }
        public void Clear() => air.Clear();
        public void Step(float dt, Transform eye)
        {
            if (!air.Falling) { if (shown) { shown = false; air.Shape.Clear(); mesh.Show(air.Shape); } return; }
            var mid = Middle(eye, out _); air.Step(Mathf.Min(dt, .1f)); air.Draw(mid.x, mid.z); mesh.Show(air.Shape); shown = true;
        }
        public void Destroy() { mesh.Destroy(); shown = false; }
    }
}
