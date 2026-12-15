using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 돌 공급량을 늘리는 일회성 빌더.
// ResourceNode_Rock 프리팹의 1회 채집량을 2개로 바꾸고, Village 씬의 [Group] Resources에 바위 2개를 추가함.
// 다시 실행하면 이 빌더가 추가한 바위를 지우고 새로 만듦.
// 실행: unity command script run --file AgentScripts/BuildRockSupply.cs --entry BuildRockSupply.All
public static class BuildRockSupply
{
    const string VILLAGE_SCENE = "Assets/_Project/01_Scenes/Village.unity";
    const string ROCK_PREFAB = "Assets/_Project/03_Prefabs/Environment/ResourceNode_Rock.prefab";
    const string ROOT_NAME = "[Group] Resources";
    const int ROCK_AMOUNT = 2;

    // 기존 바위(-5, 0, 0) 주변. 나무 줄(z = 10, -15)과 겹치지 않는 자리.
    static readonly (string name, Vector3 position)[] NewRocks =
    {
        ("ResourceNode_Rock (1)", new Vector3(-8f, 0f, 0f)),
        ("ResourceNode_Rock (2)", new Vector3(-6.5f, 0f, -2.5f)),
    };

    public static string All()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VILLAGE_SCENE) return "Village 씬을 열고 실행하세요.";
        if (scene.isDirty) return "Village 씬에 저장 안 된 변경이 있어 중단합니다.";

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ROCK_PREFAB);
        var root = GameObject.Find(ROOT_NAME);
        if (prefab == null || root == null) return "바위 프리팹 또는 [Group] Resources를 찾지 못했습니다.";

        var node = prefab.GetComponent<ResourceNode>();
        var so = new SerializedObject(node);
        so.FindProperty("_amount").intValue = ROCK_AMOUNT;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();

        foreach (var (name, position) in NewRocks)
        {
            var old = root.transform.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // ResourceRespawner는 자식 순번으로 세이브하므로, 기존 세이브의 순번이 밀리지 않게 맨 뒤에 붙임.
            var rock = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            rock.name = name;
            rock.transform.position = position;
            rock.transform.SetAsLastSibling();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"바위 {NewRocks.Length}개 추가, 1회 채집량 {ROCK_AMOUNT}개";
    }
}
