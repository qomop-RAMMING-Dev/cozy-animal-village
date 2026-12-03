using UnityEngine;

/// <summary>
/// NPC의 상호작용을 담당하는 컴포넌트.
/// 상호작용 안내 문구와 기준 위치를 제공하고, 상호작용 시 NPC의 인사말을 출력함.
/// </summary>
[RequireComponent(typeof(NPC))]
[DisallowMultipleComponent]
public class NPCInteractable : MonoBehaviour, IInteractable
{
    // 받침에 따른 조사(와/과) 처리를 피하기 위해 '에게'를 사용.
    private const string PROMPT_FORMAT = "{0}에게 말 걸기";

    [Tooltip("거리 및 각도 계산의 기준 위치. 비워 두면 이 오브젝트의 위치를 사용함.")]
    [SerializeField] private Transform _interactionPoint;

    private NPC _npc;
    private string _interactionPrompt;

    public string InteractionPrompt => _interactionPrompt;

    public Vector3 InteractionPosition =>
        _interactionPoint != null ? _interactionPoint.position : transform.position;

    private void Awake()
    {
        _npc = GetComponent<NPC>();

        if (_npc.Data == null)
        {
            // 비활성화하면 PlayerInteractor의 감지 대상에서 자동으로 제외됨.
            Debug.LogError($"[{nameof(NPCInteractable)}] '{name}'의 NPC에 데이터가 없어 상호작용을 비활성화합니다.", this);
            enabled = false;
            return;
        }

        // 안내 UI가 대상이 바뀔 때마다 읽으므로 문자열을 한 번만 만들어서 재사용함.
        _interactionPrompt = string.Format(PROMPT_FORMAT, _npc.Data.DisplayName);
    }

    // 대화 시스템 도입 시 대화 중 여부 등 상태에 따라 상호작용을 제한할 예정.
    public bool CanInteract(PlayerInteractor interactor) => true;

    public void Interact(PlayerInteractor interactor)
    {
        NPCData data = _npc.Data;
        var greetings = data.Greetings;

        if (greetings.Count == 0)
        {
            Debug.LogWarning($"[{nameof(NPCInteractable)}] '{data.DisplayName}'의 인사말이 없습니다.", this);
            return;
        }

        // Random.Range(int, int)는 최댓값을 포함하지 않으므로 Count를 그대로 사용함.
        string greeting = greetings[Random.Range(0, greetings.Count)];
        Debug.Log($"[{data.DisplayName}] {greeting}", this);
    }
}
