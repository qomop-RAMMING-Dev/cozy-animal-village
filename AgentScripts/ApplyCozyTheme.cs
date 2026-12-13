using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 코지 UI 테마를 스프라이트 임포트 설정, 씬, 프리팹에 한 번에 적용하는 일회성 빌더
public static class ApplyCozyTheme
{
    const string SPRITE_DIR = "Assets/_Project/06_UI/Sprites/";
    static readonly Color Cream = new Color(1f, 0.965f, 0.898f, 0.95f);
    static readonly Color Beige = new Color(0.92f, 0.86f, 0.77f, 1f);
    static readonly Color BeigeSoft = new Color(0.92f, 0.86f, 0.77f, 0.9f);
    static readonly Color Honey = new Color(0.965f, 0.78f, 0.48f, 1f);
    static readonly Color Sage = new Color(0.61f, 0.77f, 0.6f, 1f);
    static readonly Color Coral = new Color(0.95f, 0.6f, 0.29f, 1f);
    static readonly Color Wood = new Color(0.36f, 0.25f, 0.2f, 1f);
    static readonly Color Shade = new Color(0.23f, 0.16f, 0.12f, 0.55f);
    static readonly Color ShadeStrong = new Color(0.23f, 0.16f, 0.12f, 0.92f);

    static Sprite _panel, _pill;
    static readonly StringBuilder Log = new StringBuilder();

    public static string All()
    {
        Log.Clear();
        _panel = ImportSprite("UI_RoundedPanel.png", 16);
        _pill = ImportSprite("UI_Pill.png", 31);

        ApplyScene("Assets/_Project/01_Scenes/Title.unity", new Dictionary<string, (Sprite, Color?)>
        {
            ["NewGameButton"] = (_pill, Honey), ["ContinueButton"] = (_pill, Honey),
            ["QuitButton"] = (_pill, Honey), ["YesButton"] = (_pill, Honey), ["NoButton"] = (_pill, Beige),
            ["TitleMenu"] = (null, Sage), ["ConfirmPanel"] = (_panel, ShadeStrong),
        });
        ApplyScene("Assets/_Project/01_Scenes/Village.unity", new Dictionary<string, (Sprite, Color?)>
        {
            ["ClockPanel"] = (_panel, Cream), ["PineconePanel"] = (_panel, Cream), ["QuestPanel"] = (_panel, Cream),
            ["NotificationPanel"] = (_panel, Cream), ["PromptPanel"] = (_panel, Cream),
            ["DialoguePanel"] = (_panel, Cream), ["GiftListPanel"] = (_panel, Cream), ["SleepMenuPanel"] = (_panel, Cream),
            ["NameTag"] = (_pill, Honey), ["ConfirmButton"] = (_pill, Honey), ["GiftButton"] = (_pill, Honey),
            ["CancelButton"] = (_pill, Beige), ["FullSleepButton"] = (_pill, Beige),
            ["TodayTab"] = (_pill, Beige), ["NextDayTab"] = (_pill, Beige),
            ["GaugeBackground"] = (_pill, Shade), ["GaugeFill"] = (_pill, Sage), ["SelectedMark"] = (_pill, Coral),
        });

        ApplyPrefab("Assets/_Project/03_Prefabs/UI/GiftSlot.prefab");
        ApplyPrefab("Assets/_Project/03_Prefabs/UI/SleepTimeSlot.prefab");
        ApplyPrefab("Assets/_Project/03_Prefabs/UI/ToolWheelSlot.prefab");
        AssetDatabase.SaveAssets();
        return Log.ToString();
    }

    static Sprite ImportSprite(string file, int border)
    {
        string path = SPRITE_DIR + file;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteBorder = new Vector4(border, border, border, border);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Log.AppendLine($"sprite {file}: {(sprite != null ? "ok" : "FAILED")} border={sprite?.border}");
        return sprite;
    }

    // "[Button] ConfirmButton" → "ConfirmButton"
    static string Key(string name) => name.Contains("] ") ? name.Substring(name.IndexOf("] ") + 2) : name;

    static void ApplyScene(string path, Dictionary<string, (Sprite sprite, Color? color)> map)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var hit = new HashSet<string>();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (!map.TryGetValue(Key(img.gameObject.name), out var style)) continue;
                Undo.RecordObject(img, "Cozy Theme");
                if (style.sprite != null)
                {
                    img.sprite = style.sprite;
                    // Filled 게이지는 채움 방식을 유지해야 하므로 타입을 바꾸지 않음
                    if (img.type != Image.Type.Filled) img.type = Image.Type.Sliced;
                }
                if (style.color.HasValue) img.color = style.color.Value;
                EditorUtility.SetDirty(img);
                hit.Add(Key(img.gameObject.name));
            }
            RecolorDarkTexts(root);
            RecolorSlotViews(root);
        }
        foreach (var k in map.Keys) if (!hit.Contains(k)) Log.AppendLine($"  {path}: NOT FOUND {k}");
        Log.AppendLine($"scene {path}: {hit.Count}/{map.Count} styled");
        EditorSceneManager.SaveScene(scene);
    }

    static void ApplyPrefab(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        var img = root.GetComponent<Image>();
        if (img != null && !path.Contains("ToolWheel"))
        {
            img.sprite = _panel;
            img.type = Image.Type.Sliced;
            img.color = BeigeSoft;
        }
        RecolorDarkTexts(root);
        RecolorSlotViews(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        Log.AppendLine($"prefab {path}: ok");
    }

    // 기본 검정/회색 글자만 Wood로 바꿈 (흰 글자 등 의도된 색은 유지)
    static void RecolorDarkTexts(GameObject root)
    {
        int n = 0;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            var c = t.color;
            if (c.r < 0.35f && c.g < 0.35f && c.b < 0.35f)
            {
                Undo.RecordObject(t, "Cozy Theme");
                t.color = new Color(Wood.r, Wood.g, Wood.b, c.a);
                EditorUtility.SetDirty(t);
                n++;
            }
        }
        if (n > 0) Log.AppendLine($"  {root.name}: {n} texts → Wood");
    }

    static void RecolorSlotViews(GameObject root)
    {
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            var so = new SerializedObject(mb);
            bool changed = false;
            changed |= SetColor(so, "_normalColor", BeigeSoft);
            changed |= SetColor(so, "_selectedColor", Coral);
            changed |= SetColor(so, "_highlightColor", Coral);
            if (changed) { so.ApplyModifiedProperties(); Log.AppendLine($"  {mb.GetType().Name}: slot colors"); }
        }
    }

    static bool SetColor(SerializedObject so, string field, Color color)
    {
        var p = so.FindProperty(field);
        if (p == null || p.propertyType != SerializedPropertyType.Color) return false;
        p.colorValue = color;
        return true;
    }
}
