using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class SellManager : MonoBehaviour
{
    [Header("Shop")]
    [SerializeField] private float rateChangeInterval = 30f;

    [Header("Gold Counter UI")]
    [SerializeField] private UIElementSettings goldPanelLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(28f, -118f), size = new Vector2(270f, 92f) };
    [SerializeField] private UIElementSettings coinIconLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(12f, -12f), size = new Vector2(64f, 64f) };
    [SerializeField] private UIElementSettings coinMarkLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(18f, -16f), size = new Vector2(46f, 46f), content = "$", fontSize = 25 };
    [SerializeField] private UIElementSettings goldAmountLayout = new UIElementSettings { anchor = new Vector2(0f, 1f), position = new Vector2(88f, -13f), size = new Vector2(160f, 60f), content = "0", fontSize = 38 };

    [Header("Gear Menu UI")]
    [SerializeField] private UIElementSettings gearButtonLayout = new UIElementSettings { anchor = Vector2.one, position = new Vector2(-244f, -28f), size = new Vector2(100f, 100f) };
    [SerializeField] private UIElementSettings gearIconLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), size = new Vector2(60f, 60f) };
    [SerializeField] private UIElementSettings shopToggleButtonLayout = new UIElementSettings { anchor = Vector2.one, position = new Vector2(-28f, -28f), size = new Vector2(100f, 100f), content = "商店", fontSize = 40 };
    [SerializeField] private UIElementSettings gearMenuPanelLayout = new UIElementSettings { anchor = Vector2.one, position = new Vector2(-140f, -145f), size = new Vector2(500f, 390f) };
    [SerializeField] private UIElementSettings openSettingsButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.82f), size = new Vector2(340f, 70f), content = "設定", fontSize = 30 };
    [SerializeField] private UIElementSettings returnToMenuButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), size = new Vector2(340f, 70f), content = "返回主選單", fontSize = 30 };
    [SerializeField] private UIElementSettings menuExitButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.18f), size = new Vector2(340f, 70f), content = "退出遊戲", fontSize = 30 };
    [SerializeField] private UIElementSettings settingsPanelLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), size = new Vector2(1000f, 1000f) };
    [SerializeField] private UIElementSettings settingsTitleLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.82f), position = new Vector2(0f, 120f), size = new Vector2(500f, 60f), content = "設定", fontSize = 44 };
    [SerializeField] private UIElementSettings settingsBackButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), position = new Vector2(0f, -440f), size = new Vector2(320f, 58f), content = "返回", fontSize = 24 };

    [Header("Shop UI")]
    [SerializeField] private UIElementSettings shopPanelLayout = new UIElementSettings { anchor = Vector2.one, position = new Vector2(-140f, -145f), size = new Vector2(750f, 690f) };
    [SerializeField] private UIElementSettings exchangeRateLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), position = new Vector2(0f, 150f), size = new Vector2(690f, 100f), content = "1 木頭 = 2 金幣", fontSize = 48 };
    [SerializeField] private UIElementSettings rateTimerLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), position = Vector2.zero, size = new Vector2(690f, 80f), content = "匯率將於 30 秒後變更", fontSize = 42 };
    [SerializeField] private string rateTimerFormat = "匯率將於 {0} 秒後變更";
    [SerializeField] private UIElementSettings exchangeButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0f), position = new Vector2(0f, 45f), size = new Vector2(660f, 168f), content = "賣出 1 個木頭", fontSize = 48 };
    [SerializeField] private UIElementSettings sell25ButtonLayout = new UIElementSettings { anchor = new Vector2(0.17f, 0f), position = new Vector2(0f, 250f), size = new Vector2(160f, 56f), content = "賣 25%", fontSize = 24 };
    [SerializeField] private UIElementSettings sell50ButtonLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0f), position = new Vector2(0f, 250f), size = new Vector2(160f, 56f), content = "賣 50%", fontSize = 24 };
    [SerializeField] private UIElementSettings sell100ButtonLayout = new UIElementSettings { anchor = new Vector2(0.83f, 0f), position = new Vector2(0f, 250f), size = new Vector2(160f, 56f), content = "賣 100%", fontSize = 24 };
    [SerializeField, Min(0f)] private float holdSellStartDelay = 0.3f;
    [SerializeField, Min(0.05f)] private float holdSellStartInterval = 0.45f;
    [SerializeField, Min(0.03f)] private float holdSellMinimumInterval = 0.08f;
    [SerializeField, Range(0.5f, 0.99f)] private float holdSellAcceleration = 0.85f;

    private TreeManager treeManager;
    private GameObject shopPanel;
    private GameObject gearMenuPanel;
    private GameObject settingsPanel;
    private GameObject tutorialPanel;
    private Image tutorialImage;
    private Text tutorialErrorText;
    private Button tutorialNextButton;
    private Button tutorialCloseButton;
    private RectTransform tutorialArrowRect;
    private GameObject tutorialModalCanvas;
    private Transform tutorialOriginalParent;
    private int tutorialOriginalSiblingIndex;
    private bool initialTutorialActive;
    private float timeScaleBeforeTutorial;
    private readonly Sprite[] tutorialPages = new Sprite[7];
    private int tutorialPage;
    private readonly UIElementSettings tutorialPanelLayout = new UIElementSettings { anchor = new Vector2(0.5f, 0.5f), size = new Vector2(1360f, 1020f) };
    private Text goldAmountText;
    private Text exchangeRateText;
    private Text exchangeRateIconAmountText;
    private Text rateTimerText;
    private Button exchangeButton;
    private readonly Button[] sellPercentButtons = new Button[3];
    private int goldCount;
    private int goldPerWood;
    private float rateTimeRemaining;
    private bool isHoldingExchange;
    private bool holdSaleOccurred;
    private bool ignoreNextExchangeClick;
    private Coroutine holdSellRoutine;

    private void Awake()
    {
        if (GameSaveData.IsInitialTutorialPending)
        {
            initialTutorialActive = true;
            timeScaleBeforeTutorial = Time.timeScale;
            Time.timeScale = 0f;
        }
    }

    private void Start()
    {
        treeManager = FindAnyObjectByType<TreeManager>();
        goldCount = GameSaveData.Gold;
        goldPerWood = Random.Range(2, 5);
        rateTimeRemaining = Mathf.Max(1f, rateChangeInterval);
        CreateShopUI();
        if (initialTutorialActive)
        {
            ShowInitialTutorial();
        }
    }

    private void Update()
    {
        rateTimeRemaining -= Time.deltaTime;
        if (rateTimeRemaining <= 0f)
        {
            goldPerWood = Random.Range(2, 5);
            rateTimeRemaining = Mathf.Max(1f, rateChangeInterval);
            UpdateShopUI();
        }

        if (shopPanel != null && shopPanel.activeSelf)
        {
            UpdateShopUI();
        }
        UpgradePanelUI.FitToCanvas(tutorialPanel, tutorialPanelLayout);
    }

    private void CreateShopUI()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        GameObject canvasObject = new GameObject("ShopCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateGoldCounter(canvas.transform, font);
        CreateShopPanel(canvas.transform, font);
        CreateGearMenu(canvas.transform, font);
        CreateTutorialPanel(canvas.transform, font);
        CreateTutorialToggleButton(canvas.transform, font);
        CreateShopToggleButton(canvas.transform, font);
    }

    private void CreateGoldCounter(Transform canvas, Font font)
    {
        GameObject panel = CreatePanel(canvas, "GoldCounter", goldPanelLayout, new Color(0.035f, 0.055f, 0.045f, 0.94f));
        Image coinIcon = CreateImage(panel.transform, "CoinIcon", coinIconLayout, Color.white);
        Texture2D coinIconTexture = Resources.Load<Texture2D>("coin icon");
        if (coinIconTexture != null)
        {
            coinIcon.sprite = Sprite.Create(
                coinIconTexture,
                new Rect(0f, 0f, coinIconTexture.width, coinIconTexture.height),
                new Vector2(0.5f, 0.5f));
            coinIcon.preserveAspect = true;
            coinIcon.raycastTarget = false;
        }
        else
        {
            coinIcon.sprite = CreateCoinSprite();
            coinIcon.color = new Color(1f, 0.76f, 0.22f);
        }
        goldAmountText = CreateText(panel.transform, font, "GoldAmount", goldAmountLayout, new Color(1f, 0.88f, 0.48f), FontStyle.Bold);
        goldAmountText.text = goldCount.ToString();
        GamePanelStyle.Apply(panel.GetComponent<Image>(), dark: true, rectangular: true);
    }

    private void CreateGearMenu(Transform canvas, Font font)
    {
        GameObject gearButton = new GameObject("GearButton", typeof(RectTransform), typeof(Image), typeof(Button));
        gearButton.transform.SetParent(canvas, false);
        ApplyLayout(gearButton.GetComponent<RectTransform>(), gearButtonLayout);
        Image gearButtonImage = gearButton.GetComponent<Image>();
        gearButtonImage.color = new Color(0.035f, 0.055f, 0.045f, 0.94f);
        Button gearButtonComponent = gearButton.GetComponent<Button>();
        gearButtonComponent.targetGraphic = gearButtonImage;
        gearButtonComponent.onClick.AddListener(() =>
        {
            GameAudio.PlayMenuButton();
            ToggleGearMenu();
        });
        Image gearIcon = CreateImage(gearButton.transform, "GearIcon", gearIconLayout, new Color(0.9f, 0.88f, 0.78f));
        gearIcon.sprite = CreateGearSprite();

        gearMenuPanel = CreatePanel(canvas, "GearMenuPanel", gearMenuPanelLayout, new Color(0.035f, 0.055f, 0.045f, 0.97f));
        CreateMenuButton(gearMenuPanel.transform, font, "SettingsButton", openSettingsButtonLayout, ShowSettings);
        CreateMenuButton(gearMenuPanel.transform, font, "ReturnToMenuButton", returnToMenuButtonLayout, ReturnToMenu);
        CreateMenuButton(gearMenuPanel.transform, font, "ExitButton", menuExitButtonLayout, SaveAndQuit);

        settingsPanel = CreatePanel(canvas, "GameSettingsPanel", settingsPanelLayout, new Color(0.035f, 0.055f, 0.045f, 0.98f));
        bool styledSettings = GamePanelStyle.Apply(settingsPanel.GetComponent<Image>());
        CreateText(settingsPanel.transform, font, "SettingsTitle", settingsTitleLayout, new Color(0.95f, 0.83f, 0.56f), FontStyle.Bold, true);
        Color settingsAccent = styledSettings ? new Color(0.50f, 0.25f, 0.08f) : new Color(0.95f, 0.73f, 0.32f);
        RuntimeGameSettings.CreateControls(settingsPanel.transform, font, settingsAccent, new Color(0.12f, 0.16f, 0.14f));
        CreateMenuButton(settingsPanel.transform, font, "SettingsBackButton", settingsBackButtonLayout, BackToGearMenu);
        UIElementSettings cheatButtonLayout = new UIElementSettings
        {
            anchor = new Vector2(0.5f, 0.5f),
            position = new Vector2(320f, -440f),
            size = new Vector2(240f, 58f),
            content = "作弊：+100 木頭",
            fontSize = 24
        };
        CreateMenuButton(settingsPanel.transform, font, "AddWoodCheatButton", cheatButtonLayout, AddCheatWood);
        if (GamePanelStyle.Apply(gearMenuPanel.GetComponent<Image>()))
        {
            GamePanelStyle.ApplyTextContrast(gearMenuPanel.transform);
        }
        if (styledSettings)
        {
            RuntimeGameSettings.ApplyLightPanelTextStyle(settingsPanel.transform);
        }
        gearMenuPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void CreateShopToggleButton(Transform canvas, Font font)
    {
        GameObject buttonObject = new GameObject("ShopToggleButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), shopToggleButtonLayout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.035f, 0.055f, 0.045f, 0.94f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            GameAudio.PlayMenuButton();
            ToggleShopPanel();
        });
        CreateButtonLabel(buttonObject.transform, font, shopToggleButtonLayout, Color.white);
    }

    private void CreateTutorialToggleButton(Transform canvas, Font font)
    {
        UIElementSettings layout = new UIElementSettings
        {
            anchor = Vector2.one,
            position = new Vector2(-136f, -28f),
            size = new Vector2(100f, 100f),
            content = "?",
            fontSize = 60
        };
        GameObject buttonObject = new GameObject("TutorialToggleButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), layout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.035f, 0.055f, 0.045f, 0.94f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            GameAudio.PlayMenuButton();
            if (tutorialPanel.activeSelf)
            {
                GamePanelController.Hide(tutorialPanel);
            }
            else
            {
                ShowTutorialPage(0);
                GamePanelController.Show(tutorialPanel);
            }
        });
        CreateButtonLabel(buttonObject.transform, font, layout, Color.white);
    }

    private void CreateTutorialPanel(Transform canvas, Font font)
    {
        tutorialPanel = CreatePanel(canvas, "TutorialPanel", tutorialPanelLayout, new Color(0f, 0f, 0f, 0.85f));
        CreateText(tutorialPanel.transform, font, "TutorialTitle", new UIElementSettings
        {
            position = new Vector2(0f, 463f), size = new Vector2(700f, 60f), content = "遊戲教學", fontSize = 48
        }, Color.white, FontStyle.Bold, true);
        tutorialCloseButton = CreateMenuButton(tutorialPanel.transform, font, "TutorialCloseButton", new UIElementSettings
        {
            position = new Vector2(585f, 458f), size = new Vector2(90f, 70f), content = "X", fontSize = 40
        }, () => GamePanelController.Hide(tutorialPanel));
        tutorialImage = CreateImage(tutorialPanel.transform, "TutorialImage", new UIElementSettings
        {
            position = new Vector2(0f, -34f), size = new Vector2(1200f, 900f)
        }, Color.white);
        tutorialImage.preserveAspect = true;
        GameObject arrowObject = new GameObject("TutorialImageArrow", typeof(RectTransform), typeof(Image), typeof(Button));
        arrowObject.transform.SetParent(tutorialImage.transform, false);
        tutorialArrowRect = arrowObject.GetComponent<RectTransform>();
        Image arrowHitArea = arrowObject.GetComponent<Image>();
        arrowHitArea.color = Color.clear;
        Button arrowButton = arrowObject.GetComponent<Button>();
        arrowButton.targetGraphic = arrowHitArea;
        arrowButton.transition = Selectable.Transition.None;
        arrowButton.onClick.AddListener(() =>
        {
            GameAudio.PlayMenuButton();
            AdvanceTutorial();
        });
        tutorialNextButton = CreateMenuButton(tutorialPanel.transform, font, "TutorialNextButton", new UIElementSettings
        {
            position = new Vector2(350f, -465f), size = new Vector2(220f, 60f), content = "下一頁", fontSize = 30
        }, AdvanceTutorial);
        tutorialErrorText = CreateText(tutorialPanel.transform, font, "TutorialError", new UIElementSettings
        {
            size = new Vector2(700f, 60f), fontSize = 30
        }, Color.white, FontStyle.Bold, true);
        tutorialPanel.SetActive(false);
    }

    private void ShowInitialTutorial()
    {
        tutorialOriginalParent = tutorialPanel.transform.parent;
        tutorialOriginalSiblingIndex = tutorialPanel.transform.GetSiblingIndex();
        tutorialModalCanvas = new GameObject("InitialTutorialCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = tutorialModalCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = tutorialModalCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject blocker = new GameObject("TutorialInputBlocker", typeof(RectTransform), typeof(Image));
        blocker.transform.SetParent(tutorialModalCanvas.transform, false);
        RectTransform blockerRect = blocker.GetComponent<RectTransform>();
        blockerRect.anchorMin = Vector2.zero;
        blockerRect.anchorMax = Vector2.one;
        blockerRect.offsetMin = Vector2.zero;
        blockerRect.offsetMax = Vector2.zero;
        blocker.GetComponent<Image>().color = Color.clear;

        tutorialPanel.transform.SetParent(tutorialModalCanvas.transform, false);
        tutorialCloseButton.gameObject.SetActive(false);
        ShowTutorialPage(0);
        GamePanelController.Show(tutorialPanel);
    }

    private void AdvanceTutorial()
    {
        if (tutorialPage < tutorialPages.Length - 1)
        {
            ShowTutorialPage(tutorialPage + 1);
            return;
        }

        if (initialTutorialActive)
        {
            GameSaveData.CompleteInitialTutorial();
            RestoreAfterInitialTutorial();
        }
        GamePanelController.Hide(tutorialPanel);
    }

    private void RestoreAfterInitialTutorial()
    {
        if (!initialTutorialActive)
        {
            return;
        }

        initialTutorialActive = false;
        Time.timeScale = timeScaleBeforeTutorial;
        if (tutorialPanel != null && tutorialOriginalParent != null)
        {
            tutorialPanel.transform.SetParent(tutorialOriginalParent, false);
            tutorialPanel.transform.SetSiblingIndex(tutorialOriginalSiblingIndex);
            tutorialCloseButton.gameObject.SetActive(true);
        }
        if (tutorialModalCanvas != null)
        {
            Destroy(tutorialModalCanvas);
        }
    }

    private void ShowTutorialPage(int page)
    {
        if (page < 0 || page >= tutorialPages.Length)
        {
            return;
        }

        tutorialPage = page;
        if (tutorialPages[page] == null)
        {
            string resourceName = $"tutorial/{page + 1}";
            Texture2D texture = Resources.Load<Texture2D>(resourceName);
            if (texture != null)
            {
                tutorialPages[page] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
            else
            {
                Debug.LogError($"Could not load Assets/Resources/{resourceName}.png.", this);
            }
        }

        tutorialImage.sprite = tutorialPages[page];
        tutorialImage.enabled = tutorialImage.sprite != null;
        tutorialArrowRect.gameObject.SetActive(tutorialImage.enabled);
        tutorialArrowRect.anchorMin = new Vector2(0.91f, page == 1 ? 623f / 768f : page == 0 ? 43f / 768f : 26f / 768f);
        tutorialArrowRect.anchorMax = new Vector2(1f, page == 1 ? 725f / 768f : page == 0 ? 145f / 768f : 128f / 768f);
        tutorialArrowRect.offsetMin = Vector2.zero;
        tutorialArrowRect.offsetMax = Vector2.zero;
        tutorialErrorText.gameObject.SetActive(!tutorialImage.enabled);
        tutorialErrorText.text = $"第 {page + 1} 頁圖片載入失敗";
        tutorialNextButton.gameObject.SetActive(!tutorialImage.enabled);
        tutorialNextButton.interactable = true;
        tutorialNextButton.GetComponentInChildren<Text>().text = page == tutorialPages.Length - 1 ? "結束教學" : "下一頁";
    }

    private void ToggleShopPanel()
    {
        if (shopPanel.activeSelf)
        {
            GamePanelController.Hide(shopPanel);
        }
        else
        {
            GamePanelController.Show(shopPanel, CancelHoldSell);
            UpdateShopUI();
        }
    }

    private void ToggleGearMenu()
    {
        if (gearMenuPanel.activeSelf)
        {
            GamePanelController.Hide(gearMenuPanel);
        }
        else
        {
            GamePanelController.Show(gearMenuPanel);
        }
    }

    private void ShowSettings()
    {
        GamePanelController.Show(settingsPanel);
    }

    private void BackToGearMenu()
    {
        GamePanelController.Show(gearMenuPanel);
    }

    private void AddCheatWood()
    {
        if (treeManager == null)
        {
            Debug.LogError("無法增加木頭：找不到 TreeManager。", this);
            return;
        }

        if (GameSaveData.Wood > int.MaxValue - 100)
        {
            Debug.LogError("無法增加 100 木頭：已超過可儲存的數量上限。", this);
            return;
        }

        treeManager.AddStoredWood(100);
    }

    private Button CreateMenuButton(Transform parent, Font font, string objectName, UIElementSettings layout, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), layout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.32f, 0.25f, 0.15f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            GameAudio.PlayMenuButton();
            action();
        });
        CreateButtonLabel(buttonObject.transform, font, layout, Color.white);
        return button;
    }

    private void CreateShopPanel(Transform canvas, Font font)
    {
        shopPanel = CreatePanel(canvas, "ShopPanel", shopPanelLayout, new Color(0.035f, 0.055f, 0.045f, 0.96f));
        CreateExchangeRateDisplay(shopPanel.transform, font);
        rateTimerText = CreateText(shopPanel.transform, font, "RateTimer", rateTimerLayout, new Color(0.72f, 0.78f, 0.68f), FontStyle.Normal, true);

        GameObject buttonObject = new GameObject("ExchangeButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(shopPanel.transform, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), exchangeButtonLayout);
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.55f, 0.36f, 0.14f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.colors = new ColorBlock
        {
            normalColor = new Color(0.55f, 0.36f, 0.14f),
            highlightedColor = new Color(0.7f, 0.48f, 0.18f),
            pressedColor = new Color(0.38f, 0.24f, 0.1f),
            selectedColor = new Color(0.7f, 0.48f, 0.18f),
            disabledColor = new Color(0.24f, 0.25f, 0.21f),
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };
        button.onClick.AddListener(HandleExchangeButtonClick);
        AddExchangePointerTrigger(buttonObject, EventTriggerType.PointerDown, _ => BeginHoldSell());
        AddExchangePointerTrigger(buttonObject, EventTriggerType.PointerUp, _ => FinishHoldSell());
        AddExchangePointerTrigger(buttonObject, EventTriggerType.PointerExit, _ => CancelHoldSell());
        exchangeButton = button;
        CreateButtonLabel(buttonObject.transform, font, exchangeButtonLayout, Color.white);
        sellPercentButtons[0] = CreateSellPercentButton(shopPanel.transform, font, "Sell25PercentButton", sell25ButtonLayout, 0.25f);
        sellPercentButtons[1] = CreateSellPercentButton(shopPanel.transform, font, "Sell50PercentButton", sell50ButtonLayout, 0.5f);
        sellPercentButtons[2] = CreateSellPercentButton(shopPanel.transform, font, "Sell100PercentButton", sell100ButtonLayout, 1f);
        if (GamePanelStyle.Apply(shopPanel.GetComponent<Image>(), dark: true))
        {
            GamePanelStyle.ApplyTextContrast(shopPanel.transform);
        }
        shopPanel.SetActive(false);
    }

    private void CreateExchangeRateDisplay(Transform parent, Font font)
    {
        Color rateColor = new Color(0.95f, 0.83f, 0.56f);
        UIElementSettings textLayout = new UIElementSettings
        {
            anchor = exchangeRateLayout.anchor,
            position = exchangeRateLayout.position + new Vector2(0f, 28f),
            size = new Vector2(exchangeRateLayout.size.x, 48f),
            fontSize = 38
        };
        exchangeRateText = CreateText(
            parent,
            font,
            "ExchangeRateText",
            new UIElementSettings
            {
                anchor = textLayout.anchor,
                position = textLayout.position,
                size = textLayout.size,
                content = $"1 木頭 = {goldPerWood} 金幣",
                fontSize = textLayout.fontSize
            },
            rateColor,
            FontStyle.Bold,
            true);

        GameObject row = new GameObject("ExchangeRateDisplay", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        UIElementSettings iconRowLayout = new UIElementSettings
        {
            anchor = exchangeRateLayout.anchor,
            position = exchangeRateLayout.position + new Vector2(0f, -28f),
            size = new Vector2(exchangeRateLayout.size.x, 48f)
        };
        ApplyLayout(row.GetComponent<RectTransform>(), iconRowLayout);

        CreateText(row.transform, font, "WoodRateAmount", CreateExchangeItemLayout(-178f, new Vector2(54f, 48f), "1", 38), rateColor, FontStyle.Bold, true);
        CreateExchangeIcon(row.transform, font, "WoodRateIcon", "wood icon", new Vector2(-85f, 0f), new Vector2(44f, 44f), "木頭");
        CreateText(row.transform, font, "ExchangeEquals", CreateExchangeItemLayout(8f, new Vector2(54f, 48f), "=", 38), rateColor, FontStyle.Bold, true);
        exchangeRateIconAmountText = CreateText(
            row.transform,
            font,
            "GoldRateAmount",
            CreateExchangeItemLayout(90f, new Vector2(78f, 48f), goldPerWood.ToString(), 38),
            rateColor,
            FontStyle.Bold,
            true);
        CreateExchangeIcon(row.transform, font, "GoldRateIcon", "coin icon", new Vector2(183f, 0f), new Vector2(44f, 44f), "金幣");
    }

    private static UIElementSettings CreateExchangeItemLayout(float x, Vector2 size, string content, int fontSize)
    {
        return new UIElementSettings
        {
            anchor = new Vector2(0.5f, 0.5f),
            position = new Vector2(x, 0f),
            size = size,
            content = content,
            fontSize = fontSize
        };
    }

    private static void CreateExchangeIcon(Transform parent, Font font, string objectName, string resourceName, Vector2 position, Vector2 size, string fallbackLabel)
    {
        Texture2D texture = Resources.Load<Texture2D>(resourceName);
        UIElementSettings layout = CreateExchangeItemLayout(position.x, size, string.Empty, 0);
        if (texture == null)
        {
            layout.content = fallbackLabel;
            layout.fontSize = 24;
            CreateText(parent, font, $"{objectName}Fallback", layout, Color.white, FontStyle.Bold, true);
            return;
        }

        Image icon = CreateImage(parent, objectName, layout, Color.white);
        icon.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        icon.preserveAspect = true;
    }

    private Button CreateSellPercentButton(Transform parent, Font font, string objectName, UIElementSettings layout, float percentage)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        ApplyLayout(buttonObject.GetComponent<RectTransform>(), layout);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.32f, 0.25f, 0.15f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            GameAudio.PlayMenuButton();
            SellWoodPercentage(percentage);
        });
        CreateButtonLabel(buttonObject.transform, font, layout, Color.white);
        return button;
    }

    private void UpdateShopUI()
    {
        int storedWood = treeManager != null ? treeManager.WoodCount : 0;
        if (exchangeRateText != null)
        {
            exchangeRateText.text = $"1 木頭 = {goldPerWood} 金幣";
        }
        if (exchangeRateIconAmountText != null)
        {
            exchangeRateIconAmountText.text = goldPerWood.ToString();
        }
        if (rateTimerText != null)
        {
            rateTimerText.text = string.Format(rateTimerFormat, Mathf.CeilToInt(rateTimeRemaining));
        }
        if (exchangeButton != null)
        {
            exchangeButton.interactable = storedWood > 0;
        }
        foreach (Button button in sellPercentButtons)
        {
            if (button != null)
            {
                button.interactable = storedWood > 0;
            }
        }
    }

    private void HandleExchangeButtonClick()
    {
        if (ignoreNextExchangeClick)
        {
            ignoreNextExchangeClick = false;
            return;
        }

        ExchangeOneWood();
    }

    private void BeginHoldSell()
    {
        if (isHoldingExchange)
        {
            return;
        }

        isHoldingExchange = true;
        holdSaleOccurred = false;
        holdSellRoutine = StartCoroutine(HoldSellRoutine());
    }

    private IEnumerator HoldSellRoutine()
    {
        yield return new WaitForSecondsRealtime(holdSellStartDelay);
        float interval = holdSellStartInterval;

        while (isHoldingExchange)
        {
            if (!ExchangeOneWood())
            {
                holdSaleOccurred = true;
                break;
            }

            holdSaleOccurred = true;
            yield return new WaitForSecondsRealtime(interval);
            interval = Mathf.Max(holdSellMinimumInterval, interval * holdSellAcceleration);
        }

        isHoldingExchange = false;
        holdSellRoutine = null;
    }

    private void FinishHoldSell()
    {
        if (holdSaleOccurred)
        {
            ignoreNextExchangeClick = true;
        }

        StopHoldSell();
    }

    private void CancelHoldSell()
    {
        ignoreNextExchangeClick = false;
        holdSaleOccurred = false;
        StopHoldSell();
    }

    private void StopHoldSell()
    {
        isHoldingExchange = false;
        if (holdSellRoutine != null)
        {
            StopCoroutine(holdSellRoutine);
            holdSellRoutine = null;
        }
    }

    private static void AddExchangePointerTrigger(GameObject target, EventTriggerType eventType, UnityEngine.Events.UnityAction<BaseEventData> callback)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = target.AddComponent<EventTrigger>();
        }

        trigger.triggers ??= new List<EventTrigger.Entry>();
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(callback);
        trigger.triggers.Add(entry);
    }

    private bool ExchangeOneWood()
    {
        return ExchangeWoodAmount(1);
    }

    private void SellWoodPercentage(float percentage)
    {
        int storedWood = treeManager != null ? treeManager.WoodCount : 0;
        if (storedWood <= 0)
        {
            GameAudio.PlayError();
            UpdateShopUI();
            return;
        }

        int amount = Mathf.Clamp(Mathf.FloorToInt(storedWood * percentage), 1, storedWood);
        ExchangeWoodAmount(amount);
    }

    private bool ExchangeWoodAmount(int amount)
    {
        if (treeManager == null || !treeManager.TrySpendWood(amount))
        {
            GameAudio.PlayError();
            UpdateShopUI();
            return false;
        }

        AddGold(goldPerWood * amount);
        GameAudio.PlayExchange();
        UpdateShopUI();
        return true;
    }

    public bool TrySpendGold(int amount)
    {
        if (amount <= 0 || goldCount < amount)
        {
            return false;
        }

        goldCount -= amount;
        goldAmountText.text = goldCount.ToString();
        GameSaveData.SaveGold(goldCount);
        return true;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        goldCount += amount;
        if (goldAmountText != null)
        {
            goldAmountText.text = goldCount.ToString();
        }
        GameSaveData.SaveGold(goldCount);
    }

    private void SaveAndQuit()
    {
        int storedWood = treeManager != null ? treeManager.WoodCount : GameSaveData.Wood;
        GameSaveData.SaveResources(storedWood, goldCount);
        GameSaveData.QuitApplication();
    }

    private void ReturnToMenu()
    {
        int storedWood = treeManager != null ? treeManager.WoodCount : GameSaveData.Wood;
        GameSaveData.SaveResources(storedWood, goldCount);
        GameSceneTransition.LoadScene("menu");
    }

    private void OnApplicationQuit()
    {
        int storedWood = treeManager != null ? treeManager.WoodCount : GameSaveData.Wood;
        GameSaveData.SaveResources(storedWood, goldCount);
    }

    private void OnDisable()
    {
        CancelHoldSell();
        RestoreAfterInitialTutorial();
    }

    private static GameObject CreatePanel(Transform parent, string name, UIElementSettings layout, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        ApplyLayout(panel.GetComponent<RectTransform>(), layout);
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return panel;
    }

    private static Image CreateImage(Transform parent, string name, UIElementSettings layout, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        ApplyLayout(imageObject.GetComponent<RectTransform>(), layout);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(Transform parent, Font font, string name, UIElementSettings layout, Color color, FontStyle style, bool centered = false)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        ApplyLayout(textObject.GetComponent<RectTransform>(), layout);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = layout.content;
        text.fontSize = layout.fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void CreateButtonLabel(Transform parent, Font font, UIElementSettings buttonLayout, Color color)
    {
        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = buttonLayout.content;
        text.fontSize = buttonLayout.fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
    }

    private static void ApplyLayout(RectTransform rect, UIElementSettings layout)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = layout.anchor;
        rect.anchoredPosition = layout.position;
        rect.sizeDelta = layout.size;
    }

    private static Sprite CreateCoinSprite()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];
        Vector2 center = new Vector2(31.5f, 31.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                pixels[y * size + x] = distance > 30f ? new Color32(0, 0, 0, 0) : distance > 25f ? new Color32(188, 128, 34, 255) : new Color32(255, 202, 74, 255);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateGearSprite()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];
        Vector2 center = new Vector2(31.5f, 31.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new Vector2(x, y) - center;
                float radius = offset.magnitude;
                float angle = Mathf.Atan2(offset.y, offset.x);
                float toothAngle = Mathf.Repeat(angle + Mathf.PI, Mathf.PI / 4f) - Mathf.PI / 8f;
                bool visible = (radius >= 19f && radius <= 25f || Mathf.Abs(toothAngle) < 0.105f && radius < 31f) && radius >= 9f;
                pixels[y * size + x] = visible ? new Color32(235, 225, 200, 255) : new Color32(0, 0, 0, 0);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }
}