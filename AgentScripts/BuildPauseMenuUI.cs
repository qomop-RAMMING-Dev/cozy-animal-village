using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Village 씬 HUDCanvas에 일시정지 메뉴(메뉴 창 + 확인 창 + SettingsView)를 만들고 PauseMenuView 참조를 연결하는 일회성 빌더.
// 다시 실행하면 기존 일시정지 메뉴를 지우고 새로 만듦.
// 실행: unity command script run --file AgentScripts/BuildPauseMenuUI.cs --entry BuildPauseMenuUI.All
public static class BuildPauseMenuUI
{
    const string SPRITE_DIR = "Assets/_Project/06_UI/Sprites/";
    const string FONT_PATH = "Assets/_Project/06_UI/Fonts/HSHwalgongGulim/HSHwalgongGulim-Bold SDF.asset";
    const string SETTINGS_PREFAB = "Assets/_Project/03_Prefabs/UI/SettingsView.prefab";
    const string VILLAGE_SCENE = "Assets/_Project/01_Scenes/Village.unity";
    const string GROUP_NAME = "[Group] PauseMenu";

    // ApplyCozyTheme과 같은 팔레트
    static readonly Color Cream = new Color(1f, 0.965f, 0.898f, 1f);
    static readonly Color Honey = new Color(0.965f, 0.78f, 0.48f, 1f);
    static readonly Color Wood = new Color(0.36f, 0.25f, 0.2f, 1f);
    static readonly Color Shade = new Color(0.23f, 0.16f, 0.12f, 0.55f);
    static readonly Color ShadeStrong = new Color(0.23f, 0.16f, 0.12f, 0.92f);

    static Sprite _pill, _panel;
    static TMP_FontAsset _font;
    static readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();

    public static string All()
    {
        Log.Clear();
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VILLAGE_SCENE) return "Village 씬을 열고 실행하세요.";
        if (scene.isDirty) return "Village 씬에 저장 안 된 변경이 있어 중단합니다.";

