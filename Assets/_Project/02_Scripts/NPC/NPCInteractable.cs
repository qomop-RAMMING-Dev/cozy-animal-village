using UnityEngine;

/// <summary>
/// NPC의 상호작용을 담당하는 컴포넌트.
/// 상호작용 안내 문구와 기준 위치를 제공하고, 상호작용 시 플레이어의 대화를 시작함.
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

    // 퀘스트를 주는 NPC에만 있음. 없으면 null.
    private QuestGiver _questGiver;

    // 단계 상승 이벤트가 있는 NPC에만 있음. 없으면 null.
    private StageEventTrigger _stageEventTrigger;

    // 고정 대사만 하는 주민에게만 있음. 없으면 null.
    private ScriptedNpc _scriptedNpc;

    public string InteractionPrompt => _interactionPrompt;
    
    public Vector3 InteractionPosition =>
        _interactionPoint != null ? _interactionPoint.position : transform.position;

    // 대화는 누르는 즉시 시작함.
    public float HoldDuration => 0f;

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

        TryGetComponent(out _questGiver);
        TryGetComponent(out _stageEventTrigger);
        TryGetComponent(out _scriptedNpc);
    }

    // 대화 중에는 PlayerDialogueController가 PlayerInteractor를 비활성화하므로 별도의 제한이 필요 없음.
    public bool CanInteract(PlayerInteractor interactor, out string blockedReason)
    {
        blockedReason = null;
        return true;
    }

    public void Interact(PlayerInteractor interactor)
    {
        // 대화 기능은 플레이어 쪽 컴포넌트가 담당하므로, 상호작용한 플레이어에게서 찾아 대화를 요청함.
        if (!interactor.TryGetComponent(
            out PlayerDialogueController dialogueController))
        {
            Debug.LogWarning($"[{nameof(NPCInteractable)}] '{interactor.name}'에 PlayerDialogueController가 없습니다.", this);
            return;
        }

        // 첫 대사 우선순위: 퀘스트 완료 대사 -> 단계 상승 이벤트 -> 고정 대사 -> 인사말(null).
        // 퀘스트 보고로 단계가 오르면 이벤트는 다음 대화에서 나옴.
        string openingLine = null;
        bool turnedIn = _questGiver != null && _questGiver.TryTurnIn(out openingLine);

        if (!turnedIn && _stageEventTrigger != null)
            _stageEventTrigger.TryPlay(out openingLine);

        if (openingLine == null && _scriptedNpc != null)
            openingLine = _scriptedNpc.GetLine();

        dialogueController.StartDialogue(_npc, openingLine);
    }
}
