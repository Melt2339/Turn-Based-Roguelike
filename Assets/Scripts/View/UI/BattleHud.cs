using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TBR.View.UI
{
    /// <summary>
    /// 전투 화면 UI (uGUI). 지금은 코드로 생성하는 임시 UI이며, 7단계에서 디자인을 입힌 프리팹으로 교체한다.
    ///   왼쪽 위: 진행 상황 (전투 몇 번째, 턴, 파티 체력)
    ///   오른쪽 아래: 되돌리기, 턴 종료 버튼
    ///   가운데: 승리/패배/회복소 안내 창
    /// </summary>
    public class BattleHud : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.12f, 0.95f);
        private static readonly Color ButtonColor = new Color(0.22f, 0.4f, 0.75f);
        private static readonly Color ButtonDisabledColor = new Color(0.3f, 0.3f, 0.33f);

        private Font font;
        private Text statusText;
        private Text hintText;
        private Button endTurnButton;
        private Button undoButton;
        private GameObject panelRoot;
        private Text panelTitle;
        private Text panelBody;
        private Button panelButton;
        private Text panelButtonLabel;
        private Action panelAction;

        public event Action EndTurnClicked;
        public event Action UndoClicked;

        public static BattleHud Create()
        {
            EnsureEventSystem();

            var canvasObject = new GameObject("Battle HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var hud = canvasObject.AddComponent<BattleHud>();
            hud.Build();
            return hud;
        }

        // ---------- 외부에서 쓰는 기능 ----------

        public void SetStatus(string text) => statusText.text = text;

        public void SetHint(string text) => hintText.text = text;

        public void SetBattleButtonsVisible(bool visible)
        {
            endTurnButton.gameObject.SetActive(visible);
            undoButton.gameObject.SetActive(visible);
        }

        public void SetButtonStates(bool canEndTurn, bool canUndo)
        {
            SetInteractable(endTurnButton, canEndTurn);
            SetInteractable(undoButton, canUndo);
        }

        /// <summary>가운데 안내 창을 띄운다. 창이 떠 있는 동안 뒤쪽은 클릭되지 않는다.</summary>
        public void ShowPanel(string title, string body, string buttonLabel, Action onClick)
        {
            panelTitle.text = title;
            panelBody.text = body;
            panelButtonLabel.text = buttonLabel;
            panelAction = onClick;
            panelRoot.SetActive(true);
        }

        public void HidePanel()
        {
            panelRoot.SetActive(false);
            panelAction = null;
        }

        public bool IsPanelOpen => panelRoot.activeSelf;

        // ---------- 생성 ----------

        private void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = (RectTransform)transform;

            statusText = CreateText(root, "Status", 30, TextAnchor.UpperLeft);
            Place(statusText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -25), new Vector2(900, 260));

            hintText = CreateText(root, "Hint", 22, TextAnchor.LowerLeft);
            hintText.color = new Color(1f, 1f, 1f, 0.7f);
            Place(hintText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 25), new Vector2(1200, 80));

            endTurnButton = CreateButton(root, "턴 종료 (Space)", out _);
            Place((RectTransform)endTurnButton.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 30), new Vector2(260, 80));
            endTurnButton.onClick.AddListener(() => EndTurnClicked?.Invoke());

            undoButton = CreateButton(root, "되돌리기 (Z)", out _);
            Place((RectTransform)undoButton.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-310, 30), new Vector2(260, 80));
            undoButton.onClick.AddListener(() => UndoClicked?.Invoke());

            BuildPanel(root);
        }

        private void BuildPanel(RectTransform root)
        {
            // 화면 전체를 덮는 반투명 막: 창이 떠 있을 때 뒤쪽 클릭을 막는다
            panelRoot = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var blocker = (RectTransform)panelRoot.transform;
            blocker.SetParent(root, false);
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = Vector2.zero;
            blocker.offsetMax = Vector2.zero;
            panelRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            var boxRect = (RectTransform)box.transform;
            boxRect.SetParent(blocker, false);
            Place(boxRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 460));
            box.GetComponent<Image>().color = PanelColor;

            panelTitle = CreateText(boxRect, "Title", 46, TextAnchor.UpperCenter);
            Place(panelTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -35), new Vector2(700, 70));

            panelBody = CreateText(boxRect, "Body", 28, TextAnchor.MiddleCenter);
            Place(panelBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(680, 220));

            panelButton = CreateButton(boxRect, "확인", out panelButtonLabel);
            Place((RectTransform)panelButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 35), new Vector2(300, 80));
            panelButton.onClick.AddListener(() =>
            {
                Action action = panelAction;
                HidePanel();
                action?.Invoke();
            });

            panelRoot.SetActive(false);
        }

        private Text CreateText(RectTransform parent, string objectName, int size, TextAnchor anchor)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(RectTransform parent, string label, out Text labelText)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonColor;

            labelText = CreateText((RectTransform)go.transform, "Label", 26, TextAnchor.MiddleCenter);
            var labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            labelText.text = label;

            return go.GetComponent<Button>();
        }

        private static void SetInteractable(Button button, bool value)
        {
            if (button.interactable == value) return;
            button.interactable = value;
            button.GetComponent<Image>().color = value ? ButtonColor : ButtonDisabledColor;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>버튼 클릭에는 EventSystem이 필요하다. Input System 패키지를 쓰므로 그에 맞는 입력 모듈을 붙인다.</summary>
        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
                return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
