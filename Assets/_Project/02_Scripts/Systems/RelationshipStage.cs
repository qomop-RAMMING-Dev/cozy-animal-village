/// <summary>
/// 플레이어와 NPC의 호감도 단계. 선언 순서가 단계의 높낮이이므로 순서를 바꾸지 않음.
/// AI 서버에는 camelCase 문자열("bestFriend" 등)로 전달되므로, 이름을 바꾸면 Server/schemas.py도 함께 고쳐야 함.
/// </summary>
public enum RelationshipStage
{
    Stranger,
    Friendly,
    BestFriend
}
