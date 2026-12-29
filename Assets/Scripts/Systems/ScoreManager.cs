using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>Skor, bonus kombo, dan high score (disimpan di PlayerPrefs).</summary>
    public class ScoreManager : MonoBehaviour
    {
        [Min(1)] public int pointsPerBubble = 10;
        [Min(0)] public int pointsPerDrop = 20;
        [Min(0)] public int pointsPerAmmoLeft = 50;

        const string HighScoreKey = "BS3D_HighScore";

        public int Score { get; private set; }
        public int HighScore { get; private set; }

        /// <summary>(skor, high score)</summary>
        public event System.Action<int, int> ScoreChanged;

        void Awake()
        {
            HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        }

        public void ResetScore()
        {
            Score = 0;
            Raise();
        }

        public void SetScore(int value)
        {
            Score = Mathf.Max(0, value);
            Raise();
        }

        /// <summary>
        /// Poin per bola meletus; makin banyak bola sekaligus, makin besar pengali:
        /// 3 bola = 30, 4 = 60, 5 = 100, 6 = 150, 10 = 450. Bola jatuh juga mendapat bonus.
        /// </summary>
        public int AddMatch(int popped, int dropped)
        {
            int points = 0;
            if (popped > 0)
            {
                float multiplier = 1f + Mathf.Max(0, popped - 3) * 0.5f;
                points += Mathf.RoundToInt(popped * pointsPerBubble * multiplier);
            }
            if (dropped > 0)
                points += Mathf.RoundToInt(dropped * pointsPerDrop * (1f + dropped * 0.1f));

            Score += points;
            Raise();
            return points;
        }

        public int AddLevelBonus(int ammoLeft)
        {
            int bonus = Mathf.Max(0, ammoLeft) * pointsPerAmmoLeft;
            Score += bonus;
            Raise();
            return bonus;
        }

        public void SaveHighScore()
        {
            if (Score > HighScore) HighScore = Score;
            PlayerPrefs.SetInt(HighScoreKey, HighScore);
            PlayerPrefs.Save();
        }

        void Raise()
        {
            if (Score > HighScore) HighScore = Score;
            if (ScoreChanged != null) ScoreChanged(Score, HighScore);
        }
    }
}
