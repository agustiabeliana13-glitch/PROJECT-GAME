using UnityEngine;
using UnityEngine.Rendering;

namespace BubbleShooter3D
{
    /// <summary>
    /// Membangun suasana 3D: kamera perspektif, pencahayaan, background gradien,
    /// dan partikel bokeh yang melayang pelan (tanpa Update, jadi ringan).
    /// </summary>
    public class EnvironmentBuilder : MonoBehaviour
    {
        public GridManager grid;
        public Camera targetCamera;
        public bool setupCamera = true;
        public bool setupLighting = true;
        [Range(30f, 80f)] public float fieldOfView = 50f;
        [Range(0f, 20f)] public float cameraTilt = 8f;

        public Color backgroundTop = new Color(0.16f, 0.10f, 0.38f);
        public Color backgroundBottom = new Color(0.04f, 0.30f, 0.52f);

        void Awake()
        {
            if (grid == null) grid = GetComponent<GridManager>();
            if (grid == null) grid = Compat.Find<GridManager>();
        }

        void Start()
        {
            if (setupCamera) SetupCamera();
            if (setupLighting) SetupLighting();
            BuildBackground();
            BuildBokeh();
            RefitCamera();
        }

        // ------------------------------------------------------------ Kamera

        void SetupCamera()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                targetCamera = go.AddComponent<Camera>();
            }
            if (Compat.Find<AudioListener>() == null)
                targetCamera.gameObject.AddComponent<AudioListener>();

            targetCamera.orthographic = false;
            targetCamera.fieldOfView = fieldOfView;
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = backgroundBottom * 0.5f;
            targetCamera.nearClipPlane = 0.3f;
            targetCamera.farClipPlane = 120f;
        }

        /// <summary>Menghitung ulang jarak kamera agar seluruh arena selalu terlihat (aspek apa pun).</summary>
        public void RefitCamera()
        {
            if (targetCamera == null || grid == null) return;

            float yTop = grid.topY + 1.2f;
            float yBottom = grid.LauncherY - 2.4f;
            float centerY = (yTop + yBottom) * 0.5f;
            float halfH = (yTop - yBottom) * 0.5f;
            float halfW = (grid.RightX - grid.LeftX) * 0.5f + 1.4f;

            float tan = Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float distH = halfH / tan;
            float distW = halfW / (tan * Mathf.Max(0.3f, targetCamera.aspect));
            float dist = Mathf.Max(distH, distW) * 1.04f;

            float tilt = cameraTilt * Mathf.Deg2Rad;
            Vector3 target = new Vector3(0f, centerY, 0f);
            targetCamera.transform.position = target + new Vector3(0f, Mathf.Sin(tilt), -Mathf.Cos(tilt)) * dist;
            targetCamera.transform.LookAt(target);
        }

        // ------------------------------------------------------------ Cahaya

        void SetupLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.50f, 0.52f, 0.68f);

            Light dir = null;
            Light[] lights = Compat.FindAll<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { dir = lights[i]; break; }
            }
            if (dir == null)
            {
                GameObject go = new GameObject("Directional Light");
                dir = go.AddComponent<Light>();
                dir.type = LightType.Directional;
            }
            dir.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            dir.color = new Color(1f, 0.96f, 0.88f);
            dir.intensity = 1.15f;
            dir.shadows = LightShadows.None;

            CreatePointLight("FillLight_Cyan", new Vector3(-6f, 3f, -9f), new Color(0.35f, 0.85f, 1f), 0.9f);
            CreatePointLight("FillLight_Magenta", new Vector3(6f, -4f, -9f), new Color(1f, 0.4f, 0.8f), 0.8f);
        }

        void CreatePointLight(string lightName, Vector3 pos, Color color, float intensity)
        {
            GameObject go = new GameObject(lightName);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = 40f;
            l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------ Background

        void BuildBackground()
        {
            float centerY = grid != null ? grid.LauncherY * 0.5f + grid.topY * 0.5f : 0f;
            Texture2D gradient = MaterialFactory.VerticalGradient(backgroundTop, backgroundBottom);
            GameObject quad = Compat.Primitive(PrimitiveType.Quad, "Background", transform,
                MaterialFactory.Unlit(Color.white, gradient), false);
            quad.transform.position = new Vector3(0f, centerY, 14f);
            quad.transform.localScale = new Vector3(110f, 75f, 1f);
        }

        void BuildBokeh()
        {
            GameObject go = new GameObject("BokehParticles");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, -4f, 8f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 14f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.4f, 0.9f, 1f, 0.12f), new Color(1f, 0.45f, 0.85f, 0.12f));
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 5f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 28f, 1f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            vel.y = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialFactory.Unlit(Color.white, MaterialFactory.SoftCircle());
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
        }
    }
}
