using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Football3D.Core;
using Football3D.Gameplay;

namespace Football3D.UI
{
    public class FootballUI : MonoBehaviour
    {
        private GameObject _readyPanel;
        private GameObject _hudPanel;
        private GameObject _endPanel;

        private Text _homeScoreText;
        private Text _awayScoreText;
        private Text _timerText;
        private Text _goalBannerText;
        private Text _countdownText;
        private Text _endTitleText;
        private Text _endScoreText;
        private Image _staminaFill;
        private Image _powerFill;

        private Font _uiFont;
        private HumanPlayerInput _humanInput;
        private float _goalBannerTimer;
        private float _countdownTimer;

        public void Initialize(HumanPlayerInput humanInput)
        {
            _humanInput = humanInput;
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null)
                _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 32);

            EnsureEventSystem();
            BuildCanvas();

            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                OnStateChanged(GameLoop.Instance.State);
            }
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            _homeScoreText.text = GameLoop.Instance.HomeScore.ToString();
            _awayScoreText.text = GameLoop.Instance.AwayScore.ToString();

            int secs = Mathf.CeilToInt(Mathf.Max(0f, GameLoop.Instance.TimeRemaining));
            _timerText.text = $"{secs / 60:00}:{secs % 60:00}";

            if (_humanInput != null && _humanInput.ActivePlayer != null)
            {
                _staminaFill.fillAmount = _humanInput.ActivePlayer.Stamina;
                _powerFill.fillAmount = _humanInput.ShotCharge;
            }

            if (_goalBannerTimer > 0f)
            {
                _goalBannerTimer -= Time.deltaTime;
                if (_goalBannerTimer <= 0f)
                    _goalBannerText.gameObject.SetActive(false);
            }

            if (_countdownTimer > 0f)
            {
                _countdownTimer -= Time.deltaTime;
                if (_countdownTimer <= 0f)
                    _countdownText.gameObject.SetActive(false);
            }
        }

        public void ShowGoalBanner(bool homeScored)
        {
            _goalBannerText.text = homeScored ? "GOAL! HOME SCORES!" : "GOAL! AWAY SCORES!";
            _goalBannerText.color = homeScored ? Palette.AccentGold : Palette.AwaySecondary;
            _goalBannerText.gameObject.SetActive(true);
            _goalBannerTimer = 0.8f;
        }

        public void ShowCountdown(string text, float duration = 0.95f)
        {
            _goalBannerText.gameObject.SetActive(false);
            _countdownText.text = text;
            _countdownText.gameObject.SetActive(true);
            _countdownTimer = duration;
        }

        private void OnStateChanged(GameLoop.RunState state)
        {
            _readyPanel.SetActive(state == GameLoop.RunState.Ready);
            _hudPanel.SetActive(state == GameLoop.RunState.Running);
            _endPanel.SetActive(state == GameLoop.RunState.Won || state == GameLoop.RunState.Lost);

            if (state == GameLoop.RunState.Won || state == GameLoop.RunState.Lost)
            {
                _goalBannerText.gameObject.SetActive(false);
                _countdownText.gameObject.SetActive(false);
                bool won = state == GameLoop.RunState.Won;
                _endTitleText.text = won ? "VICTORY! (FIRST TO 3)" : "DEFEAT! (AWAY REACHED 3)";
                _endTitleText.color = won ? Palette.AccentGold : Palette.AwaySecondary;
                _endScoreText.text = $"FINAL SCORE:  HOME {GameLoop.Instance.HomeScore}  -  {GameLoop.Instance.AwayScore} AWAY";
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("FootballCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            _hudPanel = CreatePanel("HUD", canvasGo.transform, Vector2.zero, Vector2.one, Color.clear);

            var board = CreatePanel("Scoreboard", _hudPanel.transform, new Vector2(0.28f, 0.88f), new Vector2(0.72f, 0.98f), Palette.HudPanel);
            var homeTag = CreatePanel("HomeTag", board.transform, new Vector2(0f, 0f), new Vector2(0.24f, 1f), Palette.HomePrimary);
            CreateText("HomeLbl", homeTag.transform, "HOME", 26, Palette.LineWhite, Vector2.zero, Vector2.one);

            var homeScoreBox = CreatePanel("HomeScoreBox", board.transform, new Vector2(0.24f, 0f), new Vector2(0.38f, 1f), new Color(0.10f, 0.14f, 0.22f, 0.95f));
            _homeScoreText = CreateText("HomeScore", homeScoreBox.transform, "0", 44, Palette.LineWhite, Vector2.zero, Vector2.one);

            CreateText("TargetLbl", board.transform, $"FIRST TO {GameLoop.WinScoreTarget}", 14, Palette.HomeSecondary, new Vector2(0.38f, 0.62f), new Vector2(0.62f, 0.96f));
            _timerText = CreateText("TimerText", board.transform, "01:30", 28, Palette.AccentGold, new Vector2(0.38f, 0.04f), new Vector2(0.62f, 0.62f));

            var awayScoreBox = CreatePanel("AwayScoreBox", board.transform, new Vector2(0.62f, 0f), new Vector2(0.76f, 1f), new Color(0.10f, 0.14f, 0.22f, 0.95f));
            _awayScoreText = CreateText("AwayScore", awayScoreBox.transform, "0", 44, Palette.LineWhite, Vector2.zero, Vector2.one);

            var awayTag = CreatePanel("AwayTag", board.transform, new Vector2(0.76f, 0f), new Vector2(1f, 1f), Palette.AwayPrimary);
            CreateText("AwayLbl", awayTag.transform, "AWAY", 26, Palette.LineWhite, Vector2.zero, Vector2.one);

            _goalBannerText = CreateText("GoalBanner", _hudPanel.transform, "GOAL!", 68, Palette.AccentGold, new Vector2(0.15f, 0.45f), new Vector2(0.85f, 0.65f));
            _goalBannerText.gameObject.SetActive(false);

            _countdownText = CreateText("CountdownText", _hudPanel.transform, "3", 120, Palette.AccentGold, new Vector2(0.25f, 0.36f), new Vector2(0.75f, 0.68f));
            _countdownText.gameObject.SetActive(false);

            var bars = CreatePanel("Bars", _hudPanel.transform, new Vector2(0.03f, 0.04f), new Vector2(0.24f, 0.14f), Palette.HudPanel);
            CreateText("StaminaLbl", bars.transform, "STAMINA (Shift)", 16, Palette.LineWhite, new Vector2(0.05f, 0.55f), new Vector2(0.95f, 0.95f), TextAnchor.MiddleLeft);
            _staminaFill = CreateBar("StaminaBar", bars.transform, new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.64f), Palette.StaminaGreen);
            CreateText("PowerLbl", bars.transform, "SHOT POWER (Space)", 16, Palette.LineWhite, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.48f), TextAnchor.MiddleLeft);
            _powerFill = CreateBar("PowerBar", bars.transform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.22f), Palette.PowerRed);

            CreateText("ControlsHint", _hudPanel.transform, "Move: WASD/Arrows | Pass: K/E | Shoot: Space/J | Switch: Tab/Q", 18, Palette.HomeSecondary, new Vector2(0.28f, 0.02f), new Vector2(0.97f, 0.07f), TextAnchor.MiddleRight);

            _readyPanel = CreatePanel("ReadyPanel", canvasGo.transform, Vector2.zero, Vector2.one, new Color(0.04f, 0.06f, 0.10f, 0.78f));
            CreateText("Title", _readyPanel.transform, "STADIUM STRIKERS 3v3", 64, Palette.AccentGold, new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.78f));
            CreateText("Sub", _readyPanel.transform, "First to 3 Goals Wins  |  WASD: Move  |  Shift: Sprint  |  Space/J: Shoot  |  K/E: Pass  |  Tab/Q: Switch", 22, Palette.LineWhite, new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.56f));
            CreateButton("PlayBtn", _readyPanel.transform, "KICK OFF", new Vector2(0.40f, 0.26f), new Vector2(0.60f, 0.37f), Palette.HomePrimary, () => GameLoop.Instance?.StartMatch());

            _endPanel = CreatePanel("EndPanel", canvasGo.transform, Vector2.zero, Vector2.one, new Color(0.04f, 0.06f, 0.10f, 0.84f));
            _endTitleText = CreateText("EndTitle", _endPanel.transform, "VICTORY!", 60, Palette.AccentGold, new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.78f));
            _endScoreText = CreateText("EndScore", _endPanel.transform, "FINAL SCORE: 0 - 0", 34, Palette.LineWhite, new Vector2(0.1f, 0.44f), new Vector2(0.9f, 0.56f));
            CreateButton("RestartBtn", _endPanel.transform, "PLAY AGAIN", new Vector2(0.40f, 0.26f), new Vector2(0.60f, 0.37f), Palette.HomePrimary, () => GameLoop.Instance?.RestartMatch());
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            return go;
        }

        private Text CreateText(string name, Transform parent, string text, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = text;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = FontStyle.Bold;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static Image CreateBar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color fillColor)
        {
            var bg = CreatePanel(name + "_BG", parent, anchorMin, anchorMax, new Color(0.15f, 0.18f, 0.24f, 0.9f));
            var fillGo = new GameObject(name + "_Fill");
            fillGo.transform.SetParent(bg.transform, false);
            var rt = fillGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = fillGo.AddComponent<Image>();
            img.color = fillColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            return img;
        }

        private void CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreatePanel(name, parent, anchorMin, anchorMax, bgColor);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText("Label", go.transform, label, 28, Palette.LineWhite, Vector2.zero, Vector2.one);
        }
    }
}
