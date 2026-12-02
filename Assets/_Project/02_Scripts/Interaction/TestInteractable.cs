using UnityEngine;

/// <summary>
/// 상호작용 시스템 검증용 임시 컴포넌트.
/// NPC가 IInteractable을 구현하면 삭제 예정.
/// </summary>
public class TestInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string _interactionPrompt = "조사하기";

    [Tooltip("false로 두면 감지는 되지만 상호작용은 거부됨 (CanInteract 테스트용)")]
    [SerializeField] private bool _canInteract = true;

    public string InteractionPrompt => _interactionPrompt;
    public Vector3 InteractionPosition => transform.position;

    public bool CanInteract(PlayerInteractor interactor) => _canInteract;

    public void Interact(PlayerInteractor interactor)
    {
        Debug.Log($"[{nameof(TestInteractable)}] '{name}'와 상호작용했습니다.", this);
    }
}
