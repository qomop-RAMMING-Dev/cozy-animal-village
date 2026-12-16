using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 선물용 상품(꽃다발) 아이템과 판매대를 추가하고, 백당근 선물 목록과 SaveManager 알려진 아이템에 등록하는 일회성 빌더.
// 당근 판매대(ShopStand)를 복제해 외형과 Collider, Layer를 그대로 씀.
// 다시 실행해도 아이템과 목록은 중복되지 않고, 판매대는 지우고 새로 만듦.
// 실행: unity command script run --file AgentScripts/BuildShopGoods.cs --entry BuildShopGoods.All
public static class BuildShopGoods
{
    const string VILLAGE_SCENE = "Assets/_Project/01_Scenes/Village.unity";
    const string ITEM_DIR = "Assets/_Project/07_ScriptableObjects/Items/";
    const string BOUQUET_PATH = ITEM_DIR + "ItemData_Bouquet.asset";
    const string NPC_PATH = "Assets/_Project/07_ScriptableObjects/NPC/NPCData_Baekdanggeun.asset";
    const string OBJECT_NAME = "ShopStand_Bouquet";
    const int PRICE = 20;

    // 좋아함 선물 대사 중 당근을 직접 말하는 줄. 꽃다발에도 나오므로 일반 문장으로 바꿈.
    const string CARROT_LINE = "당근이다! 이거 진짜 나 주는 거야? 고마워!";
    const string GENERIC_LINE = "이거 진짜 나 주는 거야? 고마워!";

    // 당근 판매대(6, 0, 4) 왼쪽 3m. 오른쪽 3m에는 채집물 판매대가 있음.
    static readonly Vector3 Position = new Vector3(3f, 0f, 4f);

    public static string All()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VILLAGE_SCENE) return "Village 씬을 열고 실행하세요.";
        if (scene.isDirty) return "Village 씬에 저장 안 된 변경이 있어 중단합니다.";

        var carrot = AssetDatabase.LoadAssetAtPath<ItemData>(ITEM_DIR + "ItemData_Carrot.asset");
        var npc = AssetDatabase.LoadAssetAtPath<NPCData>(NPC_PATH);
        if (carrot == null || npc == null) return "당근 ItemData 또는 백당근 NPCData를 찾지 못했습니다.";

        var stands = Object.FindObjectsByType<ShopStand>(FindObjectsInactive.Include);
        var carrotStand = stands.FirstOrDefault(s => new SerializedObject(s).FindProperty("_item").objectReferenceValue == carrot);
        var saveManager = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
        if (carrotStand == null || saveManager == null) return "당근 ShopStand 또는 SaveManager를 찾지 못했습니다.";

        var bouquet = CreateBouquet();

        var npcSo = new SerializedObject(npc);
        AppendUnique(npcSo.FindProperty("_likedGifts"), bouquet);
        var lines = npcSo.FindProperty("_likedGiftLines");
        for (int i = 0; i < lines.arraySize; i++)
        {
            var line = lines.GetArrayElementAtIndex(i);
            if (line.stringValue == CARROT_LINE) line.stringValue = GENERIC_LINE;
        }
        npcSo.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();

        var saveSo = new SerializedObject(saveManager);
        AppendUnique(saveSo.FindProperty("_knownItems"), bouquet);
        saveSo.ApplyModifiedPropertiesWithoutUndo();

        var old = GameObject.Find(OBJECT_NAME);
        if (old != null) Object.DestroyImmediate(old);

        var go = Object.Instantiate(carrotStand.gameObject, carrotStand.transform.parent);
        go.name = OBJECT_NAME;
        go.transform.SetPositionAndRotation(Position, carrotStand.transform.rotation);
        go.transform.SetSiblingIndex(carrotStand.transform.GetSiblingIndex() + 1);

        var standSo = new SerializedObject(go.GetComponent<ShopStand>());
        standSo.FindProperty("_item").objectReferenceValue = bouquet;
        standSo.FindProperty("_price").intValue = PRICE;
        standSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"꽃다발 판매대 배치 완료 {Position}, 가격 {PRICE}";
    }

    static ItemData CreateBouquet()
    {
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(BOUQUET_PATH);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, BOUQUET_PATH);
        }

        var so = new SerializedObject(item);
        so.FindProperty("_itemId").stringValue = "bouquet";
        so.FindProperty("_displayName").stringValue = "꽃다발";
        // 설명은 GameEventLog에서 바깥세상 물건의 사연으로 AI에 전달되므로 당근처럼 비워 둠.
        so.FindProperty("_description").stringValue = "";
        so.FindProperty("_sellPrice").intValue = 0; // 되팔 수 없게 해서 사고팔기 순환을 막음.
        so.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }

    static void AppendUnique(SerializedProperty array, Object value)
    {
        for (int i = 0; i < array.arraySize; i++)
            if (array.GetArrayElementAtIndex(i).objectReferenceValue == value) return;

        array.arraySize++;
        array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = value;
    }
}
