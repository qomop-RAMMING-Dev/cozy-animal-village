using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 설정 화면 프리팹(행 3종 + SettingsView)을 만들고 Title 씬의 빈 설정 패널을 교체하는 일회성 빌더.
// 실행: unity command script run --file AgentScripts/BuildSettingsUI.cs --entry BuildSettingsUI.All
public static class BuildSettingsUI
{
    const string PREFAB_DIR = "Assets/_Project/03_Prefabs/UI/";
    const string SPRITE_DIR = "Assets/_Project/06_UI/Sprites/";
    const string FONT_PATH = "Assets/_Project/06_UI/Fonts/HSHwalgongGulim/HSHwalgongGulim-Bold SDF.asset";
    const string TITLE_SCENE = "Assets/_Project/01_Scenes/Title.unity";

    // ApplyCozyTheme과 같은 팔레트
    static readonly Color Cream = new Color(1f, 0.965f, 0.898f, 1f);
    static readonly Color Beige = new Color(0.92f, 0.86f, 0.77f, 1f);
    static readonly Color Honey = new Color(0.965f, 0.78f, 0.48f, 1f);
    static readonly Color Wood = new Color(0.36f, 0.25f, 0.2f, 1f);
    static readonly Color WoodFaint = new Color(0.36f, 0.25f, 0.2f, 0.12f);
    static readonly Color WoodSoft = new Color(0.36f, 0.25f, 0.2f, 0.25f);
    static readonly Color WoodMuted = new Color(0.36f, 0.25f, 0.2f, 0.6f);
    static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

    const float ROW_HEIGHT = 100f;

    static Sprite _pill, _panel;
    static TMP_FontAsset _font;
    static readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();

