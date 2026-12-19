using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GameAudio : MonoBehaviour
{
    private const string MusicVolumeKey = "TreeIdle.MusicVolume";
    private const string MasterVolumeKey = "TreeIdle.MasterVolume";
    private const string SoundVolumeKey = "TreeIdle.SoundVolume";
    private const float DefaultMusicVolume = 0.5f;
    private const float DefaultMasterVolume = 1f;
    private const float DefaultSoundVolume = 1f;
    private static GameAudio instance;

    [Header("Background Music")]
    [SerializeField] private AudioClip[] backgroundMusicClips;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;

    [Header("UI Sounds")]
    [SerializeField] private AudioClip menuButtonClip;
    [SerializeField, Range(0f, 2f)] private float menuButtonVolumeScale = 1.5f;
    [SerializeField] private AudioClip upgradeButtonClip;
    [SerializeField, Range(0f, 2f)] private float upgradeButtonVolumeScale = 1.5f;
    [SerializeField] private AudioClip transitionClip;
    [SerializeField] private AudioClip[] exchangeClips;
    [SerializeField] private AudioClip errorClip;

    [Header("World Sounds")]
    [SerializeField] private AudioClip[] leafClips;
    [SerializeField] private AudioClip treeChoppedClip;
    [SerializeField] private AudioClip restockClip;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    private AudioSource musicSource;
    private AudioSource soundSource;
    private int currentBackgroundMusicIndex = -1;

    public static float MusicVolume => instance != null
        ? instance.musicVolume
        : PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume);
    public static float MasterVolume => instance != null
        ? instance.masterVolume
        : PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume);
    public static float SoundVolume => instance != null
        ? instance.soundVolume
        : PlayerPrefs.GetFloat(SoundVolumeKey, DefaultSoundVolume);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        instance = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume));
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, masterVolume));
        soundVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SoundVolumeKey, soundVolume));
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = false;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume * masterVolume;

        soundSource = gameObject.AddComponent<AudioSource>();
        soundSource.playOnAwake = false;
        soundSource.loop = false;
        soundSource.spatialBlend = 0f;
        soundSource.volume = soundVolume * masterVolume;

        if (backgroundMusicClips != null && backgroundMusicClips.Length > 0)
        {
            int randomStartIndex = UnityEngine.Random.Range(0, backgroundMusicClips.Length);
            PlayBackgroundMusicFrom(randomStartIndex);
        }
    }

    private void Update()
    {
        if (musicSource == null || backgroundMusicClips == null || backgroundMusicClips.Length == 0)
        {
            return;
        }

        if (!musicSource.isPlaying && currentBackgroundMusicIndex >= 0)
        {
            PlayBackgroundMusicFrom((currentBackgroundMusicIndex + 1) % backgroundMusicClips.Length);
        }
    }

    private void PlayBackgroundMusicFrom(int startIndex)
    {
        if (backgroundMusicClips == null || backgroundMusicClips.Length == 0)
        {
            return;
        }

        for (int offset = 0; offset < backgroundMusicClips.Length; offset++)
        {
            int index = (startIndex + offset) % backgroundMusicClips.Length;
            AudioClip clip = backgroundMusicClips[index];
            if (clip == null)
            {
                continue;
            }

            currentBackgroundMusicIndex = index;
            musicSource.clip = clip;
            musicSource.Play();
            return;
        }

        currentBackgroundMusicIndex = -1;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public static void PlayMenuButton()
    {
        Play(instance != null ? instance.menuButtonClip : null, instance != null ? instance.menuButtonVolumeScale : 1f);
    }

    public static void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MusicVolumeKey, volume);
        PlayerPrefs.Save();

        if (instance != null)
        {
            instance.musicVolume = volume;
            if (instance.musicSource != null)
            {
                instance.musicSource.volume = volume * instance.masterVolume;
            }
        }
    }

    public static void SetMasterVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MasterVolumeKey, volume);
        PlayerPrefs.Save();

        if (instance != null)
        {
            instance.masterVolume = volume;
            if (instance.musicSource != null)
            {
                instance.musicSource.volume = instance.musicVolume * volume;
            }
            if (instance.soundSource != null)
            {
                instance.soundSource.volume = instance.soundVolume * volume;
            }
        }
    }

    public static void SetSoundVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(SoundVolumeKey, volume);
        PlayerPrefs.Save();

        if (instance != null)
        {
            instance.soundVolume = volume;
            if (instance.soundSource != null)
            {
                instance.soundSource.volume = instance.masterVolume * volume;
            }
        }
    }

    public static void PlayUpgradeButton()
    {
        Play(instance != null ? instance.upgradeButtonClip : null, instance != null ? instance.upgradeButtonVolumeScale : 1f);
    }

    public static void PlayTransition()
    {
        Play(instance != null ? instance.transitionClip : null);
    }

    public static void PlayExchange()
    {
        PlayRandom(instance != null ? instance.exchangeClips : null);
    }

    public static void PlayError()
    {
        Play(instance != null ? instance.errorClip : null);
    }

    public static void PlayLeaf()
    {
        PlayRandom(instance != null ? instance.leafClips : null);
    }

    public static void PlayTreeChopped()
    {
        Play(instance != null ? instance.treeChoppedClip : null);
    }

    public static void PlayRestock()
    {
        Play(instance != null ? instance.restockClip : null);
    }

    private static void PlayRandom(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
        {
            return;
        }

            Play(clips[UnityEngine.Random.Range(0, clips.Length)]);
    }

    private static void Play(AudioClip clip)
    {
        Play(clip, 1f);
    }

    private static void Play(AudioClip clip, float volumeScale)
    {
        if (instance != null && clip != null && instance.soundSource != null)
        {
            instance.soundSource.PlayOneShot(clip, volumeScale);
        }
    }
}

