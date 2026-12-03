/// <summary>
/// 대화 세션의 진행 상태.
/// </summary>
public enum DialogueState
{
    /// <summary> 대화 중이 아님. </summary>
    Idle,

    /// <summary> 플레이어의 입력을 기다리는 중. </summary>
    WaitingForInput,

    /// <summary> NPC의 응답을 기다리는 중. AI 연동 시 비동기 응답 대기에 사용됨. </summary>
    WaitingForResponse
}
