using System.Collections;
using UnityEngine;

namespace BubbleShooter3D
{
    public enum BubbleColor { Red = 0, Blue = 1, Green = 2, Yellow = 3, Purple = 4, Orange = 5 }

    public enum BubbleState { Pooled, Grid, Held, Flying, Falling, Popping }

    /// <summary>
    /// Satu bola. Mengatur warna, state (di grid / di launcher / melayang / jatuh / meletus)
    /// serta animasinya. Objek ini di-pool oleh BubbleSpawner.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public class Bubble : MonoBehaviour
    {
        public const int ColorCount = 6;

        public static readonly Color[] Palette =
        {
            new Color(0.96f, 0.17f, 0.22f), // Merah
            new Color(0.20f, 0.46f, 1.00f), // Biru
            new Color(0.17f, 0.82f, 0.33f), // Hijau
            new Color(1.00f, 0.88f, 0.14f), // Kuning
            new Color(0.66f, 0.30f, 0.96f), // Ungu
            new Color(1.00f, 0.54f, 0.08f), // Oranye
        };

        public BubbleColor ColorId { get; private set; }
        public BubbleState State { get; private set; } = BubbleState.Pooled;
        public int Row { get; private set; } = -1;
        public int Col { get; private set; } = -1;
        public Rigidbody Body { get { return rb; } }

        /// <summary>Dipanggil saat bola yang sedang melayang menyentuh sesuatu.</summary>
        public System.Action<Bubble, Collider> Contact;

        Rigidbody rb;
        SphereCollider sphere;
        Renderer rend;
        BubbleSpawner owner;
        float baseScale = 1f;
        Coroutine routine;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            sphere = GetComponent<SphereCollider>();
            rend = GetComponentInChildren<Renderer>();

            rb.useGravity = false;
            rb.isKinematic = true;
            Compat.ApplyBounce(sphere);

            if (rend != null)
            {
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }
        }

        public void Init(BubbleSpawner spawner, float diameter)
        {
            owner = spawner;
            baseScale = diameter;
            transform.localScale = Vector3.one * baseScale;
        }

        public void SetColor(BubbleColor c)
        {
            ColorId = c;
            if (rend != null) rend.sharedMaterial = MaterialFactory.BubbleMaterial(c);
        }

        // ------------------------------------------------------------ State & fisika

        void StopRoutine()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
        }

        void MakeKinematic()
        {
            if (!rb.isKinematic)
            {
                Compat.SetVelocity(rb, Vector3.zero);
                rb.angularVelocity = Vector3.zero;
            }
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.isKinematic = true;
        }

        /// <summary>Bola dipegang launcher (tanpa collider).</summary>
        public void SetHeld(Vector3 pos)
        {
            StopRoutine();
            MakeKinematic();
            sphere.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * baseScale;
            State = BubbleState.Held;
            Row = Col = -1;
            Contact = null;
        }

        /// <summary>Menempel di sel grid.</summary>
        public void PlaceInGrid(int row, int col, Vector3 pos)
        {
            StopRoutine();
            MakeKinematic();
            sphere.enabled = true;
            transform.position = pos;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * baseScale;
            State = BubbleState.Grid;
            Row = row;
            Col = col;
            Contact = null;
        }

        /// <summary>Menembakkan bola dengan fisika 3D (Rigidbody).</summary>
        public void Launch(Vector3 direction, float speed)
        {
            StopRoutine();
            sphere.enabled = true;
            Row = Col = -1;
            State = BubbleState.Flying;

            rb.isKinematic = false;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            Compat.SetVelocity(rb, direction.normalized * speed);
        }

        /// <summary>Hentikan gerak (setelah menempel). State diubah oleh PlaceInGrid.</summary>
        public void StopFlying()
        {
            MakeKinematic();
        }

        /// <summary>Kembalikan ke kondisi bersih sebelum masuk pool.</summary>
        public void ResetForPool()
        {
            StopRoutine();
            if (rb == null) return;
            MakeKinematic();
            sphere.enabled = false;
            Contact = null;
            State = BubbleState.Pooled;
            Row = Col = -1;
            transform.localScale = Vector3.one * baseScale;
        }

        void OnCollisionEnter(Collision c)
        {
            if (State == BubbleState.Flying && Contact != null)
                Contact(this, c.collider);
        }

        // ------------------------------------------------------------ Animasi

        static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        /// <summary>Animasi muncul (scale 0 -> 1 dengan sedikit overshoot).</summary>
        public void PlayAppear(float delay)
        {
            StopRoutine();
            routine = StartCoroutine(AppearRoutine(delay));
        }

        IEnumerator AppearRoutine(float delay)
        {
            transform.localScale = Vector3.zero;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            const float dur = 0.28f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.one * (baseScale * EaseOutBack(Mathf.Clamp01(t / dur)));
                yield return null;
            }
            transform.localScale = Vector3.one * baseScale;
            routine = null;
        }

        /// <summary>Efek "membal" kecil (saat menempel / bertukar warna).</summary>
        public void Bump()
        {
            StopRoutine();
            routine = StartCoroutine(BumpRoutine());
        }

        IEnumerator BumpRoutine()
        {
            const float dur = 0.14f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                transform.localScale = Vector3.one * (baseScale * (1f + 0.2f * k));
                yield return null;
            }
            transform.localScale = Vector3.one * baseScale;
            routine = null;
        }

        /// <summary>Geser halus ke posisi lain (bola berikutnya -> launcher).</summary>
        public void MoveTo(Vector3 target, float duration)
        {
            StopRoutine();
            routine = StartCoroutine(MoveRoutine(target, duration));
        }

        IEnumerator MoveRoutine(Vector3 target, float duration)
        {
            Vector3 start = transform.position;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                transform.position = Vector3.Lerp(start, target, k);
                yield return null;
            }
            transform.position = target;
            routine = null;
        }

        /// <summary>Meletus (setelah jeda) lalu kembali ke pool.</summary>
        public void Pop(float delay, int index)
        {
            StopRoutine();
            MakeKinematic();
            sphere.enabled = false;
            State = BubbleState.Popping;
            routine = StartCoroutine(PopRoutine(delay, index));
        }

        IEnumerator PopRoutine(float delay, int index)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            float t = 0f;
            while (t < 0.06f)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.one * (baseScale * (1f + 0.3f * (t / 0.06f)));
                yield return null;
            }

            owner.NotifyPop(this, index);

            t = 0f;
            while (t < 0.1f)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.one * (baseScale * 1.3f * (1f - Mathf.Clamp01(t / 0.1f)));
                yield return null;
            }

            routine = null;
            owner.Return(this);
        }

        /// <summary>Jatuh karena tidak terhubung ke atap, lalu kembali ke pool.</summary>
        public void Drop(float delay)
        {
            StopRoutine();
            MakeKinematic();
            sphere.enabled = false;
            State = BubbleState.Falling;
            routine = StartCoroutine(DropRoutine(delay));
        }

        IEnumerator DropRoutine(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            rb.isKinematic = false;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.FreezePositionZ;
            Compat.SetVelocity(rb, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.5f, 2.5f), 0f));
            rb.AddTorque(Random.insideUnitSphere * 4f, ForceMode.Impulse);
            owner.NotifyDrop(this);

            yield return new WaitForSeconds(1.6f);

            routine = null;
            owner.Return(this);
        }
    }
}
