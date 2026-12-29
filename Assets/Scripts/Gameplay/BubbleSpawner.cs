using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>
    /// Membuat & mengatur kumpulan bola di papan, sekaligus menjadi Object Pool untuk semua bola.
    /// Tidak ada Instantiate/Destroy saat bermain: bola selalu diambil dari dan dikembalikan ke pool.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class BubbleSpawner : MonoBehaviour
    {
        public GridManager grid;
        [Tooltip("Opsional. Prefab berisi Bubble + Rigidbody + SphereCollider + mesh Sphere. Jika kosong, bola dibuat lewat kode.")]
        public Bubble bubblePrefab;
        [Min(10)] public int prewarmCount = 200;
        public AudioManager audioManager;
        public EffectsManager effects;

        readonly Queue<Bubble> pool = new Queue<Bubble>();
        readonly List<Bubble> tempList = new List<Bubble>(256);
        Transform poolRoot;

        public float Diameter { get { return grid.bubbleDiameter; } }

        void Awake()
        {
            if (grid == null) grid = GetComponent<GridManager>();
            if (grid == null) grid = Compat.Find<GridManager>();

            poolRoot = new GameObject("BubblePool").transform;
            poolRoot.SetParent(transform, false);

            for (int i = 0; i < prewarmCount; i++)
                pool.Enqueue(CreateBubble());
        }

        Bubble CreateBubble()
        {
            Bubble b;
            if (bubblePrefab != null)
            {
                b = Instantiate(bubblePrefab, poolRoot);
            }
            else
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Bubble";
                go.transform.SetParent(poolRoot, false);
                b = go.AddComponent<Bubble>();
            }
            b.Init(this, Diameter);
            b.ResetForPool();
            b.gameObject.SetActive(false);
            return b;
        }

        /// <summary>Ambil bola dari pool (aktif, berwarna sesuai parameter).</summary>
        public Bubble Get(BubbleColor color)
        {
            Bubble b = pool.Count > 0 ? pool.Dequeue() : CreateBubble();
            b.gameObject.SetActive(true);
            b.SetColor(color);
            return b;
        }

        /// <summary>Kembalikan bola ke pool.</summary>
        public void Return(Bubble b)
        {
            if (b == null || b.State == BubbleState.Pooled) return;
            b.ResetForPool();
            b.gameObject.SetActive(false);
            pool.Enqueue(b);
        }

        /// <summary>Menyusun bola level baru di grid.</summary>
        public void BuildBoard(LevelData data)
        {
            System.Random rng = new System.Random(data.seed);
            int cols = grid.columns;

            for (int r = 0; r < data.rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (r >= 1 && rng.NextDouble() < data.holeChance) continue;

                    Bubble left = c > 0 ? grid.Get(r, c - 1) : null;
                    Bubble up = r > 0 ? grid.Get(r - 1, c) : null;

                    int color;
                    double p = rng.NextDouble();
                    if (p < 0.38 && left != null) color = (int)left.ColorId;
                    else if (p < 0.62 && up != null) color = (int)up.ColorId;
                    else color = rng.Next(data.colorCount);

                    Bubble b = Get((BubbleColor)color);
                    b.PlaceInGrid(r, c, grid.CellToWorld(r, c));
                    grid.Set(r, c, b);
                    b.PlayAppear(r * 0.05f + c * 0.012f);
                }
            }
            Physics.SyncTransforms();
        }

        /// <summary>Membersihkan semua bola di papan (dikembalikan ke pool).</summary>
        public void ClearBoard()
        {
            grid.CollectAll(tempList);
            for (int i = 0; i < tempList.Count; i++) Return(tempList[i]);
            tempList.Clear();
            grid.Clear();
        }

        public void NotifyPop(Bubble b, int index)
        {
            if (effects != null) effects.Burst(b.transform.position, Bubble.Palette[(int)b.ColorId], 14);
            if (audioManager != null) audioManager.PlayPop(index);
        }

        public void NotifyDrop(Bubble b)
        {
            if (audioManager != null) audioManager.PlayDrop();
        }
    }
}
