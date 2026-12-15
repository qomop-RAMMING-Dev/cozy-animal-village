using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 설정 화면 조작 탭의 키 변경 목록.
/// 편집 전용 GameInput 인스턴스에서 키를 바꾸고, 결과를 GameSettings.Current에 JSON으로 기록함.
/// 파일 저장은 SettingsView가 닫힐 때 함께 처리됨.
/// </summary>
public class KeyBindingSettings : MonoBehaviour
{
    [SerializeField] private KeyBindingRow[] _rows;
    [SerializeField] private Button _resetButton;

    // 리바인딩은 비활성 액션에만 할 수 있으므로 이 인스턴스는 Enable하지 않음.
    private GameInput _gameInput;
    private InputActionRebindingExtensions.RebindingOperation _rebindOperation;

    private void Awake()
    {
        if (_rows == null || _rows.Length == 0 || _resetButton == null)
        {
            Debug.LogError($"[{nameof(KeyBindingSettings)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        _gameInput = new GameInput();
    }

    private void OnEnable()
    {
        GameSettings.ApplyBindingOverrides(_gameInput.asset);
        RefreshAll();

        foreach (KeyBindingRow row in _rows)
            row.RebindRequested += HandleRebindRequested;
        _resetButton.onClick.AddListener(HandleResetClicked);
    }

    private void OnDisable()
    {
        // 탭 전환이나 창 닫기 중에 대기 상태가 남지 않도록 취소함.
        CancelRebind();

        foreach (KeyBindingRow row in _rows)
        {
            if (row != null)
                row.RebindRequested -= HandleRebindRequested;
        }
        if (_resetButton != null)
            _resetButton.onClick.RemoveListener(HandleResetClicked);
    }

    private void OnDestroy()
    {
        _gameInput?.Dispose();
    }

    private void HandleRebindRequested(KeyBindingRow row)
    {
        // 다른 줄이 대기 중이었다면 먼저 취소함.
        CancelRebind();

        if (!row.TryFindBinding(_gameInput.asset, out InputAction action, out int bindingIndex))
        {
            Debug.LogError($"[{nameof(KeyBindingSettings)}] 바꿀 바인딩을 찾지 못했습니다.", row);
            return;
        }

        string previousPath = action.bindings[bindingIndex].effectivePath;
        row.ShowWaiting();

        // Button 타입 액션은 Esc 취소가 자동으로 붙지 않으므로 직접 지정함.
        // anyKey는 실제 키가 아닌 합성 컨트롤이라 제외함.
        _rebindOperation = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(_ =>
            {
                SwapDuplicate(action, bindingIndex, previousPath);
                FinishRebind();
            })
            .OnCancel(_ => FinishRebind())
            .Start();
    }

    private void HandleResetClicked()
    {
        CancelRebind();
        _gameInput.asset.RemoveAllBindingOverrides();
        StoreOverrides();
        RefreshAll();
    }

    /// <summary>
    /// 새 키를 이미 쓰던 다른 바인딩에 이전 키를 넘겨 두 키를 맞바꿈.
    /// Gameplay 맵 안에서만 확인함. 대화 맵은 게임플레이와 동시에 켜지지 않으므로 겹쳐도 됨.
    /// </summary>
    private void SwapDuplicate(InputAction changedAction, int changedIndex, string previousPath)
    {
        string newPath = changedAction.bindings[changedIndex].effectivePath;

        foreach (InputAction action in _gameInput.Gameplay.Get().actions)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action == changedAction && i == changedIndex) continue;

                if (string.Equals(action.bindings[i].effectivePath, newPath, StringComparison.OrdinalIgnoreCase))
                    action.ApplyBindingOverride(i, previousPath);
            }
        }
    }

    private void FinishRebind()
    {
        _rebindOperation?.Dispose();
        _rebindOperation = null;

        StoreOverrides();
        RefreshAll();
    }

    private void CancelRebind()
    {
        // Cancel()은 OnCancel 콜백을 바로 호출하므로 정리는 FinishRebind에서 처리됨.
        _rebindOperation?.Cancel();
    }

    private void StoreOverrides()
    {
        GameSettings.Current.BindingOverridesJson = _gameInput.asset.SaveBindingOverridesAsJson();
    }

    private void RefreshAll()
    {
        foreach (KeyBindingRow row in _rows)
            row.Refresh(_gameInput.asset);
    }
}
