using System.Collections;
using UnityEngine;

namespace BubbleShooter3D
{
    public enum GameState { MainMenu, Playing, Paused, LevelComplete, GameOver }

    /// <summary>
    /// Pengatur utama permainan: alur Main Menu -> Play -> Pause/Resume/Restart -> Level Complete / Game Over,
    /// jumlah peluru, kondisi menang & kalah, serta penghubung antar-manager.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public class GameManager : MonoBehaviour
    {
        [Header("Referensi (kosongkan = dicari otomatis)")]
        public GridManager grid;
        public BubbleSpawner spawner;
        public BubbleMatcher matcher;
        public BubbleShooter shooter;
        public ScoreManager score;
        public LevelManager levels;
        public UIManager ui;
        public AudioManager audioManager;
        public EffectsManager effects;
        public EnvironmentBuilder environment;

        public GameState State { get; private set; } = GameState.MainMenu;
        public int Ammo { get { return ammo; } }

        int ammo;
        int levelStartScore;
        Coroutine endRoutine;

        void Awake()
        {
            if (grid == null) grid = Compat.Find<GridManager>();
            if (spawner == null) spawner = Compat.Find<BubbleSpawner>();
            if (matcher == null) matcher = Compat.Find<BubbleMatcher>();
            if (shooter == null) shooter = Compat.Find<BubbleShooter>();
            if (score == null) score = Compat.Find<ScoreManager>();
            if (levels == null) levels = Compat.Find<LevelManager>();
            if (ui == null) ui = Compat.Find<UIManager>();
            if (audioManager == null) audioManager = Compat.Find<AudioManager>();
            if (effects == null) effects = Compat.Find<EffectsManager>();
            if (environment == null) environment = Compat.Find<EnvironmentBuilder>();

            // Hubungkan referensi silang yang belum diisi
            if (spawner != null)
            {
                if (spawner.audioManager == null) spawner.audioManager = audioManager;
                if (spawner.effects == null) spawner.effects = effects;
            }
            if (shooter != null)
            {
                shooter.game = this;
                if (shooter.audioManager == null) shooter.audioManager = audioManager;
                if (shooter.effects == null) shooter.effects = effects;
            }
        }

        void Start()
        {
            Time.timeScale = 1f;
            ui.Init(this, score, levels, audioManager);
            GoToMainMenu();
        }

        void Update()
        {
            if (InputHelper.PausePressed)
            {
                if (State == GameState.Playing) PauseGame();
                else if (State == GameState.Paused) ResumeGame();
            }
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && State == GameState.Playing) PauseGame();
        }

        void OnApplicationQuit()
        {
            if (score != null) score.SaveHighScore();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------ Tombol / alur menu

        /// <summary>Tombol MAIN: mulai dari level 1 dengan skor 0.</summary>
        public void StartGame()
        {
            score.ResetScore();
            LoadLevel(1, true);
            if (audioManager != null) audioManager.PlayMusic();
        }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            shooter.CanShoot = false;
            Time.timeScale = 0f;
            ui.ShowPause(true);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            State = GameState.Playing;
            shooter.CanShoot = true;
            ui.ShowPause(false);
        }

        /// <summary>Mengulang level saat ini (skor dikembalikan ke skor awal level).</summary>
        public void RestartGame()
        {
            int restoreScore = levelStartScore;
            score.SetScore(restoreScore);
            LoadLevel(levels.CurrentLevel, true);
        }

        public void NextLevel()
        {
            LoadLevel(levels.CurrentLevel + 1, true);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            if (endRoutine != null) { StopCoroutine(endRoutine); endRoutine = null; }
            score.SaveHighScore();
            score.ResetScore();
            LoadLevel(1, false); // papan hiasan di belakang menu
            State = GameState.MainMenu;
            shooter.CanShoot = false;
            ui.ShowMainMenu(score.HighScore);
        }

