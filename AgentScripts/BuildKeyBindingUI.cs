using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// KeyBindingRow 프리팹을 만들고 SettingsView 프리팹의 조작 탭에 키 변경 목록을 추가하는 일회성 빌더.
// 행 모양은 기존 SettingToggleRow 프리팹을 복사해 맞추고, 키 버튼은 드롭다운과 같은 색을 씀.
// 실행: unity command script run --file AgentScripts/BuildKeyBindingUI.cs --entry BuildKeyBindingUI.All
public static class BuildKeyBindingUI
{
    const string PREFAB_DIR = "Assets/_Project/03_Prefabs/UI/";
    const string INPUT_ASSET = "Assets/_Project/08_Settings/GameInput.inputactions";
    const string SPRITE_PILL = "Assets/_Project/06_UI/Sprites/UI_Pill.png";

    static readonly Color Wood = new Color(0.36f, 0.25f, 0.2f, 1f);
    static readonly Color WoodFaint = new Color(0.36f, 0.25f, 0.2f, 0.12f);

    // (행 이름, 액션, 컴포지트 파트)
    static readonly (string label, string action, string part)[] Rows =
    {
        ("앞으로 이동", "Move", "up"),
        ("뒤로 이동", "Move", "down"),
        ("왼쪽 이동", "Move", "left"),
        ("오른쪽 이동", "Move", "right"),
        ("달리기", "Sprint", ""),
        ("상호작용", "Interact", ""),
        ("도구 휠", "ToolWheel", ""),
    };

    public static string All()
    {
        var log = new System.Text.StringBuilder();
        var pill = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PILL);
        var references = AssetDatabase.LoadAllAssetsAtPath(INPUT_ASSET).OfType<InputActionReference>()
            .Where(r => r.action != null && r.action.actionMap.name == "Gameplay")
            .GroupBy(r => r.action.name).ToDictionary(g => g.Key, g => g.First());
        if (pill == null || references.Count == 0) return "스프라이트 또는 입력 액션 참조를 찾지 못했습니다.";

        // 1. KeyBindingRow 프리팹: SettingToggleRow에서 스위치를 빼고 키 버튼을 붙임.
        var row = PrefabUtility.LoadPrefabContents(PREFAB_DIR + "SettingToggleRow.prefab");
        Object.DestroyImmediate(row.transform.Find("[Toggle] Switch").gameObject);
        row.name = "KeyBindingRow";
        var labelText = row.transform.Find("[Text (TMP)] Label").GetComponent<TMP_Text>();

        var buttonGo = new GameObject("[Button] KeyButton", typeof(RectTransform));
        buttonGo.layer = row.layer;
        buttonGo.transform.SetParent(row.transform, false);
        var buttonRt = (RectTransform)buttonGo.transform;
        buttonRt.anchorMin = buttonRt.anchorMax = new Vector2(1f, 0.5f);
        buttonRt.pivot = new Vector2(1f, 0.5f);
        buttonRt.anchoredPosition = new Vector2(-28f, 0f);
        buttonRt.sizeDelta = new Vector2(320f, 72f);
        var buttonImage = buttonGo.AddComponent<Image>();
        buttonImage.sprite = pill;
        buttonImage.type = Image.Type.Sliced;
        buttonImage.color = WoodFaint;
        var button = buttonGo.AddComponent<Button>();
        button.targetGraphic = buttonImage;

        var keyGo = new GameObject("[Text (TMP)] KeyText", typeof(RectTransform));
        keyGo.layer = row.layer;
        keyGo.transform.SetParent(buttonGo.transform, false);
        var keyRt = (RectTransform)keyGo.transform;
        keyRt.anchorMin = Vector2.zero;
        keyRt.anchorMax = Vector2.one;
        keyRt.offsetMin = keyRt.offsetMax = Vector2.zero;
        var keyText = keyGo.AddComponent<TextMeshProUGUI>();
        keyText.font = labelText.font;
        keyText.fontSize = 30f;
        keyText.color = Wood;
        keyText.alignment = TextAlignmentOptions.Center;
        keyText.textWrappingMode = TextWrappingModes.NoWrap;
        keyText.raycastTarget = false;
        keyText.text = "-";

        var rowView = row.AddComponent<KeyBindingRow>();
        Set(rowView, "_button", button);
        Set(rowView, "_keyText", keyText);

        var rowPrefab = PrefabUtility.SaveAsPrefabAsset(row, PREFAB_DIR + "KeyBindingRow.prefab", out bool rowSaved);
        PrefabUtility.UnloadPrefabContents(row);
        log.AppendLine($"KeyBindingRow.prefab: {(rowSaved ? "ok" : "FAILED")}");
        if (!rowSaved) return log.ToString();

        // 2. SettingsView 조작 탭에 행 추가
        var view = PrefabUtility.LoadPrefabContents(PREFAB_DIR + "SettingsView.prefab");
        var page = view.transform.Find("[Group] Pages/[Page] Control");
        var content = page.Find("Viewport/Content");
        if (page.GetComponent<KeyBindingSettings>() != null)
        {
            PrefabUtility.UnloadPrefabContents(view);
            return "이미 키 목록이 있어 중단합니다.";
        }

        var rows = new KeyBindingRow[Rows.Length];
        for (int i = 0; i < Rows.Length; i++)
        {
            var (label, action, part) = Rows[i];
            var instance = AddRow(rowPrefab, content, label);
            rows[i] = instance.GetComponent<KeyBindingRow>();
            Set(rows[i], "_action", references[action]);
            var so = new SerializedObject(rows[i]);
            so.FindProperty("_compositePartName").stringValue = part;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 기본값 버튼 행: 같은 모양을 쓰되 KeyBindingRow는 떼어 냄.
        var reset = AddRow(rowPrefab, content, "키 설정 초기화");
        PrefabUtility.UnpackPrefabInstance(reset, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        reset.name = "KeyBindingResetRow";
        Object.DestroyImmediate(reset.GetComponent<KeyBindingRow>());
        reset.transform.Find("[Button] KeyButton/[Text (TMP)] KeyText")
            .GetComponent<TMP_Text>().text = "기본값으로";
        var resetButton = reset.transform.Find("[Button] KeyButton").GetComponent<Button>();

        var settings = page.gameObject.AddComponent<KeyBindingSettings>();
        SetArray(settings, "_rows", rows);
        Set(settings, "_resetButton", resetButton);

        PrefabUtility.SaveAsPrefabAsset(view, PREFAB_DIR + "SettingsView.prefab", out bool viewSaved);
        PrefabUtility.UnloadPrefabContents(view);
        log.AppendLine($"SettingsView.prefab: {(viewSaved ? "ok" : "FAILED")}");

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static GameObject AddRow(GameObject prefab, Transform parent, string label)
    {
        var row = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        row.name = $"{prefab.name} ({label})";
        row.transform.Find("[Text (TMP)] Label").GetComponent<TMP_Text>().text = label;
        return row;
    }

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
}
