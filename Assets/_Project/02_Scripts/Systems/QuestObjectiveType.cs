/// <summary>
/// 퀘스트 목표의 종류.
/// 종류마다 완료되는 시점이 다름.
/// </summary>
public enum QuestObjectiveType
{
    /// <summary> 퀘스트를 준 NPC에게 말을 걸면 완료. </summary>
    Talk,

    /// <summary> 목표 아이템을 수량만큼 가진 채 말을 걸면 완료. 보고할 때 아이템을 차감함. </summary>
    DeliverItem,

    /// <summary> 선물 이벤트로 완료. </summary>
    Gift,

    /// <summary> 지정한 지역에 들어가면 즉시 완료. </summary>
    ReachArea,
}
