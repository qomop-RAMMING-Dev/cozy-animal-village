using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Dialogue 액션맵의 입력을 읽어 다른 컴포넌트에 전달하는 입력 전용 컴포넌트.
/// 대화 중에만 활성화되며, 이 컴포넌트의 활성화 상태가 곧 Dialogue 액션맵의 활성화 상태임.
/// </summary>
public class DialogueInputReader : MonoBehaviour, GameInput.IDialogueActions
{
    /// <summary> 대화 종료 키(Esc)를 눌렀을 때 호출됨. </summary>
    public event Action CancelPressed;

    private GameInput _gameInput;

    private void Awake()
    {
        _gameInput = new GameInput();
        _gameInput.Dialogue.AddCallbacks(this);
    }

    private void OnEnable()
    {
        _gameInput.Dialogue.Enable();
    }

    private void OnDisable()
    {
        _gameInput.Dialogue.Disable();
    }

    private void OnDestroy()
    {
        _gameInput.Dialogue.RemoveCallbacks(this);
        _gameInput.Dispose();
    }

    public void OnSubmit(InputAction.CallbackContext context)
    {
        // 메시지 전송은 한글 IME 조합 문제를 피하기 위해 TMP_InputField.onSubmit에서 처리함.
        // 인터페이스 구현을 위해 메서드만 두고, 이 액션은 사용하지 않음.
    }

    public void OnCancel(InputAction.CallbackContext context)
    {
        if (context.performed)
            CancelPressed?.Invoke();
    }
}
