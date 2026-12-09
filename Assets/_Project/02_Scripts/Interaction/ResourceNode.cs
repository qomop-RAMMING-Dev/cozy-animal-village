using UnityEngine;

/// <summary>
/// 나무 및 돌처럼 홀드로 채집하는 자원 오브젝트.
/// 필요한 도구를 확인하고, 채집하면 플레이어 인벤토리에 아이템을 지급한 뒤 재생성될 때까지 숨겨짐.
/// </summary>
[DisallowMultipleComponent]
public class ResourceNode : MonoBehaviour, IInteractable
{
    // 데모 도구(도끼, 곡괭이)는 모두 모음으로 끝나므로 조사를 '가'로 고정함.
    private const string TOOL_REQUIRED_FORMAT = "{0}가 필요해.";

    [Header("Gathering")]
    [Tooltip("채집 시 얻는 아이템")]
    [SerializeField] private ItemData _item;

    [Tooltip("한 번 채집할 때 얻는 개수")]
    [SerializeField, Min(1)] private int _amount = 1;

    [Tooltip("채집에 필요한 도구. 비워 두면 도구 없이 채집할 수 있음.")]
    [SerializeField] private ToolData _requiredTool;

    [Tooltip("채집에 필요한 홀드 시간 (초)")]
    [SerializeField, Min(0.1f)] private float _holdDuration = 1.5f;

    [Header("Presentation")]
    [Tooltip("상호작용 안내 문구 (예: 나무 베기)")]
    [SerializeField] private string _interactionPrompt;

    [Tooltip("채집 후 숨길 외형 오브젝트. 이 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _visualRoot;

    [Tooltip("거리 및 각도 계산의 기준 위치. 비워 두면 이 오브젝트의 위치를 사용함.")]
    [SerializeField] private Transform _interactionPoint;

    private Collider _collider;
    private string _toolRequiredMessage;

    /// <summary> 채집되어 재생성을 기다리는 상태인지 여부. </summary>
    public bool IsDepleted { get; private set; }

    public string InteractionPrompt => _interactionPrompt;

    public Vector3 InteractionPosition =>
        _interactionPoint != null ? _interactionPoint.position : transform.position;

    public float HoldDuration => _holdDuration;

    private void Awake()
    {
        // PlayerInteractor는 감지된 Collider와 같은 오브젝트에서 IInteractable을 찾으므로,
        // Collider가 이 오브젝트에 있어야 감지됨.
        if (!TryGetComponent(out _collider))
        {
            Debug.LogError($"[{nameof(ResourceNode)}] '{name}'에 Collider가 없습니다.", this);
            enabled = false;
            return;
        }

        if (_item == null || _visualRoot == null)
        {
            Debug.LogError($"[{nameof(ResourceNode)}] '{name}'에 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 자기 자신을 숨기면 이 컴포넌트도 꺼져서 재생성 요청을 받을 수 없음.
        if (_visualRoot == gameObject)
        {
            Debug.LogError($"[{nameof(ResourceNode)}] Visual Root는 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        // 누를 때마다 문자열을 만들지 않도록 안내 문구를 미리 만들어 둠.
        if (_requiredTool != null)
            _toolRequiredMessage = string.Format(TOOL_REQUIRED_FORMAT, _requiredTool.DisplayName);
    }

    public bool CanInteract(PlayerInteractor interactor, out string blockedReason)
    {
        blockedReason = null;

        // 채집 직후 다음 감지 전까지 대상으로 남아 있는 짧은 시간에 다시 눌린 경우. 안내 없이 무시함.
        if (IsDepleted) return false;

        if (_requiredTool == null) return true;

        if (!interactor.TryGetComponent(out ToolController toolController))
        {
            Debug.LogWarning($"[{nameof(ResourceNode)}] '{interactor.name}'에 ToolController가 없습니다.", this);
            return false;
        }

        if (toolController.CurrentTool != _requiredTool)
        {
            blockedReason = _toolRequiredMessage;
            return false;
        }

        return true;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!interactor.TryGetComponent(out PlayerInventory playerInventory))
        {
            Debug.LogWarning($"[{nameof(ResourceNode)}] '{interactor.name}'에 PlayerInventory가 없습니다.", this);
            return;
        }

        playerInventory.Inventory.Add(_item, _amount);
        SetDepleted(true);
    }

    /// <summary>
    /// 채집된 자원을 다시 나타나게 함.
    /// ResourceRespawner가 새로운 날이 시작될 때 호출함.
    /// </summary>
    public void Respawn()
    {
        if (!IsDepleted) return;

        SetDepleted(false);
    }

    /// <summary>
    /// 채집된 상태로 만듦.
    /// 불러오기 전용이며 아이템은 지급하지 않음.
    /// </summary>
    public void RestoreDepleted()
    {
        // 비활성 오브젝트라 Awake가 아직 실행되지 않았거나, 참조 누락으로 초기화에 실패한 경우
        if (IsDepleted || _collider == null) return;

        SetDepleted(true);
    }

    private void SetDepleted(bool depleted)
    {
        IsDepleted = depleted;

        // Collider를 끄면 PlayerInteractor의 감지(OverlapSphere)에서 제외되고, 플레이어도 지나갈 수 있게 됨.
        // 컴포넌트 자체는 켜진 상태로 두어 재생성 요청을 받을 수 있게 함.
        _collider.enabled = !depleted;
        _visualRoot.SetActive(!depleted);
    }
}