internal static class RuntimeGameSettings
{
    private const string DisplayModeKey = "TreeIdle.DisplayMode";
    private const string ResolutionWidthKey = "TreeIdle.ResolutionWidth";
    private const string ResolutionHeightKey = "TreeIdle.ResolutionHeight";
    private const string FrameRateKey = "TreeIdle.FrameRate";
    private const string QualityKey = "TreeIdle.Quality";
    private static readonly int[] FrameRates = { 30, 60, -1 };
    private static readonly string[] FrameRateLabels = { "30 FPS", "60 FPS", "不限" };
    private static readonly string[] DisplayModeLabels = { "全螢幕", "無邊框", "視窗化" };
    private static readonly string[] QualityLabels = { "低", "中", "高" };
    private static bool initialized;
    private static int displayModeIndex;
    private static int frameRateIndex = 1;
    private static int qualityIndex = 1;
    private static int resolutionIndex;
    private static List<ResolutionOption> resolutions;

    private struct ResolutionOption
    {
        public int Width;
        public int Height;

        public ResolutionOption(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public override string ToString() => $"{Width} x {Height}";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        initialized = false;
        resolutions = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedSettingsBeforeSceneLoad()
    {
        Initialize();
    }

    public static void CreateControls(Transform parent, Font font, Color accentColor, Color buttonColor)
    {
        Initialize();

        CreateSliderRow(parent, font, "MasterVolume", "主音量", 245f, GameAudio.MasterVolume, GameAudio.SetMasterVolume, accentColor, buttonColor);
        CreateSliderRow(parent, font, "MusicVolume", "背景音樂", 160f, GameAudio.MusicVolume, GameAudio.SetMusicVolume, accentColor, buttonColor);
        CreateSliderRow(parent, font, "SoundVolume", "音效", 75f, GameAudio.SoundVolume, GameAudio.SetSoundVolume, accentColor, buttonColor);

        CreateSegmentedRow(parent, font, "DisplayMode", "顯示模式", -20f, DisplayModeLabels, () => displayModeIndex, SetDisplayMode, accentColor, buttonColor);
        CreateResolutionRow(parent, font, accentColor, buttonColor);
        CreateSegmentedRow(parent, font, "FrameRate", "FPS 上限", -215f, FrameRateLabels, () => frameRateIndex, SetFrameRate, accentColor, buttonColor);
        CreateSegmentedRow(parent, font, "Quality", "畫質", -315f, QualityLabels, () => qualityIndex, SetQuality, accentColor, buttonColor);
    }

    public static void ApplyLightPanelTextStyle(Transform panel)
    {
        foreach (Text text in panel.GetComponentsInChildren<Text>(true))
        {
            if (text.GetComponentInParent<Button>() == null && text.GetComponentInParent<Dropdown>() == null)
            {
                text.color = new Color(0.08f, 0.04f, 0.02f);
                text.fontStyle = FontStyle.Bold;
            }
        }
    }

    private static void Initialize()
    {
        if (initialized)
        {
            return;
        }

        resolutions = GetAvailableResolutions();
        displayModeIndex = PlayerPrefs.GetInt(DisplayModeKey, GetCurrentDisplayModeIndex());
        displayModeIndex = Mathf.Clamp(displayModeIndex, 0, DisplayModeLabels.Length - 1);
        int savedWidth = PlayerPrefs.GetInt(ResolutionWidthKey, Screen.width);
        int savedHeight = PlayerPrefs.GetInt(ResolutionHeightKey, Screen.height);
        resolutionIndex = FindResolutionIndex(savedWidth, savedHeight);
        frameRateIndex = Mathf.Clamp(PlayerPrefs.GetInt(FrameRateKey, 1), 0, FrameRates.Length - 1);
        qualityIndex = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, GetCurrentQualityIndex()), 0, QualityLabels.Length - 1);
        initialized = true;

