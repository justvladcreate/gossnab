using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace Gossnab
{
    public class UiActionButton : VisualElement
    {
        public Action OnClick;
        private int _lastInvokeFrame = -1;

        public void Invoke()
        {
            if (_lastInvokeFrame == Time.frameCount) return;
            _lastInvokeFrame = Time.frameCount;
            var action = OnClick;
            if (action != null) action();
        }
    }

    public class UIManager : MonoBehaviour
    {
        private GameManager _game;
        private UIDocument _document;
        private PanelSettings _panelSettings;
        private VisualElement _root;
        private VisualElement _hud;
        private VisualElement _overlays;

        private VisualElement _healthFill;
        private Label _healthText;
        private VisualElement _errorPips;
        private Label _hintLabel;
        private VisualElement _hintPanel;
        private float _hintHideAt;

        private VisualElement _orderCard;
        private Label _orderHeaderNumber;
        private Label _orderRack;
        private Label _orderInfo;
        private Label _orderTrait;
        private VisualElement _orderBox;
        private VisualElement _orderStickers;
        private VisualElement _tabHint;
        private Package _shownOrderPackage;

        private VisualElement _premiumCard;
        private Label _premiumNumber;
        private Label _premiumRack;
        private Label _premiumTime;
        private VisualElement _premiumStickers;
        private Package _shownPremiumPackage;

        private VisualElement _statsPanel;
        private Label _moneyLabel;
        private Label _deliveredLabel;
        private Label _timerLabel;
        private VisualElement _timerFill;
        private Label _timerCaption;
        private Label _pillsLabel;

        private VisualElement _promptPanel;
        private Label _promptLabel;
        private VisualElement _crosshairDot;
        private VisualElement _crosshairRing;

        private VisualElement _toastPanel;
        private Label _toastLabel;
        private float _toastHideAt;
        private Color _toastColor;

        private VisualElement _damageOverlay;
        private VisualElement _conditionOverlay;
        private float _damageFlash;

        private VisualElement _introOverlay;
        private bool _introOpen;
        private VisualElement _mainMenuOverlay;
        private bool _mainMenuOpen;
        private VisualElement _pauseOverlay;
        private bool _pauseOpen;
        private VisualElement _settingsOverlay;
        private bool _settingsOpen;
        private Label _musicValueLabel;
        private Label _sfxValueLabel;
        private VisualElement _musicFill;
        private VisualElement _sfxFill;
        private VisualElement _debugOverlay;
        private bool _debugOpen;
        private bool _fullscreen;
        private UiActionButton _fullscreenButton;
        private Label _fullscreenValueLabel;

        private VisualElement _eventOverlay;
        private Label _eventTitle;
        private Label _eventBody;
        private VisualElement _eventAccent;
        private Action _eventOnClose;
        private bool _eventOpen;

        private VisualElement _shopOverlay;
        private VisualElement _shopGrid;
        private Label _shopMoney;
        private Label _shopNotice;
        private bool _shopOpen;
        private int _uiInputFrame = -1;
        private int _journalOpenedFrame = -1;

        private VisualElement _journalOverlay;
        private VisualElement _journalBody;
        private bool _journalOpen;

        private VisualElement _endOverlay;
        private Label _endTitle;
        private Label _endBody;
        private Label _endStats;
        private VisualElement _endAccent;
        private bool _endOpen;

        private static readonly Color BgDark = new Color(0.035f, 0.055f, 0.075f, 0.96f);
        private static readonly Color BgPanel = new Color(0.06f, 0.085f, 0.115f, 0.95f);
        private static readonly Color BgPanelLight = new Color(0.09f, 0.12f, 0.16f, 0.96f);
        private static readonly Color Accent = new Color(0.0f, 0.36f, 1f);
        private static readonly Color AccentSoft = new Color(0.32f, 0.66f, 1f);
        private static readonly Color TextMain = new Color(0.92f, 0.95f, 0.98f);
        private static readonly Color TextDim = new Color(0.58f, 0.65f, 0.72f);
        private static readonly Color Danger = new Color(1f, 0.35f, 0.38f);
        private static readonly Color Success = new Color(0.35f, 0.94f, 0.58f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.25f);
        private static readonly Color Raspberry = new Color(0.95f, 0.08f, 0.35f);
        private static readonly Color Paper = new Color(0.91f, 0.87f, 0.76f, 1f);
        private static readonly Color PaperDark = new Color(0.83f, 0.77f, 0.63f, 1f);
        private static readonly Color PaperInk = new Color(0.13f, 0.12f, 0.09f);
        private static readonly Color PaperMuted = new Color(0.37f, 0.33f, 0.25f);
        private static readonly Color PaperLine = new Color(0.62f, 0.54f, 0.4f, 0.55f);
        private static readonly Color PaperRed = new Color(0.58f, 0.13f, 0.13f);

        public bool IsBlocking
        {
            get
            {
                return _mainMenuOpen || _introOpen || _pauseOpen || _settingsOpen || _eventOpen ||
                       _shopOpen || _journalOpen || _endOpen || _debugOpen;
            }
        }

        public bool IsShopOpen { get { return _shopOpen; } }
        public bool IsJournalOpen { get { return _journalOpen; } }
        public bool IsEventOpen { get { return _eventOpen; } }
        public bool ConsumedUiInputThisFrame { get { return _uiInputFrame == Time.frameCount; } }

        public void Build(GameManager game)
        {
            _game = game;

            _document = gameObject.AddComponent<UIDocument>();
            _panelSettings = Resources.Load<PanelSettings>("GossnabPanelSettings");
            if (_panelSettings == null)
            {
                _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                _panelSettings.name = "GossnabRuntimePanel";
                _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                _panelSettings.referenceResolution = new Vector2Int(1536, 864);
                _panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                _panelSettings.match = 0.5f;
                _panelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("GossnabTheme");
            }
            _document.panelSettings = _panelSettings;
            _document.sortingOrder = 100;

            _root = _document.rootVisualElement;
            _root.style.position = Position.Absolute;
            _root.style.left = 0;
            _root.style.top = 0;
            _root.style.right = 0;
            _root.style.bottom = 0;
            _root.pickingMode = PickingMode.Ignore;

            BuildHud();
            BuildOverlays();
            SetHudVisible(false);
            LoadDisplaySettings();

            if (EventSystem.current == null)
            {
                var eventSystemGo = new GameObject("UI_EVENT_SYSTEM");
                eventSystemGo.transform.SetParent(transform);
                eventSystemGo.AddComponent<EventSystem>();
                var inputModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();
            }
        }

        private void BuildHud()
        {
            _hud = new VisualElement();
            FullScreen(_hud);
            _hud.pickingMode = PickingMode.Ignore;
            _root.Add(_hud);

            BuildTopBar();
            BuildBottomHud();
            BuildCrosshairAndFlash();
        }

        private void BuildTopBar()
        {
            var top = new VisualElement();
            top.style.position = Position.Absolute;
            top.style.left = 20;
            top.style.right = 20;
            top.style.top = 18;
            top.style.flexDirection = FlexDirection.Row;
            top.style.alignItems = Align.FlexStart;
            top.style.justifyContent = Justify.SpaceBetween;
            top.pickingMode = PickingMode.Ignore;
            _hud.Add(top);

            // Health and mistakes.
            var left = new VisualElement();
            left.style.width = 336;
            left.pickingMode = PickingMode.Ignore;
            top.Add(left);

            var healthCard = Panel(new Color(0.03f, 0.05f, 0.07f, 0.9f), 10);
            healthCard.style.paddingLeft = 15;
            healthCard.style.paddingRight = 15;
            healthCard.style.paddingTop = 10;
            healthCard.style.paddingBottom = 10;
            healthCard.style.borderLeftWidth = 3;
            healthCard.style.borderLeftColor = Accent;
            left.Add(healthCard);

            var healthHeader = new VisualElement();
            healthHeader.style.flexDirection = FlexDirection.Row;
            healthHeader.style.justifyContent = Justify.SpaceBetween;
            healthHeader.style.marginBottom = 5;
            healthCard.Add(healthHeader);
            healthHeader.Add(Label("ЗДОРОВЬЕ", 11, TextDim, true));
            healthHeader.Add(Label("СМЕНА", 11, Raspberry, true));

            var healthBg = new VisualElement();
            healthBg.style.height = 34;
            healthBg.style.backgroundColor = new Color(0.12f, 0.16f, 0.2f);
            Radius(healthBg, 5);
            healthBg.style.overflow = Overflow.Hidden;
            healthBg.style.justifyContent = Justify.Center;
            healthCard.Add(healthBg);

            _healthFill = new VisualElement();
            _healthFill.style.position = Position.Absolute;
            _healthFill.style.left = 0;
            _healthFill.style.top = 0;
            _healthFill.style.bottom = 0;
            _healthFill.style.width = Length.Percent(100);
            _healthFill.style.backgroundColor = new Color(0.28f, 0.86f, 0.52f);
            healthBg.Add(_healthFill);

            _healthText = Label("100 / 100", 15, new Color(0.02f, 0.07f, 0.04f), true);
            _healthText.style.unityTextAlign = TextAnchor.MiddleCenter;
            _healthText.style.position = Position.Absolute;
            _healthText.style.left = 0;
            _healthText.style.right = 0;
            healthBg.Add(_healthText);

            var mistakeRow = new VisualElement();
            mistakeRow.style.flexDirection = FlexDirection.Row;
            mistakeRow.style.alignItems = Align.Center;
            mistakeRow.style.marginTop = 8;
            healthCard.Add(mistakeRow);
            mistakeRow.Add(Label("ОШИБКИ", 10, TextDim, true));
            _errorPips = new VisualElement();
            _errorPips.style.flexDirection = FlexDirection.Row;
            _errorPips.style.marginLeft = 10;
            mistakeRow.Add(_errorPips);
            for (int i = 0; i < 5; i++)
            {
                var pip = new VisualElement();
                pip.style.width = 28;
                pip.style.height = 9;
                pip.style.marginRight = 4;
                pip.style.backgroundColor = new Color(0.18f, 0.22f, 0.26f);
                Radius(pip, 3);
                _errorPips.Add(pip);
            }

            // Center objective.
            var center = new VisualElement();
            center.style.flexGrow = 1;
            center.style.alignItems = Align.Center;
            center.style.paddingLeft = 24;
            center.style.paddingRight = 24;
            center.pickingMode = PickingMode.Ignore;
            top.Add(center);

            _hintPanel = Panel(new Color(0.02f, 0.04f, 0.06f, 0.82f), 9);
            _hintPanel.style.maxWidth = 800;
            _hintPanel.style.paddingLeft = 18;
            _hintPanel.style.paddingRight = 18;
            _hintPanel.style.paddingTop = 10;
            _hintPanel.style.paddingBottom = 10;
            _hintPanel.style.borderBottomWidth = 2;
            _hintPanel.style.borderBottomColor = Accent;
            center.Add(_hintPanel);
            _hintLabel = Label("", 15, TextMain, false);
            _hintLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _hintLabel.style.whiteSpace = WhiteSpace.Normal;
            _hintPanel.Add(_hintLabel);

            // Order cards.
            var right = new VisualElement();
            right.style.width = 412;
            right.pickingMode = PickingMode.Ignore;
            top.Add(right);

            _orderCard = BuildOrderCard();
            _orderCard.style.display = DisplayStyle.None;
            right.Add(_orderCard);

            _premiumCard = BuildPremiumCard();
            _premiumCard.style.display = DisplayStyle.None;
            _premiumCard.style.marginTop = 8;
            right.Add(_premiumCard);
        }

        private VisualElement BuildOrderCard()
        {
            var card = Panel(BgDark, 12);
            card.style.paddingLeft = 14;
            card.style.paddingRight = 14;
            card.style.paddingTop = 12;
            card.style.paddingBottom = 10;
            card.style.borderTopWidth = 2;
            card.style.borderTopColor = Accent;

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            card.Add(header);
            header.Add(Label("КАРТОЧКА ТОВАРА", 10, AccentSoft, true));
            _orderHeaderNumber = Label("#0000", 17, TextMain, true);
            header.Add(_orderHeaderNumber);

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.marginTop = 8;
            card.Add(body);

            var illustrationWrap = new VisualElement();
            illustrationWrap.style.width = 118;
            illustrationWrap.style.marginRight = 12;
            body.Add(illustrationWrap);

            _orderBox = new VisualElement();
            _orderBox.style.width = 114;
            _orderBox.style.height = 83;
            _orderBox.style.backgroundColor = new Color(0.62f, 0.43f, 0.25f);
            _orderBox.style.borderTopWidth = 2;
            _orderBox.style.borderBottomWidth = 3;
            _orderBox.style.borderLeftWidth = 2;
            _orderBox.style.borderRightWidth = 2;
            _orderBox.style.borderTopColor = new Color(0.82f, 0.63f, 0.4f);
            _orderBox.style.borderBottomColor = new Color(0.36f, 0.22f, 0.11f);
            _orderBox.style.borderLeftColor = new Color(0.78f, 0.57f, 0.34f);
            _orderBox.style.borderRightColor = new Color(0.45f, 0.29f, 0.14f);
            Radius(_orderBox, 4);
            illustrationWrap.Add(_orderBox);

            var tape = new VisualElement();
            tape.style.position = Position.Absolute;
            tape.style.left = 48;
            tape.style.top = 0;
            tape.style.width = 18;
            tape.style.bottom = 0;
            tape.style.backgroundColor = new Color(0.8f, 0.72f, 0.56f, 0.8f);
            _orderBox.Add(tape);

            var labelLine = new VisualElement();
            labelLine.style.position = Position.Absolute;
            labelLine.style.left = 8;
            labelLine.style.top = 11;
            labelLine.style.width = 45;
            labelLine.style.height = 23;
            labelLine.style.backgroundColor = new Color(0.94f, 0.92f, 0.84f);
            _orderBox.Add(labelLine);

            var tabOnBox = Keycap("TAB");
            tabOnBox.style.position = Position.Absolute;
            tabOnBox.style.right = 5;
            tabOnBox.style.bottom = 5;
            _orderBox.Add(tabOnBox);

            _orderStickers = new VisualElement();
            _orderStickers.style.flexDirection = FlexDirection.Row;
            _orderStickers.style.flexWrap = Wrap.Wrap;
            _orderStickers.style.marginTop = 5;
            illustrationWrap.Add(_orderStickers);

            var details = new VisualElement();
            details.style.flexGrow = 1;
            body.Add(details);

            var rackRow = new VisualElement();
            rackRow.style.flexDirection = FlexDirection.Row;
            rackRow.style.alignItems = Align.Center;
            details.Add(rackRow);
            rackRow.Add(Label("СТЕЛЛАЖ", 9, TextDim, true));
            _orderRack = Label("A1", 25, TextMain, true);
            _orderRack.style.marginLeft = 8;
            rackRow.Add(_orderRack);

            _orderInfo = Label("", 12, TextMain);
            _orderInfo.style.whiteSpace = WhiteSpace.Normal;
            _orderInfo.style.marginTop = 1;
            details.Add(_orderInfo);

            _orderTrait = Label("", 11, AccentSoft, true);
            _orderTrait.style.marginTop = 4;
            details.Add(_orderTrait);

            _tabHint = new VisualElement();
            _tabHint.style.flexDirection = FlexDirection.Row;
            _tabHint.style.alignItems = Align.Center;
            _tabHint.style.marginTop = 6;
            details.Add(_tabHint);
            _tabHint.Add(Keycap("TAB"));
            var tabText = Label("подробнее", 10, TextDim);
            tabText.style.marginLeft = 6;
            _tabHint.Add(tabText);

            return card;
        }

        private VisualElement BuildPremiumCard()
        {
            var card = Panel(new Color(0.13f, 0.09f, 0.025f, 0.97f), 12);
            card.style.paddingLeft = 14;
            card.style.paddingRight = 14;
            card.style.paddingTop = 9;
            card.style.paddingBottom = 9;
            card.style.borderTopWidth = 2;
            card.style.borderBottomWidth = 1;
            card.style.borderLeftWidth = 1;
            card.style.borderRightWidth = 1;
            card.style.borderTopColor = Gold;
            card.style.borderBottomColor = new Color(0.65f, 0.45f, 0.1f);
            card.style.borderLeftColor = new Color(0.65f, 0.45f, 0.1f);
            card.style.borderRightColor = new Color(0.65f, 0.45f, 0.1f);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            card.Add(header);
            header.Add(Label("ПРЕМИУМ-ЗАКАЗ", 11, Gold, true));
            _premiumTime = Label("00:38", 17, Gold, true);
            header.Add(_premiumTime);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginTop = 4;
            card.Add(row);
            _premiumNumber = Label("#0000", 20, TextMain, true);
            row.Add(_premiumNumber);
            _premiumRack = Label("· P1", 14, Gold, true);
            _premiumRack.style.marginLeft = 8;
            row.Add(_premiumRack);

            _premiumStickers = new VisualElement();
            _premiumStickers.style.flexDirection = FlexDirection.Row;
            _premiumStickers.style.marginTop = 3;
            card.Add(_premiumStickers);
            return card;
        }

        private void BuildBottomHud()
        {
            // Interaction prompt.
            var promptCenter = new VisualElement();
            promptCenter.style.position = Position.Absolute;
            promptCenter.style.left = 0;
            promptCenter.style.right = 0;
            promptCenter.style.bottom = 122;
            promptCenter.style.alignItems = Align.Center;
            promptCenter.pickingMode = PickingMode.Ignore;
            _hud.Add(promptCenter);

            _promptPanel = Panel(new Color(0.02f, 0.035f, 0.05f, 0.88f), 7);
            _promptPanel.style.paddingLeft = 18;
            _promptPanel.style.paddingRight = 18;
            _promptPanel.style.paddingTop = 8;
            _promptPanel.style.paddingBottom = 8;
            _promptPanel.style.borderTopWidth = 1;
            _promptPanel.style.borderTopColor = new Color(0.3f, 0.45f, 0.6f);
            _promptPanel.style.display = DisplayStyle.None;
            promptCenter.Add(_promptPanel);
            _promptLabel = Label("", 17, TextMain, true);
            _promptLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _promptPanel.Add(_promptLabel);

            // Toast above prompt.
            var toastCenter = new VisualElement();
            toastCenter.style.position = Position.Absolute;
            toastCenter.style.left = 0;
            toastCenter.style.right = 0;
            toastCenter.style.bottom = 172;
            toastCenter.style.alignItems = Align.Center;
            toastCenter.pickingMode = PickingMode.Ignore;
            _hud.Add(toastCenter);

            _toastPanel = Panel(new Color(0.02f, 0.035f, 0.05f, 0.92f), 7);
            _toastPanel.style.paddingLeft = 15;
            _toastPanel.style.paddingRight = 15;
            _toastPanel.style.paddingTop = 7;
            _toastPanel.style.paddingBottom = 7;
            _toastPanel.style.display = DisplayStyle.None;
            toastCenter.Add(_toastPanel);
            _toastLabel = Label("", 17, TextMain, true);
            _toastLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _toastPanel.Add(_toastLabel);

            // Money / timer panel.
            _statsPanel = Panel(BgDark, 11);
            _statsPanel.style.position = Position.Absolute;
            _statsPanel.style.right = 24;
            _statsPanel.style.bottom = 22;
            _statsPanel.style.width = 380;
            _statsPanel.style.paddingLeft = 15;
            _statsPanel.style.paddingRight = 15;
            _statsPanel.style.paddingTop = 10;
            _statsPanel.style.paddingBottom = 10;
            _statsPanel.style.borderRightWidth = 2;
            _statsPanel.style.borderRightColor = Accent;
            _hud.Add(_statsPanel);

            var moneyRow = new VisualElement();
            moneyRow.style.flexDirection = FlexDirection.Row;
            moneyRow.style.justifyContent = Justify.SpaceBetween;
            moneyRow.style.alignItems = Align.Center;
            _statsPanel.Add(moneyRow);
            moneyRow.Add(Label("ЗАРПЛАТА", 10, TextDim, true));
            _moneyLabel = Label("0 ₽", 29, new Color(0.5f, 1f, 0.65f), true);
            moneyRow.Add(_moneyLabel);

            var progressRow = new VisualElement();
            progressRow.style.flexDirection = FlexDirection.Row;
            progressRow.style.justifyContent = Justify.SpaceBetween;
            progressRow.style.alignItems = Align.Center;
            _statsPanel.Add(progressRow);
            progressRow.Add(Label("ОТПРАВЛЕНО", 9, TextDim, true));
            _deliveredLabel = Label("0 / 100", 11, AccentSoft, true);
            progressRow.Add(_deliveredLabel);

            _pillsLabel = Label("", 10, new Color(1f, 0.58f, 0.62f), true);
            _pillsLabel.style.marginTop = 0;
            _statsPanel.Add(_pillsLabel);

            var timerHeader = new VisualElement();
            timerHeader.style.flexDirection = FlexDirection.Row;
            timerHeader.style.justifyContent = Justify.SpaceBetween;
            timerHeader.style.marginTop = 6;
            _statsPanel.Add(timerHeader);
            _timerCaption = Label("ТАЙМЕР ЗАКАЗА", 9, TextDim, true);
            timerHeader.Add(_timerCaption);
            _timerLabel = Label("--:--", 16, TextMain, true);
            timerHeader.Add(_timerLabel);

            var timerBg = new VisualElement();
            timerBg.style.height = 12;
            timerBg.style.backgroundColor = new Color(0.12f, 0.16f, 0.2f);
            Radius(timerBg, 5);
            timerBg.style.overflow = Overflow.Hidden;
            timerBg.style.marginTop = 3;
            _statsPanel.Add(timerBg);

            _timerFill = new VisualElement();
            _timerFill.style.position = Position.Absolute;
            _timerFill.style.left = 0;
            _timerFill.style.top = 0;
            _timerFill.style.bottom = 0;
            _timerFill.style.width = Length.Percent(100);
            _timerFill.style.backgroundColor = Accent;
            timerBg.Add(_timerFill);
        }

        private void BuildCrosshairAndFlash()
        {
            var crosshair = new VisualElement();
            FullScreen(crosshair);
            crosshair.style.alignItems = Align.Center;
            crosshair.style.justifyContent = Justify.Center;
            crosshair.pickingMode = PickingMode.Ignore;
            _hud.Add(crosshair);

            _crosshairRing = new VisualElement();
            _crosshairRing.style.width = 27;
            _crosshairRing.style.height = 27;
            _crosshairRing.style.borderTopWidth = 1;
            _crosshairRing.style.borderBottomWidth = 1;
            _crosshairRing.style.borderLeftWidth = 1;
            _crosshairRing.style.borderRightWidth = 1;
            _crosshairRing.style.borderTopColor = new Color(1f, 1f, 1f, 0.55f);
            _crosshairRing.style.borderBottomColor = new Color(1f, 1f, 1f, 0.55f);
            _crosshairRing.style.borderLeftColor = new Color(1f, 1f, 1f, 0.55f);
            _crosshairRing.style.borderRightColor = new Color(1f, 1f, 1f, 0.55f);
            Radius(_crosshairRing, 12);
            crosshair.Add(_crosshairRing);

            _crosshairDot = new VisualElement();
            _crosshairDot.style.position = Position.Absolute;
            _crosshairDot.style.width = 5;
            _crosshairDot.style.height = 5;
            _crosshairDot.style.backgroundColor = new Color(1f, 1f, 1f, 0.9f);
            Radius(_crosshairDot, 2);
            crosshair.Add(_crosshairDot);

            _damageOverlay = new VisualElement();
            FullScreen(_damageOverlay);
            _damageOverlay.style.backgroundColor = new Color(0.9f, 0.05f, 0.1f, 1f);
            _damageOverlay.style.opacity = 0f;
            _damageOverlay.pickingMode = PickingMode.Ignore;
            _hud.Add(_damageOverlay);

            _conditionOverlay = new VisualElement();
            FullScreen(_conditionOverlay);
            _conditionOverlay.style.backgroundColor = new Color(0.55f, 0.02f, 0.02f, 1f);
            _conditionOverlay.style.opacity = 0f;
            _conditionOverlay.pickingMode = PickingMode.Ignore;
            _hud.Add(_conditionOverlay);
        }

        private void BuildOverlays()
        {
            _overlays = new VisualElement();
            FullScreen(_overlays);
            _overlays.pickingMode = PickingMode.Ignore;
            _root.Add(_overlays);

            BuildIntro();
            BuildMainMenu();
            BuildEvent();
            BuildShop();
            BuildJournal();
            BuildPause();
            BuildSettings();
            BuildDebug();
            BuildEnd();
        }

        private void BuildMainMenu()
        {
            _mainMenuOverlay = new VisualElement();
            FullScreen(_mainMenuOverlay);
            _mainMenuOverlay.style.backgroundColor = new Color(0.008f, 0.014f, 0.022f, 0.82f);
            _mainMenuOverlay.style.alignItems = Align.Center;
            _mainMenuOverlay.style.justifyContent = Justify.Center;
            _mainMenuOverlay.pickingMode = PickingMode.Position;
            _mainMenuOverlay.style.display = DisplayStyle.None;
            _overlays.Add(_mainMenuOverlay);

            var content = new VisualElement();
            content.style.width = 940;
            content.style.alignItems = Align.FlexStart;
            var menuPanel = Panel(new Color(0.018f, 0.03f, 0.042f, 0.82f), 12);
            menuPanel.style.paddingLeft = 42;
            menuPanel.style.paddingRight = 42;
            menuPanel.style.paddingTop = 34;
            menuPanel.style.paddingBottom = 34;
            menuPanel.style.borderLeftWidth = 3;
            menuPanel.style.borderLeftColor = Accent;
            menuPanel.Add(content);
            _mainMenuOverlay.Add(menuPanel);

            content.Add(Label("OZON  /  СОРТИРОВОЧНЫЙ ЦЕНТР", 15, Accent, true));
            var title = Label("ГОС. СНАБ.", 92, TextMain, true);
            title.style.marginTop = 2;
            content.Add(title);

            var rule = new VisualElement();
            rule.style.width = 160;
            rule.style.height = 3;
            rule.style.backgroundColor = Accent;
            rule.style.marginTop = 24;
            rule.style.marginBottom = 30;
            content.Add(rule);

            var pinkRule = new VisualElement();
            pinkRule.style.width = 78;
            pinkRule.style.height = 3;
            pinkRule.style.backgroundColor = Raspberry;
            pinkRule.style.marginTop = -30;
            pinkRule.style.marginBottom = 30;
            content.Add(pinkRule);

            var play = MakeButton("ИГРАТЬ", new Color(0.05f, 0.33f, 0.58f), Accent,
                () => StartStoryFromMenu());
            play.style.width = 420;
            play.style.height = 62;
            content.Add(play);

            var settings = MakeButton("НАСТРОЙКИ", new Color(0.08f, 0.12f, 0.16f), new Color(0.25f, 0.38f, 0.5f),
                () => OpenSettings(false));
            settings.style.width = 420;
            settings.style.height = 56;
            settings.style.marginTop = 12;
            content.Add(settings);

            var quit = MakeButton("ВЫХОД", new Color(0.08f, 0.1f, 0.12f), new Color(0.2f, 0.24f, 0.28f),
                () => Application.Quit());
            quit.style.width = 420;
            quit.style.height = 48;
            quit.style.marginTop = 12;
            content.Add(quit);

            var version = Label("PROTOTYPE  •  UNITY 6  •  UI TOOLKIT", 11, new Color(0.35f, 0.45f, 0.56f), true);
            version.style.position = Position.Absolute;
            version.style.right = 26;
            version.style.bottom = 20;
            _mainMenuOverlay.Add(version);
        }

        public void ShowMainMenu()
        {
            _mainMenuOpen = true;
            _introOpen = false;
            _mainMenuOverlay.style.display = DisplayStyle.Flex;
            _introOverlay.style.display = DisplayStyle.None;
            SetHudVisible(false);
        }

        private void StartStoryFromMenu()
        {
            if (!_mainMenuOpen) return;
            _uiInputFrame = Time.frameCount;
            _mainMenuOpen = false;
            _mainMenuOverlay.style.display = DisplayStyle.None;
            ShowIntro();
        }

        private void BuildPause()
        {
            _pauseOverlay = new VisualElement();
            FullScreen(_pauseOverlay);
            _pauseOverlay.style.backgroundColor = new Color(0f, 0.01f, 0.02f, 0.78f);
            _pauseOverlay.style.alignItems = Align.Center;
            _pauseOverlay.style.justifyContent = Justify.Center;
            _pauseOverlay.style.display = DisplayStyle.None;
            _pauseOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_pauseOverlay);

            var window = Panel(new Color(0.03f, 0.05f, 0.07f, 0.99f), 14);
            window.style.width = 640;
            window.style.paddingLeft = 36;
            window.style.paddingRight = 36;
            window.style.paddingTop = 30;
            window.style.paddingBottom = 30;
            window.style.borderTopWidth = 2;
            window.style.borderTopColor = Accent;
            _pauseOverlay.Add(window);

            window.Add(Label("ПАУЗА", 39, TextMain, true));
            window.Add(Label("Смена приостановлена. Конвейер подождёт.", 15, TextDim));

            var resume = MakeButton("ПРОДОЛЖИТЬ", new Color(0.06f, 0.31f, 0.5f), Accent, ClosePause);
            resume.style.width = Length.Percent(100f);
            resume.style.height = 54;
            resume.style.marginTop = 26;
            window.Add(resume);

            var settings = MakeButton("НАСТРОЙКИ", new Color(0.08f, 0.12f, 0.16f), new Color(0.25f, 0.38f, 0.5f),
                () => OpenSettings(true));
            settings.style.width = Length.Percent(100f);
            settings.style.height = 48;
            settings.style.marginTop = 10;
            window.Add(settings);

            var returnGoods = MakeButton("ВЕРНУТЬ ТОВАРЫ НА ПОЛКИ",
                new Color(0.07f, 0.18f, 0.11f), new Color(0.3f, 0.62f, 0.38f),
                () =>
                {
                    ClosePause();
                    if (_game != null) _game.ReturnAllPackagesToShelves();
                });
            returnGoods.style.width = Length.Percent(100f);
            returnGoods.style.height = 48;
            returnGoods.style.marginTop = 10;
            window.Add(returnGoods);

            var menu = MakeButton("В ГЛАВНОЕ МЕНЮ", new Color(0.14f, 0.08f, 0.08f), new Color(0.45f, 0.2f, 0.2f),
                () => { if (_game != null) _game.ReturnToMainMenu(); });
            menu.style.width = Length.Percent(100f);
            menu.style.height = 48;
            menu.style.marginTop = 10;
            window.Add(menu);
        }

        private void BuildSettings()
        {
            _settingsOverlay = new VisualElement();
            FullScreen(_settingsOverlay);
            _settingsOverlay.style.backgroundColor = new Color(0f, 0.01f, 0.02f, 0.82f);
            _settingsOverlay.style.alignItems = Align.Center;
            _settingsOverlay.style.justifyContent = Justify.Center;
            _settingsOverlay.style.display = DisplayStyle.None;
            _settingsOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_settingsOverlay);

            var window = Panel(new Color(0.03f, 0.05f, 0.07f, 0.99f), 14);
            window.style.width = 820;
            window.style.paddingLeft = 40;
            window.style.paddingRight = 40;
            window.style.paddingTop = 30;
            window.style.paddingBottom = 28;
            window.style.borderTopWidth = 2;
            window.style.borderTopColor = Accent;
            _settingsOverlay.Add(window);

            window.Add(Label("НАСТРОЙКИ", 38, TextMain, true));
            window.Add(Label("Громкость музыки и звуков сохраняется между сменами.", 15, TextDim));

            BuildVolumeRow(window, "МУЗЫКА", true);
            BuildVolumeRow(window, "ЗВУКИ", false);

            var fullscreenRow = new VisualElement();
            fullscreenRow.style.marginTop = 26;
            fullscreenRow.style.flexDirection = FlexDirection.Row;
            fullscreenRow.style.alignItems = Align.Center;
            window.Add(fullscreenRow);
            var fullscreenTitle = Label("ПОЛНЫЙ ЭКРАН", 18, TextMain, true);
            fullscreenTitle.style.width = 180;
            fullscreenRow.Add(fullscreenTitle);
            _fullscreenButton = MakeButton("ПЕРЕКЛЮЧИТЬ", new Color(0.08f, 0.12f, 0.16f), Accent,
                ToggleFullscreen);
            _fullscreenButton.style.width = 210;
            _fullscreenButton.style.height = 42;
            fullscreenRow.Add(_fullscreenButton);
            _fullscreenValueLabel = Label("", 16, AccentSoft, true);
            _fullscreenValueLabel.style.marginLeft = 16;
            fullscreenRow.Add(_fullscreenValueLabel);

            var back = MakeButton("НАЗАД", new Color(0.06f, 0.28f, 0.42f), Accent, CloseSettings);
            back.style.width = 220;
            back.style.height = 48;
            back.style.marginTop = 28;
            window.Add(back);

            RefreshFullscreenUI();
        }

        private void BuildVolumeRow(VisualElement parent, string title, bool music)
        {
            var row = new VisualElement();
            row.style.marginTop = 26;
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            parent.Add(row);

            var titleLabel = Label(title, 18, TextMain, true);
            titleLabel.style.width = 180;
            row.Add(titleLabel);

            var minus = MakeButton("−", new Color(0.09f, 0.13f, 0.17f), new Color(0.3f, 0.4f, 0.5f),
                () =>
                {
                    if (music) ChangeMusicVolume(-0.1f);
                    else ChangeSfxVolume(-0.1f);
                });
            minus.style.width = 48;
            minus.style.height = 42;
            row.Add(minus);

            var barWrap = new VisualElement();
            barWrap.style.flexGrow = 1;
            barWrap.style.height = 22;
            barWrap.style.marginLeft = 14;
            barWrap.style.marginRight = 14;
            barWrap.style.backgroundColor = new Color(0.12f, 0.16f, 0.2f);
            Radius(barWrap, 6);
            barWrap.style.overflow = Overflow.Hidden;
            row.Add(barWrap);

            var fill = new VisualElement();
            fill.style.height = Length.Percent(100f);
            fill.style.width = Length.Percent(50f);
            fill.style.backgroundColor = Accent;
            barWrap.Add(fill);

            var plus = MakeButton("+", new Color(0.09f, 0.13f, 0.17f), new Color(0.3f, 0.4f, 0.5f),
                () =>
                {
                    if (music) ChangeMusicVolume(0.1f);
                    else ChangeSfxVolume(0.1f);
                });
            plus.style.width = 48;
            plus.style.height = 42;
            row.Add(plus);

            var value = Label("50%", 16, AccentSoft, true);
            value.style.width = 68;
            value.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(value);

            if (music)
            {
                _musicFill = fill;
                _musicValueLabel = value;
            }
            else
            {
                _sfxFill = fill;
                _sfxValueLabel = value;
            }
        }

        public void OpenPause()
        {
            if (_game == null || !_game.Started || _game.IsGameOver || _pauseOpen) return;
            _pauseOpen = true;
            _pauseOverlay.style.display = DisplayStyle.Flex;
            SetHudVisible(false);
        }

        public void ClosePause()
        {
            if (!_pauseOpen) return;
            _pauseOpen = false;
            _pauseOverlay.style.display = DisplayStyle.None;
            RestoreHudIfNeeded();
        }

        public void OpenSettings(bool fromPause)
        {
            _settingsOpen = true;
            _settingsOverlay.style.display = DisplayStyle.Flex;
            RefreshVolumeUI();
        }

        public void CloseSettings()
        {
            if (!_settingsOpen) return;
            _settingsOpen = false;
            _settingsOverlay.style.display = DisplayStyle.None;
            if (!_mainMenuOpen && !_pauseOpen) RestoreHudIfNeeded();
        }

        private void ChangeMusicVolume(float delta)
        {
            if (_game == null || _game.Audio == null) return;
            _game.Audio.SetMusicVolume(_game.Audio.MusicVolume + delta);
            RefreshVolumeUI();
        }

        private void ChangeSfxVolume(float delta)
        {
            if (_game == null || _game.Audio == null) return;
            _game.Audio.SetSfxVolume(_game.Audio.SfxVolume + delta);
            RefreshVolumeUI();
        }

        private void RefreshVolumeUI()
        {
            if (_game == null || _game.Audio == null) return;
            if (_musicFill != null)
            {
                _musicFill.style.width = Length.Percent(_game.Audio.MusicVolume * 100f);
                _musicValueLabel.text = Mathf.RoundToInt(_game.Audio.MusicVolume * 100f) + "%";
            }
            if (_sfxFill != null)
            {
                _sfxFill.style.width = Length.Percent(_game.Audio.SfxVolume * 100f);
                _sfxValueLabel.text = Mathf.RoundToInt(_game.Audio.SfxVolume * 100f) + "%";
            }
        }

        private void BuildDebug()
        {
            _debugOverlay = new VisualElement();
            FullScreen(_debugOverlay);
            _debugOverlay.style.backgroundColor = new Color(0f, 0.005f, 0.01f, 0.9f);
            _debugOverlay.style.alignItems = Align.Center;
            _debugOverlay.style.justifyContent = Justify.Center;
            _debugOverlay.style.display = DisplayStyle.None;
            _debugOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_debugOverlay);

            var window = Panel(new Color(0.025f, 0.04f, 0.055f, 0.99f), 12);
            window.style.width = 920;
            window.style.paddingLeft = 28;
            window.style.paddingRight = 28;
            window.style.paddingTop = 22;
            window.style.paddingBottom = 22;
            window.style.borderTopWidth = 2;
            window.style.borderTopColor = new Color(1f, 0.55f, 0.16f);
            _debugOverlay.Add(window);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            window.Add(header);
            var titleBlock = new VisualElement();
            header.Add(titleBlock);
            titleBlock.Add(Label("DEBUG MENU", 34, new Color(1f, 0.66f, 0.25f), true));
            titleBlock.Add(Label("Ctrl + Shift + D", 14, TextDim));
            var close = MakeButton("ЗАКРЫТЬ", new Color(0.1f, 0.08f, 0.06f), new Color(0.4f, 0.25f, 0.12f), CloseDebug);
            close.style.width = 150;
            close.style.height = 42;
            header.Add(close);

            var grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.justifyContent = Justify.SpaceBetween;
            grid.style.marginTop = 18;
            window.Add(grid);

            AddDebugButton(grid, "+1000 ₽", () => { _game.Money += 1000; });
            AddDebugButton(grid, "+1 ОТПРАВКА", () => { _game.Delivered++; });
            AddDebugButton(grid, "99 ОТПРАВОК", () => { _game.Delivered = 99; });
            AddDebugButton(grid, "+1 ОШИБКА", () => _game.AddMistake("DEBUG: тестовая ошибка", 0));
            AddDebugButton(grid, "ИСЦЕЛИТЬ", () => { _game.Health = 100f; });
            AddDebugButton(grid, "ВЫДАТЬ ВСЁ", () => _game.DebugGiveAll());
            AddDebugButton(grid, "ПРЕМИУМ", () => { CloseDebug(); _game.DebugTriggerPremium(); });
            AddDebugButton(grid, "ДОСТАВИТЬ ТЕКУЩУЮ", () => { CloseDebug(); _game.DebugDeliverCurrent(); });
            AddDebugButton(grid, "ОБНУЛИТЬ РИСК", () => { _game.ContrabandRisk = 0.03f; });
            AddDebugButton(grid, "ПОБЕДА", () => _game.DebugWin());
            AddDebugButton(grid, "УВОЛИТЬ", () => _game.DebugLose());
            AddDebugButton(grid, "В МЕНЮ", () => { if (_game != null) _game.ReturnToMainMenu(); });
        }

        private void AddDebugButton(VisualElement grid, string text, Action action)
        {
            var button = MakeButton(text, new Color(0.07f, 0.11f, 0.14f), new Color(0.32f, 0.42f, 0.48f), action);
            button.style.width = Length.Percent(48.5f);
            button.style.height = 46;
            button.style.marginBottom = 8;
            grid.Add(button);
        }

        private void OpenDebug()
        {
            if (_game == null || !_game.Started || _game.IsGameOver) return;
            _debugOpen = true;
            _debugOverlay.style.display = DisplayStyle.Flex;
            SetHudVisible(false);
        }

        private void CloseDebug()
        {
            if (!_debugOpen) return;
            _debugOpen = false;
            _debugOverlay.style.display = DisplayStyle.None;
            RestoreHudIfNeeded();
        }

        private void LoadDisplaySettings()
        {
            bool autotest = false;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autotest") autotest = true;
            }
            PlayerPrefs.SetInt("gossnab_fullscreen", PlayerPrefs.GetInt("gossnab_fullscreen", 1));
            _fullscreen = PlayerPrefs.GetInt("gossnab_fullscreen", 1) == 1 && !autotest;
            ApplyFullscreen();
            RefreshFullscreenUI();
        }

        private void ToggleFullscreen()
        {
            _fullscreen = !_fullscreen;
            PlayerPrefs.SetInt("gossnab_fullscreen", _fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            ApplyFullscreen();
            RefreshFullscreenUI();
        }

        private void ApplyFullscreen()
        {
            if (Application.isEditor) return;
            if (_fullscreen)
            {
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                Screen.fullScreen = true;
            }
            else
            {
                Screen.fullScreenMode = FullScreenMode.Windowed;
                Screen.fullScreen = false;
                Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            }
        }

        private void RefreshFullscreenUI()
        {
            if (_fullscreenValueLabel == null) return;
            _fullscreenValueLabel.text = _fullscreen ? "ВКЛ" : "ВЫКЛ";
            _fullscreenValueLabel.style.color = _fullscreen ? Success : TextDim;
        }

        private void BuildIntro()
        {
            _introOverlay = new VisualElement();
            FullScreen(_introOverlay);
            _introOverlay.style.backgroundColor = new Color(0.005f, 0.008f, 0.012f, 1f);
            _introOverlay.style.alignItems = Align.Center;
            _introOverlay.style.justifyContent = Justify.Center;
            _introOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_introOverlay);

            var content = new VisualElement();
            content.style.width = 860;
            content.style.alignItems = Align.FlexStart;
            _introOverlay.Add(content);

            content.Add(Label("OZON  /  НОЧНАЯ СМЕНА", 12, Accent, true));
            var title = Label("ГОС. СНАБ.", 66, TextMain, true);
            title.style.marginTop = 5;
            content.Add(title);

            var rule = new VisualElement();
            rule.style.width = 120;
            rule.style.height = 2;
            rule.style.backgroundColor = Accent;
            rule.style.marginTop = 10;
            rule.style.marginBottom = 20;
            content.Add(rule);

            var story = Label(
                "Я устроился в этот грёбаный Ozon.\n\n" +
                "Ночная смена, конвейер, стеллажи до потолка. Говорят, если отправить сотню посылок и не сломаться, отсюда можно выйти боссом склада.\n\n" +
                "Главное — не перепутать коробки. И не разбить стекло. И не попасться с контрабандой.",
                19, new Color(0.78f, 0.83f, 0.88f));
            story.style.whiteSpace = WhiteSpace.Normal;
            content.Add(story);

            var hint = new VisualElement();
            hint.style.flexDirection = FlexDirection.Row;
            hint.style.alignItems = Align.Center;
            hint.style.marginTop = 32;
            content.Add(hint);
            hint.Add(Keycap("ПРОБЕЛ"));
            var hintLabel = Label("начать смену", 14, TextDim);
            hintLabel.style.marginLeft = 10;
            hint.Add(hintLabel);

            var startButton = MakeButton("ПРИСТУПИТЬ К РАБОТЕ", new Color(0.06f, 0.34f, 0.58f), new Color(0.08f, 0.46f, 0.8f),
                () => { if (_game != null) _game.BeginShift(); });
            startButton.style.width = 300;
            startButton.style.marginTop = 18;
            content.Add(startButton);

            _introOverlay.style.display = DisplayStyle.None;
            _introOpen = false;
        }

        private void BuildEvent()
        {
            _eventOverlay = new VisualElement();
            FullScreen(_eventOverlay);
            _eventOverlay.style.backgroundColor = new Color(0f, 0f, 0f, 0.78f);
            _eventOverlay.style.alignItems = Align.Center;
            _eventOverlay.style.justifyContent = Justify.Center;
            _eventOverlay.style.display = DisplayStyle.None;
            _eventOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_eventOverlay);

            var card = Panel(new Color(0.035f, 0.055f, 0.075f, 0.99f), 14);
            card.style.width = 760;
            card.style.flexDirection = FlexDirection.Row;
            card.style.borderTopWidth = 1;
            card.style.borderBottomWidth = 1;
            card.style.borderLeftWidth = 1;
            card.style.borderRightWidth = 1;
            card.style.borderTopColor = new Color(0.28f, 0.34f, 0.4f);
            card.style.borderBottomColor = new Color(0.16f, 0.2f, 0.24f);
            card.style.borderLeftColor = new Color(0.16f, 0.2f, 0.24f);
            card.style.borderRightColor = new Color(0.16f, 0.2f, 0.24f);
            _eventOverlay.Add(card);

            _eventAccent = new VisualElement();
            _eventAccent.style.width = 5;
            _eventAccent.style.backgroundColor = Accent;
            _eventAccent.style.marginRight = 24;
            _eventAccent.style.borderTopLeftRadius = 3;
            _eventAccent.style.borderBottomLeftRadius = 3;
            card.Add(_eventAccent);

            var content = new VisualElement();
            content.style.flexGrow = 1;
            content.style.paddingTop = 22;
            content.style.paddingBottom = 22;
            content.style.paddingRight = 24;
            card.Add(content);

            content.Add(Label("ВАЖНО ЗНАТЬ", 11, TextDim, true));
            _eventTitle = Label("СОБЫТИЕ", 32, TextMain, true);
            _eventTitle.style.marginTop = 5;
            content.Add(_eventTitle);

            _eventBody = Label("", 16, new Color(0.78f, 0.84f, 0.9f));
            _eventBody.style.whiteSpace = WhiteSpace.Normal;
            _eventBody.style.marginTop = 15;
            content.Add(_eventBody);

            var footer = new VisualElement();
            footer.style.flexDirection = FlexDirection.Row;
            footer.style.alignItems = Align.Center;
            footer.style.marginTop = 26;
            content.Add(footer);
            footer.Add(Keycap("ПРОБЕЛ"));
            var continueLabel = Label("продолжить", 13, TextDim);
            continueLabel.style.marginLeft = 9;
            footer.Add(continueLabel);

            var button = MakeButton("ПОНЯТНО", new Color(0.06f, 0.28f, 0.44f), new Color(0.07f, 0.4f, 0.65f), CloseEvent);
            button.style.marginLeft = 30;
            button.style.width = 180;
            footer.Add(button);
        }

        private void BuildShop()
        {
            _shopOverlay = new VisualElement();
            FullScreen(_shopOverlay);
            _shopOverlay.style.backgroundColor = new Color(0f, 0.01f, 0.02f, 0.82f);
            _shopOverlay.style.alignItems = Align.Center;
            _shopOverlay.style.justifyContent = Justify.Center;
            _shopOverlay.style.display = DisplayStyle.None;
            _shopOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_shopOverlay);

            var window = Panel(new Color(0.03f, 0.05f, 0.07f, 0.99f), 16);
            window.style.width = 1260;
            window.style.maxHeight = 840;
            window.style.paddingLeft = 26;
            window.style.paddingRight = 26;
            window.style.paddingTop = 20;
            window.style.paddingBottom = 16;
            window.style.borderTopWidth = 2;
            window.style.borderTopColor = Accent;
            _shopOverlay.Add(window);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            window.Add(header);

            var titleBlock = new VisualElement();
            header.Add(titleBlock);
            titleBlock.Add(Label("МАГАЗИН", 40, TextMain, true));
            titleBlock.Add(Label("Снаряжение для смены", 14, TextDim));

            var moneyBlock = new VisualElement();
            moneyBlock.style.alignItems = Align.FlexEnd;
            header.Add(moneyBlock);
            moneyBlock.Add(Label("НА СЧЕТУ", 10, TextDim, true));
            _shopMoney = Label("0 ₽", 30, new Color(0.5f, 1f, 0.65f), true);
            moneyBlock.Add(_shopMoney);

            var closeButton = MakeButton("ЗАКРЫТЬ", new Color(0.08f, 0.1f, 0.13f), new Color(0.15f, 0.2f, 0.26f), CloseShop);
            closeButton.style.width = 160;
            closeButton.style.height = 42;
            closeButton.style.marginLeft = 22;
            header.Add(closeButton);

            var line = new VisualElement();
            line.style.height = 1;
            line.style.backgroundColor = new Color(0.16f, 0.22f, 0.28f);
            line.style.marginTop = 12;
            line.style.marginBottom = 10;
            window.Add(line);

            _shopGrid = new VisualElement();
            _shopGrid.style.flexDirection = FlexDirection.Row;
            _shopGrid.style.flexWrap = Wrap.Wrap;
            _shopGrid.style.justifyContent = Justify.SpaceBetween;
            window.Add(_shopGrid);

            _shopNotice = Label("", 13, Success, true);
            _shopNotice.style.marginTop = 4;
            _shopNotice.style.whiteSpace = WhiteSpace.Normal;
            window.Add(_shopNotice);
        }

        private void BuildJournal()
        {
            _journalOverlay = new VisualElement();
            FullScreen(_journalOverlay);
            _journalOverlay.style.backgroundColor = new Color(0f, 0.008f, 0.015f, 0.86f);
            _journalOverlay.style.alignItems = Align.Center;
            _journalOverlay.style.justifyContent = Justify.Center;
            _journalOverlay.style.display = DisplayStyle.None;
            _journalOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_journalOverlay);

            var window = new VisualElement();
            window.style.width = 1260;
            window.style.height = 800;
            window.style.backgroundColor = Paper;
            window.style.paddingLeft = 42;
            window.style.paddingRight = 30;
            window.style.paddingTop = 22;
            window.style.paddingBottom = 20;
            window.style.overflow = Overflow.Hidden;
            window.style.borderTopWidth = 2;
            window.style.borderBottomWidth = 2;
            window.style.borderLeftWidth = 2;
            window.style.borderRightWidth = 2;
            window.style.borderTopColor = new Color(0.55f, 0.45f, 0.3f);
            window.style.borderBottomColor = new Color(0.42f, 0.34f, 0.22f);
            window.style.borderLeftColor = new Color(0.54f, 0.44f, 0.29f);
            window.style.borderRightColor = new Color(0.44f, 0.36f, 0.24f);
            Radius(window, 7);
            _journalOverlay.Add(window);

            for (int i = 0; i < 5; i++)
            {
                var hole = new VisualElement();
                hole.style.position = Position.Absolute;
                hole.style.left = 13;
                hole.style.top = 95 + i * 132;
                hole.style.width = 17;
                hole.style.height = 17;
                hole.style.backgroundColor = new Color(0.08f, 0.08f, 0.07f);
                hole.style.borderTopWidth = 2;
                hole.style.borderBottomWidth = 2;
                hole.style.borderLeftWidth = 2;
                hole.style.borderRightWidth = 2;
                hole.style.borderTopColor = new Color(0.56f, 0.48f, 0.34f);
                hole.style.borderBottomColor = new Color(0.62f, 0.54f, 0.4f);
                hole.style.borderLeftColor = new Color(0.62f, 0.54f, 0.4f);
                hole.style.borderRightColor = new Color(0.56f, 0.48f, 0.34f);
                Radius(hole, 9);
                window.Add(hole);
            }

            var margin = new VisualElement();
            margin.style.position = Position.Absolute;
            margin.style.left = 88;
            margin.style.top = 0;
            margin.style.bottom = 0;
            margin.style.width = 1;
            margin.style.backgroundColor = new Color(0.68f, 0.3f, 0.27f, 0.38f);
            window.Add(margin);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            window.Add(header);

            var titleBlock = new VisualElement();
            header.Add(titleBlock);
            titleBlock.Add(Label("ЖУРНАЛ СМЕНЫ", 38, PaperInk, true));
            titleBlock.Add(Label("OZON · СОРТИРОВОЧНЫЙ ЦЕНТР · НОЧНАЯ СМЕНА", 13, PaperMuted, true));

            var closeButton = MakeButton("ЗАКРЫТЬ", new Color(0.2f, 0.16f, 0.11f), new Color(0.45f, 0.33f, 0.2f), CloseJournal);
            closeButton.style.width = 150;
            closeButton.style.height = 44;
            header.Add(closeButton);

            var line = new VisualElement();
            line.style.height = 2;
            line.style.backgroundColor = PaperLine;
            line.style.marginTop = 14;
            line.style.marginBottom = 16;
            window.Add(line);

            _journalBody = new VisualElement();
            _journalBody.style.flexDirection = FlexDirection.Row;
            _journalBody.style.flexGrow = 1;
            window.Add(_journalBody);
        }

        private void BuildEnd()
        {
            _endOverlay = new VisualElement();
            FullScreen(_endOverlay);
            _endOverlay.style.backgroundColor = new Color(0.005f, 0.008f, 0.012f, 0.93f);
            _endOverlay.style.alignItems = Align.Center;
            _endOverlay.style.justifyContent = Justify.Center;
            _endOverlay.style.display = DisplayStyle.None;
            _endOverlay.pickingMode = PickingMode.Position;
            _overlays.Add(_endOverlay);

            var card = Panel(new Color(0.03f, 0.05f, 0.07f, 0.99f), 16);
            card.style.width = 820;
            card.style.paddingLeft = 46;
            card.style.paddingRight = 46;
            card.style.paddingTop = 38;
            card.style.paddingBottom = 34;
            card.style.borderTopWidth = 3;
            _endOverlay.Add(card);

            _endAccent = new VisualElement();
            _endAccent.style.height = 4;
            _endAccent.style.width = 90;
            _endAccent.style.backgroundColor = Danger;
            card.Add(_endAccent);

            _endTitle = Label("ВАС УВОЛИЛИ", 46, TextMain, true);
            _endTitle.style.marginTop = 16;
            card.Add(_endTitle);

            _endBody = Label("", 17, new Color(0.78f, 0.84f, 0.9f));
            _endBody.style.whiteSpace = WhiteSpace.Normal;
            _endBody.style.marginTop = 14;
            card.Add(_endBody);

            _endStats = Label("", 14, TextDim, true);
            _endStats.style.marginTop = 20;
            _endStats.style.whiteSpace = WhiteSpace.Normal;
            card.Add(_endStats);

            var footer = new VisualElement();
            footer.style.flexDirection = FlexDirection.Row;
            footer.style.alignItems = Align.Center;
            footer.style.marginTop = 28;
            card.Add(footer);

            var restart = MakeButton("НОВАЯ СМЕНА", new Color(0.06f, 0.3f, 0.46f), new Color(0.07f, 0.42f, 0.68f),
                () => { if (_game != null) _game.RestartGame(); });
            restart.style.width = 230;
            footer.Add(restart);

            var key = Keycap("R");
            key.style.marginLeft = 22;
            footer.Add(key);
            var hint = Label("перезапустить", 12, TextDim);
            hint.style.marginLeft = 8;
            footer.Add(hint);
        }

        private void OpenShopInternal()
        {
            _shopOpen = true;
            _shopOverlay.style.display = DisplayStyle.Flex;
            _shopMoney.text = GossnabText.Money(_game.Money);
            BuildShopContent();
        }

        public void OpenShop()
        {
            if (IsBlocking) return;
            SetHudVisible(false);
            OpenShopInternal();
        }

        public void CloseShop()
        {
            if (!_shopOpen) return;
            _shopOpen = false;
            _shopOverlay.style.display = DisplayStyle.None;
            RestoreHudIfNeeded();
        }

        public void OpenJournal()
        {
            if (IsBlocking) return;
            _journalOpen = true;
            _journalOpenedFrame = Time.frameCount;
            _journalOverlay.style.display = DisplayStyle.Flex;
            SetHudVisible(false);
            BuildJournalContent();
        }

        public void CloseJournal()
        {
            if (!_journalOpen) return;
            _journalOpen = false;
            _journalOverlay.style.display = DisplayStyle.None;
            RestoreHudIfNeeded();
        }

        public void ShowIntro()
        {
            _introOpen = true;
            _mainMenuOpen = false;
            _introOverlay.style.display = DisplayStyle.Flex;
            _mainMenuOverlay.style.display = DisplayStyle.None;
            SetHudVisible(false);
        }

        public void CloseIntro()
        {
            _introOpen = false;
            _introOverlay.style.display = DisplayStyle.None;
            SetHudVisible(true);
            ShowHint("Найдите посылку по карточке справа.", 0f);
        }

        public void ShowEvent(string title, string body, string buttonText, Color accent)
        {
            ShowEvent(title, body, buttonText, accent, null);
        }

        public void ShowEvent(string title, string body, string buttonText, Color accent, Action onClose)
        {
            _eventOpen = true;
            _eventTitle.text = title;
            _eventBody.text = body;
            _eventAccent.style.backgroundColor = accent;
            _eventOnClose = onClose;
            _eventOverlay.style.display = DisplayStyle.Flex;
            SetHudVisible(false);
        }

        public void CloseEvent()
        {
            if (!_eventOpen) return;
            _eventOpen = false;
            _eventOverlay.style.display = DisplayStyle.None;
            RestoreHudIfNeeded();
            var callback = _eventOnClose;
            _eventOnClose = null;
            if (callback != null) callback();
        }

        public void ShowEnd(bool win, string title, string body)
        {
            _endOpen = true;
            _introOpen = false;
            _mainMenuOpen = false;
            _pauseOpen = false;
            _settingsOpen = false;
            _debugOpen = false;
            _shopOpen = false;
            _journalOpen = false;
            _eventOpen = false;
            if (_mainMenuOverlay != null) _mainMenuOverlay.style.display = DisplayStyle.None;
            if (_pauseOverlay != null) _pauseOverlay.style.display = DisplayStyle.None;
            if (_settingsOverlay != null) _settingsOverlay.style.display = DisplayStyle.None;
            if (_debugOverlay != null) _debugOverlay.style.display = DisplayStyle.None;
            _shopOverlay.style.display = DisplayStyle.None;
            _journalOverlay.style.display = DisplayStyle.None;
            _eventOverlay.style.display = DisplayStyle.None;
            _introOverlay.style.display = DisplayStyle.None;

            _endTitle.text = title;
            _endBody.text = body;
            _endAccent.style.backgroundColor = win ? Success : Danger;
            _endTitle.style.color = win ? new Color(0.75f, 1f, 0.82f) : TextMain;
            _endStats.text = "ОТПРАВЛЕНО: " + _game.Delivered + " / 100     ОШИБКИ: " + _game.Errors + " / 5     ЗАРПЛАТА: " + GossnabText.Money(_game.Money);
            _endOverlay.style.display = DisplayStyle.Flex;
            SetHudVisible(false);
        }

        public void SetPrompt(bool visible, string text)
        {
            if (_promptPanel == null) return;
            _promptPanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible) _promptLabel.text = text;
        }

        public void SetCrosshairActive(bool active)
        {
            if (_crosshairRing == null) return;
            Color color = active ? new Color(1f, 0.76f, 0.24f, 0.95f) : new Color(1f, 1f, 1f, 0.5f);
            _crosshairRing.style.borderTopColor = color;
            _crosshairRing.style.borderBottomColor = color;
            _crosshairRing.style.borderLeftColor = color;
            _crosshairRing.style.borderRightColor = color;
            _crosshairDot.style.backgroundColor = color;
        }

        public void ShowHint(string text, float seconds)
        {
            if (_hintLabel == null) return;
            _hintLabel.text = text;
            _hintPanel.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            _hintHideAt = seconds > 0f ? Time.unscaledTime + seconds : 0f;
        }

        public void ShowToast(string text, Color color)
        {
            ShowToast(text, color, 2.6f);
        }

        public void ShowToast(string text, Color color, float seconds)
        {
            if (_toastLabel == null) return;
            _toastLabel.text = text;
            _toastLabel.style.color = color;
            _toastColor = color;
            _toastPanel.style.display = DisplayStyle.Flex;
            _toastHideAt = Time.unscaledTime + seconds;

            if (_shopNotice != null && _shopOpen)
            {
                _shopNotice.text = text;
                _shopNotice.style.color = color;
            }
        }

        public void FlashDamage(float strength)
        {
            _damageFlash = Mathf.Max(_damageFlash, strength);
        }
        private void SetHudVisible(bool visible)
        {
            if (_hud != null) _hud.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void RestoreHudIfNeeded()
        {
            bool show = _game != null && _game.Started && !_game.IsGameOver && !IsBlocking;
            SetHudVisible(show);
        }

        private void Update()
        {
            if (_game == null) return;
            UpdatePersistentEffects();
            var kb = Keyboard.current;
            if (kb != null && !IsBlocking && _game.Started && !_game.IsGameOver &&
                (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed) &&
                (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) &&
                kb.dKey.wasPressedThisFrame)
            {
                OpenDebug();
                return;
            }
            HandleOverlayInput();
            if (!IsBlocking) RefreshHud();
            HandlePointerClicks();
        }

        private void UpdatePersistentEffects()
        {
            float dt = Time.unscaledDeltaTime;

            if (_hintPanel != null && _hintHideAt > 0f && Time.unscaledTime >= _hintHideAt)
            {
                _hintPanel.style.display = DisplayStyle.None;
                _hintHideAt = 0f;
            }

            if (_toastPanel != null && Time.unscaledTime >= _toastHideAt)
            {
                _toastPanel.style.display = DisplayStyle.None;
            }

            if (_damageOverlay != null)
            {
                _damageFlash = Mathf.Max(0f, _damageFlash - dt * 1.8f);
                _damageOverlay.style.opacity = _damageFlash;
            }
        }

        private void HandleOverlayInput()
        {
            var kb = Keyboard.current;
            bool space = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool tab = kb != null && kb.tabKey.wasPressedThisFrame;

            if (_settingsOpen)
            {
                if (esc)
                {
                    _uiInputFrame = Time.frameCount;
                    CloseSettings();
                }
                return;
            }

            if (_debugOpen)
            {
                if (esc)
                {
                    _uiInputFrame = Time.frameCount;
                    CloseDebug();
                }
                return;
            }

            if (_mainMenuOpen)
            {
                if (space) StartStoryFromMenu();
                return;
            }

            if (_pauseOpen)
            {
                if (esc)
                {
                    _uiInputFrame = Time.frameCount;
                    ClosePause();
                }
                return;
            }

            if (_introOpen)
            {
                if (space)
                {
                    _uiInputFrame = Time.frameCount;
                    _game.BeginShift();
                }
                return;
            }

            if (_endOpen)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame)
                {
                    _uiInputFrame = Time.frameCount;
                    _game.RestartGame();
                }
                return;
            }

            if (_eventOpen)
            {
                if (space || esc)
                {
                    _uiInputFrame = Time.frameCount;
                    CloseEvent();
                }
                return;
            }

            if (_shopOpen)
            {
                HandleShopHotkeys(kb);
                if (esc || (kb != null && kb.bKey.wasPressedThisFrame))
                {
                    _uiInputFrame = Time.frameCount;
                    CloseShop();
                }
                return;
            }

            if (_journalOpen)
            {
                if (Time.frameCount == _journalOpenedFrame) return;
                if (tab || esc)
                {
                    _uiInputFrame = Time.frameCount;
                    CloseJournal();
                }
                return;
            }

            if (esc && _game.Started && !_game.IsGameOver)
            {
                _uiInputFrame = Time.frameCount;
                OpenPause();
            }
        }

        private void RefreshHud()
        {
            if (_hud == null || _hud.style.display == DisplayStyle.None) return;

            // Health.
            float health01 = Mathf.Clamp01(_game.Health / 100f);
            _healthFill.style.width = Length.Percent(health01 * 100f);
            Color healthColor = health01 > 0.55f ? new Color(0.28f, 0.86f, 0.52f) :
                health01 > 0.25f ? new Color(1f, 0.72f, 0.25f) : new Color(1f, 0.3f, 0.32f);
            _healthFill.style.backgroundColor = healthColor;
            _healthText.text = Mathf.CeilToInt(_game.Health) + " / 100";
            _healthText.style.color = health01 > 0.45f ? new Color(0.02f, 0.07f, 0.04f) : new Color(0.1f, 0.03f, 0.03f);

            // Mistakes.
            for (int i = 0; i < _errorPips.childCount; i++)
            {
                _errorPips[i].style.backgroundColor = i < _game.Errors ? Danger : new Color(0.18f, 0.22f, 0.26f);
            }

            // Money.
            _moneyLabel.text = GossnabText.Money(_game.Money);
            _moneyLabel.style.color = _game.Money < 0 ? Danger : new Color(0.5f, 1f, 0.65f);
            _deliveredLabel.text = _game.Delivered + " / 100";
            _pillsLabel.text = _game.Pills > 0 ? "ТАБЛЕТКИ: " + _game.Pills + "   [H]" : "";

            // Orders.
            bool hasNormal = _game.NormalOrder != null;
            _orderCard.style.display = hasNormal ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasNormal)
            {
                UpdateOrderCard(_game.NormalOrder);
            }

            bool hasPremium = _game.PremiumOrder != null;
            _premiumCard.style.display = hasPremium ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasPremium)
            {
                UpdatePremiumCard(_game.PremiumOrder);
            }

            // Timer.
            Order timerOrder = _game.PremiumOrder ?? _game.NormalOrder;
            if (timerOrder != null)
            {
                _timerCaption.text = _game.PremiumOrder != null ? "ПРЕМИУМ-ТАЙМЕР" : "ТАЙМЕР ЗАКАЗА";
                _timerLabel.text = GossnabText.Time(timerOrder.TimeLeft);
                _timerFill.style.width = Length.Percent(timerOrder.Progress01 * 100f);
                Color timerColor = timerOrder.Progress01 > 0.35f ? Accent :
                    timerOrder.Progress01 > 0.15f ? new Color(1f, 0.66f, 0.25f) : Danger;
                _timerFill.style.backgroundColor = timerColor;
                _timerLabel.style.color = timerColor;
                if (_game.PremiumOrder == null && timerOrder.TimeLeft <= 0f)
                {
                    _timerLabel.text = "00:00";
                }
            }
            else
            {
                _timerCaption.text = "ТАЙМЕР ЗАКАЗА";
                _timerLabel.text = "--:--";
                _timerLabel.style.color = TextDim;
                _timerFill.style.width = Length.Percent(0f);
            }

            // Heavy strain / low health tint.
            float condition = 0f;
            if (_game.Player != null && _game.Player.CarriedPackage != null)
            {
                var carried = _game.Player.CarriedPackage;
                float weight01 = Mathf.Clamp01(carried.Info.Weight / 55f);
                if (carried.Info.Trait == CargoTrait.Heavy || carried.Info.Weight >= 28f)
                {
                    condition += 0.05f + weight01 * 0.1f;
                }
                condition += _game.Player.CarryFatigue * 0.08f;
            }
            if (health01 < 0.45f) condition += (0.45f - health01) * 0.3f;
            if (_conditionOverlay != null)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.08f;
                _conditionOverlay.style.opacity = Mathf.Clamp(condition * pulse, 0f, 0.28f);
            }

            // Prompt.
            bool showPrompt = _game.Player != null && _game.Player.HasPrompt;
            _promptPanel.style.display = showPrompt ? DisplayStyle.Flex : DisplayStyle.None;
            if (showPrompt) _promptLabel.text = _game.Player.PromptText;

            // Journal tab hint stays visible only when an order exists.
            _tabHint.style.display = hasNormal ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void UpdateOrderCard(Order order)
        {
            var p = order.Target;
            if (p == null) return;
            _orderHeaderNumber.text = "#" + p.Info.Number;
            _orderRack.text = p.Info.RackCode;
            _orderInfo.text = p.Info.SectionName + "\n" + p.Info.Weight.ToString("0") + " кг · " + p.Info.Content;
            _orderTrait.text = "● " + p.Info.TraitName + "   ·   " + GossnabText.Time(order.TimeLeft);
            _orderTrait.style.color = p.Info.TraitColor;

            if (_shownOrderPackage != p)
            {
                _shownOrderPackage = p;
                _orderStickers.Clear();
                _orderStickers.Add(MakeIconBadge(IconFactory.SectionKey(p.Info.Section), 42, p.Info.SectionColor));
                _orderStickers.Add(MakeIconBadge(IconFactory.TraitKey(p.Info.Trait), 42, p.Info.TraitColor));
            }
        }

        private void UpdatePremiumCard(Order order)
        {
            var p = order.Target;
            if (p == null) return;
            _premiumNumber.text = "#" + p.Info.Number;
            _premiumRack.text = "· " + p.Info.RackCode + " · " + p.Info.Weight.ToString("0") + " кг";
            _premiumTime.text = GossnabText.Time(order.TimeLeft);
            if (_shownPremiumPackage != p)
            {
                _shownPremiumPackage = p;
                _premiumStickers.Clear();
                _premiumStickers.Add(MakeIconBadge(IconFactory.SectionKey(PackageSection.Premium), 40, Gold));
                _premiumStickers.Add(MakeIconBadge(IconFactory.TraitKey(CargoTrait.Premium), 40, Gold));
            }
        }

        private void BuildShopContent()
        {
            _shopGrid.Clear();
            int hotkeyIndex = 1;
            for (int i = 0; i < _game.ShopItems.Count; i++)
            {
                var item = _game.ShopItems[i];
                bool owned = item.OneTime && _game.IsOwned(item.Id);
                int price = _game.GetPrice(item);
                bool canBuy = !owned && _game.Money >= price;
                string stateText = owned ? "КУПЛЕНО" : "КУПИТЬ  " + GossnabText.Money(price);
                if (item.Id == "pills" && _game.Pills > 0) stateText = "КУПИТЬ  " + GossnabText.Money(price);

                var card = Panel(new Color(0.06f, 0.085f, 0.11f, 0.98f), 10);
                card.style.width = Length.Percent(49f);
                card.style.height = 128;
                card.style.marginBottom = 6;
                card.style.paddingLeft = 12;
                card.style.paddingRight = 12;
                card.style.paddingTop = 9;
                card.style.paddingBottom = 8;
                card.style.borderLeftWidth = 3;
                card.style.borderLeftColor = item.Accent;
                card.style.flexDirection = FlexDirection.Row;
                _shopGrid.Add(card);

                var icon = MakeIconBadge(IconFactory.ShopKey(item.Id), 64, item.Accent);
                icon.style.marginRight = 12;
                icon.style.flexShrink = 0;
                card.Add(icon);

                var content = new VisualElement();
                content.style.flexGrow = 1;
                card.Add(content);

                var nameRow = new VisualElement();
                nameRow.style.flexDirection = FlexDirection.Row;
                nameRow.style.justifyContent = Justify.SpaceBetween;
                nameRow.style.alignItems = Align.Center;
                content.Add(nameRow);
                nameRow.Add(Label(item.Name, 20, TextMain, true));

                if (item.Id == "pills")
                {
                    var count = Label("x" + _game.Pills, 14, item.Accent, true);
                    nameRow.Add(count);
                }

                string description = item.Description;
                var desc = Label(description, 12, TextDim);
                desc.style.whiteSpace = WhiteSpace.Normal;
                desc.style.marginTop = 1;
                desc.style.marginBottom = 1;
                content.Add(desc);

                var buy = MakeButton(stateText, new Color(0.05f, 0.24f, 0.36f), canBuy ? item.Accent : new Color(0.15f, 0.18f, 0.2f),
                    () =>
                    {
                        if (!_game.PurchaseItem(item.Id)) return;
                        if (_game.IsGameOver)
                        {
                            CloseShop();
                            return;
                        }
                        _shopMoney.text = GossnabText.Money(_game.Money);
                        BuildShopContent();
                    });
                buy.style.height = 31;
                buy.style.alignSelf = Align.FlexStart;
                buy.style.minWidth = 140;
                buy.style.marginTop = 0;
                if (owned || !canBuy)
                {
                    buy.OnClick = null;
                    buy.style.opacity = 0.55f;
                }
                content.Add(buy);

                hotkeyIndex++;
            }
        }

        private void HandleShopHotkeys(Keyboard kb)
        {
            if (kb == null) return;
            int index = -1;
            if (kb.digit1Key.wasPressedThisFrame) index = 0;
            else if (kb.digit2Key.wasPressedThisFrame) index = 1;
            else if (kb.digit3Key.wasPressedThisFrame) index = 2;
            else if (kb.digit4Key.wasPressedThisFrame) index = 3;
            else if (kb.digit5Key.wasPressedThisFrame) index = 4;
            else if (kb.digit6Key.wasPressedThisFrame) index = 5;
            else if (kb.digit7Key.wasPressedThisFrame) index = 6;
            else if (kb.digit8Key.wasPressedThisFrame) index = 7;
            else if (kb.digit9Key.wasPressedThisFrame) index = 8;
            else if (kb.digit0Key.wasPressedThisFrame) index = 9;
            if (index < 0 || index >= _game.ShopItems.Count) return;

            var item = _game.ShopItems[index];
            if (_game.PurchaseItem(item.Id))
            {
                if (_game.IsGameOver) CloseShop();
                else
                {
                    _shopMoney.text = GossnabText.Money(_game.Money);
                    BuildShopContent();
                }
            }
        }

        private void BuildJournalContent()
        {
            _journalBody.Clear();
            Order order = _game.PremiumOrder ?? _game.NormalOrder;
            if (order == null || order.Target == null)
            {
                var empty = Label("Активного заказа нет. Следующая карточка появится справа сверху.", 20, PaperMuted);
                empty.style.whiteSpace = WhiteSpace.Normal;
                _journalBody.Add(empty);
                return;
            }

            var p = order.Target;

            var left = new VisualElement();
            left.style.width = Length.Percent(53f);
            left.style.paddingRight = 24;
            _journalBody.Add(left);

            var boxWrap = new VisualElement();
            boxWrap.style.flexDirection = FlexDirection.Row;
            boxWrap.style.alignItems = Align.FlexStart;
            left.Add(boxWrap);

            var bigBox = new VisualElement();
            bigBox.style.width = 220;
            bigBox.style.height = 160;
            bigBox.style.backgroundColor = new Color(0.62f, 0.43f, 0.25f);
            bigBox.style.borderTopWidth = 3;
            bigBox.style.borderBottomWidth = 4;
            bigBox.style.borderLeftWidth = 3;
            bigBox.style.borderRightWidth = 3;
            bigBox.style.borderTopColor = new Color(0.82f, 0.63f, 0.4f);
            bigBox.style.borderBottomColor = new Color(0.36f, 0.22f, 0.11f);
            bigBox.style.borderLeftColor = new Color(0.78f, 0.57f, 0.34f);
            bigBox.style.borderRightColor = new Color(0.45f, 0.29f, 0.14f);
            bigBox.style.marginRight = 22;
            Radius(bigBox, 6);
            boxWrap.Add(bigBox);

            var tape = new VisualElement();
            tape.style.position = Position.Absolute;
            tape.style.left = 95;
            tape.style.top = 0;
            tape.style.width = 36;
            tape.style.bottom = 0;
            tape.style.backgroundColor = new Color(0.8f, 0.72f, 0.56f, 0.82f);
            bigBox.Add(tape);

            var stickerRow = new VisualElement();
            stickerRow.style.position = Position.Absolute;
            stickerRow.style.left = 10;
            stickerRow.style.right = 10;
            stickerRow.style.bottom = 10;
            stickerRow.style.flexDirection = FlexDirection.Row;
            stickerRow.style.flexWrap = Wrap.Wrap;
            bigBox.Add(stickerRow);
            stickerRow.Add(MakeIconBadge(IconFactory.SectionKey(p.Info.Section), 46, p.Info.SectionColor));
            stickerRow.Add(MakeIconBadge(IconFactory.TraitKey(p.Info.Trait), 46, p.Info.TraitColor));

            var headerInfo = new VisualElement();
            headerInfo.style.flexGrow = 1;
            boxWrap.Add(headerInfo);
            var num = Label("#" + p.Info.Number, 43, PaperInk, true);
            headerInfo.Add(num);
            var sect = Label(p.Info.SectionName, 16, PaperInk, true);
            headerInfo.Add(sect);
            var trait = Label(p.Info.TraitName, 24, PaperInk, true);
            trait.style.marginTop = 7;
            headerInfo.Add(trait);
            var premium = Label(order.IsPremium ? "ПРЕМИУМ-ЗАКАЗ · ОСОБЫЙ ТАЙМЕР" : "ОБЫЧНЫЙ ЗАКАЗ", 14,
                order.IsPremium ? PaperRed : PaperMuted, true);
            premium.style.marginTop = 8;
            headerInfo.Add(premium);

            var grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.marginTop = 22;
            left.Add(grid);
            AddInfoCell(grid, "СТЕЛЛАЖ", p.Info.RackCode, PaperInk);
            AddInfoCell(grid, "ВЕС", p.Info.Weight.ToString("0") + " кг", PaperInk);
            AddInfoCell(grid, "СОДЕРЖИМОЕ", p.Info.Content, PaperInk);
            AddInfoCell(grid, "СЕКЦИЯ", p.Info.SectionName, PaperInk);

            var explanationTitle = Label("ЧТО ЭТО ЗНАЧИТ", 14, PaperMuted, true);
            explanationTitle.style.marginTop = 18;
            left.Add(explanationTitle);
            var explanation = Label(p.Info.TraitExplanation, 17, PaperInk);
            explanation.style.whiteSpace = WhiteSpace.Normal;
            explanation.style.marginTop = 7;
            left.Add(explanation);

            if (p.Info.Trait == CargoTrait.Contraband)
            {
                var risk = Label("Текущий риск на ленте: " + Mathf.RoundToInt(_game.EffectiveContrabandRisk * 100f) + "%" +
                                 (_game.HasDetector ? "  (детектор ослаблен)" : "") +
                                 "\nНе хотите рисковать — выбросьте посылку в мусорный контейнер.", 15,
                    PaperRed, true);
                risk.style.whiteSpace = WhiteSpace.Normal;
                risk.style.marginTop = 10;
                left.Add(risk);
            }

            var tips = Label("Сверяйте номер, стеллаж и значки.", 14, PaperMuted);
            tips.style.whiteSpace = WhiteSpace.Normal;
            tips.style.marginTop = 18;
            left.Add(tips);

            var right = new VisualElement();
            right.style.flexGrow = 1;
            right.style.minWidth = 0;
            right.style.paddingLeft = 22;
            right.style.paddingRight = 8;
            right.style.borderLeftWidth = 1;
            right.style.borderLeftColor = PaperLine;
            _journalBody.Add(right);

            right.Add(Label("РАСШИФРОВКА ЗНАЧКОВ", 17, PaperInk, true));
            AddLegendRow(right, IconFactory.SectionKey(PackageSection.Oversized), new Color(0.8f, 0.5f, 0.12f),
                "Крупногабаритная секция");
            AddLegendRow(right, IconFactory.SectionKey(PackageSection.Medium), new Color(0.2f, 0.62f, 0.28f),
                "Средние посылки");
            AddLegendRow(right, IconFactory.SectionKey(PackageSection.Small), new Color(0.15f, 0.48f, 0.8f),
                "Малые посылки");
            AddLegendRow(right, IconFactory.SectionKey(PackageSection.Premium), new Color(0.65f, 0.48f, 0.1f),
                "Премиум-зона");
            AddLegendRow(right, IconFactory.TraitKey(CargoTrait.Heavy), new Color(0.8f, 0.48f, 0.1f),
                "Тяжёлый груз. Замедляет, вредит здоровью. Нужна рохля или помощь Коли.");
            AddLegendRow(right, IconFactory.TraitKey(CargoTrait.Glass), new Color(0.1f, 0.5f, 0.72f),
                "Стекло бьётся от удара или броска. Штраф за ущерб.");
            AddLegendRow(right, IconFactory.TraitKey(CargoTrait.Fragile), new Color(0.68f, 0.48f, 0.12f),
                "Хрупкий груз мнётся при падении. Стоимость заказа падает.");
            AddLegendRow(right, IconFactory.TraitKey(CargoTrait.Radioactive), new Color(0.28f, 0.56f, 0.12f),
                "Радиация. Без ХБЗ здоровье падает при переноске.");
            AddLegendRow(right, IconFactory.TraitKey(CargoTrait.Contraband), PaperRed,
                "Контрабанда. Риск быть пойманным, успех оплачивается x4.");
            AddLegendRow(right, IconFactory.TraitKey(CargoTrait.Premium), new Color(0.65f, 0.48f, 0.1f),
                "Премиум. Срочный отдельный таймер.");
        }

        private void AddInfoCell(VisualElement parent, string label, string value, Color color)
        {
            var cell = new VisualElement();
            cell.style.width = Length.Percent(50f);
            cell.style.marginBottom = 12;
            cell.style.paddingRight = 10;
            parent.Add(cell);
            var l = Label(label, 11, PaperMuted, true);
            cell.Add(l);
            var v = Label(value, 21, color, true);
            v.style.whiteSpace = WhiteSpace.Normal;
            cell.Add(v);
        }

        private void AddLegendRow(VisualElement parent, string badge, Color color, string text)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.width = Length.Percent(100f);
            row.style.marginTop = 6;
            parent.Add(row);

            var b = MakeIconBadge(badge, 48, color);
            row.Add(b);

            var label = Label(text, 12, PaperMuted);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.minWidth = 0;
            label.style.marginLeft = 10;
            row.Add(label);
        }

        private VisualElement MakeIconBadge(string key, int size, Color accent)
        {
            var badge = new VisualElement();
            badge.style.width = size;
            badge.style.height = size;
            badge.style.minWidth = size;
            badge.style.minHeight = size;
            badge.style.flexShrink = 0;
            badge.style.marginRight = 4;
            badge.style.marginBottom = 4;
            badge.style.backgroundColor = new Color(0.035f, 0.055f, 0.07f, 0.92f);
            badge.style.borderTopWidth = 1;
            badge.style.borderBottomWidth = 1;
            badge.style.borderLeftWidth = 1;
            badge.style.borderRightWidth = 1;
            badge.style.borderTopColor = new Color(accent.r, accent.g, accent.b, 0.8f);
            badge.style.borderBottomColor = new Color(accent.r * 0.5f, accent.g * 0.5f, accent.b * 0.5f);
            badge.style.borderLeftColor = new Color(accent.r * 0.5f, accent.g * 0.5f, accent.b * 0.5f);
            badge.style.borderRightColor = new Color(accent.r * 0.5f, accent.g * 0.5f, accent.b * 0.5f);
            badge.style.backgroundImage = new StyleBackground(IconFactory.GetTexture(key));
            badge.pickingMode = PickingMode.Ignore;
            Radius(badge, 5);
            return badge;
        }

        private Label MakeSticker(string text, Color color, int width)
        {
            var sticker = Label(text, 8, new Color(0.04f, 0.05f, 0.06f), true);
            sticker.style.width = width;
            sticker.style.height = 18;
            sticker.style.backgroundColor = color;
            sticker.style.unityTextAlign = TextAnchor.MiddleCenter;
            sticker.style.marginRight = 3;
            sticker.style.marginBottom = 3;
            sticker.style.paddingLeft = 1;
            sticker.style.paddingRight = 1;
            Radius(sticker, 3);
            return sticker;
        }

        private void HandlePointerClicks()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (!_introOpen && !_eventOpen && !_shopOpen && !_journalOpen && !_endOpen) return;

            Vector2 mouse = Mouse.current.position.ReadValue();
            var panel = _root.panel;
            if (panel == null) return;

            UiActionButton button = null;
            try
            {
                Vector2 screen = new Vector2(mouse.x, Screen.height - mouse.y);
                Vector2 point = RuntimePanelUtils.ScreenToPanel(panel, screen);
                button = FindAction(panel.Pick(point));
                if (button == null)
                {
                    Vector2 point2 = RuntimePanelUtils.ScreenToPanel(panel, mouse);
                    button = FindAction(panel.Pick(point2));
                }
                if (button == null)
                {
                    button = FindAction(panel.Pick(mouse));
                }
            }
            catch
            {
                // Fallback below uses direct picking.
            }

            if (button == null)
            {
                Vector2 direct = new Vector2(mouse.x, Screen.height - mouse.y);
                button = FindAction(panel.Pick(direct));
            }

            if (button != null)
            {
                button.Invoke();
            }
        }

        private UiActionButton FindAction(VisualElement element)
        {
            while (element != null)
            {
                var button = element as UiActionButton;
                if (button != null) return button;
                element = element.parent;
            }
            return null;
        }

        private UiActionButton MakeButton(string text, Color background, Color hover, Action action)
        {
            var button = new UiActionButton();
            button.OnClick = () =>
            {
                if (_game != null && _game.Audio != null) _game.Audio.PlayUiClick();
                if (action != null) action();
            };
            button.RegisterCallback<ClickEvent>(evt => button.Invoke());
            button.style.height = 36;
            button.style.minWidth = 120;
            button.style.backgroundColor = background;
            button.style.justifyContent = Justify.Center;
            button.style.alignItems = Align.Center;
            button.style.paddingLeft = 16;
            button.style.paddingRight = 16;
            button.style.borderTopWidth = 1;
            button.style.borderBottomWidth = 1;
            button.style.borderLeftWidth = 1;
            button.style.borderRightWidth = 1;
            button.style.borderTopColor = hover;
            button.style.borderBottomColor = background;
            button.style.borderLeftColor = hover;
            button.style.borderRightColor = background;
            Radius(button, 5);
            var label = Label(text, 13, TextMain, true);
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.pickingMode = PickingMode.Ignore;
            button.Add(label);
            return button;
        }

        private VisualElement Keycap(string text)
        {
            var key = Panel(new Color(0.13f, 0.17f, 0.22f, 1f), 4);
            key.style.paddingLeft = 8;
            key.style.paddingRight = 8;
            key.style.paddingTop = 3;
            key.style.paddingBottom = 3;
            key.style.borderTopWidth = 1;
            key.style.borderBottomWidth = 2;
            key.style.borderLeftWidth = 1;
            key.style.borderRightWidth = 1;
            key.style.borderTopColor = new Color(0.32f, 0.38f, 0.44f);
            key.style.borderBottomColor = new Color(0.08f, 0.1f, 0.12f);
            key.style.borderLeftColor = new Color(0.25f, 0.3f, 0.35f);
            key.style.borderRightColor = new Color(0.25f, 0.3f, 0.35f);
            var label = Label(text, 10, new Color(0.85f, 0.9f, 0.95f), true);
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            key.Add(label);
            return key;
        }

        private VisualElement Panel(Color background, int radius)
        {
            var element = new VisualElement();
            element.style.backgroundColor = background;
            element.style.borderTopLeftRadius = radius;
            element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = radius;
            element.style.borderBottomRightRadius = radius;
            element.pickingMode = PickingMode.Ignore;
            return element;
        }

        private void Radius(VisualElement element, int radius)
        {
            element.style.borderTopLeftRadius = radius;
            element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = radius;
            element.style.borderBottomRightRadius = radius;
        }

        private void FullScreen(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0;
            element.style.top = 0;
            element.style.right = 0;
            element.style.bottom = 0;
        }

        private Label Label(string text, int size, Color color, bool bold = false)
        {
            var label = new Label(text);
            int scaledSize;
            if (size <= 14) scaledSize = Mathf.Max(15, Mathf.RoundToInt(size * 1.4f));
            else if (size <= 28) scaledSize = Mathf.RoundToInt(size * 1.28f);
            else scaledSize = Mathf.RoundToInt(size * 1.1f);
            label.style.fontSize = scaledSize;
            label.style.unityFont = WarehouseBuilder.UiFont;
            label.style.color = color;
            label.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            label.style.marginLeft = 0;
            label.style.marginRight = 0;
            label.style.marginTop = 0;
            label.style.marginBottom = 0;
            label.style.paddingLeft = 0;
            label.style.paddingRight = 0;
            label.style.paddingTop = 0;
            label.style.paddingBottom = 0;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.pickingMode = PickingMode.Ignore;
            return label;
        }
    }
}









