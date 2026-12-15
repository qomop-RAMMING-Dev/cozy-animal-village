using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gameplay 액션맵의 입력을 읽어 다른 컴포넌트에 전달하는 입력 전용 컴포넌트.
/// 이동, 카메라 등 실제 동작 로직은 포함하지 않음.
/// </summary>
public class PlayerInputReader : MonoBehaviour, GameInput.IGameplayActions
{
    /// <summary> 상호작용 키를 눌렀을 때 호출됨. </summary>
    public event Action InteractPressed;

    /// <summary> 상호작용 키에서 손을 뗐을 때 호출됨. 홀드 취소에 사용함. </summary>
    public event Action InteractReleased;

    /// <summary> 도구 휠 키를 눌렀을 때 호출됨. </summary>
    public event Action ToolWheelPressed;

    /// <summary> 도구 휠 키에서 손을 뗐을 때 호출됨. 선택 확정에 사용함. </summary>
    public event Action ToolWheelReleased;

    /// <summary> 일시정지 키(Esc)를 눌렀을 때 호출됨. </summary>
    public event Action PausePressed;

    public Vector2 MoveInput { get; private set; }
    public bool IsSprintHeld { get; private set; }
    public Vector2 LookInput { get; private set; }
    public float ZoomInput { get; private set; }
    public Vector2 PointerPosition { get; private set; }

    /// <summary> 현재 상호작용 키의 표시 이름(예: F). 안내 UI에 사용함. </summary>
    public string InteractKeyName => _gameInput.Gameplay.Interact.GetBindingDisplayString();

    private GameInput _gameInput;

    private void Awake()
    {
        _gameInput = new GameInput();
        _gameInput.Gameplay.AddCallbacks(this);
    }

    private void OnEnable()
    {
        // 일시정지 메뉴의 설정에서 바꾼 키가 메뉴를 닫고 다시 켜질 때 바로 적용되도록 켤 때마다 읽음.
        // 바인딩 변경은 액션맵이 꺼진 상태에서 해야 하므로 Enable보다 먼저 호출함.
        GameSettings.ApplyBindingOverrides(_gameInput.asset);
        _gameInput.Gameplay.Enable();
    }

    private void OnDisable()
    {
        // Disable 시 진행 중인 액션은 canceled 콜백이 호출되어 값이 기본값으로 돌아감.
        _gameInput.Gameplay.Disable();
    }

    private void OnDestroy()
    {
        _gameInput.Gameplay.RemoveCallbacks(this);
        _gameInput.Dispose();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        // 누를 때 performed(true), 뗄 때 canceled(false)
        IsSprintHeld = context.ReadValueAsButton();
    }

    public void OnRotateCamera(InputAction.CallbackContext context)
    {
        // 마우스 이동량(delta)을 그대로 전달함.
        LookInput = context.ReadValue<Vector2>();
    }

    public void OnZoom(InputAction.CallbackContext context)
    {
        ZoomInput = context.ReadValue<float>();
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        // Button 타입(Interaction 없음)은 누를 때 performed, 뗄 때 canceled가 호출됨.
        if (context.performed)
            InteractPressed?.Invoke();
        else if (context.canceled)
            InteractReleased?.Invoke();
    }

    public void OnToolWheel(InputAction.CallbackContext context)
    {
        // Button 타입(Interaction 없음)은 누를 때 performed.
        // 뗄 때 canceled가 호출됨.
        if (context.performed)
            ToolWheelPressed?.Invoke();
        else if (context.canceled)
            ToolWheelReleased?.Invoke();
    }

    public void OnPause(InputAction.CallbackContext context)
    {
        if (context.performed)
            PausePressed?.Invoke();
    }

    public void OnPoint(InputAction.CallbackContext context)
    {
        PointerPosition = context.ReadValue<Vector2>();
    }
}
