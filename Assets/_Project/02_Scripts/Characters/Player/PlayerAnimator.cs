using UnityEngine;

/// <summary>
/// 플레이어 이동 속도를 Animator의 Speed 파라미터로 전달함.
/// </summary>
[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimator : MonoBehaviour
{
    private static readonly int SPEED_HASH = Animator.StringToHash("Speed");

    [SerializeField] private Animator _animator;
    private PlayerMovement _movement;

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        _animator.SetFloat(SPEED_HASH, _movement.CurrentSpeed);
    }
}
