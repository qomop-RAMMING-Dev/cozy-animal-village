using UnityEngine;

/// <summary>
/// 플레이어가 상호작용할 수 있는 대상(NPC, 사물 등)이 구현하는 인터페이스.
/// 대상 감지 및 선택은 PlayerInteractor가 담당하고, 이 인터페이스는 상호작용 시 "무엇을 할지"만 정의함.
/// </summary>
public interface IInteractable
{
    /// <summary> 상호작용 안내 UI에 표시할 문구 (예: "대화하기"). </summary>
    string InteractionPrompt { get; }

    /// <summary> 상호작용 기준 위치. </summary>
    Vector3 InteractionPosition { get; }

    /// <summary>
    /// 상호작용을 실행하기 위해 키를 누르고 있어야 하는 시간(초).
    /// 0 이하이면 누르는 즉시 실행됨.
    /// </summary>
    float HoldDuration { get; }

    /// <summary>
    /// 현재 상호작용 가능한 상태인지 여부.
    /// </summary>
    /// <param name="blockedReason"> 불가능할 때 플레이어에게 보여 줄 이유. 안내가 필요 없으면 null. </param>
    bool CanInteract(PlayerInteractor interactor, out string blockedReason);

    /// <summary> 상호작용을 실행함. CanInteract가 true일 때만 호출됨. </summary>
    void Interact(PlayerInteractor interactor);
}
