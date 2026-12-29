using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>Data satu level (dihasilkan otomatis oleh LevelManager).</summary>
    [System.Serializable]
    public class LevelData
    {
        public int level;
        public int rows;
        public int colorCount;
        public int ammo;
        public int seed;
        public float holeChance;
    }

    /// <summary>
    /// Mengatur level & tingkat kesulitan. Semakin tinggi level:
    /// lebih banyak baris, lebih banyak warna, peluru lebih hemat, dan ada "lubang" di susunan.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Kesulitan")]
        [Min(2)] public int startRows = 4;
        [Min(4)] public int maxRows = 9;
        [Range(3, 6)] public int baseColors = 3;
        [Range(3, 6)] public int maxColors = 6;
        [Tooltip("Rasio peluru terhadap jumlah bola pada level 1.")]
        [Range(0.3f, 1.5f)] public float ammoFactorStart = 0.85f;
        [Tooltip("Rasio peluru terhadap jumlah bola pada level tinggi.")]
        [Range(0.3f, 1.5f)] public float ammoFactorEnd = 0.50f;
        [Tooltip("Level di mana ammoFactorEnd tercapai.")]
        [Min(2)] public int levelsToHardest = 12;
        [Min(0)] public int ammoPadding = 6;
        public int columnsHint = 11;

        public int CurrentLevel { get; private set; } = 1;
        public LevelData Current { get; private set; }

        public LevelData BuildLevelData(int level)
        {
            level = Mathf.Max(1, level);
            LevelData d = new LevelData();
            d.level = level;
            d.rows = Mathf.Min(startRows + (level - 1), maxRows);
            d.colorCount = Mathf.Clamp(baseColors + (level - 1) / 2, baseColors, maxColors);
            d.seed = 1000 + level * 7919;
            d.holeChance = Mathf.Min(0.015f * (level - 1), 0.12f);

            float k = Mathf.Clamp01((level - 1) / (float)(levelsToHardest - 1));
            float factor = Mathf.Lerp(ammoFactorStart, ammoFactorEnd, k);
            int estimatedBubbles = d.rows * columnsHint;
            d.ammo = Mathf.CeilToInt(estimatedBubbles * factor) + ammoPadding;
            return d;
        }

        public void SetLevel(int level, int columns)
        {
            columnsHint = columns;
            CurrentLevel = Mathf.Max(1, level);
            Current = BuildLevelData(CurrentLevel);
        }
    }
}
