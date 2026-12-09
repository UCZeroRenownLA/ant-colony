using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && ANTS_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace AntColony.UI
{
    /// <summary>
    /// Placeholder HUD built in code with uGUI so the project runs without prefabs.
    /// Phase 5 replaces it with designed screens (Colony Dial, Colony Pulse, Field Notes).
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public const float TopBarHeight = 70f;
        public const float BottomBarHeight = 110f;

        static readonly Color Wood = new Color32(58, 39, 23, 240);
        static readonly Color Soil = new Color32(36, 24, 15, 235);
        static readonly Color Ink = new Color32(243, 230, 210, 255);
        static readonly Color Dim = new Color32(196, 172, 140, 255);
        static readonly Color GoldColor = new Color32(255, 200, 61, 255);

        Font _font;
        Canvas _canvas;

        /// <summary>Screen pixels per HUD unit, for fitting the camera between the bars.</summary>
        public float PixelScale => _canvas != null ? _canvas.scaleFactor : 1f;
        Text _stats, _log, _endTitle, _endBody, _dialLabel;
        Button _marchButton, _pauseButton, _speedButton, _scentButton;
        Text _marchLabel, _pauseLabel, _speedLabel, _scentLabel;
        Slider _dial;
        GameObject _startPanel, _endPanel;
        readonly List<string> _logLines = new List<string>();

        public event Action StartPressed, NewGamePressed, RallyPressed, MarchPressed, PausePressed, SpeedPressed, ScentPressed;

        /// <summary>Soldier share chosen on the colony dial (0..1).</summary>
        public float SoldierShare => _dial != null ? _dial.value : 0.25f;

        public void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();

            var canvasGo = new GameObject("HUD Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            _canvas = canvas;
            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = (RectTransform)canvasGo.transform;

            // Top bar: title and colony stats.
            var top = Panel(root, "TopBar", Wood);
            Anchor(top, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -TopBarHeight), Vector2.zero);
            var title = Label(top, "Title", "Backyard Colony", 30, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            Anchor(title.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(16, 0), new Vector2(300, 0));
            _stats = Label(top, "Stats", "", 18, Ink, TextAnchor.MiddleRight);
            Anchor(_stats.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(300, 0), new Vector2(-16, 0));

            // Bottom bar: commands, colony dial, event log.
            var bottom = Panel(root, "BottomBar", Wood);
            Anchor(bottom, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, BottomBarHeight));

            var row = new GameObject("Commands", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(bottom, false);
            Anchor(row, new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -56), new Vector2(-12, -8));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            MakeButton(row, "Rally (R)", 120, () => RallyPressed?.Invoke(), out _);
            _marchButton = MakeButton(row, "March (F)", 190, () => MarchPressed?.Invoke(), out _marchLabel);
            BuildDial(row);
            _scentButton = MakeButton(row, "Scent: on (T)", 150, () => ScentPressed?.Invoke(), out _scentLabel);
            _speedButton = MakeButton(row, "Speed 1x", 110, () => SpeedPressed?.Invoke(), out _speedLabel);
            _pauseButton = MakeButton(row, "Pause (P)", 120, () => PausePressed?.Invoke(), out _pauseLabel);
            MakeButton(row, "New game", 120, () => NewGamePressed?.Invoke(), out _);

            _log = Label(bottom, "Log", "", 16, Dim, TextAnchor.UpperLeft);
            Anchor(_log.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 4), new Vector2(-16, 50));

            // Start card.
            _startPanel = Overlay(root, "StartCard", "Lift the rock. Run the nest.",
                "Your black colony lives in the bottom-left mound. The red colony across the lawn wants the same crumbs.\n\n" +
                "• Steer your Scout (gold ring) with WASD or the arrow keys, or hold the mouse on the yard.\n" +
                "• Walk onto food to grab it and bring it home. While carrying, you lay a scent trail your nestmates follow.\n" +
                "• R rallies nearby ants to follow you. F sends your soldiers to march on the red nest.\n" +
                "• Every 4 food hatches a new ant. Turn the colony dial toward workers or soldiers.\n" +
                "• Watch out for the spider. Gang up on it and it becomes a feast.\n\n" +
                "Win by wrecking the red nest. If your Scout dies, you take over another ant.",
                "Start the colony", () => StartPressed?.Invoke(), out _);

            _endPanel = Overlay(root, "EndCard", "", "", "Play again", () => NewGamePressed?.Invoke(), out var endTexts);
            _endTitle = endTexts[0];
            _endBody = endTexts[1];
            _endPanel.SetActive(false);
        }

        void BuildDial(RectTransform row)
        {
            var holder = Panel(row, "ColonyDial", Soil);
            var le = holder.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 300;
            _dialLabel = Label(holder, "Label", "", 15, Ink, TextAnchor.MiddleLeft);
            Anchor(_dialLabel.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(10, 0), new Vector2(160, 0));

            GameObject sliderGo = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderGo.transform.SetParent(holder, false);
            Anchor((RectTransform)sliderGo.transform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(170, -10), new Vector2(-12, 10));
            _dial = sliderGo.GetComponent<Slider>();
            _dial.minValue = 0;
            _dial.maxValue = 1;
            _dial.value = 0.25f;
            foreach (var img in sliderGo.GetComponentsInChildren<Image>())
            {
                if (img.gameObject.name == "Fill") img.color = GoldColor;
                else if (img.gameObject.name == "Handle") img.color = Ink;
                else img.color = new Color(0, 0, 0, 0.4f);
            }
            _dial.onValueChanged.AddListener(_ => RefreshDialLabel());
            RefreshDialLabel();
        }

        void RefreshDialLabel()
        {
            int pct = Mathf.RoundToInt(SoldierShare * 100);
            _dialLabel.text = $"Colony dial: {pct}% soldiers";
        }

        public void SetStats(string text) => _stats.text = text;

        public void SetMarch(float cooldown)
        {
            _marchButton.interactable = cooldown <= 0;
            _marchLabel.text = cooldown > 0 ? $"March again in {Mathf.CeilToInt(cooldown)}s" : "March (F)";
        }

        public void SetPaused(bool paused) => _pauseLabel.text = paused ? "Resume (P)" : "Pause (P)";
        public void SetSpeed(int speed) => _speedLabel.text = $"Speed {speed}x";
        public void SetScent(bool on) => _scentLabel.text = on ? "Scent: on (T)" : "Scent: off (T)";

        public void Log(string message)
        {
            _logLines.Insert(0, message);
            if (_logLines.Count > 2) _logLines.RemoveAt(_logLines.Count - 1);
            _log.text = string.Join("\n", _logLines);
        }

        public void ClearLog()
        {
            _logLines.Clear();
            _log.text = "";
        }

        public void ShowStart(bool show) => _startPanel.SetActive(show);

        public void ShowEnd(string title, string body)
        {
            _endTitle.text = title;
            _endBody.text = body;
            _endPanel.SetActive(true);
        }

        public void HideEnd() => _endPanel.SetActive(false);

        // ------------------------------------------------------------------ builders

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && ANTS_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        RectTransform Panel(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        Text Label(RectTransform parent, string name, string text, int size, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(RectTransform parent, string text, float width, Action onClick, out Text label)
        {
            var rt = Panel(parent, text, Soil);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            var b = rt.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            b.colors = colors;
            b.onClick.AddListener(() => onClick());
            label = Label(rt, "Label", text, 18, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(label.rectTransform);
            return b;
        }

        GameObject Overlay(RectTransform root, string name, string title, string body, string buttonText, Action onClick, out Text[] texts)
        {
            var shade = Panel(root, name, new Color32(26, 17, 10, 210));
            Stretch(shade);
            var card = Panel(shade, "Card", Soil);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(620, 460);

            var t = Label(card, "Title", title, 34, Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            Anchor(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -70), new Vector2(-24, -20));
            var b = Label(card, "Body", body, 17, Dim, TextAnchor.UpperLeft);
            Anchor(b.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(24, 80), new Vector2(-24, -80));

            var buttonRow = new GameObject("ButtonRow", typeof(RectTransform)).GetComponent<RectTransform>();
            buttonRow.SetParent(card, false);
            Anchor(buttonRow, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 20), new Vector2(244, 70));
            var btn = MakeButton(buttonRow, buttonText, 220, onClick, out var btnLabel);
            Stretch((RectTransform)btn.transform);
            btn.GetComponent<Image>().color = GoldColor;
            btnLabel.color = new Color32(42, 26, 8, 255);

            texts = new[] { t, b };
            return shade.gameObject;
        }

        static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static void Stretch(RectTransform rt) => Anchor(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }
}
