using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gameplay 액션맵의 입력을 읽어 다른 컴포넌트에 전달하는 입력 전용 컴포넌트.
/// 이동, 카메라 등 실제 동작 로직은 포함하지 않음.
/// </summary>
public class PlayerInputReader : MonoBehaviour, GameInput.IGameplayActions
{
    /// <summary> 상호작용 키(F)를 눌렀을 때 호출됨. </summary>
    public event Action InteractPressed;

    /// <summary> 도구 휠 키(Tab)를 눌렀을 때 호출됨. </summary>
    public event Action ToolWheelPressed;

    public Vector2 MoveInput { get; private set; }
    public bool IsSprintHeld { get; private set; }
    public Vector2 LookInput { get; private set; }
    public float ZoomInput { get; private set; }
    public Vector2 PointerPosition { get; private set; }

    private GameInput _gameInput;

    private void Awake()
    {
        _gameInput = new GameInput();
        _gameInput.Gameplay.AddCallbacks(this);
    }

    private void OnEnable()
    {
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
        // OneModifier 컴포지트: 우클릭을 누르고 있을 때만 마우스 delta가 전달됨.
        LookInput = context.ReadValue<Vector2>();
    }

    public void OnZoom(InputAction.CallbackContext context)
    {
        ZoomInput = context.ReadValue<float>();
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed)
            InteractPressed?.Invoke();
    }

    public void OnToolWheel(InputAction.CallbackContext context)
    {
        if (context.performed)
            ToolWheelPressed?.Invoke();
    }

    public void OnPoint(InputAction.CallbackContext context)
    {
        PointerPosition = context.ReadValue<Vector2>();
    }
}
