using System;
using System.Collections.Generic;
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
    ///   가운데: 승리/패배/회복소 안내 창, 보상 카드 선택 창
    /// </summary>
    public class BattleHud : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.12f, 0.95f);
        private static readonly Color ButtonColor = new Color(0.22f, 0.4f, 0.75f);
        private static readonly Color ButtonDisabledColor = new Color(0.3f, 0.3f, 0.33f);

        private Font font;
        private Text statusText;
        private Text hintText;
        private Text bannerText;
        private Coroutine bannerRoutine;
        private Button endTurnButton;
        private Button undoButton;
        private GameObject panelRoot;
        private Text panelTitle;
        private Text panelBody;
        private Button panelButton;
        private Text panelButtonLabel;
        private Action panelAction;
        private Text undoNote;
        private GameObject cardPanelRoot;
        private Text cardPanelTitle;
        private RectTransform cardRow;
        private Button newRunButton;
        private GameObject confirmRoot;
        private Text confirmBody;
        private Action confirmAction;

        /// <summary>카드 선택 창에 보여줄 카드 한 장.</summary>
        public struct CardInfo
        {
            public string Name;
            public string Rarity;
            public Color RarityColor;
            public string Benefits;
            public string Costs;   // 비어 있으면 안전 카드
        }

        private static readonly Color BenefitColor = new Color(0.55f, 1f, 0.6f);
        private static readonly Color CostColor = new Color(1f, 0.5f, 0.45f);

        public event Action EndTurnClicked;
        public event Action UndoClicked;

        /// <summary>오른쪽 위 '새로 시작'을 누르고 확인 창에서 '예'를 골랐을 때.</summary>
        public event Action NewRunConfirmed;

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

        public bool IsPanelOpen => panelRoot.activeSelf || cardPanelRoot.activeSelf || confirmRoot.activeSelf;

        /// <summary>확인 창이 떠 있는지. 떠 있는 동안 전투 단축키를 막는 데 쓴다.</summary>
        public bool IsConfirmOpen => confirmRoot.activeSelf;

        public void SetNewRunButtonVisible(bool visible) => newRunButton.gameObject.SetActive(visible);

        /// <summary>되돌리기 버튼 위 작은 안내 (왜 되돌릴 수 없는지 등). 빈 문자열이면 숨김.</summary>
        public void SetUndoNote(string text)
        {
            undoNote.text = text;
        }

        /// <summary>보상 카드 선택 창. 카드를 고를 때까지 닫히지 않는다.</summary>
        public void ShowCardChoice(string title, IReadOnlyList<CardInfo> cards, Action<int> onPick)
        {
            HidePanel();
            cardPanelTitle.text = title;

            for (int i = cardRow.childCount - 1; i >= 0; i--)
                Destroy(cardRow.GetChild(i).gameObject);

            const float cardWidth = 440f;
            const float spacing = 40f;
            float totalWidth = cards.Count * cardWidth + (cards.Count - 1) * spacing;

            for (int i = 0; i < cards.Count; i++)
            {
                int index = i;
                float x = -totalWidth / 2f + cardWidth / 2f + i * (cardWidth + spacing);
                BuildCard(cards[i], x, cardWidth, () =>
                {
                    cardPanelRoot.SetActive(false);
                    onPick?.Invoke(index);
                });
            }

            cardPanelRoot.SetActive(true);
        }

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

            undoNote = CreateText(root, "UndoNote", 20, TextAnchor.LowerRight);
            undoNote.color = new Color(1f, 0.85f, 0.5f);
            Place(undoNote.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 120), new Vector2(700, 60));

            newRunButton = CreateButton(root, "새로 시작", out _);
            Place((RectTransform)newRunButton.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -25), new Vector2(200, 60));
            newRunButton.GetComponent<Image>().color = new Color(0.45f, 0.2f, 0.2f);
            newRunButton.onClick.AddListener(() =>
                ShowConfirm("지금 판을 버리고 처음부터 다시 시작할까요?\n저장된 진행도 지워집니다.", () => NewRunConfirmed?.Invoke()));

            BuildPanel(root);
            BuildCardPanel(root);
            bannerText = CreateText(root, "Banner", 64, TextAnchor.MiddleCenter);
            Place(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1200, 120));
            bannerText.fontStyle = FontStyle.Bold;
            bannerText.raycastTarget = false;
            bannerText.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
            bannerText.gameObject.SetActive(false);

            BuildConfirm(root); // 다른 창보다 위에 그려지도록 마지막에 만든다
        }

        /// <summary>화면 가운데에 잠깐 떴다 사라지는 큰 글씨 (턴 시작 알림 등). 클릭을 막지 않는다.</summary>
        public void ShowBanner(string text, Color color)
        {
            if (bannerRoutine != null)
                StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(BannerRoutine(text, color));
        }

        private System.Collections.IEnumerator BannerRoutine(string text, Color color)
        {
            bannerText.text = text;
            bannerText.gameObject.SetActive(true);
            const float fadeIn = 0.15f, hold = 0.6f, fadeOut = 0.35f;
            for (float t = 0f; t < fadeIn + hold + fadeOut; t += Time.deltaTime)
            {
                float alpha = t < fadeIn ? t / fadeIn : t < fadeIn + hold ? 1f : 1f - (t - fadeIn - hold) / fadeOut;
                float scale = t < fadeIn ? Mathf.Lerp(1.3f, 1f, t / fadeIn) : 1f;
                bannerText.color = new Color(color.r, color.g, color.b, alpha);
                bannerText.rectTransform.localScale = Vector3.one * scale;
                yield return null;
            }
            bannerText.gameObject.SetActive(false);
            bannerRoutine = null;
        }

        /// <summary>예/아니오 확인 창. 다른 창 위에 뜨고, 아니오를 누르면 아래 창은 그대로 남는다.</summary>
        private void ShowConfirm(string body, Action onYes)
        {
            confirmBody.text = body;
            confirmAction = onYes;
            confirmRoot.SetActive(true);
        }

        private void BuildConfirm(RectTransform root)
        {
            confirmRoot = new GameObject("Confirm", typeof(RectTransform), typeof(Image));
            var blocker = (RectTransform)confirmRoot.transform;
            blocker.SetParent(root, false);
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = Vector2.zero;
            blocker.offsetMax = Vector2.zero;
            confirmRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            var boxRect = (RectTransform)box.transform;
            boxRect.SetParent(blocker, false);
            Place(boxRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 320));
            box.GetComponent<Image>().color = PanelColor;

            confirmBody = CreateText(boxRect, "Body", 28, TextAnchor.MiddleCenter);
            Place(confirmBody.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(640, 160));

            Button yes = CreateButton(boxRect, "예, 새로 시작", out _);
            Place((RectTransform)yes.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 30), new Vector2(260, 70));
            yes.GetComponent<Image>().color = new Color(0.6f, 0.25f, 0.25f);
            yes.onClick.AddListener(() =>
            {
                Action action = confirmAction;
                confirmAction = null;
                confirmRoot.SetActive(false);
                action?.Invoke();
            });

            Button no = CreateButton(boxRect, "아니오", out _);
            Place((RectTransform)no.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(150, 30), new Vector2(260, 70));
            no.onClick.AddListener(() =>
            {
                confirmAction = null;
                confirmRoot.SetActive(false);
            });

            confirmRoot.SetActive(false);
        }

        private void BuildCardPanel(RectTransform root)
        {
            cardPanelRoot = new GameObject("CardPanel", typeof(RectTransform), typeof(Image));
            var blocker = (RectTransform)cardPanelRoot.transform;
            blocker.SetParent(root, false);
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = Vector2.zero;
            blocker.offsetMax = Vector2.zero;
            cardPanelRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

            cardPanelTitle = CreateText(blocker, "Title", 46, TextAnchor.UpperCenter);
            Place(cardPanelTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(1600, 140));

            var row = new GameObject("Cards", typeof(RectTransform));
            cardRow = (RectTransform)row.transform;
            cardRow.SetParent(blocker, false);
            Place(cardRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1600, 600));

            cardPanelRoot.SetActive(false);
        }

        private void BuildCard(CardInfo info, float x, float width, Action onPick)
        {
            var box = new GameObject(info.Name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)box.transform;
            rect.SetParent(cardRow, false);
            Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(width, 600));
            box.GetComponent<Image>().color = PanelColor;

            Text nameText = CreateText(rect, "Name", 36, TextAnchor.UpperCenter);
            nameText.text = info.Name;
            Place(nameText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -25), new Vector2(width - 40, 50));

            Text rarityText = CreateText(rect, "Rarity", 24, TextAnchor.UpperCenter);
            rarityText.text = info.Rarity;
            rarityText.color = info.RarityColor;
            Place(rarityText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(width - 40, 36));

            Text benefitText = CreateText(rect, "Benefits", 26, TextAnchor.UpperLeft);
            benefitText.text = "이득\n" + info.Benefits;
            benefitText.color = BenefitColor;
            Place(benefitText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(width - 60, 170));

            Text costText = CreateText(rect, "Costs", 26, TextAnchor.UpperLeft);
            bool safe = string.IsNullOrEmpty(info.Costs);
            costText.text = safe ? "대가 없음 (안전)" : "대가\n" + info.Costs;
            costText.color = safe ? new Color(0.75f, 0.75f, 0.75f) : CostColor;
            Place(costText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(width - 60, 170));

            Button pick = CreateButton(rect, "선택", out _);
            Place((RectTransform)pick.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 25), new Vector2(240, 70));
            pick.onClick.AddListener(() => onPick());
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
