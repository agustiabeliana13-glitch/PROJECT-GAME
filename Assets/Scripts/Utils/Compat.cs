using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>
    /// Pembungkus kecil agar kode berjalan di banyak versi Unity (2021.3 LTS s.d. Unity 6).
    /// </summary>
    public static class Compat
    {
        public static T Find<T>() where T : UnityEngine.Object
        {
#if UNITY_2023_1_OR_NEWER
            return UnityEngine.Object.FindFirstObjectByType<T>();
#else
            return UnityEngine.Object.FindObjectOfType<T>();
#endif
        }

        public static T[] FindAll<T>() where T : UnityEngine.Object
        {
#if UNITY_2023_1_OR_NEWER
            return UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return UnityEngine.Object.FindObjectsOfType<T>();
#endif
        }

        public static Vector3 GetVelocity(Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody rb, Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        public static Font GetUIFont()
        {
#if UNITY_2022_2_OR_NEWER
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
        }

#if UNITY_6000_0_OR_NEWER
        static PhysicsMaterial bounceMaterial;
#else
        static PhysicMaterial bounceMaterial;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            bounceMaterial = null;
        }

        /// <summary>Memberi material fisika "memantul sempurna, tanpa gesekan" ke collider.</summary>
        public static void ApplyBounce(Collider c)
        {
            if (c == null) return;
            if (bounceMaterial == null)
            {
#if UNITY_6000_0_OR_NEWER
                bounceMaterial = new PhysicsMaterial("BubbleBounce");
                bounceMaterial.bounceCombine = PhysicsMaterialCombine.Maximum;
                bounceMaterial.frictionCombine = PhysicsMaterialCombine.Minimum;
#else
                bounceMaterial = new PhysicMaterial("BubbleBounce");
                bounceMaterial.bounceCombine = PhysicMaterialCombine.Maximum;
                bounceMaterial.frictionCombine = PhysicMaterialCombine.Minimum;
#endif
                bounceMaterial.bounciness = 1f;
                bounceMaterial.dynamicFriction = 0f;
                bounceMaterial.staticFriction = 0f;
            }
            c.sharedMaterial = bounceMaterial;
        }

        /// <summary>Membuat primitive (Sphere/Cube/dst) dengan material tertentu. Collider bisa dibuang.</summary>
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            Renderer r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.Destroy(col);
            }
            return go;
        }
    }
}
