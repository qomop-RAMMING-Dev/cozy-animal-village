using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 설정 화면의 "동작 이름 + 현재 키" 한 줄.
/// 키 변경은 직접 하지 않고, 버튼을 누르면 RebindRequested로 알리기만 함.
/// </summary>
public class KeyBindingRow : MonoBehaviour
{
    private const string WAITING_TEXT = "키를 누르세요";

    [Tooltip("바꿀 액션. GameInput 에셋의 Gameplay 액션을 지정함.")]
    [SerializeField] private InputActionReference _action;

    [Tooltip("컴포지트(이동)의 파트 이름(up/down/left/right). 일반 액션이면 비워 둠.")]
    [SerializeField] private string _compositePartName;

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _keyText;

    /// <summary> 키 버튼을 눌렀을 때 호출됨. </summary>
    public event Action<KeyBindingRow> RebindRequested;

    private void Awake()
    {
        if (_action == null || _button == null || _keyText == null)
        {
            Debug.LogError($"[{nameof(KeyBindingRow)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _button.onClick.AddListener(HandleButtonClicked);
    }

    private void OnDisable()
    {
        if (_button != null)
            _button.onClick.RemoveListener(HandleButtonClicked);
    }

    /// <summary>
    /// 주어진 에셋 인스턴스에서 이 줄이 바꿀 액션과 바인딩 인덱스를 찾음.
    /// InputActionReference는 원본 에셋을 가리키므로 ID로 인스턴스의 액션을 다시 찾음.
    /// </summary>
    public bool TryFindBinding(InputActionAsset asset, out InputAction action, out int bindingIndex)
    {
        action = asset.FindAction(_action.action.id);
        bindingIndex = -1;
        if (action == null) return false;

        bool isPart = !string.IsNullOrEmpty(_compositePartName);
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            bool isTarget = isPart
                ? binding.isPartOfComposite && string.Equals(binding.name, _compositePartName, StringComparison.OrdinalIgnoreCase)
                : !binding.isComposite && !binding.isPartOfComposite;

            if (isTarget)
            {
                bindingIndex = i;
                return true;
            }
        }

        return false;
    }

    /// <summary> 현재 바인딩된 키 이름으로 표시를 갱신함. </summary>
    public void Refresh(InputActionAsset asset)
    {
        _keyText.SetText(TryFindBinding(asset, out InputAction action, out int index)
            ? action.GetBindingDisplayString(index)
            : "-");
    }

    /// <summary> 키 입력을 기다리는 중임을 표시함. </summary>
    public void ShowWaiting()
    {
        _keyText.SetText(WAITING_TEXT);
    }

    private void HandleButtonClicked()
    {
        RebindRequested?.Invoke(this);
    }
}