        if (PlayerPrefs.HasKey(DisplayModeKey) || PlayerPrefs.HasKey(ResolutionWidthKey))
        {
            ApplyDisplaySettings();
        }
        ApplyFrameRate();
        if (PlayerPrefs.HasKey(QualityKey))
        {
            ApplyQuality();
        }
    }

    private static List<ResolutionOption> GetAvailableResolutions()
    {
        List<ResolutionOption> result = new List<ResolutionOption>();
        foreach (Resolution resolution in Screen.resolutions)
        {
            AddResolutionIfMissing(result, resolution.width, resolution.height);
        }
        AddResolutionIfMissing(result, Screen.width, Screen.height);
        if (result.Count == 0)
        {
            result.Add(new ResolutionOption(1280, 720));
            result.Add(new ResolutionOption(1920, 1080));
        }
        result.Sort((left, right) => left.Width != right.Width
            ? left.Width.CompareTo(right.Width)
            : left.Height.CompareTo(right.Height));
        return result;
    }

    private static void AddResolutionIfMissing(List<ResolutionOption> options, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }
        foreach (ResolutionOption option in options)
        {
            if (option.Width == width && option.Height == height)
            {
                return;
            }
        }
        options.Add(new ResolutionOption(width, height));
    }

    private static int FindResolutionIndex(int width, int height)
    {
        for (int index = 0; index < resolutions.Count; index++)
        {
            if (resolutions[index].Width == width && resolutions[index].Height == height)
            {
                return index;
            }
        }
        return Mathf.Clamp(resolutions.Count - 1, 0, resolutions.Count - 1);
    }

    private static int GetCurrentDisplayModeIndex()
    {
        switch (Screen.fullScreenMode)
        {
            case FullScreenMode.ExclusiveFullScreen: return 0;
            case FullScreenMode.FullScreenWindow: return 1;
            default: return 2;
        }
    }

    private static FullScreenMode GetFullScreenMode(int modeIndex)
    {
        switch (modeIndex)
        {
            case 0: return FullScreenMode.ExclusiveFullScreen;
            case 1: return FullScreenMode.FullScreenWindow;
            default: return FullScreenMode.Windowed;
        }
    }

    private static int GetCurrentQualityIndex()
    {
        string[] names = QualitySettings.names;
        int currentIndex = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, names.Length - 1);
        string currentName = names.Length > 0 ? names[currentIndex].ToLowerInvariant() : "";
        if (currentName == "low") return 0;
        if (currentName == "medium") return 1;
        return 2;
    }

    private static int GetUnityQualityLevel(int tier)
    {
        string targetName = QualityLabels[Mathf.Clamp(tier, 0, QualityLabels.Length - 1)];
        string englishName = tier == 0 ? "low" : tier == 1 ? "medium" : "high";
        string[] names = QualitySettings.names;
        for (int index = 0; index < names.Length; index++)
        {
            if (string.Equals(names[index], englishName, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }
        return Mathf.Clamp(tier + 1, 0, Mathf.Max(0, names.Length - 1));
    }

    private static void SetDisplayMode(int value)
    {
        displayModeIndex = value;
        PlayerPrefs.SetInt(DisplayModeKey, value);
        PlayerPrefs.Save();
        ApplyDisplaySettings();
    }

    private static void SetResolution(int index)
    {
        if (index < 0 || index >= resolutions.Count)
        {
            Debug.LogError($"Invalid resolution index: {index}");
            return;
        }

        resolutionIndex = index;
        ResolutionOption resolution = resolutions[resolutionIndex];
        PlayerPrefs.SetInt(ResolutionWidthKey, resolution.Width);
        PlayerPrefs.SetInt(ResolutionHeightKey, resolution.Height);
        PlayerPrefs.Save();
        ApplyDisplaySettings();
    }

    private static void ApplyDisplaySettings()
    {
        ResolutionOption resolution = resolutions[resolutionIndex];
        Screen.SetResolution(resolution.Width, resolution.Height, GetFullScreenMode(displayModeIndex));
    }

    private static void SetFrameRate(int value)
    {
        frameRateIndex = value;
        PlayerPrefs.SetInt(FrameRateKey, value);
        PlayerPrefs.Save();
        ApplyFrameRate();
    }

    private static void ApplyFrameRate()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FrameRates[frameRateIndex];
    }

    private static void SetQuality(int value)
    {
        qualityIndex = value;
        PlayerPrefs.SetInt(QualityKey, value);
        PlayerPrefs.Save();
        ApplyQuality();
    }

    private static void ApplyQuality()
    {
        QualitySettings.SetQualityLevel(GetUnityQualityLevel(qualityIndex), true);
        ApplyFrameRate();
    }

    private static void CreateSliderRow(Transform parent, Font font, string id, string label, float y, float initialValue, Action<float> onValueChanged, Color accentColor, Color buttonColor)
    {
        CreateText(parent, font, $"{id}Label", label, new Vector2(-355f, y), new Vector2(240f, 34f), Color.white, 26);
        GameObject sliderObject = new GameObject($"{id}Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        SetRect(sliderObject.GetComponent<RectTransform>(), new Vector2(100f, y), new Vector2(420f, 24f));
        Image track = sliderObject.GetComponent<Image>();
        track.color = buttonColor;
        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = Mathf.Clamp01(initialValue);
        slider.direction = Slider.Direction.LeftToRight;
        slider.transition = Selectable.Transition.None;
        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(sliderObject.transform, false);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = handleRect.anchorMax = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(26f, 38f);
        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.color = accentColor;
        slider.targetGraphic = handleImage;
        slider.handleRect = handleRect;
        Text valueText = CreateText(parent, font, $"{id}Value", $"{Mathf.RoundToInt(slider.value * 100f)}%", new Vector2(405f, y), new Vector2(90f, 34f), accentColor, 24);
        slider.onValueChanged.AddListener(value =>
        {
            onValueChanged(value);
            valueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        });
    }

    private static void CreateSegmentedRow(Transform parent, Font font, string id, string label, float y, string[] options, Func<int> getSelected, Action<int> setSelected, Color accentColor, Color buttonColor)
    {
        CreateText(parent, font, $"{id}Label", label, new Vector2(-355f, y), new Vector2(240f, 34f), Color.white, 26);
        Button[] buttons = new Button[options.Length];
        float buttonWidth = 138f;
        float gap = 12f;
        float startX = -((buttonWidth + gap) * (options.Length - 1)) * 0.5f;
        for (int index = 0; index < options.Length; index++)
        {
            int optionIndex = index;
            buttons[index] = CreateButton(parent, font, $"{id}Option{index}", options[index], new Vector2(startX + index * (buttonWidth + gap), y), new Vector2(buttonWidth, 44f), buttonColor, Color.white);
            buttons[index].onClick.AddListener(() =>
            {
                GameAudio.PlayMenuButton();
                setSelected(optionIndex);
                UpdateSegmentSelection(buttons, getSelected(), accentColor, buttonColor);
            });
        }
        UpdateSegmentSelection(buttons, getSelected(), accentColor, buttonColor);
    }

    private static void CreateResolutionRow(Transform parent, Font font, Color accentColor, Color buttonColor)
    {
        CreateText(parent, font, "ResolutionLabel", "解析度", new Vector2(-355f, -150f), new Vector2(240f, 34f), Color.white, 26);
        GameObject dropdownObject = new GameObject("ResolutionDropdown", typeof(RectTransform), typeof(Image), typeof(Dropdown));
        dropdownObject.transform.SetParent(parent, false);
        SetRect(dropdownObject.GetComponent<RectTransform>(), new Vector2(105f, -150f), new Vector2(420f, 44f));
        Image background = dropdownObject.GetComponent<Image>();
        background.color = buttonColor;
        Dropdown dropdown = dropdownObject.GetComponent<Dropdown>();
        dropdown.targetGraphic = background;
        dropdown.transition = Selectable.Transition.None;
        dropdown.captionText = CreateText(dropdownObject.transform, font, "Value", "", new Vector2(-18f, 0f), new Vector2(360f, 44f), Color.white, 24);
        CreateText(dropdownObject.transform, font, "Arrow", "▼", new Vector2(180f, 0f), new Vector2(40f, 44f), Color.white, 24);

        GameObject templateObject = new GameObject("Template", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        templateObject.transform.SetParent(dropdownObject.transform, false);
        RectTransform template = templateObject.GetComponent<RectTransform>();
        template.anchorMin = new Vector2(0f, 0f);
        template.anchorMax = new Vector2(1f, 0f);
        template.pivot = new Vector2(0.5f, 1f);
        template.anchoredPosition = Vector2.zero;
        template.sizeDelta = new Vector2(0f, 234f);
        templateObject.GetComponent<Image>().color = buttonColor;

        GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewportObject.transform.SetParent(templateObject.transform, false);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-20f, 0f);

        GameObject contentObject = new GameObject("Content", typeof(RectTransform));
        contentObject.transform.SetParent(viewport, false);
        RectTransform content = contentObject.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 48f);
        ScrollRect scroll = templateObject.GetComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 36f;

        GameObject scrollbarObject = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        scrollbarObject.transform.SetParent(templateObject.transform, false);
        RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = Vector2.one;
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.sizeDelta = new Vector2(20f, 0f);
        scrollbarRect.anchoredPosition = Vector2.zero;
        Image scrollbarBackground = scrollbarObject.GetComponent<Image>();
        scrollbarBackground.color = buttonColor;
        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(scrollbarObject.transform, false);
        RectTransform scrollbarHandle = handleObject.GetComponent<RectTransform>();
        scrollbarHandle.anchorMin = Vector2.zero;
        scrollbarHandle.anchorMax = Vector2.one;
        scrollbarHandle.offsetMin = Vector2.zero;
        scrollbarHandle.offsetMax = Vector2.zero;
        Image scrollbarHandleImage = handleObject.GetComponent<Image>();
        scrollbarHandleImage.color = accentColor;
        Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = scrollbarHandleImage;
        scrollbar.handleRect = scrollbarHandle;
        scroll.verticalScrollbar = scrollbar;

        GameObject itemObject = new GameObject("Item", typeof(RectTransform), typeof(Image), typeof(Toggle));
        itemObject.transform.SetParent(content, false);
        RectTransform item = itemObject.GetComponent<RectTransform>();
        item.anchorMin = new Vector2(0f, 0.5f);
        item.anchorMax = new Vector2(1f, 0.5f);
        item.sizeDelta = new Vector2(0f, 48f);
        Image itemBackground = itemObject.GetComponent<Image>();
        itemBackground.color = buttonColor;
        Toggle itemToggle = itemObject.GetComponent<Toggle>();
        itemToggle.targetGraphic = itemBackground;
        GameObject selectedObject = new GameObject("Selected", typeof(RectTransform), typeof(Image));
        selectedObject.transform.SetParent(item, false);
        RectTransform selectedRect = selectedObject.GetComponent<RectTransform>();
        selectedRect.anchorMin = Vector2.zero;
        selectedRect.anchorMax = Vector2.one;
        selectedRect.offsetMin = Vector2.zero;
        selectedRect.offsetMax = Vector2.zero;
        Image selectedImage = selectedObject.GetComponent<Image>();
        selectedImage.color = accentColor;
        selectedImage.raycastTarget = false;
        itemToggle.graphic = selectedImage;
        Text itemText = CreateText(item, font, "ItemLabel", "", Vector2.zero, new Vector2(400f, 48f), Color.white, 24);

        dropdown.template = template;
        dropdown.itemText = itemText;
        List<string> options = new List<string>();
        foreach (ResolutionOption resolution in resolutions)
        {
            options.Add(resolution.ToString());
        }
        dropdown.AddOptions(options);
        dropdown.SetValueWithoutNotify(resolutionIndex);
        dropdown.RefreshShownValue();
        dropdown.onValueChanged.AddListener(index =>
        {
            GameAudio.PlayMenuButton();
            SetResolution(index);
        });
        templateObject.SetActive(false);
    }

    private static void UpdateSegmentSelection(Button[] buttons, int selected, Color selectedColor, Color normalColor)
    {
        for (int index = 0; index < buttons.Length; index++)
        {
            buttons[index].GetComponent<Image>().color = index == selected ? selectedColor : normalColor;
        }
    }

    private static Button CreateButton(Transform parent, Font font, string name, string label, Vector2 position, Vector2 size, Color background, Color foreground)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        SetRect(buttonObject.GetComponent<RectTransform>(), position, size);
        Image image = buttonObject.GetComponent<Image>();
        image.color = background;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        CreateText(buttonObject.transform, font, "Label", label, Vector2.zero, size, foreground, 24, true);
        return button;
    }

    private static Text CreateText(Transform parent, Font font, string name, string value, Vector2 position, Vector2 size, Color color, int fontSize, bool raycastTarget = false)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        SetRect(textObject.GetComponent<RectTransform>(), position, size);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = raycastTarget;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}