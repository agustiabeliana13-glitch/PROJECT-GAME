using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>
    /// Mengatur susunan bola (grid heksagonal), posisi sel, tetangga, dan membangun arena 3D
    /// (dinding pantul, atap, garis bahaya).
    ///
    /// Tata letak "odd-r": baris genap bergeser sedikit ke kiri, baris ganjil ke kanan.
    /// Koordinat sel: (row, col). Row 0 = baris paling atas (menempel di atap).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GridManager : MonoBehaviour
    {
        [Header("Grid")]
        [Min(5)] public int columns = 11;
        [Min(8)] public int maxRows = 16;
        [Tooltip("Jika ada bola di baris ini (atau lebih bawah), pemain kalah.")]
        [Min(6)] public int loseRow = 12;
        public float bubbleDiameter = 1f;

        [Header("Arena")]
        public float topY = 8f;
        public float wallThickness = 0.8f;
        public Color wallColor = new Color(0.35f, 0.85f, 1f, 0.30f);
        public Color dangerLineColor = new Color(1f, 0.25f, 0.3f, 0.85f);

        public float Radius { get { return bubbleDiameter * 0.5f; } }
        public float RowHeight { get { return bubbleDiameter * 0.8660254f; } }
        public float LeftX { get; private set; }
        public float RightX { get; private set; }
        public int BubbleCount { get; private set; }
        public Collider CeilingCollider { get; private set; }
        public float LauncherY { get { return CellToWorld(loseRow, 0).y - 2.6f * bubbleDiameter; } }
        public Vector3 LauncherPosition { get { return new Vector3(0f, LauncherY, 0f); } }
        public Vector3 NextPreviewPosition { get { return new Vector3(-3.4f * bubbleDiameter, LauncherY - 0.3f, 0f); } }

        static readonly int[] NeighborDr = { 0, 0, -1, -1, 1, 1 };
        static readonly int[] EvenDc = { -1, 1, -1, 0, -1, 0 };
        static readonly int[] OddDc = { -1, 1, 0, 1, 0, 1 };

        Bubble[,] cells;
        bool built;

        void Awake()
        {
            EnsureBuilt();
        }

        void EnsureBuilt()
        {
            if (built) return;
            built = true;
            maxRows = Mathf.Max(maxRows, loseRow + 2);
            cells = new Bubble[maxRows, columns];
            LeftX = -(columns + 0.5f) * bubbleDiameter * 0.5f;
            RightX = -LeftX;
            BuildArena();
        }

        // ------------------------------------------------------------ Akses sel

        public bool InBounds(int r, int c)
        {
            return r >= 0 && r < maxRows && c >= 0 && c < columns;
        }

        public Bubble Get(int r, int c)
        {
            return InBounds(r, c) ? cells[r, c] : null;
        }

        public void Set(int r, int c, Bubble b)
        {
            if (!InBounds(r, c)) return;
            if (cells[r, c] != null) BubbleCount--;
            cells[r, c] = b;
            if (b != null) BubbleCount++;
        }

        public Vector3 CellToWorld(int r, int c)
        {
            float x = (c - (columns - 1) * 0.5f - 0.25f + ((r & 1) == 1 ? 0.5f : 0f)) * bubbleDiameter;
            float y = topY - Radius - r * RowHeight;
            return new Vector3(x, y, 0f);
        }

        /// <summary>Mengisi buffer (min. 6 elemen) dengan tetangga valid. Vector2Int.x = row, y = col.</summary>
        public int GetNeighbors(int r, int c, Vector2Int[] buffer)
        {
            int[] dc = (r & 1) == 0 ? EvenDc : OddDc;
            int n = 0;
            for (int i = 0; i < 6; i++)
            {
                int nr = r + NeighborDr[i];
                int nc = c + dc[i];
                if (InBounds(nr, nc)) buffer[n++] = new Vector2Int(nr, nc);
            }
            return n;
        }

        bool HasOccupiedNeighbor(int r, int c)
        {
            int[] dc = (r & 1) == 0 ? EvenDc : OddDc;
            for (int i = 0; i < 6; i++)
            {
                int nr = r + NeighborDr[i];
                int nc = c + dc[i];
                if (InBounds(nr, nc) && cells[nr, nc] != null) return true;
            }
            return false;
        }

        /// <summary>Mencari sel kosong terdekat (yang menempel ke atap / bola lain) dari posisi dunia.</summary>
        public bool TryFindSnapCell(Vector3 worldPos, out int row, out int col)
        {
            row = -1;
            col = -1;
            float best = float.MaxValue;
            for (int r = 0; r < maxRows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    if (cells[r, c] != null) continue;
                    if (r != 0 && !HasOccupiedNeighbor(r, c)) continue;
                    Vector3 p = CellToWorld(r, c);
                    float dx = p.x - worldPos.x;
                    float dy = p.y - worldPos.y;
                    float d = dx * dx + dy * dy;
                    if (d < best)
                    {
                        best = d;
                        row = r;
                        col = c;
                    }
                }
            }
            return row >= 0;
        }

        public int LowestOccupiedRow()
        {
            for (int r = maxRows - 1; r >= 0; r--)
                for (int c = 0; c < columns; c++)
                    if (cells[r, c] != null) return r;
            return -1;
        }

        /// <summary>Mengisi list dengan warna yang masih ada di papan. Mengembalikan jumlahnya.</summary>
        public int FillPresentColors(List<BubbleColor> list)
        {
            list.Clear();
            bool[] seen = new bool[Bubble.ColorCount];
            for (int r = 0; r < maxRows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    Bubble b = cells[r, c];
                    if (b != null) seen[(int)b.ColorId] = true;
                }
            }
            for (int i = 0; i < seen.Length; i++)
                if (seen[i]) list.Add((BubbleColor)i);
            return list.Count;
        }

        public void CollectAll(List<Bubble> list)
        {
            list.Clear();
            for (int r = 0; r < maxRows; r++)
                for (int c = 0; c < columns; c++)
                    if (cells[r, c] != null) list.Add(cells[r, c]);
        }

        public void Clear()
        {
            System.Array.Clear(cells, 0, cells.Length);
            BubbleCount = 0;
        }

        // ------------------------------------------------------------ Arena 3D

        void BuildArena()
        {
            Transform root = new GameObject("Arena").transform;
            root.SetParent(transform, false);

            float bottom = LauncherY - 3.2f;
            float height = (topY + wallThickness) - bottom;
            float centerY = (topY + wallThickness + bottom) * 0.5f;
            float width = RightX - LeftX;
            const float depth = 3f;

            Material glass = MaterialFactory.Unlit(wallColor);

            GameObject left = Compat.Primitive(PrimitiveType.Cube, "WallLeft", root, glass, true);
            left.transform.position = new Vector3(LeftX - wallThickness * 0.5f, centerY, 0f);
            left.transform.localScale = new Vector3(wallThickness, height, depth);
            Compat.ApplyBounce(left.GetComponent<Collider>());

            GameObject right = Compat.Primitive(PrimitiveType.Cube, "WallRight", root, glass, true);
            right.transform.position = new Vector3(RightX + wallThickness * 0.5f, centerY, 0f);
            right.transform.localScale = new Vector3(wallThickness, height, depth);
            Compat.ApplyBounce(right.GetComponent<Collider>());

            GameObject ceiling = Compat.Primitive(PrimitiveType.Cube, "Ceiling", root, glass, true);
            ceiling.transform.position = new Vector3(0f, topY + wallThickness * 0.5f, 0f);
            ceiling.transform.localScale = new Vector3(width + wallThickness * 2f, wallThickness, depth);
            Compat.ApplyBounce(ceiling.GetComponent<Collider>());
            CeilingCollider = ceiling.GetComponent<Collider>();

            // Garis bahaya (batas kalah)
            float dangerY = CellToWorld(loseRow, 0).y + Radius;
            GameObject danger = Compat.Primitive(PrimitiveType.Cube, "DangerLine", root,
                MaterialFactory.Unlit(dangerLineColor), false);
            danger.transform.position = new Vector3(0f, dangerY, 0.35f);
            danger.transform.localScale = new Vector3(width, 0.07f, 0.07f);
        }
    }
}
