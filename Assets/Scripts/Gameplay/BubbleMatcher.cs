using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter3D
{
    public struct MatchResult
    {
        public int popped;   // bola yang meletus karena cocok >= 3
        public int dropped;  // bola yang jatuh karena terputus dari atap
    }

    /// <summary>
    /// Memeriksa kecocokan minimal 3 bola sewarna (flood-fill / BFS) dan bola yang terputus dari atap.
    /// Semua koleksi dipakai ulang (tanpa alokasi memori baru setiap tembakan).
    /// </summary>
    public class BubbleMatcher : MonoBehaviour
    {
        public GridManager grid;
        public BubbleSpawner spawner;
        [Min(2)] public int minMatch = 3;
        [Tooltip("Jeda antar ledakan agar efek berurutan terlihat.")]
        public float popStagger = 0.035f;

        readonly Queue<Vector2Int> queue = new Queue<Vector2Int>(64);
        readonly List<Bubble> group = new List<Bubble>(64);
        readonly List<Bubble> floating = new List<Bubble>(128);
        readonly Vector2Int[] neighbors = new Vector2Int[6];
        bool[,] visited;

        void Awake()
        {
            if (grid == null) grid = GetComponent<GridManager>();
            if (grid == null) grid = Compat.Find<GridManager>();
            if (spawner == null) spawner = GetComponent<BubbleSpawner>();
            if (spawner == null) spawner = Compat.Find<BubbleSpawner>();
        }

        void EnsureVisited()
        {
            if (visited == null || visited.GetLength(0) != grid.maxRows || visited.GetLength(1) != grid.columns)
                visited = new bool[grid.maxRows, grid.columns];
        }

        /// <summary>Memproses bola yang baru menempel. Mengembalikan jumlah yang meletus & jatuh.</summary>
        public MatchResult Resolve(Bubble placed)
        {
            MatchResult res = new MatchResult();
            if (placed == null || placed.State != BubbleState.Grid) return res;

            CollectSameColor(placed.Row, placed.Col, group);
            if (group.Count >= minMatch)
            {
                for (int i = 0; i < group.Count; i++)
                {
                    Bubble b = group[i];
                    grid.Set(b.Row, b.Col, null);
                    b.Pop(i * popStagger, i);
                }
                res.popped = group.Count;
                res.dropped = DropFloating(true);
            }
            return res;
        }

        void CollectSameColor(int row, int col, List<Bubble> result)
        {
            EnsureVisited();
            System.Array.Clear(visited, 0, visited.Length);
            result.Clear();
            queue.Clear();

            Bubble start = grid.Get(row, col);
            if (start == null) return;
            BubbleColor color = start.ColorId;

            visited[row, col] = true;
            queue.Enqueue(new Vector2Int(row, col));
            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                result.Add(grid.Get(p.x, p.y));
                int n = grid.GetNeighbors(p.x, p.y, neighbors);
                for (int i = 0; i < n; i++)
                {
                    Vector2Int q = neighbors[i];
                    if (visited[q.x, q.y]) continue;
                    Bubble nb = grid.Get(q.x, q.y);
                    if (nb == null || nb.ColorId != color) continue;
                    visited[q.x, q.y] = true;
                    queue.Enqueue(q);
                }
            }
        }

        /// <summary>Menjatuhkan semua bola yang tidak terhubung ke baris atas. Mengembalikan jumlahnya.</summary>
        public int DropFloating(bool animate)
        {
            EnsureVisited();
            System.Array.Clear(visited, 0, visited.Length);
            queue.Clear();

            for (int c = 0; c < grid.columns; c++)
            {
                if (grid.Get(0, c) == null) continue;
                visited[0, c] = true;
                queue.Enqueue(new Vector2Int(0, c));
            }

            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                int n = grid.GetNeighbors(p.x, p.y, neighbors);
                for (int i = 0; i < n; i++)
                {
                    Vector2Int q = neighbors[i];
                    if (visited[q.x, q.y] || grid.Get(q.x, q.y) == null) continue;
                    visited[q.x, q.y] = true;
                    queue.Enqueue(q);
                }
            }

            floating.Clear();
            for (int r = 0; r < grid.maxRows; r++)
            {
                for (int c = 0; c < grid.columns; c++)
                {
                    Bubble b = grid.Get(r, c);
                    if (b != null && !visited[r, c]) floating.Add(b);
                }
            }

            int count = floating.Count;
            for (int i = 0; i < count; i++)
            {
                Bubble b = floating[i];
                grid.Set(b.Row, b.Col, null);
                if (animate) b.Drop(i * 0.03f);
                else spawner.Return(b);
            }
            floating.Clear();
            return count;
        }

        /// <summary>Menjatuhkan seluruh isi papan (efek saat kalah).</summary>
        public void DropEverything()
        {
            grid.CollectAll(floating);
            for (int i = 0; i < floating.Count; i++)
            {
                Bubble b = floating[i];
                grid.Set(b.Row, b.Col, null);
                b.Drop(Random.Range(0f, 0.5f));
            }
            floating.Clear();
        }
    }
}
