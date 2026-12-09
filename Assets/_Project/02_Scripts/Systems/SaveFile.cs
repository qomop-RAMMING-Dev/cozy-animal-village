using Newtonsoft.Json;
using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 세이브 파일의 경로, 읽기, 쓰기, 삭제를 담당하는 클래스.
/// 게임 상태를 모으고 적용하는 일은 SaveManager가 담당함.
/// SaveManager가 없는 Title 씬에서도 쓸 수 있도록 static으로 둠.
/// </summary>
public static class SaveFile
{
    private const string FILE_NAME = "save.json";
    private const string TEMP_FILE_NAME = "save.json.tmp";
    private const string CORRUPT_FILE_NAME = "save.corrupt.json";

    private static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);
    private static string TempPath => Path.Combine(Application.persistentDataPath, TEMP_FILE_NAME);
    private static string CorruptPath => Path.Combine(Application.persistentDataPath, CORRUPT_FILE_NAME);

    /// <summary> 세이브 파일이 있는지 여부. 타이틀의 이어하기 버튼 활성화에 사용함. </summary>
    public static bool Exists => File.Exists(FilePath);

    /// <summary>
    /// 세이브 파일을 읽음. 파일이 없거나 읽지 못하면 false를 반환함.
    /// 읽지 못한 파일은 다음 저장에 덮어써지기 전에 save.corrupt.json으로 복사해 둠.
    /// </summary>
    public static bool TryLoad(out SaveData data)
    {
        data = null;
        if (!Exists) return false;

        try
        {
            data = JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(FilePath));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is JsonException)
        {
            Debug.LogError($"[{nameof(SaveFile)}] 세이브 파일을 읽지 못했습니다: {e.Message}");
        }

        // 빈 파일은 예외 없이 null이 되므로 손상으로 함께 처리함.
        if (data != null) return true;

        BackupCorruptFile();
        return false;
    }

    /// <summary>
    /// 세이브 파일을 씀. 실패하면 기존 파일은 그대로 남고 false를 반환함.
    /// </summary>
    public static bool TrySave(SaveData data)
    {
        try
        {
            // 임시 파일에 다 쓴 뒤 교체함.
            // 쓰는 도중 게임이 꺼져도 기존 세이브가 깨지지 않게 하기 위함.
            File.WriteAllText(TempPath, JsonConvert.SerializeObject(data, Formatting.Indented));

            if (Exists)
                File.Replace(TempPath, FilePath, null);
            else
                File.Move(TempPath, FilePath);

            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[{nameof(SaveFile)}] 세이브 파일을 쓰지 못했습니다: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 세이브 파일을 지움. "처음부터"에서 사용함.
    /// 지우지 못하면 false를 반환함 (이전 세이브로 이어지지 않도록 호출한 쪽에서 진행을 멈춰야 함).
    /// </summary>
    public static bool TryDelete()
    {
        try
        {
            if (Exists)
                File.Delete(FilePath);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[{nameof(SaveFile)}] 세이브 파일을 지우지 못했습니다: {e.Message}");
            return false;
        }
    }

    private static void BackupCorruptFile()
    {
        try
        {
            File.Copy(FilePath, CorruptPath, true);
            Debug.LogWarning($"[{nameof(SaveFile)}] 손상된 세이브를 보관했습니다: {CorruptPath}");
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[{nameof(SaveFile)}] 손상된 세이브를 보관하지 못했습니다: {e.Message}");
        }
    }
}
