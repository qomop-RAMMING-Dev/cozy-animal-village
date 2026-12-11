using UnityEngine;

/// <summary>
/// 퀘스트 보상으로 나타나는 이삿짐 상자.
/// 홀드로 열면 바깥세상 물건 1개를 지급하고 사라짐.
/// 열림 상태는 영구적이며, 저장 연동을 위해 BoxId와 RestoreOpened를 제공함.
/// </summary>
[DisallowMultipleComponent]
public class MovingBox : MonoBehaviour, IInteractable
{
    [Header("Identity")]
    [Tooltip("저장 데이터에서 상자를 구분하는 고유 ID (예: box_1). 한 번 정하면 바꾸지 않음.")]
    [SerializeField] private string _boxId;

    [Header("Content")]
    [Tooltip("열면 얻는 물건 1개. 기획 확정 전에는 비워 둘 수 있음 (열림 처리만 됨).")]
    [SerializeField] private ItemData _contentItem;

    [Header("Interaction")]
    [Tooltip("상자를 여는 데 필요한 홀드 시간 (초).")]
    [SerializeField, Min(0.1f)] private float _holdDuration = 1.5f;

    [Tooltip("상호작용 안내 문구")]
    [SerializeField] private string _interactionPrompt = "상자 열기";

    [Header("Presentation")]
    [Tooltip("연 뒤 숨길 외형 오브젝트. 이 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _visualRoot;

    [Tooltip("거리 및 각도 계산의 기준 위치. 비워두면 이 오브젝트의 위치를 사용함.")]
    [SerializeField] private Transform _interactionPoint;

    private Collider _collider;

    public string BoxId => _boxId;

    /// <summary> 이미 연 상자인지 여부. </summary>
    public bool IsOpened { get; private set; }

    public string InteractionPrompt => _interactionPrompt;

    public Vector3 InteractionPosition => _interactionPoint != null ?
        _interactionPoint.position : transform.position;

    public float HoldDuration => _holdDuration;

    private void Awake()
    {
        // PlayerInteractor는 감지된 Collider와 같은 오브젝트에서 IInteractable을 찾음.
        if (!TryGetComponent(out _collider))
        {
            Debug.LogError($"[{nameof(MovingBox)}] '{name}'에 Collider가 없습니다.", this);
            enabled = false;
            return;
        }

        if (_visualRoot == null)
        {
            Debug.LogError($"[{nameof(MovingBox)}] '{name}'에 Visual Root가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 자기 자신을 숨기면 QuestActivator가 켜는 대상과 겹쳐 상태가 꼬임.
        if (_visualRoot == gameObject)
        {
            Debug.LogError($"[{nameof(MovingBox)}] Visual Root는 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        // 꺼져 있는 동안 RestoreOpened로 열림 상태가 정해졌을 수 있으므로 켜질 때 반영함.
        ApplyOpened();
    }

    public bool CanInteract(PlayerInteractor interactor, out string blockedReason)
    {
        blockedReason = null;

        // 연 직후 다음 감지 전까지 대상으로 남아 있는 짧은 시간에 다시 눌린 경우.
        return !IsOpened;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!interactor.TryGetComponent(out PlayerInventory playerInventory))
        {
            Debug.LogWarning($"[{nameof(MovingBox)}] '{interactor.name}'에 PlayerInventory가 없습니다.", this);
            return;
        }

        if (_contentItem != null)
            playerInventory.Inventory.Add(_contentItem, 1);

        IsOpened = true;
        ApplyOpened();
    }

    /// <summary>
    /// 연 상태로 만듦. 불러오기 전용이며 물건은 지급하지 않음.
    /// 상자가 아직 꺼져 있어도(Awake 전) 호출할 수 있음.
    /// </summary>
    public void RestoreOpened()
    {
        IsOpened = true;

        // Awake 전(_collider 없음)이면 켜질 때 Awake에서 반영되고,
        // Awake가 참조 누락으로 실패했으면(enabled = false) 반영하지 않음.
        if (_collider != null && enabled)
            ApplyOpened();
    }

    private void ApplyOpened()
    {
        // Collider를 끄면 PlayerInteractor의 감지에서 빠지고, 루트는 켜 둔 채 외형만 숨김.
        _collider.enabled = !IsOpened;
        _visualRoot.SetActive(!IsOpened);
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(_boxId))
            Debug.LogWarning($"[{nameof(MovingBox)}] '{name}'의 Box Id가 비어 있습니다.", this);

        if (_contentItem == null)
            Debug.LogWarning($"[{nameof(MovingBox)}] '{name}'에 Content Item이 없습니다. 열어도 물건을 주지 않습니다.", this);
    }
}
