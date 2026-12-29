using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BubbleShooter3D
{
    /// <summary>
    /// Seluruh antarmuka (HUD, Main Menu, Pause, Game Over, Level Complete) dibuat lewat kode
    /// memakai UI Text bawaan Unity, sehingga tidak perlu menyusun Canvas secara manual.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        GameManager game;
        ScoreManager score;
        LevelManager levels;
        AudioManager audioMgr;

        Font font;
        Canvas canvas;
        RectTransform root;

        GameObject hud, mainMenu, pausePanel, gameOverPanel, levelCompletePanel;
        Text scoreText, highText, levelText, ammoText, nextLabel, gainText, controlsText;
        Text menuTitle, menuHighText, goScoreText, goHighText, goTitle, lcScoreText, lcBonusText, lcTitle, muteLabel;
        Image flash;
        Coroutine gainRoutine, flashRoutine;

        static readonly Color PanelDim = new Color(0.03f, 0.02f, 0.10f, 0.72f);
        static readonly Color Accent = new Color(0.36f, 0.30f, 0.95f, 1f);
        static readonly Color AccentGreen = new Color(0.14f, 0.68f, 0.42f, 1f);
        static readonly Color AccentRed = new Color(0.85f, 0.25f, 0.30f, 1f);
        static readonly Color AccentGray = new Color(0.30f, 0.33f, 0.45f, 1f);

        // ------------------------------------------------------------ Inisialisasi

        void Awake()
        {
            font = Compat.GetUIFont();
            EnsureEventSystem();
            BuildCanvas();
            BuildHud();
            BuildMainMenu();
            BuildPause();
            BuildGameOver();
            BuildLevelComplete();
            BuildFlash();
            HideEverything();
        }

        public void Init(GameManager gm, ScoreManager sm, LevelManager lm, AudioManager am)
        {
            game = gm;
            levels = lm;
            audioMgr = am;
            if (score != null) score.ScoreChanged -= SetScore;
            score = sm;
            if (score != null) score.ScoreChanged += SetScore;
            UpdateMuteLabel();
        }

        void OnDestroy()
        {
            if (score != null) score.ScoreChanged -= SetScore;
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Compat.Find<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.UI.InputSystemUIInputModule module =
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        // ------------------------------------------------------------ Helper pembuat UI

        RectTransform NewRect(string objName, Transform parent)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        Image NewImage(string objName, Transform parent, Color color, bool raycast)
        {
            RectTransform rt = NewRect(objName, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        Text NewText(Transform parent, string content, int size, TextAnchor align, Color color,
                     Vector2 anchor, Vector2 pos, Vector2 box)
        {
            RectTransform rt = NewRect("Text", parent);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;

            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        Button NewButton(Transform parent, string label, Vector2 pos, Vector2 size, Color color,
                         UnityAction onClick, out Text labelText)
        {
            Image img = NewImage("Button_" + label, parent, color, true);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.82f, 0.9f, 1f);
            cb.pressedColor = new Color(0.62f, 0.68f, 0.85f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            labelText = NewText(rt, label, 38, TextAnchor.MiddleCenter, Color.white,
                                new Vector2(0.5f, 0.5f), Vector2.zero, size);
            btn.onClick.AddListener(() =>
            {
                if (audioMgr != null) audioMgr.PlayClick();
                onClick();
            });
            return btn;
        }

        Button NewButton(Transform parent, string label, Vector2 pos, Vector2 size, Color color, UnityAction onClick)
        {
            Text unused;
            return NewButton(parent, label, pos, size, color, onClick, out unused);
        }

        GameObject NewPanel(string objName, Color dim)
        {
            Image img = NewImage(objName, root, dim, true);
            Stretch(img.rectTransform);
            return img.gameObject;
        }

        // ------------------------------------------------------------ Pembangunan layar

        void BuildCanvas()
        {
            GameObject cgo = new GameObject("GameCanvas");
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            cgo.AddComponent<GraphicRaycaster>();
            root = (RectTransform)cgo.transform;
        }

        void BuildHud()
        {
            RectTransform hudRt = NewRect("HUD", root);
            Stretch(hudRt);
            hud = hudRt.gameObject;

            Image bar = NewImage("TopBar", hudRt, new Color(0.03f, 0.02f, 0.12f, 0.55f), false);
            RectTransform br = bar.rectTransform;
            br.anchorMin = new Vector2(0f, 1f);
            br.anchorMax = new Vector2(1f, 1f);
            br.pivot = new Vector2(0.5f, 1f);
            br.anchoredPosition = Vector2.zero;
            br.sizeDelta = new Vector2(0f, 96f);

            Vector2 tl = new Vector2(0f, 1f);
            Vector2 tr = new Vector2(1f, 1f);
            Vector2 tc = new Vector2(0.5f, 1f);

            NewText(hudRt, "SKOR", 26, TextAnchor.UpperLeft, new Color(0.7f, 0.85f, 1f), tl, new Vector2(40f, -10f), new Vector2(300f, 36f));
            scoreText = NewText(hudRt, "0", 54, TextAnchor.UpperLeft, Color.white, tl, new Vector2(40f, -36f), new Vector2(500f, 60f));

            levelText = NewText(hudRt, "LEVEL 1", 50, TextAnchor.UpperCenter, new Color(1f, 0.92f, 0.5f), tc, new Vector2(0f, -22f), new Vector2(500f, 60f));

            NewText(hudRt, "REKOR", 26, TextAnchor.UpperRight, new Color(0.7f, 0.85f, 1f), tr, new Vector2(-190f, -10f), new Vector2(300f, 36f));
            highText = NewText(hudRt, "0", 54, TextAnchor.UpperRight, new Color(1f, 0.85f, 0.4f), tr, new Vector2(-190f, -36f), new Vector2(500f, 60f));

            Button pauseBtn = NewButton(hudRt, "II", new Vector2(-70f, -48f), new Vector2(80f, 70f), AccentGray,
                                        () => { if (game != null) game.PauseGame(); });
            RectTransform pr = (RectTransform)pauseBtn.transform;
            pr.anchorMin = pr.anchorMax = pr.pivot = tr;
            pr.anchoredPosition = new Vector2(-60f, -48f);

            Vector2 br2 = new Vector2(1f, 0f);
            NewText(hudRt, "PELURU", 26, TextAnchor.LowerRight, new Color(0.7f, 0.85f, 1f), br2, new Vector2(-50f, 110f), new Vector2(300f, 36f));
            ammoText = NewText(hudRt, "0", 80, TextAnchor.LowerRight, Color.white, br2, new Vector2(-50f, 30f), new Vector2(300f, 90f));

            nextLabel = NewText(hudRt, "BERIKUTNYA", 26, TextAnchor.UpperCenter, new Color(0.7f, 0.85f, 1f),
                                Vector2.zero, new Vector2(300f, 200f), new Vector2(300f, 36f));

            controlsText = NewText(hudRt, "Mouse: bidik   |   Klik Kiri: tembak   |   Klik Kanan / Spasi: tukar warna   |   ESC: jeda",
                                   22, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.6f),
                                   new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1400f, 30f));

            gainText = NewText(hudRt, "", 64, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.5f),
                               new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(900f, 140f));
        }

        void BuildMainMenu()
        {
            mainMenu = NewPanel("MainMenu", new Color(0.03f, 0.02f, 0.12f, 0.45f));
            Transform t = mainMenu.transform;
            Vector2 c = new Vector2(0.5f, 0.5f);

            menuTitle = NewText(t, "BUBBLE SHOOTER 3D", 120, TextAnchor.MiddleCenter, Color.white, c, new Vector2(0f, 250f), new Vector2(1700f, 170f));
            NewText(t, "Tembak dan cocokkan 3 bola atau lebih dengan warna sama!", 36, TextAnchor.MiddleCenter, new Color(0.85f, 0.92f, 1f), c, new Vector2(0f, 150f), new Vector2(1500f, 50f));

            menuHighText = NewText(t, "REKOR: 0", 44, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f), c, new Vector2(0f, 60f), new Vector2(900f, 60f));

            NewButton(t, "MAIN", new Vector2(0f, -60f), new Vector2(460f, 100f), AccentGreen, () => game.StartGame());
#if !UNITY_WEBGL
            NewButton(t, "KELUAR", new Vector2(0f, -190f), new Vector2(460f, 100f), AccentRed, () => game.QuitGame());
#endif
            NewText(t, "Mouse: bidik   |   Klik Kiri: tembak   |   Klik Kanan / Spasi: tukar warna   |   ESC: jeda",
                    24, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.65f), c, new Vector2(0f, -330f), new Vector2(1500f, 40f));
        }

        void BuildPause()
        {
            pausePanel = NewPanel("PausePanel", PanelDim);
            Transform t = pausePanel.transform;
            Vector2 c = new Vector2(0.5f, 0.5f);
            NewText(t, "JEDA", 100, TextAnchor.MiddleCenter, Color.white, c, new Vector2(0f, 270f), new Vector2(900f, 130f));
            NewButton(t, "LANJUTKAN", new Vector2(0f, 120f), new Vector2(520f, 90f), AccentGreen, () => game.ResumeGame());
            NewButton(t, "ULANGI LEVEL", new Vector2(0f, 10f), new Vector2(520f, 90f), Accent, () => game.RestartGame());
            NewButton(t, "SUARA: ON", new Vector2(0f, -100f), new Vector2(520f, 90f), AccentGray,
                      () => { if (audioMgr != null) { audioMgr.ToggleMute(); UpdateMuteLabel(); } }, out muteLabel);
            NewButton(t, "MENU UTAMA", new Vector2(0f, -210f), new Vector2(520f, 90f), AccentRed, () => game.GoToMainMenu());
        }

        void BuildGameOver()
        {
            gameOverPanel = NewPanel("GameOverPanel", new Color(0.18f, 0.02f, 0.05f, 0.78f));
            Transform t = gameOverPanel.transform;
            Vector2 c = new Vector2(0.5f, 0.5f);
            goTitle = NewText(t, "GAME OVER", 120, TextAnchor.MiddleCenter, new Color(1f, 0.45f, 0.45f), c, new Vector2(0f, 240f), new Vector2(1300f, 160f));
            goScoreText = NewText(t, "SKOR: 0", 60, TextAnchor.MiddleCenter, Color.white, c, new Vector2(0f, 110f), new Vector2(1000f, 80f));
            goHighText = NewText(t, "REKOR: 0", 44, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f), c, new Vector2(0f, 40f), new Vector2(1000f, 60f));
            NewButton(t, "COBA LAGI", new Vector2(0f, -80f), new Vector2(520f, 95f), AccentGreen, () => game.RestartGame());
            NewButton(t, "MENU UTAMA", new Vector2(0f, -195f), new Vector2(520f, 95f), AccentGray, () => game.GoToMainMenu());
        }

        void BuildLevelComplete()
        {
            levelCompletePanel = NewPanel("LevelCompletePanel", new Color(0.02f, 0.12f, 0.10f, 0.78f));
            Transform t = levelCompletePanel.transform;
            Vector2 c = new Vector2(0.5f, 0.5f);
            lcTitle = NewText(t, "LEVEL SELESAI!", 110, TextAnchor.MiddleCenter, new Color(0.5f, 1f, 0.65f), c, new Vector2(0f, 240f), new Vector2(1500f, 150f));
            lcScoreText = NewText(t, "SKOR: 0", 60, TextAnchor.MiddleCenter, Color.white, c, new Vector2(0f, 110f), new Vector2(1000f, 80f));
            lcBonusText = NewText(t, "Bonus peluru: 0", 42, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.5f), c, new Vector2(0f, 40f), new Vector2(1000f, 60f));
            NewButton(t, "LEVEL BERIKUTNYA", new Vector2(0f, -80f), new Vector2(620f, 95f), AccentGreen, () => game.NextLevel());
            NewButton(t, "MENU UTAMA", new Vector2(0f, -195f), new Vector2(620f, 95f), AccentGray, () => game.GoToMainMenu());
        }

        void BuildFlash()
        {
            flash = NewImage("Flash", root, new Color(1f, 1f, 1f, 0f), false);
            Stretch(flash.rectTransform);
        }

        void HideEverything()
        {
            hud.SetActive(false);
            mainMenu.SetActive(false);
            pausePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            levelCompletePanel.SetActive(false);
        }

        // ------------------------------------------------------------ Tampilan layar (dipanggil GameManager)

        public void ShowMainMenu(int highScore)
        {
            HideEverything();
            menuHighText.text = "REKOR: " + highScore;
            mainMenu.SetActive(true);
            StartCoroutine(PulseRoutine(menuTitle, mainMenu));
        }

        public void ShowHud()
        {
            HideEverything();
            hud.SetActive(true);
        }

        public void ShowPause(bool show)
        {
            pausePanel.SetActive(show);
            if (show) UpdateMuteLabel();
        }

        public void ShowGameOver(int scoreValue, int highScore)
        {
            goScoreText.text = "SKOR: " + scoreValue;
            goHighText.text = scoreValue >= highScore && scoreValue > 0 ? "REKOR BARU!  " + highScore : "REKOR: " + highScore;
            gameOverPanel.SetActive(true);
            StartCoroutine(PulseRoutine(goTitle, gameOverPanel));
        }

        public void ShowLevelComplete(int level, int scoreValue, int bonus)
        {
            lcTitle.text = "LEVEL " + level + " SELESAI!";
            lcScoreText.text = "SKOR: " + scoreValue;
            lcBonusText.text = "Bonus sisa peluru: +" + bonus;
            levelCompletePanel.SetActive(true);
            StartCoroutine(PulseRoutine(lcTitle, levelCompletePanel));
        }

        public void HideEndPanels()
        {
            gameOverPanel.SetActive(false);
            levelCompletePanel.SetActive(false);
            pausePanel.SetActive(false);
        }

        public void SetScore(int scoreValue, int highScore)
        {
            if (scoreText != null) scoreText.text = scoreValue.ToString();
            if (highText != null) highText.text = highScore.ToString();
        }

        public void SetAmmo(int ammo)
        {
            if (ammoText == null) return;
            ammoText.text = ammo.ToString();
            ammoText.color = ammo <= 5 ? new Color(1f, 0.45f, 0.4f) : Color.white;
        }

        public void SetLevel(int level)
        {
            if (levelText != null) levelText.text = "LEVEL " + level;
        }

        public void SetNextVisible(bool visible)
        {
            if (nextLabel != null) nextLabel.gameObject.SetActive(visible);
        }

        /// <summary>Menaruh label "BERIKUTNYA" tepat di bawah bola berikutnya (posisi dunia 3D -> layar).</summary>
        public void PositionNextLabel(Camera cam, Vector3 worldPos)
        {
            if (cam == null || nextLabel == null) return;
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            float s = canvas.scaleFactor;
            RectTransform rt = nextLabel.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(sp.x / s, sp.y / s - 50f);
        }

        void UpdateMuteLabel()
        {
            if (muteLabel != null && audioMgr != null)
                muteLabel.text = audioMgr.IsMuted ? "SUARA: OFF" : "SUARA: ON";
        }

        // ------------------------------------------------------------ Animasi UI (waktu tak terpengaruh pause)

        public void ShowGain(int points, int popped, int dropped)
        {
            string text = "+" + points;
            if (popped >= 4) text += "\nKOMBO " + popped + " BOLA!";
            else if (dropped > 0) text += "\nJATUH " + dropped + " BOLA!";
            if (gainRoutine != null) StopCoroutine(gainRoutine);
            gainRoutine = StartCoroutine(GainRoutine(text));
        }

        IEnumerator GainRoutine(string text)
        {
            gainText.text = text;
            RectTransform rt = gainText.rectTransform;
            Vector2 start = new Vector2(0f, -190f);
            const float dur = 1.1f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = t / dur;
                rt.anchoredPosition = start + new Vector2(0f, 50f * k);
                float punch = 1f + 0.35f * Mathf.Exp(-k * 12f);
                rt.localScale = Vector3.one * punch;
                Color col = gainText.color;
                col.a = k < 0.65f ? 1f : Mathf.Clamp01(1f - (k - 0.65f) / 0.35f);
                gainText.color = col;
                yield return null;
            }
            gainText.text = "";
            gainRoutine = null;
        }

        public void Flash(Color color, float duration)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine(color, duration));
        }

        IEnumerator FlashRoutine(Color color, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                Color c = color;
                c.a = color.a * (1f - Mathf.Clamp01(t / duration));
                flash.color = c;
                yield return null;
            }
            flash.color = new Color(1f, 1f, 1f, 0f);
            flashRoutine = null;
        }

        IEnumerator PulseRoutine(Text label, GameObject owner)
        {
            while (label != null && owner.activeInHierarchy)
            {
                float s = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f);
                label.rectTransform.localScale = Vector3.one * s;
                yield return null;
            }
        }
    }
}
