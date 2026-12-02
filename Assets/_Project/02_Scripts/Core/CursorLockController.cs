using UnityEngine;

/// <summary>
/// 게임플레이 중 마우스 커서의 잠금 및 표시 상태를 관리하는 컴포넌트.
/// 기본은 잠금 상태이며, UI가 열릴 때 UnlockCursor(), 닫힐 때 LockCursor()를 호출함.
/// </summary>
public class CursorLockController : MonoBehaviour
{
    // 실제 Cursor.lockState는 Alt+Tab, 에디터의 Esc 등으로 외부에서 풀릴 수 있으므로,
    // 포커스 복귀 시 어떤 상태로 되돌릴지 판단하기 위해 별도로 보관함.
    private bool _shouldLock = true;

    /// <summary> 게임플레이 기준으로 커서를 잠가야 하는 상태인지 여부. </summary>
    public bool ShouldLock => _shouldLock;

    private void OnEnable()
    {
        ApplyCursorState();
    }

    private void OnDisable()
    {
        // 씬 전환 등으로 이 컴포넌트가 비활성화될 때 커서가 잠긴 채 남지 않도록 해제함.
        // _shouldLock은 건드리지 않으므로, 다시 활성화되면 원래 의도한 상태로 복원됨.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus || !enabled) return;

        // 창으로 돌아왔을 때 UI가 열려 있지 않으면 다시 잠금.
        ApplyCursorState();
    }

    /// <summary>
    /// 커서를 화면 중앙에 고정하고 숨김. UI가 닫힐 때 호출함.
    /// </summary>
    public void LockCursor()
    {
        _shouldLock = true;
        ApplyCursorState();
    }

    /// <summary>
    /// 커서 고정을 해제하고 표시함. UI가 열릴 때 호출함.
    /// </summary>
    public void UnlockCursor()
    {
        _shouldLock = false;
        ApplyCursorState();
    }

    private void ApplyCursorState()
    {
        Cursor.lockState = _shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !_shouldLock;
    }
}
