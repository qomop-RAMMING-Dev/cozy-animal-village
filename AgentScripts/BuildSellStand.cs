using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Village 씬에 채집물 판매대(SellStand)를 배치하고, 나무·돌 판매가와 NotificationView 참조를 설정하는 일회성 빌더.
// ShopStand를 복제해 외형과 Collider, Layer를 그대로 쓰고 컴포넌트만 SellStand로 바꿈.
// 다시 실행하면 기존 SellStand를 지우고 새로 만듦.
// 실행: unity command script run --file AgentScripts/BuildSellStand.cs --entry BuildSellStand.All
public static class BuildSellStand
{
    const string VILLAGE_SCENE = "Assets/_Project/01_Scenes/Village.unity";
    const string ITEM_DIR = "Assets/_Project/07_ScriptableObjects/Items/";
    const string OBJECT_NAME = "SellStand";

    // 판매대(6, 0, 4) 오른쪽 3m. 밤송이(9, 0, 0)의 앞쪽이라 동선이 겹치지 않음.
    static readonly Vector3 Position = new Vector3(9f, 0f, 4f);

    public static string All()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VILLAGE_SCENE) return "Village 씬을 열고 실행하세요.";
        if (scene.isDirty) return "Village 씬에 저장 안 된 변경이 있어 중단합니다.";

        var wood = AssetDatabase.LoadAssetAtPath<ItemData>(ITEM_DIR + "ItemData_Wood.asset");
        var stone = AssetDatabase.LoadAssetAtPath<ItemData>(ITEM_DIR + "ItemData_Stone.asset");
        var pinecone = AssetDatabase.LoadAssetAtPath<ItemData>(ITEM_DIR + "ItemData_Pinecone.asset");
        if (wood == null || stone == null || pinecone == null)
            return "나무, 돌 또는 솔방울 ItemData를 찾지 못했습니다.";

        var shopStand = Object.FindAnyObjectByType<ShopStand>(FindObjectsInactive.Include);
        var questManager = Object.FindAnyObjectByType<QuestManager>(FindObjectsInactive.Include);
        var notification = Object.FindAnyObjectByType<NotificationView>(FindObjectsInactive.Include);
        if (shopStand == null || questManager == null || notification == null)
            return "ShopStand, QuestManager 또는 NotificationView를 찾지 못했습니다.";

        // 초기 밸런스 값. 플레이 테스트 후 에셋에서 조정함.
        SetInt(wood, "_sellPrice", 2);
        SetInt(stone, "_sellPrice", 4);
        AssetDatabase.SaveAssets();

        var old = Object.FindAnyObjectByType<SellStand>(FindObjectsInactive.Include);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var go = Object.Instantiate(shopStand.gameObject, shopStand.transform.parent);
        go.name = OBJECT_NAME;
        go.transform.SetPositionAndRotation(Position, shopStand.transform.rotation);
        go.transform.SetSiblingIndex(shopStand.transform.GetSiblingIndex() + 1);
        Object.DestroyImmediate(go.GetComponent<ShopStand>());

        var sellStand = go.AddComponent<SellStand>();
        var so = new SerializedObject(sellStand);
        so.FindProperty("_pineconeItem").objectReferenceValue = pinecone;
        so.FindProperty("_questManager").objectReferenceValue = questManager;
        so.ApplyModifiedPropertiesWithoutUndo();

        var notificationSo = new SerializedObject(notification);
        notificationSo.FindProperty("_sellStand").objectReferenceValue = sellStand;
        notificationSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"SellStand 배치 완료 {Position}, 판매가 나무 {wood.SellPrice} / 돌 {stone.SellPrice}";
    }

    static void SetInt(Object target, string property, int value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(property).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