        _pill = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_DIR + "UI_Pill.png");
        _panel = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_DIR + "UI_RoundedPanel.png");
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
        var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SETTINGS_PREFAB);
        if (_pill == null || _panel == null || _font == null || settingsPrefab == null)
            return "스프라이트, 폰트 또는 SettingsView 프리팹을 찾지 못했습니다.";

        var inputReader = Object.FindAnyObjectByType<PlayerInputReader>(FindObjectsInactive.Include);
        var cursorLock = Object.FindAnyObjectByType<CursorLockController>(FindObjectsInactive.Include);
        var debugPanel = Object.FindAnyObjectByType<DebugPanel>(FindObjectsInactive.Include);
        if (inputReader == null || cursorLock == null || debugPanel == null)
            return "PlayerInputReader, CursorLockController 또는 DebugPanel(HUDCanvas 확인용)을 찾지 못했습니다.";

        var canvas = debugPanel.GetComponentInParent<Canvas>(true).transform;

        var old = canvas.Find(GROUP_NAME);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
            Log.AppendLine("이전 일시정지 메뉴 삭제");
        }

        // 가장 위에 그려지도록 마지막 자식으로 둠 (수면 페이드보다도 위).
        var group = UI(GROUP_NAME, canvas);
        Stretch(group);
        group.transform.SetAsLastSibling();

        // ---------- 메뉴 창 ----------
        var menuPanel = UI("[Panel] PauseMenu", group.transform);
        Stretch(menuPanel);
        Img(menuPanel, null, Shade);  // 뒤 화면을 어둡게 하고 클릭을 막음

        var window = UI("[Panel] Window", menuPanel.transform);
        Place(window, new Vector2(0.5f, 0.5f), new Vector2(560f, 680f));
        Img(window, _panel, Cream);
        var windowLayout = window.AddComponent<VerticalLayoutGroup>();
        windowLayout.padding = new RectOffset(48, 48, 48, 56);
        windowLayout.spacing = 24f;
        windowLayout.childAlignment = TextAnchor.UpperCenter;
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;

        var title = UI("[Text (TMP)] TitleText", window.transform);
        Text(title, "일시정지", 56f, Wood);
        title.AddComponent<LayoutElement>().preferredHeight = 120f;

        var resume = MenuButton(window.transform, "ResumeButton", "계속하기");
        var settings = MenuButton(window.transform, "SettingsButton", "설정");
        var toTitle = MenuButton(window.transform, "TitleButton", "타이틀로");
        var quit = MenuButton(window.transform, "QuitButton", "게임 종료");

        // ---------- 확인 창 ----------
        var confirmPanel = UI("[Panel] ConfirmPanel", group.transform);
        Stretch(confirmPanel);
        Img(confirmPanel, null, Shade);

        var confirmWindow = UI("[Panel] Window", confirmPanel.transform);
        Place(confirmWindow, new Vector2(0.5f, 0.5f), new Vector2(920f, 400f));
        Img(confirmWindow, _panel, ShadeStrong);

        var message = UI("[Text (TMP)] MessageText", confirmWindow.transform);
        var messageRt = (RectTransform)message.transform;
        messageRt.anchorMin = new Vector2(0f, 0.4f);
        messageRt.anchorMax = new Vector2(1f, 1f);
        messageRt.offsetMin = new Vector2(48f, 0f);
        messageRt.offsetMax = new Vector2(-48f, -40f);
        var messageText = Text(message, "타이틀로 돌아갈까요?", 38f, Cream);
        messageText.textWrappingMode = TextWrappingModes.Normal;

        var confirmButtons = UI("[Group] Buttons", confirmWindow.transform);
        var buttonsRt = (RectTransform)confirmButtons.transform;
        buttonsRt.anchorMin = new Vector2(0.5f, 0f);
        buttonsRt.anchorMax = new Vector2(0.5f, 0f);
        buttonsRt.pivot = new Vector2(0.5f, 0f);
        buttonsRt.anchoredPosition = new Vector2(0f, 48f);
        buttonsRt.sizeDelta = new Vector2(640f, 96f);
        var buttonsLayout = confirmButtons.AddComponent<HorizontalLayoutGroup>();
        buttonsLayout.spacing = 32f;
        buttonsLayout.childControlWidth = true;
        buttonsLayout.childControlHeight = true;
        buttonsLayout.childForceExpandWidth = true;
        buttonsLayout.childForceExpandHeight = true;

        var yes = MenuButton(confirmButtons.transform, "ConfirmYesButton", "예");
        var no = MenuButton(confirmButtons.transform, "ConfirmNoButton", "아니요");

        // ---------- 설정 ----------
        var settingsView = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, group.transform);
        settingsView.name = "[Panel] SettingsView";
        var settingsClose = settingsView.transform.Find("[Button] CloseButton").GetComponent<Button>();

        menuPanel.SetActive(false);
        confirmPanel.SetActive(false);
        settingsView.SetActive(false);

        // ---------- 참조 연결 ----------
        var view = group.AddComponent<PauseMenuView>();
        var so = new SerializedObject(view);
        so.FindProperty("_menuPanel").objectReferenceValue = menuPanel;
        so.FindProperty("_resumeButton").objectReferenceValue = resume;
        so.FindProperty("_settingsButton").objectReferenceValue = settings;
        so.FindProperty("_titleButton").objectReferenceValue = toTitle;
        so.FindProperty("_quitButton").objectReferenceValue = quit;
        so.FindProperty("_confirmPanel").objectReferenceValue = confirmPanel;
        so.FindProperty("_confirmMessageText").objectReferenceValue = messageText;
        so.FindProperty("_confirmYesButton").objectReferenceValue = yes;
        so.FindProperty("_confirmNoButton").objectReferenceValue = no;
        so.FindProperty("_settingsPanel").objectReferenceValue = settingsView;
        so.FindProperty("_settingsCloseButton").objectReferenceValue = settingsClose;
        so.FindProperty("_playerInputReader").objectReferenceValue = inputReader;
        so.FindProperty("_cursorLockController").objectReferenceValue = cursorLock;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        Log.AppendLine($"Village 저장: {EditorSceneManager.SaveScene(scene)}");
        return Log.ToString();
    }

    // ---------- 도우미 ----------

    static Button MenuButton(Transform parent, string name, string label)
    {
        var go = UI($"[Button] {name}", parent);
        go.AddComponent<LayoutElement>().preferredHeight = 96f;
        var image = Img(go, _pill, Honey);
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;

        var text = UI("[Text (TMP)] Label", go.transform);
        Stretch(text);
        Text(text, label, 40f, Wood);
        return button;
    }

    static GameObject UI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Place(GameObject go, Vector2 anchor, Vector2 size)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    static void Stretch(GameObject go)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Image Img(GameObject go, Sprite sprite, Color color)
    {
        var image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return image;
    }

    static TextMeshProUGUI Text(GameObject go, string text, float size, Color color)
    {
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.font = _font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }
}
