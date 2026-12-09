using UnityEngine;

/// <summary>
/// 집 침대. 상호작용하면 수면 메뉴를 열도록 SleepController에 요청함.
/// 잠자기 규칙과 메뉴 상태는 SleepController가 담당함.
/// </summary>
[DisallowMultipleComponent]
public class Bed : MonoBehaviour, IInteractable
{
    private const string INTERACTION_PROMPT = "잠자기";

    [SerializeField] private SleepController _sleepController;

    [Tooltip("거리 및 각도 계산의 기준 위치. 비워 두면 이 오브젝트의 위치를 사용함.")]
    [SerializeField] private Transform _interactionPoint;

    public string InteractionPrompt => INTERACTION_PROMPT;

    public Vector3 InteractionPosition =>
        _interactionPoint != null ? _interactionPoint.position : transform.position;

    // 메뉴는 누르는 즉시 열림.
    public float HoldDuration => 0f;

    private void Awake()
    {
        // PlayerInteractor는 감지된 Collider와 같은 오브젝트에서 IInteractable을 찾으므로,
        // Collider가 이 오브젝트에 있어야 감지됨.
        if (!TryGetComponent(out Collider _))
        {
            Debug.LogError($"[{nameof(Bed)}] '{name}'에 Collider가 없습니다.", this);
            enabled = false;
            return;
        }

        if (_sleepController == null)
        {
            // 비활성화하면 PlayerInteractor의 감지 대상에서 자동으로 제외됨.
            Debug.LogError($"[{nameof(Bed)}] SleepController가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    // 침대는 시간 제한 없이 언제든 쓸 수 있음.
    // 메뉴가 열린 동안에는 SleepController가 PlayerInteractor를 끄므로 다시 눌리지 않음.
    public bool CanInteract(PlayerInteractor interactor, out string blockedReason)
    {
        blockedReason = null;
        return true;
    }

    public void Interact(PlayerInteractor interactor)
    {
        _sleepController.OpenMenu();
    }
}
