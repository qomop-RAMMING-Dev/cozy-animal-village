/// <summary>
/// 하루의 시간대.
/// AI 서버에는 camelCase 문자열("morning" 등)로 전달되므로, 이름을 바꾸면 Server/schemas.py도 함께 고쳐야 함.
/// </summary>
public enum TimeOfDay
{
    Morning,
    Day,
    Evening,
    Night
}
