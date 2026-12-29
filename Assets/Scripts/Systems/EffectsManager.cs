using System.Collections;
using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>
    /// Efek visual: ledakan partikel, konfeti kemenangan, dan guncangan kamera.
    /// Memakai dua ParticleSystem yang dipakai ulang (tidak ada objek baru tiap ledakan).
    /// </summary>
    public class EffectsManager : MonoBehaviour
    {
        ParticleSystem burst;
        ParticleSystem confetti;
        Coroutine shakeRoutine;
        Camera cam;
        bool built;

        void Awake()
        {
            EnsureBuilt();
        }

        void EnsureBuilt()
        {
            if (built) return;
            built = true;
            burst = CreateSystem("BurstFX", MaterialFactory.Unlit(Color.white, MaterialFactory.SoftCircle()), 0.8f, 800, true);
            confetti = CreateSystem("ConfettiFX", MaterialFactory.Unlit(Color.white, MaterialFactory.White()), 0.35f, 600, false);
        }

        ParticleSystem CreateSystem(string objName, Material mat, float gravity, int maxParticles, bool shrink)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.startSize = 0.2f;
            main.gravityModifier = gravity;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            if (shrink)
            {
                ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            }

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
            return ps;
        }

        /// <summary>Ledakan partikel berwarna di posisi dunia.</summary>
        public void Burst(Vector3 position, Color color, int count)
        {
            EnsureBuilt();
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.z *= 0.4f;
                ep.position = position + Random.insideUnitSphere * 0.15f;
                ep.velocity = dir * Random.Range(2.5f, 6.5f);
                ep.startColor = color;
                ep.startSize = Random.Range(0.14f, 0.32f);
                ep.startLifetime = Random.Range(0.4f, 0.8f);
                burst.Emit(ep, 1);
            }
        }

        /// <summary>Hujan konfeti warna-warni (saat menang).</summary>
        public void PlayConfetti(float centerX, float topY, float width)
        {
            EnsureBuilt();
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < 180; i++)
            {
                ep.position = new Vector3(centerX + Random.Range(-width * 0.5f, width * 0.5f),
                                          topY + 1f + Random.Range(0f, 6f), -1f);
                ep.velocity = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-4f, -1.5f), 0f);
                ep.startColor = Bubble.Palette[Random.Range(0, Bubble.ColorCount)];
                ep.startSize = Random.Range(0.18f, 0.34f);
                ep.startLifetime = Random.Range(2.5f, 4.5f);
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = Random.Range(-360f, 360f);
                confetti.Emit(ep, 1);
            }
        }

        /// <summary>Guncangan kamera (saat kalah / kombo besar).</summary>
        public void Shake(float magnitude, float duration)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeRoutine = StartCoroutine(ShakeRoutine(magnitude, duration));
        }

        IEnumerator ShakeRoutine(float magnitude, float duration)
        {
            Transform t = cam.transform;
            Vector3 basePos = t.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float falloff = 1f - Mathf.Clamp01(elapsed / duration);
                t.position = basePos + (Vector3)(Random.insideUnitCircle * (magnitude * falloff));
                yield return null;
            }
            t.position = basePos;
            shakeRoutine = null;
        }
    }
}