        public void QuitGame()
        {
            score.SaveHighScore();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------ Level

        void LoadLevel(int level, bool playable)
        {
            Time.timeScale = 1f;
            if (endRoutine != null) { StopCoroutine(endRoutine); endRoutine = null; }

            levels.SetLevel(level, grid.columns);
            LevelData data = levels.Current;

            spawner.ClearBoard();
            spawner.BuildBoard(data);
            matcher.DropFloating(false); // buang bola melayang akibat "lubang" tanpa animasi

            ammo = data.ammo;
            levelStartScore = score.Score;

            if (environment != null) environment.RefitCamera();
            shooter.Prepare(ammo);
            shooter.CanShoot = playable;

            ui.HideEndPanels();
            if (playable) ui.ShowHud();
            else ui.ShowHud(); // HUD disembunyikan oleh ShowMainMenu setelahnya
            ui.SetLevel(data.level);
            ui.SetAmmo(ammo);
            ui.SetScore(score.Score, score.HighScore);
            ui.SetNextVisible(ammo >= 2);
            ui.PositionNextLabel(Camera.main, shooter.PreviewPosition);

            State = playable ? GameState.Playing : GameState.MainMenu;
        }

        // ------------------------------------------------------------ Dipanggil BubbleShooter

        /// <summary>Peluru berkurang satu setiap tembakan.</summary>
        public void OnShotFired()
        {
            ammo = Mathf.Max(0, ammo - 1);
            ui.SetAmmo(ammo);
        }

        /// <summary>Bola menempel di grid (null jika gagal menempel). Proses kecocokan, skor, menang/kalah.</summary>
        public void OnBubbleSnapped(Bubble placed)
        {
            if (State != GameState.Playing) return;

            MatchResult res = matcher.Resolve(placed);
            if (res.popped > 0 || res.dropped > 0)
            {
                int gained = score.AddMatch(res.popped, res.dropped);
                ui.ShowGain(gained, res.popped, res.dropped);
                if (effects != null && res.popped + res.dropped >= 8) effects.Shake(0.18f, 0.25f);
            }

            if (grid.BubbleCount == 0)
            {
                Win();
                return;
            }
            if (grid.LowestOccupiedRow() >= grid.loseRow || ammo <= 0)
            {
                Lose();
                return;
            }

            shooter.Reload(ammo);
            ui.SetNextVisible(ammo >= 2);
            ui.PositionNextLabel(Camera.main, shooter.PreviewPosition);
        }

        // ------------------------------------------------------------ Menang / kalah

        void Win()
        {
            State = GameState.LevelComplete;
            shooter.CanShoot = false;
            shooter.Reload(0);

            int bonus = score.AddLevelBonus(ammo);
            score.SaveHighScore();

            if (audioManager != null) audioManager.PlayWin();
            if (effects != null && grid != null) effects.PlayConfetti(0f, grid.topY, grid.RightX - grid.LeftX);
            ui.Flash(new Color(1f, 0.95f, 0.6f, 0.5f), 0.7f);

            endRoutine = StartCoroutine(ShowLevelCompleteAfter(1.4f, levels.CurrentLevel, bonus));
        }

        IEnumerator ShowLevelCompleteAfter(float delay, int level, int bonus)
        {
            yield return new WaitForSeconds(delay);
            ui.ShowLevelComplete(level, score.Score, bonus);
            endRoutine = null;
        }

        void Lose()
        {
            State = GameState.GameOver;
            shooter.CanShoot = false;
            shooter.Reload(0);
            score.SaveHighScore();

            matcher.DropEverything();
            if (audioManager != null) audioManager.PlayLose();
            if (effects != null) effects.Shake(0.35f, 0.6f);
            ui.Flash(new Color(1f, 0.1f, 0.15f, 0.55f), 0.9f);

            endRoutine = StartCoroutine(ShowGameOverAfter(1.2f));
        }

        IEnumerator ShowGameOverAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            ui.ShowGameOver(score.Score, score.HighScore);
            endRoutine = null;
        }
    }
}