    public static string All()
    {
        Log.Clear();
        var title = EditorSceneManager.GetActiveScene();
        if (title.path != TITLE_SCENE) return "Title 씬을 열고 실행하세요.";
        if (title.isDirty) return "Title 씬에 저장 안 된 변경이 있어 중단합니다.";

        _pill = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_DIR + "UI_Pill.png");
        _panel = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_DIR + "UI_RoundedPanel.png");
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
        if (_pill == null || _panel == null || _font == null) return "스프라이트 또는 폰트를 찾지 못했습니다.";

        var sliderRow = SavePrefab(BuildSliderRow(), "SettingSliderRow");
        var toggleRow = SavePrefab(BuildToggleRow(), "SettingToggleRow");
        var dropdownRow = SavePrefab(BuildDropdownRow(), "SettingDropdownRow");
        var view = SavePrefab(BuildSettingsView(sliderRow, toggleRow, dropdownRow), "SettingsView");

        ReplaceTitlePanel(view);
        AssetDatabase.SaveAssets();
        return Log.ToString();
    }

    // ---------- 행 프리팹 ----------

    static GameObject BuildRowBase(string name)
    {
        var row = UI(name, null);
        Img(row, _pill, Beige, false);
        var layout = row.AddComponent<LayoutElement>();
        layout.minHeight = ROW_HEIGHT;
        layout.preferredHeight = ROW_HEIGHT;

        var label = UI("[Text (TMP)] Label", row.transform);
        Place(label, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(700f, 60f));
        Text(label, "항목", 34f, Wood, TextAlignmentOptions.MidlineLeft);
        return row;
    }

    static GameObject BuildSliderRow()
    {
        var row = BuildRowBase("SettingSliderRow");

        var value = UI("[Text (TMP)] ValueText", row.transform);
        Place(value, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-520f, 0f), new Vector2(120f, 60f));
        var valueText = Text(value, "10", 34f, Wood, TextAlignmentOptions.MidlineRight);

        var sliderGo = UI("[Slider] Slider", row.transform);
        Place(sliderGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(420f, 48f));
        var slider = sliderGo.AddComponent<Slider>();

        var background = UI("Background", sliderGo.transform);
        Stretch(background, 0f, 0f, 14f, 14f);
        Img(background, _pill, WoodFaint);

        var fillArea = UI("Fill Area", sliderGo.transform);
        Stretch(fillArea, 0f, 24f, 14f, 14f);
        var fill = UI("Fill", fillArea.transform);
        Stretch(fill, 0f, -24f, 0f, 0f);
        Img(fill, _pill, Honey);

        var handleArea = UI("Handle Slide Area", sliderGo.transform);
        Stretch(handleArea, 24f, 24f, 0f, 0f);
        var handle = UI("Handle", handleArea.transform);
        // Slider가 손잡이를 세로로 늘려(anchor y 0~1) 높이를 맞추므로 세로 크기는 0으로 둠.
        Place(handle, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 0f));
        var handleImage = Img(handle, _pill, Honey);
        var dot = UI("Dot", handle.transform);
        Place(dot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
        Img(dot, _pill, Cream, false);

        slider.fillRect = (RectTransform)fill.transform;
        slider.handleRect = (RectTransform)handle.transform;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 10f;
        slider.wholeNumbers = true;
        slider.value = 10f;

        var rowView = row.AddComponent<SettingSliderRow>();
        Set(rowView, "_slider", slider);
        Set(rowView, "_valueText", valueText);
        return row;
    }

    static GameObject BuildToggleRow()
    {
        var row = BuildRowBase("SettingToggleRow");

        var switchGo = UI("[Toggle] Switch", row.transform);
        Place(switchGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(112f, 56f));
        var background = Img(switchGo, _pill, WoodSoft);

        var knob = UI("Knob", switchGo.transform);
        Place(knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-28f, 0f), new Vector2(44f, 44f));
        Img(knob, _pill, Cream, false);

        var toggle = switchGo.AddComponent<Toggle>();
        toggle.transition = Selectable.Transition.None;
        toggle.targetGraphic = background;
        toggle.graphic = null;
        toggle.isOn = false;

        var view = switchGo.AddComponent<SettingToggleSwitch>();
        Set(view, "_knob", knob.transform);
        Set(view, "_background", background);
        SetColor(view, "_onColor", Honey);
        SetColor(view, "_offColor", WoodSoft);
        SetFloat(view, "_knobOffset", 28f);
        return row;
    }

    static GameObject BuildDropdownRow()
    {
        var row = BuildRowBase("SettingDropdownRow");

        var resources = new TMP_DefaultControls.Resources
        {
            standard = _pill, background = _pill, inputField = _pill, knob = _pill,
            checkmark = _pill, dropdown = _pill, mask = _panel,
        };
        var dropdownGo = TMP_DefaultControls.CreateDropdown(resources);
        dropdownGo.name = "[Dropdown] Dropdown";
        dropdownGo.transform.SetParent(row.transform, false);
        Place(dropdownGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(500f, 72f));
        dropdownGo.GetComponent<Image>().color = WoodFaint;

        var dropdown = dropdownGo.GetComponent<TMP_Dropdown>();

        // 표시 글자
        var caption = (TextMeshProUGUI)dropdown.captionText;
        Restyle(caption, 30f, Wood, TextAlignmentOptions.Center);
        var captionRt = caption.rectTransform;
        captionRt.offsetMin = new Vector2(24f, 0f);
        captionRt.offsetMax = new Vector2(-64f, 0f);

        // 오른쪽 화살표: 원 + 삼각형 글자
        var arrow = dropdownGo.transform.Find("Arrow").gameObject;
        Place(arrow, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(44f, 44f));
        var arrowImage = arrow.GetComponent<Image>();
        arrowImage.sprite = _pill;
        arrowImage.type = Image.Type.Sliced;
        arrowImage.color = WoodFaint;
        var arrowText = UI("[Text (TMP)] Glyph", arrow.transform);
        Stretch(arrowText, 0f, 0f, 0f, 0f);
        Text(arrowText, Glyph('▼', "v"), 20f, Wood, TextAlignmentOptions.Center);

        // 펼친 목록: 어두운 판 위에 밝은 글자, 선택 항목은 꿀색
        var template = (RectTransform)dropdown.template;
        template.anchoredPosition = new Vector2(0f, -10f);
        template.sizeDelta = new Vector2(0f, 330f);
        var templateImage = template.GetComponent<Image>();
        templateImage.sprite = _panel;
        templateImage.color = Wood;

        var scrollRect = template.GetComponent<ScrollRect>();
        if (scrollRect.verticalScrollbar != null)
        {
            Object.DestroyImmediate(scrollRect.verticalScrollbar.gameObject);
            scrollRect.verticalScrollbar = null;
        }
        scrollRect.scrollSensitivity = 30f;

        var viewport = (RectTransform)template.Find("Viewport");
        viewport.offsetMin = new Vector2(10f, 10f);
        viewport.offsetMax = new Vector2(-10f, -10f);

        var item = (RectTransform)viewport.Find("Content/Item");
        item.sizeDelta = new Vector2(item.sizeDelta.x, 64f);
        var content = (RectTransform)item.parent;
        content.sizeDelta = new Vector2(content.sizeDelta.x, 64f);

        var itemToggle = item.GetComponent<Toggle>();
        var itemBackground = item.Find("Item Background").GetComponent<Image>();
        itemBackground.sprite = _pill;
        itemBackground.type = Image.Type.Sliced;
        itemBackground.color = Honey;
        var colors = itemToggle.colors;
        colors.normalColor = Clear;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.45f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.7f);
        colors.selectedColor = new Color(1f, 1f, 1f, 0.45f);
        itemToggle.colors = colors;

        var checkmark = (RectTransform)item.Find("Item Checkmark");
        checkmark.anchorMin = Vector2.zero;
        checkmark.anchorMax = Vector2.one;
        checkmark.offsetMin = new Vector2(4f, 4f);
        checkmark.offsetMax = new Vector2(-4f, -4f);
        var checkImage = checkmark.GetComponent<Image>();
        checkImage.sprite = _pill;
        checkImage.type = Image.Type.Sliced;
        checkImage.color = Honey;

        var itemLabel = item.Find("Item Label").GetComponent<TextMeshProUGUI>();
        Restyle(itemLabel, 30f, Cream, TextAlignmentOptions.Center);
        itemLabel.rectTransform.offsetMin = new Vector2(16f, 0f);
        itemLabel.rectTransform.offsetMax = new Vector2(-16f, 0f);

        dropdown.ClearOptions();
        return row;
    }

    // ---------- 설정 화면 ----------

    static GameObject BuildSettingsView(GameObject sliderRow, GameObject toggleRow, GameObject dropdownRow)
    {
        var root = UI("[Panel] SettingsView", null);
        Stretch(root, 0f, 0f, 0f, 0f);
        Img(root, null, Cream);

        // 왼쪽 위 제목
        var caption = UI("[Text (TMP)] CaptionText", root.transform);
        Place(caption, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -36f), new Vector2(300f, 36f));
        Text(caption, "설정", 28f, WoodMuted, TextAlignmentOptions.MidlineLeft);
        var tabTitle = UI("[Text (TMP)] TabTitleText", root.transform);
        Place(tabTitle, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -72f), new Vector2(400f, 56f));
        var tabTitleText = Text(tabTitle, "조작", 44f, Wood, TextAlignmentOptions.MidlineLeft);

        // 가운데 위 탭 바
        var tabBar = UI("[Group] TabBar", root.transform);
        Place(tabBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(560f, 96f));
        Img(tabBar, _pill, Wood);
        var barLayout = tabBar.AddComponent<HorizontalLayoutGroup>();
        barLayout.padding = new RectOffset(12, 12, 12, 12);
        barLayout.spacing = 8f;
        barLayout.childControlWidth = true;
        barLayout.childControlHeight = true;
        barLayout.childForceExpandWidth = true;
        barLayout.childForceExpandHeight = true;
        var group = tabBar.AddComponent<ToggleGroup>();
        group.allowSwitchOff = false;

        string[] tabNames = { "조작", "화면", "사운드" };
        var tabToggles = new Toggle[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
            tabToggles[i] = BuildTab(tabBar.transform, tabNames[i], group, i == 0);

        // 오른쪽 위 닫기
        var close = UI("[Button] CloseButton", root.transform);
        Place(close, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(96f, 96f));
        var closeImage = Img(close, _pill, Wood);
        closeImage.pixelsPerUnitMultiplier = 0.64f;  // 모서리 반경을 키워 96px 정사각형을 원으로 보이게 함
        var closeButton = close.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        var closeColors = closeButton.colors;
        closeColors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        closeColors.selectedColor = Color.white;
        closeButton.colors = closeColors;
        var closeLabel = UI("[Text (TMP)] Label", close.transform);
        Stretch(closeLabel, 0f, 0f, 0f, 0f);
        Text(closeLabel, Glyph('✕', "X"), 44f, Cream, TextAlignmentOptions.Center);

        // 탭 페이지
        var pages = UI("[Group] Pages", root.transform);
        Stretch(pages, 160f, 160f, 160f, 48f);

        var controlPage = BuildPage(pages.transform, "[Page] Control", out Transform controlContent);
        var sensitivity = AddRow(sliderRow, controlContent, "시점 감도");
        ConfigureSlider(sensitivity, GameSettingsData.MIN_LOOK_SENSITIVITY, GameSettingsData.MAX_LOOK_SENSITIVITY, false, "0.0");
        var invertY = AddRow(toggleRow, controlContent, "Y축 반전");
        var controlTab = controlPage.AddComponent<ControlSettingsTab>();
        Set(controlTab, "_lookSensitivityRow", sensitivity.GetComponent<SettingSliderRow>());
        Set(controlTab, "_invertYSwitch", invertY.GetComponentInChildren<SettingToggleSwitch>(true));

        var displayPage = BuildPage(pages.transform, "[Page] Display", out Transform displayContent);
        var screenMode = AddRow(dropdownRow, displayContent, "화면 모드");
        var resolution = AddRow(dropdownRow, displayContent, "해상도");
        var frameRate = AddRow(dropdownRow, displayContent, "프레임 속도");
        var quality = AddRow(dropdownRow, displayContent, "그래픽 품질");
        var displayTab = displayPage.AddComponent<DisplaySettingsTab>();
        Set(displayTab, "_screenModeDropdown", screenMode.GetComponentInChildren<TMP_Dropdown>(true));
        Set(displayTab, "_resolutionDropdown", resolution.GetComponentInChildren<TMP_Dropdown>(true));
        Set(displayTab, "_frameRateDropdown", frameRate.GetComponentInChildren<TMP_Dropdown>(true));
        Set(displayTab, "_qualityDropdown", quality.GetComponentInChildren<TMP_Dropdown>(true));

        var soundPage = BuildPage(pages.transform, "[Page] Sound", out Transform soundContent);
        var master = AddRow(sliderRow, soundContent, "전체 음량");
        var bgm = AddRow(sliderRow, soundContent, "음악 음량");
        var sfx = AddRow(sliderRow, soundContent, "효과음 음량");
        var background = AddRow(toggleRow, soundContent, "백그라운드에서도 계속 실행");
        var soundTab = soundPage.AddComponent<SoundSettingsTab>();
        Set(soundTab, "_masterVolumeRow", master.GetComponent<SettingSliderRow>());
        Set(soundTab, "_bgmVolumeRow", bgm.GetComponent<SettingSliderRow>());
        Set(soundTab, "_sfxVolumeRow", sfx.GetComponent<SettingSliderRow>());
        Set(soundTab, "_runInBackgroundSwitch", background.GetComponentInChildren<SettingToggleSwitch>(true));

        displayPage.SetActive(false);
        soundPage.SetActive(false);

        var view = root.AddComponent<SettingsView>();
        SetArray(view, "_tabToggles", tabToggles);
        SetArray(view, "_tabPages", new Object[] { controlPage, displayPage, soundPage });
        Set(view, "_tabTitleText", tabTitleText);
        return root;
    }

    static Toggle BuildTab(Transform parent, string label, ToggleGroup group, bool isOn)
    {
        var tab = UI($"[Toggle] {label}Tab", parent);
        var hitArea = Img(tab, _pill, Clear);

        var mark = UI("[Image] SelectedMark", tab.transform);
        Stretch(mark, 0f, 0f, 0f, 0f);
        var markImage = Img(mark, _pill, Honey, false);

        var text = UI("[Text (TMP)] Label", tab.transform);
        Stretch(text, 0f, 0f, 0f, 0f);
        Text(text, label, 32f, Cream, TextAlignmentOptions.Center);

        var toggle = tab.AddComponent<Toggle>();
        toggle.targetGraphic = hitArea;
        toggle.graphic = markImage;
        toggle.group = group;
        toggle.isOn = isOn;
        return toggle;
    }

    static GameObject BuildPage(Transform parent, string name, out Transform content)
    {
        var page = UI(name, parent);
        Stretch(page, 0f, 0f, 0f, 0f);

        var viewport = UI("Viewport", page.transform);
        Stretch(viewport, 0f, 0f, 0f, 0f);
        Img(viewport, null, Clear);  // 빈 곳에서도 휠 스크롤이 되도록 레이캐스트를 받음
        viewport.AddComponent<RectMask2D>();

        var contentGo = UI("Content", viewport.transform);
        var contentRt = (RectTransform)contentGo.transform;
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.sizeDelta = Vector2.zero;
        var layout = contentGo.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 16f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = page.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        scroll.viewport = (RectTransform)viewport.transform;
        scroll.content = contentRt;

        content = contentGo.transform;
        return page;
    }

    static GameObject AddRow(GameObject prefab, Transform parent, string label)
    {
        var row = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        row.name = $"{prefab.name} ({label})";
        row.transform.Find("[Text (TMP)] Label").GetComponent<TMP_Text>().text = label;
        return row;
    }

    static void ConfigureSlider(GameObject row, float min, float max, bool wholeNumbers, string format)
    {
        var slider = row.GetComponentInChildren<Slider>(true);
        slider.wholeNumbers = wholeNumbers;
        slider.minValue = min;
        slider.maxValue = max;
        var so = new SerializedObject(row.GetComponent<SettingSliderRow>());
        so.FindProperty("_valueFormat").stringValue = format;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Title 씬 ----------

    static void ReplaceTitlePanel(GameObject viewPrefab)
    {
        var scene = EditorSceneManager.GetActiveScene();
        var menu = Object.FindAnyObjectByType<TitleMenuView>(FindObjectsInactive.Include);
        var canvas = menu.GetComponentInParent<Canvas>(true).transform;

        var menuSo = new SerializedObject(menu);
        var oldPanel = menuSo.FindProperty("_settingsPanel").objectReferenceValue as GameObject;

        var view = (GameObject)PrefabUtility.InstantiatePrefab(viewPrefab, canvas);
        view.name = "[Panel] SettingsView";
        view.transform.SetAsLastSibling();
        view.SetActive(false);

        menuSo.FindProperty("_settingsPanel").objectReferenceValue = view;
        menuSo.FindProperty("_settingsCloseButton").objectReferenceValue =
            view.transform.Find("[Button] CloseButton").GetComponent<Button>();
        menuSo.ApplyModifiedPropertiesWithoutUndo();

        // 빈 설정 패널이든 이전에 빌드한 SettingsView든 새 인스턴스로 바꿈 (다시 실행해도 하나만 남음).
        if (oldPanel != null && oldPanel != view)
        {
            Log.AppendLine($"이전 패널 삭제: {oldPanel.name}");
            Object.DestroyImmediate(oldPanel);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Log.AppendLine($"Title 저장: {EditorSceneManager.SaveScene(scene)}");
    }

    // ---------- 도우미 ----------

    static GameObject SavePrefab(GameObject root, string name)
    {
        string path = PREFAB_DIR + name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
        Object.DestroyImmediate(root);
        Log.AppendLine($"prefab {path}: {(success ? "ok" : "FAILED")}");
        return prefab;
    }

    static GameObject UI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    static void Place(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static void Stretch(GameObject go, float left, float right, float top, float bottom)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static Image Img(GameObject go, Sprite sprite, Color color, bool raycast = true)
    {
        var image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    static TextMeshProUGUI Text(GameObject go, string text, float size, Color color, TextAlignmentOptions alignment)
    {
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        Restyle(tmp, size, color, alignment);
        return tmp;
    }

    static void Restyle(TextMeshProUGUI tmp, float size, Color color, TextAlignmentOptions alignment)
    {
        tmp.font = _font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
    }

    // 동적 폰트에 없는 기호면 대체 글자를 씀.
    static string Glyph(char preferred, string fallback) =>
        _font.HasCharacter(preferred, true, true) ? preferred.ToString() : fallback;

    static void Set(Component target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(Component target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetColor(Component target, string field, Color value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).colorValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(Component target, string field, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
