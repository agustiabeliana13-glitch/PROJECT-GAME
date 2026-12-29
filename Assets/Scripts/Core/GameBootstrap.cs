using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>
    /// Membuat seluruh sistem permainan secara otomatis jika scene belum memilikinya.
    /// Artinya: cukup buka scene kosong apa pun lalu tekan Play.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (Compat.Find<GameManager>() != null) return; // scene sudah disusun manual / lewat menu Editor
            CreateSystems();
        }

        /// <summary>Membuat satu GameObject "BubbleShooter3D" berisi semua manager dan menghubungkannya.</summary>
        public static GameObject CreateSystems()
        {
            GameObject root = new GameObject("BubbleShooter3D");

            GridManager grid = root.AddComponent<GridManager>();
            AudioManager audio = root.AddComponent<AudioManager>();
            EffectsManager fx = root.AddComponent<EffectsManager>();
            BubbleSpawner spawner = root.AddComponent<BubbleSpawner>();
            BubbleMatcher matcher = root.AddComponent<BubbleMatcher>();
            BubbleShooter shooter = root.AddComponent<BubbleShooter>();
            ScoreManager score = root.AddComponent<ScoreManager>();
            LevelManager levels = root.AddComponent<LevelManager>();
            UIManager ui = root.AddComponent<UIManager>();
            EnvironmentBuilder env = root.AddComponent<EnvironmentBuilder>();
            GameManager gm = root.AddComponent<GameManager>();

            spawner.grid = grid;
            spawner.audioManager = audio;
            spawner.effects = fx;
            matcher.grid = grid;
            matcher.spawner = spawner;
            shooter.grid = grid;
            shooter.spawner = spawner;
            shooter.game = gm;
            shooter.audioManager = audio;
            shooter.effects = fx;
            env.grid = grid;

            gm.grid = grid;
            gm.spawner = spawner;
            gm.matcher = matcher;
            gm.shooter = shooter;
            gm.score = score;
            gm.levels = levels;
            gm.ui = ui;
            gm.audioManager = audio;
            gm.effects = fx;
            gm.environment = env;
            return root;
        }
    }
}
