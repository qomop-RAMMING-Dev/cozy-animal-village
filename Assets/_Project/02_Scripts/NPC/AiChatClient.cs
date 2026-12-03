using System;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// AI 채팅 서버 호출 결과. 실패해도 예외를 던지지 않고 IsSuccess=false와 원인을 담아 돌려줌.
/// </summary>
public readonly struct ChatResult
{
    private ChatResult(bool isSuccess, string dialogue, NpcEmotion emotion, string error)
    {
        IsSuccess = isSuccess;
        Dialogue = dialogue;
        Emotion = emotion;
        Error = error;
    }

    public bool IsSuccess { get; }
    public string Dialogue { get; }
    public NpcEmotion Emotion { get; }

    /// <summary> 실패 원인. 로그용이며 화면에는 표시하지 않음. </summary>
    public string Error { get; }

    public static ChatResult Success(string dialogue, NpcEmotion emotion) =>
        new ChatResult(true, dialogue, emotion, null);

    public static ChatResult Failure(string error) =>
        new ChatResult(false, null, NpcEmotion.Calm, error);
}

/// <summary>
/// AI 채팅 서버의 POST /chat을 호출하고 응답을 해석함.
/// MonoBehaviour가 아니므로 PlayerDialogueController가 생성해서 사용함.
/// </summary>
public sealed class AiChatClient
{
    private const string CHAT_PATH = "/chat";
    private const string JSON_CONTENT_TYPE = "application/json; charset=utf-8";

    // enum을 서버와 같은 camelCase 문자열로 주고받음. (TimeOfDay.Morning <-> "morning", BestFriend <-> "bestFriend")
    private static readonly JsonSerializerSettings _jsonSettings = new JsonSerializerSettings
    {
        Converters = { new StringEnumConverter(new CamelCaseNamingStrategy()) },
    };

    private readonly string _chatUrl;
    private readonly int _timeoutSec;

    public AiChatClient(AiChatSettings settings)
    {
        if (settings == null) throw new ArgumentNullException(nameof(settings));

        _chatUrl = settings.ServerUrl.TrimEnd('/') + CHAT_PATH;
        _timeoutSec = settings.TimeoutSec;
    }

    /// <summary>
    /// 대화 요청을 보내고 결과를 돌려줌. 서버 실패, 시간 초과, 잘못된 응답은 Failure로 돌려줌.
    /// cancellationToken이 취소되면 요청을 중단하고 OperationCanceledException을 던짐.
    /// </summary>
    public async Awaitable<ChatResult> SendAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        cancellationToken.ThrowIfCancellationRequested();

        string body = JsonConvert.SerializeObject(request, _jsonSettings);

        using var webRequest = new UnityWebRequest(_chatUrl, UnityWebRequest.kHttpVerbPOST);
        webRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        webRequest.downloadHandler = new DownloadHandlerBuffer();
        webRequest.SetRequestHeader("Content-Type", JSON_CONTENT_TYPE);
        webRequest.timeout = _timeoutSec;

        // 대화가 끝나 취소되면 요청을 바로 중단해서, 늦게 온 응답을 기다리지 않게 함.
        // AsyncOperation을 await하면 요청이 끝날 때 메인 스레드에서 이어서 실행됨.
        // 연결 실패, 시간 초과, HTTP 오류도 예외 없이 끝나므로 아래에서 webRequest.result로 판단함.
        using (cancellationToken.Register(webRequest.Abort))
        {
            await webRequest.SendWebRequest();
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (webRequest.result != UnityWebRequest.Result.Success)
            return ChatResult.Failure(DescribeFailure(webRequest));

        return ParseResponse(webRequest.downloadHandler.text);
    }

    private static ChatResult ParseResponse(string json)
    {
        try
        {
            ChatResponse response = JsonConvert.DeserializeObject<ChatResponse>(json, _jsonSettings);
            if (response == null || string.IsNullOrWhiteSpace(response.Dialogue))
                return ChatResult.Failure("응답에 대사가 없음");

            return ChatResult.Success(response.Dialogue, response.Emotion);
        }
        catch (JsonException e)
        {
            // 서버가 모르는 감정 값을 보낸 경우도 여기서 걸림.
            return ChatResult.Failure($"응답 해석 실패: {e.Message}");
        }
    }

    private static string DescribeFailure(UnityWebRequest webRequest)
    {
        if (webRequest.result != UnityWebRequest.Result.ProtocolError)
            return $"{webRequest.result}: {webRequest.error}";

        // 서버가 보낸 오류 코드(rate_limited 등)가 있으면 함께 남김.
        string errorCode = null;
        try
        {
            errorCode = JsonConvert.DeserializeObject<ChatErrorResponse>(
                webRequest.downloadHandler.text, _jsonSettings)?.Error;
        }
        catch (JsonException)
        {
            // FastAPI 검증 오류(422) 등은 형식이 달라서 해석하지 않음.
        }

        return errorCode != null
            ? $"HTTP {webRequest.responseCode} ({errorCode})"
            : $"HTTP {webRequest.responseCode}";
    }
}
