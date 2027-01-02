// Just enough of UnityEngine for the game's own Runtime code to run without Unity, so that its screens can be looked at: meshes and materials do
// nothing, transforms and cameras know where they are, and everything drawn through GUI is written down (Program.cs hands it to screens.js).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace UnityEngine.SceneManagement
{
    public struct Scene { public GameObject[] GetRootGameObjects() => new GameObject[0]; } public static class SceneManager { public static Scene GetActiveScene() => default; }
}
namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 } public enum BlendMode { Zero, One, SrcAlpha = 5, OneMinusSrcAlpha = 10 } public enum RenderQueue { Transparent = 3000 } public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } public enum LightProbeUsage { Off } public enum ReflectionProbeUsage { Off }
}
namespace UnityEngine
{
    using UnityEngine.Rendering;
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad } public enum LightType { Spot, Directional, Point } public enum LightShadows { None, Hard, Soft } public enum CameraClearFlags { Skybox = 1, SolidColor = 2 }
    public enum SkinQuality { Auto, Bone1, Bone2, Bone4 } public enum TextureFormat { RGBA32 = 4, RGB24 = 3 } public enum FilterMode { Point, Bilinear, Trilinear } public enum TextureWrapMode { Repeat, Clamp } public enum HideFlags { None, DontSave = 52, HideAndDontSave = 61 } public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight } public enum FontStyle { Normal, Bold, Italic, BoldAndItalic } public enum TextClipping { Overflow, Clip }
    public enum EventType { MouseDown, MouseUp, MouseMove, MouseDrag, KeyDown, KeyUp, ScrollWheel, Repaint, Layout, Used = 12 } public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }

    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } } public sealed class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } } public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } } public sealed class SerializeField : Attribute { }
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI, Epsilon = 1e-9f, Infinity = float.PositiveInfinity;
        public static float Sin(float v) => (float)Math.Sin(v); public static float Cos(float v) => (float)Math.Cos(v); public static float Tan(float v) => (float)Math.Tan(v); public static float Atan(float v) => (float)Math.Atan(v); public static float Exp(float v) => (float)Math.Exp(v); public static float Sqrt(float v) => (float)Math.Sqrt(v); public static float Pow(float a, float b) => (float)Math.Pow(a, b); public static float Atan2(float a, float b) => (float)Math.Atan2(a, b);
        public static float Abs(float v) => Math.Abs(v); public static int Abs(int v) => Math.Abs(v); public static float Max(float a, float b) => a > b ? a : b; public static int Max(int a, int b) => a > b ? a : b; public static float Min(float a, float b) => a < b ? a : b; public static int Min(int a, int b) => a < b ? a : b; public static float Max(params float[] v) => v.Max(); public static float Min(params float[] v) => v.Min();
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => Clamp(v, 0, 1); public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float Repeat(float t, float l) => t - (float)Math.Floor(t / l) * l; public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float Floor(float v) => (float)Math.Floor(v); public static float Ceil(float v) => (float)Math.Ceiling(v); public static float Round(float v) => (float)Math.Round(v); public static int RoundToInt(float v) => (int)Math.Round(v); public static int CeilToInt(float v) => (int)Math.Ceiling(v); public static int FloorToInt(float v) => (int)Math.Floor(v); public static float Sign(float v) => v < 0 ? -1 : 1; public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static float PerlinNoise(float x, float y) => .5f + .5f * Sin(x * 1.7f + 3 * Sin(y * 1.3f));
    }
    public struct Vector2
    { public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); }
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 zero => default; public static Vector2 one => new Vector2(1, 1); public float magnitude => Mathf.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y; public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k); public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k); public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
    }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public Vector3(float x, float y) : this(x, y, 0) { }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 left => new Vector3(-1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => Mathf.Sqrt(sqrMagnitude); public Vector3 normalized { get { float m = magnitude; return m > 1e-9f ? this / m : zero; } } public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude; public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t); public static Vector3 ClampMagnitude(Vector3 v, float m) => v.magnitude > m ? v.normalized * m : v; public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z); public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k); public static Vector3 operator *(float k, Vector3 a) => a * k; public static Vector3 operator /(Vector3 a, float k) => a * (1 / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
    }
    public struct Vector4 { public static Vector4 zero => default; public float x, y, z, w; public Vector4(float x, float y, float z = 0, float w = 0) { this.x = x; this.y = y; this.z = z; this.w = w; } public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a); public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z); }
    public struct Quaternion
    {
        public float x, y, z, w; public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = Vector3.Cross(u, v) * 2; return v + t * q.w + Vector3.Cross(u, t); } public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        static Quaternion About(Vector3 a, float d) { float h = d * Mathf.Deg2Rad / 2, s = Mathf.Sin(h); return new Quaternion(a.x * s, a.y * s, a.z * s, Mathf.Cos(h)); } public static Quaternion AngleAxis(float d, Vector3 a) => About(a.normalized, d); public static Quaternion Euler(float x, float y, float z) => About(Vector3.up, y) * About(Vector3.right, x) * About(Vector3.forward, z);
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up); public static Quaternion LookRotation(Vector3 f, Vector3 up) { f = f.normalized; return Euler(-Mathf.Rad2Deg * (float)Math.Asin(Mathf.Clamp(f.y, -1, 1)), Mathf.Rad2Deg * Mathf.Atan2(f.x, f.z), 0); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { t = Mathf.Clamp01(t); if (a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0) b = new Quaternion(-b.x, -b.y, -b.z, -b.w); float x = a.x + (b.x - a.x) * t, y = a.y + (b.y - a.y) * t, z = a.z + (b.z - a.z) * t, w = a.w + (b.w - a.w) * t, l = Mathf.Sqrt(x * x + y * y + z * z + w * w); return new Quaternion(x / l, y / l, z / l, w / l); }
    }
    public struct Matrix4x4 { public float Swell; public Vector2 About; public Matrix4x4 inverse => this; public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => default; public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => a; public static Matrix4x4 identity => default; }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color clear => default; public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public static Color operator *(Color a, float k) => new Color(a.r * k, a.g * k, a.b * k, a.a * k); public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); public static bool operator ==(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a; public static bool operator !=(Color a, Color b) => !(a == b); public static implicit operator Color(Vector4 v) => new Color(v.x, v.y, v.z, v.w); public Color linear => this;
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); public static implicit operator Color32(Color c) => new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(c.a) * 255)); }
    public struct Rect
    {
        public static Rect MinMaxRect(float x, float y, float x1, float y1) => new Rect(x, y, x1 - x, y1 - y);
        public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } public float xMax { get => x + width; set => width = value - x; } public float yMax { get => y + height; set => height = value - y; } public float xMin { get => x; set { width += x - value; x = value; } } public float yMin { get => y; set { height += y - value; y = value; } } public Vector2 center => new Vector2(x + width / 2, y + height / 2); public Vector2 position => new Vector2(x, y); public Vector2 size => new Vector2(width, height);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax; public bool Overlaps(Rect o) => o.xMax > x && o.x < xMax && o.yMax > y && o.y < yMax;
    }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } public Vector3 max => center + size * .5f; public Vector3 min => center - size * .5f; public void Expand(Vector3 v) { size += v; } public void Expand(float v) { size += Vector3.one * v; } public void Encapsulate(Vector3 p) { } }
    public struct Ray { public Vector3 origin, direction; public Ray(Vector3 o, Vector3 d) { origin = o; direction = d; } }
    public struct BoneWeight { public int boneIndex0, boneIndex1; public float weight0, weight1; }
    public struct Touch { public Vector2 position, deltaPosition; public TouchPhase phase; public int fingerId; }

    public class Object
    {
        public string name; public HideFlags hideFlags; internal bool gone; public static void Destroy(Object o) { if (o is object) { o.gone = true; if (o is GameObject g && g.transform.parent != null) g.transform.Leave(); } } public static void Destroy(Object o, float t) => Destroy(o); public static void DestroyImmediate(Object o) => Destroy(o); public static void DontDestroyOnLoad(Object o) { } public static T Instantiate<T>(T o) => o;
        public static bool operator ==(Object a, Object b) { bool x = a is null || a.gone, y = b is null || b.gone; return x || y ? x == y : ReferenceEquals(a, b); } public static bool operator !=(Object a, Object b) => !(a == b); public static implicit operator bool(Object o) => o != null;
    }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>(); }
    public class Behaviour : Component { public bool enabled = true; } public class MonoBehaviour : Behaviour { public bool useGUILayout = true; } public class Collider : Component { }
    public class Transform : Component, IEnumerable<Transform>
    {
        public Transform parent; readonly List<Transform> kids = new List<Transform>(); public Vector3 localPosition, localScale = Vector3.one; public Quaternion localRotation = Quaternion.identity; internal void Leave() { parent.kids.Remove(this); } public int childCount => kids.Count; public Transform GetChild(int i) => kids[i]; IEnumerator<Transform> IEnumerable<Transform>.GetEnumerator() => kids.GetEnumerator(); System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => kids.GetEnumerator();
        public Vector3 TransformPoint(Vector3 p) => position + rotation * Vector3.Scale(localScale, p);
        public void SetParent(Transform p, bool stay) { if (parent is object) Leave(); parent = p; if (p is object) p.kids.Add(this); } public void SetParent(Transform p) => SetParent(p, true);
        public Vector3 position { get => parent is null ? localPosition : parent.position + parent.rotation * Vector3.Scale(parent.localScale, localPosition); set => localPosition = parent is null ? value : Quaternion.Inverse(parent.rotation) * (value - parent.position); }
        public Quaternion rotation { get => parent is null ? localRotation : parent.rotation * localRotation; set => localRotation = parent is null ? value : Quaternion.Inverse(parent.rotation) * value; } public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; } public Vector3 forward => rotation * Vector3.forward; public Vector3 right => rotation * Vector3.right; public Vector3 up => rotation * Vector3.up; public void LookAt(Vector3 p) { rotation = Quaternion.LookRotation(p - position); }
    }
    public sealed class GameObject : Object
    {
        public readonly Transform transform; public string tag; public bool activeSelf { get; private set; } = true; public int layer; readonly List<Component> parts = new List<Component>(); public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; } public void SetActive(bool on) { activeSelf = on; }
        public T[] GetComponentsInChildren<T>() where T : Component => parts.OfType<T>().ToArray(); public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this, name = name }; parts.Add(c); if (c is Camera k) Camera.main ??= k; return c; } public T GetComponent<T>() where T : Component => parts.OfType<T>().FirstOrDefault(); public static GameObject CreatePrimitive(PrimitiveType t) { var g = new GameObject(t.ToString()); g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>(); g.AddComponent<Collider>(); return g; }
    }
    public class Mesh : Object
    {
        public Vector3[] vertices; public Vector3[] normals; public Color32[] colors32; public BoneWeight[] boneWeights; public Matrix4x4[] bindposes; public Bounds bounds; public IndexFormat indexFormat; public void MarkDynamic() { } public void Clear() { } public void Clear(bool keep) { } public void UploadMeshData(bool b) { }
        public void SetVertices(List<Vector3> v) { } public void SetNormals(List<Vector3> v) { } public void SetColors(List<Color32> v) { } public void SetVertices(Vector3[] v) { } public void SetNormals(Vector3[] v) { } public void SetColors(Color32[] v) { } public void SetUVs(int c, List<Vector2> v) { } public void SetUVs(int c, Vector2[] v) { } public void SetTriangles(List<int> t, int s, bool b = true) { } public void SetTriangles(int[] t, int s, bool b = true) { } public void SetTriangles(ushort[] t, int s, bool b = true) { }
        public void RecalculateBounds() { if (vertices == null || vertices.Length == 0) return; Vector3 a = vertices[0], b = a; foreach (var v in vertices) { a = new Vector3(Math.Min(a.x, v.x), Math.Min(a.y, v.y), Math.Min(a.z, v.z)); b = new Vector3(Math.Max(b.x, v.x), Math.Max(b.y, v.y), Math.Max(b.z, v.z)); } bounds = new Bounds((a + b) * .5f, b - a); }
    }
    public class MeshFilter : Component { public Mesh sharedMesh, mesh; }
    public class MaterialPropertyBlock { public void Clear() { } public void SetVector(int id, Vector4 v) { } }
    public class Renderer : Component { public void SetPropertyBlock(MaterialPropertyBlock b) { } public Material sharedMaterial, material; public ShadowCastingMode shadowCastingMode; public bool receiveShadows, enabled = true; public LightProbeUsage lightProbeUsage; public ReflectionProbeUsage reflectionProbeUsage; public Bounds bounds; } public class MeshRenderer : Renderer { }
    public class SkinnedMeshRenderer : Renderer { public Transform[] bones; public Transform rootBone; public SkinQuality quality; public bool updateWhenOffscreen, skinnedMotionVectors; public Bounds localBounds; public Mesh sharedMesh; }
    public class Shader : Object { public bool isSupported => true; public static int PropertyToID(string s) => s.GetHashCode(); public static Shader Find(string s) => new Shader { name = s }; public static void SetGlobalTexture(string n, Texture t) { } public static void SetGlobalVector(int i, Vector4 v) { } public static void SetGlobalFloat(int i, float v) { } public static void SetGlobalVectorArray(int i, Vector4[] v) { } public static void SetGlobalVector(string i, Vector4 v) { } public static void SetGlobalFloat(string i, float v) { } public static void SetGlobalVectorArray(string i, Vector4[] v) { } public static void SetGlobalColor(int i, Color c) { } }
    public class Material : Object { public Color color; public int renderQueue; public Shader shader; public bool enableInstancing; public Material(Shader s) { shader = s; } public Material(Material m) { } public bool HasProperty(string s) => true; public bool HasProperty(int s) => true; public void SetFloat(string s, float v) { } public void SetFloat(int s, float v) { } public void SetColor(string s, Color v) { } public void SetColor(int s, Color v) { } public void SetInt(string s, int v) { } public void SetVector(string s, Vector4 v) { } public void SetVector(int s, Vector4 v) { } public void EnableKeyword(string s) { } public void DisableKeyword(string s) { } public void SetOverrideTag(string a, string b) { } }
    public class TextAsset : Object { public byte[] bytes; public string text => System.Text.Encoding.UTF8.GetString(bytes); }
    public class Font : Object
    {
        public string path; Dictionary<int, float> wide;
        /// <summary>How far a letter reaches, as a share of the font's size (from the file's own tables).</summary>
        public float Reach(char ch)
        {
            if (wide == null)
            {
                wide = new Dictionary<int, float>(); var d = File.ReadAllBytes(path); int U2(int o) => d[o] << 8 | d[o + 1]; int U4(int o) => U2(o) << 16 | U2(o + 2); var at = new Dictionary<string, int>(); for (int i = 0; i < U2(4); i++) at[System.Text.Encoding.ASCII.GetString(d, 12 + 16 * i, 4)] = U4(12 + 16 * i + 8);
                float em = U2(at["head"] + 18); int full = U2(at["hhea"] + 34), cm = at["cmap"]; float Adv(int g) => U2(at["hmtx"] + 4 * Math.Min(g, full - 1)) / em;
                for (int t = 0; t < U2(cm + 2); t++) { int s = cm + U4(cm + 4 + 8 * t + 4); if (U2(s) != 4) continue; int n = U2(s + 6) / 2; for (int k = 0; k < n; k++) { int end = U2(s + 14 + 2 * k), st = U2(s + 16 + 2 * n + 2 * k), delta = U2(s + 16 + 4 * n + 2 * k), ro = s + 16 + 6 * n + 2 * k, off = U2(ro); for (int c = st; c <= end && c < 0xffff; c++) { int g = off == 0 ? c + delta & 0xffff : U2(ro + off + 2 * (c - st)); if (off != 0 && g != 0) g = g + delta & 0xffff; if (g != 0) wide[c] = Adv(g); } } }
            }
            return wide.TryGetValue(ch, out var w) ? w : .6f;
        }
    }
    public class Texture : Object { public int width, height; public FilterMode filterMode; public TextureWrapMode wrapMode; public int anisoLevel; public float mipMapBias; }
    public class Texture2D : Texture { public byte[] data; public readonly int id; static int ids; static Texture2D white; public Texture2D(int w, int h) { width = w; height = h; id = ++ids; } public Texture2D(int w, int h, TextureFormat f, bool mips) : this(w, h) { } public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) : this(w, h) { } public void SetPixelData<T>(T[] d, int mip, int start = 0) { data = (byte[])(object)d.Clone(); } public void LoadRawTextureData(byte[] d) { data = (byte[])d.Clone(); } public void Apply(bool mips = true, bool forget = false) { } public static Texture2D whiteTexture => white ??= new Texture2D(1, 1) { data = new byte[] { 255, 255, 255, 255 } }; }
    public static class Resources
    {
        public static string Root; public static T Load<T>(string path) where T : Object { string dir = Path.Combine(Root, Path.GetDirectoryName(path)), file = Path.GetFileName(path); var hit = Directory.Exists(dir) ? Directory.GetFiles(dir).FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == file && !f.EndsWith(".meta")) : null; if (hit == null) return null; if (typeof(T) == typeof(TextAsset)) return new TextAsset { name = file, bytes = File.ReadAllBytes(hit) } as T; if (typeof(T) == typeof(Font)) return new Font { name = file, path = Path.GetFullPath(hit) } as T; if (typeof(T) == typeof(Shader)) return new Shader { name = file } as T; if (typeof(T) == typeof(Material)) return new Material((Shader)null) { name = file } as T; return null; } public static void UnloadAsset(Object o) { } public static void UnloadUnusedAssets() { }
    }
    public class Camera : Behaviour { public static Camera main; public CameraClearFlags clearFlags; public Color backgroundColor; public float nearClipPlane, farClipPlane, fieldOfView = 60; public float aspect => (float)Screen.width / Screen.height; public bool allowMSAA; public Vector3 WorldToScreenPoint(Vector3 w) { var d = w - transform.position; float t = Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2), z = Vector3.Dot(d, transform.forward), k = Mathf.Max(1e-3f, Mathf.Abs(z)) * t; return new Vector3((Vector3.Dot(d, transform.right) / (k * aspect) + 1) / 2 * Screen.width, (Vector3.Dot(d, transform.up) / k + 1) / 2 * Screen.height, z); } public Ray ScreenPointToRay(Vector3 p) { float t = Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2), x = (p.x / Screen.width * 2 - 1) * t * aspect, y = (p.y / Screen.height * 2 - 1) * t; return new Ray(transform.position, (transform.rotation * new Vector3(x, y, 1)).normalized); } }
    public class AudioListener : Behaviour { }
    /// <summary>Clips are kept, nothing is played: Heard has what would have been.</summary>
    public class AudioClip : Object { public float length; public static AudioClip Create(string name, int samples, int channels, int rate, bool stream) => new AudioClip { name = name, length = samples / (float)rate }; public bool SetData(float[] d, int at) => true; }
    public class AudioSource : Behaviour { public static readonly List<string> Heard = new List<string>(); public AudioClip clip; public bool playOnAwake, loop, isPlaying; public float volume, pitch = 1, spatialBlend; public int priority; float till; public void Play() { isPlaying = loop; Heard.Add(clip.name); } public void Stop() { isPlaying = false; } public void Pause() { isPlaying = false; } public void UnPause() { isPlaying = clip != null; } }
    public static class AudioSettings { public delegate void AudioConfigurationChangeHandler(bool deviceWasChanged); public static event AudioConfigurationChangeHandler OnAudioConfigurationChanged; }
    public class Light : Behaviour { public LightType type; public float intensity, shadowStrength; public Color color; public LightShadows shadows; }
    public static class Random { static readonly System.Random r = new System.Random(3); public static float value => (float)r.NextDouble(); public static float Range(float a, float b) => a + (b - a) * value; public static int Range(int a, int b) => r.Next(a, b); }
    public static class Time { public static float deltaTime, unscaledDeltaTime, time, unscaledTime, realtimeSinceStartup, timeScale = 1; public static int frameCount; }
    public static class Screen { public static int width, height; public static float dpi = 400; public static Rect safeArea => new Rect(0, 0, width, height); }
    public static class Application { public static int targetFrameRate; public static bool isMobilePlatform => true; public static bool isEditor => false; public static bool isFocused => true; public static void OpenURL(string s) { } }
    public static class PlayerPrefs { public static readonly Dictionary<string, string> All = new Dictionary<string, string>(); public static string GetString(string k, string d = "") => All.TryGetValue(k, out var v) ? v : d; public static void SetString(string k, string v) { All[k] = v; } public static int GetInt(string k, int d = 0) => All.TryGetValue(k, out var v) ? int.Parse(v) : d; public static void SetInt(string k, int v) { All[k] = v.ToString(); } public static void Save() { } public static void DeleteKey(string k) { All.Remove(k); } }
    public static class Input { public static int touchCount => 0; public static Touch GetTouch(int i) => default; }
    public static class Debug { public static void Log(object o) => Console.WriteLine(o); public static void LogWarning(object o) => Console.WriteLine("warning: " + o); public static void LogError(object o) => Console.WriteLine("ERROR: " + o); public static void LogException(Exception e) => Console.WriteLine("ERROR: " + e); }
    public static class RenderSettings { public static bool fog; public static Color ambientLight, fogColor; } public enum ShadowQuality { Disable, HardOnly, All } public enum ShadowResolution { Low, Medium, High, VeryHigh } public enum ShadowProjection { CloseFit, StableFit } public static class QualitySettings { public static float shadowDistance; public static int antiAliasing, shadowCascades, pixelLightCount, vSyncCount; public static ShadowQuality shadows; public static ShadowResolution shadowResolution; public static ShadowProjection shadowProjection; }

    public class RectOffset { public int left, right, top, bottom; public RectOffset() { } public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; } }
    public class GUIStyleState { public Texture2D background; public Color textColor = Color.white; }
    public class GUIStyle
    {
        public string name; public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState(), focused = new GUIStyleState(), onNormal = new GUIStyleState(); public RectOffset border = new RectOffset(), padding = new RectOffset(), margin = new RectOffset(), overflow = new RectOffset(); public Font font; public int fontSize = 14; public FontStyle fontStyle; public TextAnchor alignment; public bool wordWrap, richText = true; public TextClipping clipping; public Vector2 contentOffset; public float fixedWidth, fixedHeight; public bool stretchWidth;
        static GUIStyleState Same(GUIStyleState s) => new GUIStyleState { background = s.background, textColor = s.textColor }; static RectOffset Same(RectOffset r) => new RectOffset(r.left, r.right, r.top, r.bottom);
        public GUIStyle() { } public GUIStyle(GUIStyle o) { normal = Same(o.normal); hover = Same(o.hover); active = Same(o.active); focused = Same(o.focused); onNormal = Same(o.onNormal); border = Same(o.border); padding = Same(o.padding); margin = Same(o.margin); overflow = Same(o.overflow); font = o.font; fontSize = o.fontSize; fontStyle = o.fontStyle; alignment = o.alignment; wordWrap = o.wordWrap; richText = o.richText; clipping = o.clipping; contentOffset = o.contentOffset; }
        public static GUIStyle none => new GUIStyle(); static string Bare(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", ""); float Wide(string s) => Bare(s).Split('\n').Max(l => l.Sum(c => font?.Reach(c) ?? .58f)) * fontSize;
        /// <summary>Rough: the page that draws the pictures wraps the words for itself.</summary>
        public Vector2 CalcSize(GUIContent c) => new Vector2(Wide(c.text) + padding.left + padding.right, Bare(c.text).Split('\n').Length * fontSize * 1.2f + padding.top + padding.bottom);
        public float CalcHeight(GUIContent c, float w) { w -= padding.left + padding.right; int lines = 0; foreach (var l in Bare(c.text).Split('\n')) { float at = 0; lines++; foreach (var word in l.Split(' ')) { float k = Wide(word + " "); if (at > 0 && at + k - .3f * fontSize > w) { lines++; at = 0; } at += k; } } return lines * fontSize * 1.2f + padding.top + padding.bottom; }
        public void Draw(Rect r, GUIContent c, bool a, bool b, bool on, bool k) => GUI.Note(r, c.text, this, false);
    }
    public class GUIContent { public string text; public Texture image; public GUIContent(string t = "") { text = t; } public static GUIContent none => new GUIContent(); public static implicit operator GUIContent(string s) => new GUIContent(s); }
    public class GUISkin : Object { public GUIStyle label = new GUIStyle(), button = new GUIStyle(), box = new GUIStyle(), horizontalScrollbar = new GUIStyle(), verticalScrollbar = new GUIStyle(); public Font font; }
    public sealed class Event { public static Event current; public EventType type; public Vector2 mousePosition, delta; public int button, clickCount = 1; public void Use() { type = EventType.Used; } }
    public static class GUIUtility { public static void ScaleAroundPivot(Vector2 k, Vector2 p) => GUI.matrix = new Matrix4x4 { Swell = k.x, About = p }; public static int hotControl; static int next; public static int GetControlID(int hint) => ++next; internal static void Again() { next = 0; } }
    public static class GUI
    {
        public static GUISkin skin = new GUISkin(); public static bool enabled = true; public static Color color = Color.white, contentColor = Color.white, backgroundColor = Color.white; public static int depth; public static Matrix4x4 matrix;
        /// <summary>What was drawn, as lines for screens.js.</summary>
        public static readonly List<Dictionary<string, object>> Drawn = new List<Dictionary<string, object>>(); static readonly Stack<(Vector2 o, Rect clip)> within = new Stack<(Vector2, Rect)>(); static Vector2 at; static Rect clip = new Rect(0, 0, 1e5f, 1e5f); static Vector2 real;
        internal static void Begin(Event e) { Event.current = e; real = e.mousePosition; within.Clear(); at = Vector2.zero; clip = new Rect(0, 0, Screen.width, Screen.height); enabled = true; color = Color.white; GUIUtility.Again(); if (e.type == EventType.Repaint) Drawn.Clear(); }
        static float[] C(Color c) => new[] { c.r * color.r, c.g * color.g, c.b * color.b, c.a * color.a };
        static float[] Grown(float x, float y, float w, float h) { float k = matrix.Swell; var p = matrix.About; return k > 0 ? new[] { p.x + (x - p.x) * k, p.y + (y - p.y) * k, w * k, h * k } : new[] { x, y, w, h }; }
        internal static void Note(Rect r, string text, GUIStyle s, bool pressed)
        {
            if (Event.current.type != EventType.Repaint) return; var st = pressed && s.active.background != null ? s.active : s.normal; var d = new Dictionary<string, object> { ["r"] = Grown(r.x + at.x, r.y + at.y, r.width, r.height), ["clip"] = new[] { clip.x, clip.y, clip.width, clip.height }, ["a"] = enabled ? 1 : .5 };
            if (st.background != null) { d["tex"] = st.background; d["border"] = new[] { s.border.left, s.border.right, s.border.top, s.border.bottom }; d["over"] = new[] { s.overflow.left, s.overflow.right, s.overflow.top, s.overflow.bottom }; d["tint"] = C(Color.white); }
            if (!string.IsNullOrEmpty(text)) { d["text"] = text; d["size"] = matrix.Swell > 0 ? s.fontSize * matrix.Swell : s.fontSize; d["font"] = s.font?.name ?? ""; d["bold"] = s.fontStyle == FontStyle.Bold; d["anchor"] = (int)s.alignment; d["wrap"] = s.wordWrap; d["rich"] = s.richText; d["pad"] = new[] { s.padding.left + s.contentOffset.x, s.padding.right - s.contentOffset.x, s.padding.top + s.contentOffset.y, s.padding.bottom - s.contentOffset.y }; d["colour"] = C(st.textColor); d["cut"] = s.clipping == TextClipping.Clip; }
            if (d.ContainsKey("tex") || d.ContainsKey("text")) Drawn.Add(d);
        }
        public static void Label(Rect r, string t, GUIStyle s) => Note(r, t, s, false); public static void Label(Rect r, string t) => Note(r, t, skin.label, false); public static void Box(Rect r, string t, GUIStyle s) => Note(r, t, s, false); public static void Box(Rect r, string t) => Note(r, t, skin.box, false); public static void Label(Rect r, GUIContent t, GUIStyle s) => Note(r, t.text, s, false);
        public static bool Button(Rect r, string t, GUIStyle s)
        {
            int id = GUIUtility.GetControlID(0); var e = Event.current; bool on = r.Contains(e.mousePosition) && clip.Contains(real); Note(r, t, s, GUIUtility.hotControl == id && on);
            if (!enabled) return false; if (e.type == EventType.MouseDown && on) { GUIUtility.hotControl = id; e.Use(); } else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id) e.Use(); else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); return on; } return false;
        }
        public static bool Button(Rect r, string t) => Button(r, t, skin.button);
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect part) { int n = Drawn.Count; DrawTexture(r, t); if (Drawn.Count > n) Drawn[n]["flip"] = new[] { part.width < 0 ? -1f : 1, part.height < 0 ? -1f : 1 }; } // turned over, never cut
        public static void DrawTexture(Rect r, Texture t) { if (Event.current.type == EventType.Repaint && t != null) Drawn.Add(new Dictionary<string, object> { ["r"] = new[] { r.x + at.x, r.y + at.y, r.width, r.height }, ["clip"] = new[] { clip.x, clip.y, clip.width, clip.height }, ["tex"] = t, ["tint"] = C(Color.white), ["a"] = 1 }); } public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool blend = true) => DrawTexture(r, t);
        static void In(Rect r, Vector2 scroll) { within.Push((at, clip)); var a = new Rect(r.x + at.x, r.y + at.y, r.width, r.height); float x0 = Math.Max(a.x, clip.x), y0 = Math.Max(a.y, clip.y); clip = new Rect(x0, y0, Math.Max(0, Math.Min(a.xMax, clip.xMax) - x0), Math.Max(0, Math.Min(a.yMax, clip.yMax) - y0)); at = new Vector2(a.x - scroll.x, a.y - scroll.y); Event.current.mousePosition = real - at; }
        static void Out() { (at, clip) = within.Pop(); Event.current.mousePosition = real - at; } public static void BeginGroup(Rect r) => In(r, Vector2.zero); public static void EndGroup() => Out(); public static Vector2 BeginScrollView(Rect r, Vector2 s, Rect view) { In(r, s); return s; } public static void EndScrollView() => Out(); public static void EndScrollView(bool wheel) => Out();
    }
}
