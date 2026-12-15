using Newtonsoft.Json;
using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 설정 파일(settings.json)의 읽기, 쓰기를 담당하는 클래스.
/// 세이브 파일과 따로 두어 "처음부터"로 세이브를 지워도 설정은 남게 함.
/// </summary>
public static class SettingsFile
{
    private const string FILE_NAME = "settings.json";
    private const string TEMP_FILE_NAME = "settings.json.tmp";
    private const string CORRUPT_FILE_NAME = "settings.corrupt.json";

    private static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);
    private static string TempPath => Path.Combine(Application.persistentDataPath, TEMP_FILE_NAME);
    private static string CorruptPath => Path.Combine(Application.persistentDataPath, CORRUPT_FILE_NAME);

    /// <summary>
    /// 설정 파일을 읽음. 파일이 없거나 읽지 못하면 false를 반환함.
    /// 읽지 못한 파일은 다음 저장에 덮어써지기 전에 settings.corrupt.json으로 복사해 둠.
    /// </summary>
    public static bool TryLoad(out GameSettingsData data)
    {
        data = null;
        if (!File.Exists(FilePath)) return false;

        try
        {
            data = JsonConvert.DeserializeObject<GameSettingsData>(File.ReadAllText(FilePath));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is JsonException)
        {
            Debug.LogError($"[{nameof(SettingsFile)}] 설정 파일을 읽지 못했습니다: {e.Message}");
        }

        // 빈 파일은 예외 없이 null이 되므로 손상으로 함께 처리함.
        if (data != null) return true;

        BackupCorruptFile();
        return false;
    }

    /// <summary>
    /// 설정 파일을 씀. 실패하면 기존 파일은 그대로 남고 false를 반환함.
    /// </summary>
    public static bool TrySave(GameSettingsData data)
    {
        try
        {
            // 쓰는 도중 게임이 꺼져도 기존 설정이 깨지지 않도록 임시 파일에 쓴 뒤 교체함.
            File.WriteAllText(TempPath, JsonConvert.SerializeObject(data, Formatting.Indented));

            if (File.Exists(FilePath))
                File.Replace(TempPath, FilePath, null);
            else
                File.Move(TempPath, FilePath);

            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[{nameof(SettingsFile)}] 설정 파일을 쓰지 못했습니다: {e.Message}");
            return false;
        }
    }

    private static void BackupCorruptFile()
    {
        try
        {
            File.Copy(FilePath, CorruptPath, true);
            Debug.LogWarning($"[{nameof(SettingsFile)}] 손상된 설정 파일을 보관했습니다: {CorruptPath}");
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[{nameof(SettingsFile)}] 손상된 설정 파일을 보관하지 못했습니다: {e.Message}");
        }
    }
}
