using UnityEngine;

/// <summary>
/// AI 채팅 서버 연결 설정.
/// </summary>
[CreateAssetMenu(fileName = "AiChatSettings", menuName = "CozyAnimalVillage/NPC/AI Chat Settings")]
public class AiChatSettings : ScriptableObject
{
    [Tooltip("AI 채팅 서버 주소. 끝의 '/'는 있어도 되고 없어도 됨.")]
    [SerializeField] private string _serverUrl = "https://list-manufacturers-criterion-loop.trycloudflare.com";

    [Tooltip("응답을 기다리는 최대 시간 (초). 서버의 최악 응답 시간(Groq 6초 x 2회)보다 길어야 함.")]
    [SerializeField, Min(1)] private int _timeoutSec = 15;

    public string ServerUrl => _serverUrl;
    public int TimeoutSec => _timeoutSec;
}
