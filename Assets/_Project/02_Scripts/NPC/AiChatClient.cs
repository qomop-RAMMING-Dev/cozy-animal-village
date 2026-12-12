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
    private const string SAVES_PATH = "/saves/";
    private const string ROLLBACK_PATH = "/rollback";
    private const string DIALOGUE_END_PATH = "/dialogue/end";
    private const string JSON_CONTENT_TYPE = "application/json; charset=utf-8";

    // enum을 서버와 같은 camelCase 문자열로 주고받음. (TimeOfDay.Morning <-> "morning", BestFriend <-> "bestFriend")
    private static readonly JsonSerializerSettings _jsonSettings = new JsonSerializerSettings
    {
        Converters = { new StringEnumConverter(new CamelCaseNamingStrategy()) },
    };

    private readonly string _serverUrl;
    private readonly string _chatUrl;
    private readonly int _timeoutSec;

    public AiChatClient(AiChatSettings settings)
    {
        if (settings == null) throw new ArgumentNullException(nameof(settings));

        _serverUrl = settings.ServerUrl.TrimEnd('/');
        _chatUrl = _serverUrl + CHAT_PATH;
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

    /// <summary>
    /// 이어하기로 불러온 세이브의 저장 시각과 그 이후의 대화 기록을 서버에서 지움 (성공하면 true).
    /// cancellationToken이 취소되면 요청을 중단하고 OperationCanceledException을 던짐.
    /// </summary>
    public async Awaitable<bool> RollbackAsync(RollbackRequest request, CancellationToken cancellationToken)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        cancellationToken.ThrowIfCancellationRequested();

        string body = JsonConvert.SerializeObject(request, _jsonSettings);

        using var webRequest = CreateJsonPost(GetSaveUrl(request.SaveId) + ROLLBACK_PATH, body);
        await SendWebRequestAsync(webRequest, cancellationToken);

        return CheckSuccess(webRequest, "대화 기록 되돌리기");
    }

    /// <summary>
    /// 세이브 1개의 대화 기록을 서버에서 모두 지움.
    /// 성공하면 true.
    /// 처음부터 시작할 때 사용함.
    /// </summary>
    public async Awaitable<bool> DeleteSaveAsync(string saveId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(saveId)) throw new ArgumentException("saveId가 비어 있음", nameof(saveId));

        cancellationToken.ThrowIfCancellationRequested();

        using var webRequest = UnityWebRequest.Delete(GetSaveUrl(saveId));
        // Delete()는 응답을 받을 핸들러를 만들지 않아서, 실패 원인을 읽을 수 있게 직접 붙임.
        webRequest.downloadHandler = new DownloadHandlerBuffer();
        await SendWebRequestAsync(webRequest, cancellationToken);

        return CheckSuccess(webRequest, "대화 기록 삭제");
    }

    /// <summary>
    /// 대화가 끝났음을 알려 서버가 아직 정리하지 않은 대화를 장기 기억으로 요약하게 함 (성공하면 true).
    /// 실패해도 정리되지 않은 대화는 다음 대화 종료 때 함께 요약됨.
    /// </summary>
    public async Awaitable<bool> EndDialogueAsync(DialogueEndRequest request, CancellationToken cancellationToken)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        cancellationToken.ThrowIfCancellationRequested();

        string body = JsonConvert.SerializeObject(request, _jsonSettings);

        using var webRequest = CreateJsonPost(_serverUrl + DIALOGUE_END_PATH, body);
        await SendWebRequestAsync(webRequest, cancellationToken);

        return CheckSuccess(webRequest, "대화 기억 정리");
    }

    private string GetSaveUrl(string saveId) => _serverUrl + SAVES_PATH + Uri.EscapeDataString(saveId);

    private static UnityWebRequest CreateJsonPost(string url, string json)
    {
        var webRequest = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        webRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        webRequest.downloadHandler = new DownloadHandlerBuffer();
        webRequest.SetRequestHeader("Content-Type", JSON_CONTENT_TYPE);
        return webRequest;
    }

    private async Awaitable SendWebRequestAsync(UnityWebRequest webRequest, CancellationToken cancellationToken)
    {
        webRequest.timeout = _timeoutSec;
        
        // 대화가 끝나 취소되면 요청을 바로 중단해서, 늦게 온 응답을 기다리지 않게 함.
        // AsyncOperation을 await하면 요청이 끝날 때 메인 스레드에서 이어서 실행됨.
        // 연결 실패, 시간 초과, HTTP 오류도 예외 없이 끝나므로 호출한 쪽에서 webRequest.result로 판단함.
        using (cancellationToken.Register(webRequest.Abort))
        {
            await webRequest.SendWebRequest();
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private static bool CheckSuccess(UnityWebRequest webRequest, string action)
    {
        if (webRequest.result == UnityWebRequest.Result.Success) return true;
        
        Debug.LogWarning($"[{nameof(AiChatClient)}] {action} 실패: {DescribeFailure(webRequest)}");
        return false;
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
