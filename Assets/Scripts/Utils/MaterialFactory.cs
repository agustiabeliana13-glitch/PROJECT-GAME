using UnityEngine;
using UnityEngine.Rendering;

namespace BubbleShooter3D
{
    /// <summary>
    /// Membuat material lewat kode agar proyek langsung jalan tanpa aset tambahan.
    /// Mendukung Built-in Render Pipeline dan URP. Material bola di-cache (satu per warna).
    /// </summary>
    public static class MaterialFactory
    {
        static readonly Material[] bubbleMaterials = new Material[Bubble.ColorCount];
        static Texture2D softCircle;
        static Texture2D whiteTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            for (int i = 0; i < bubbleMaterials.Length; i++) bubbleMaterials[i] = null;
            softCircle = null;
            whiteTexture = null;
        }

        static Shader FindLitShader()
        {
            Shader s = null;
            if (GraphicsSettings.currentRenderPipeline != null)
                s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Sprites/Default");
            return s;
        }

        static void SetBaseColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        /// <summary>Material mengkilap untuk bola (di-cache per warna).</summary>
        public static Material BubbleMaterial(BubbleColor id)
        {
            int i = (int)id;
            if (bubbleMaterials[i] != null) return bubbleMaterials[i];

            Color c = Bubble.Palette[i];
            Material m = new Material(FindLitShader());
            m.name = "Bubble_" + id;
            SetBaseColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.88f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.88f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.12f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 0.22f);
            }
            bubbleMaterials[i] = m;
            return m;
        }

        /// <summary>Material Lit biasa (untuk launcher dsb). Membuat instance baru.</summary>
        public static Material LitColor(Color c)
        {
            Material m = new Material(FindLitShader());
            SetBaseColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.6f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.5f);
            return m;
        }

        /// <summary>Material tanpa cahaya + mendukung transparansi (shader Sprites/Default).</summary>
        public static Material Unlit(Color c, Texture2D tex = null)
        {
            Shader s = Shader.Find("Sprites/Default");
            Material m = new Material(s);
            m.color = c;
            m.mainTexture = tex != null ? tex : White();
            return m;
        }

        public static Texture2D White()
        {
            if (whiteTexture != null) return whiteTexture;
            whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            whiteTexture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            whiteTexture.Apply();
            return whiteTexture;
        }

        /// <summary>Lingkaran lembut (untuk partikel & bokeh).</summary>
        public static Texture2D SoftCircle()
        {
            if (softCircle != null) return softCircle;
            const int size = 64;
            softCircle = new Texture2D(size, size, TextureFormat.RGBA32, false);
            softCircle.wrapMode = TextureWrapMode.Clamp;
            softCircle.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half + 0.5f) * (x - half + 0.5f) + (y - half + 0.5f) * (y - half + 0.5f)) / half;
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(d));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            softCircle.SetPixels(px);
            softCircle.Apply();
            return softCircle;
        }

        /// <summary>Tekstur gradien vertikal (untuk background).</summary>
        public static Texture2D VerticalGradient(Color top, Color bottom)
        {
            const int h = 128;
            Texture2D t = new Texture2D(2, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (h - 1f));
                t.SetPixel(0, y, c);
                t.SetPixel(1, y, c);
            }
            t.Apply();
            return t;
        }
    }
}
