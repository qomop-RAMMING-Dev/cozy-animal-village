using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 대화 중인 NPC의 머리 위에 감정 기호를 표시하는 컴포넌트.
/// 씬에 하나만 두고 모든 NPC가 함께 사용함.
/// </summary>
public class EmotionBubbleView : MonoBehaviour
{
    /// <summary> 감정 하나를 나타내는 기호와 색. </summary>
    [Serializable]
    private struct EmotionStyle
    {
        [SerializeField] private NpcEmotion _emotion;
        [SerializeField] private string _symbol;
        [SerializeField] private Color _color;

        public NpcEmotion Emotion => _emotion;
        public string Symbol => _symbol;
        public Color Color => _color;
    }

    [SerializeField] private PlayerDialogueController _controller;
    [SerializeField] private Transform _cameraTransform;

    [Tooltip("기호를 표시할 3D 텍스트. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private TextMeshPro _bubbleText;

    [Tooltip("NPC의 기준점에서 기호까지의 높이.")]
    [SerializeField] private float _height = 1.5f;

    [Tooltip("목록에 없는 감정은 표시하지 않음 (예: 평온).")]
    [SerializeField] private EmotionStyle[] _styles;

    private void Awake()
    {
        if (_controller == null || _cameraTransform == null || _bubbleText == null)
        {
            Debug.LogError($"[{nameof(EmotionBubbleView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        Hide();
    }

    private void OnEnable()
    {
        _controller.EmotionChanged += HandleEmotionChanged;
        _controller.StateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (_controller != null)
        {
            _controller.EmotionChanged -= HandleEmotionChanged;
            _controller.StateChanged -= HandleStateChanged;
        }

        if (_bubbleText != null)
            Hide();
    }

    private void LateUpdate()
    {
        if (!_bubbleText.gameObject.activeSelf) return;

        Transform npc = _controller.CurrentNpcTransform;
        if (npc == null)
        {
            Hide();
            return;
        }

        // 카메라와 같은 방향을 보게 해서, 기호가 항상 화면 정면으로 보이게 함.
        _bubbleText.transform.SetPositionAndRotation(
            npc.position + Vector3.up * _height, _cameraTransform.rotation);
    }

    private void HandleEmotionChanged(NpcEmotion emotion)
    {
        foreach (EmotionStyle style in _styles)
        {
            if (style.Emotion != emotion) continue;

            _bubbleText.SetText(style.Symbol);
            _bubbleText.color = style.Color;

            _bubbleText.gameObject.SetActive(true);
            return;
        }

        Hide();
    }

    private void HandleStateChanged(DialogueState state)
    {
        // 새 응답을 기다리거나 대화가 끝나면 이전 감정을 지움.
        if (state != DialogueState.WaitingForInput)
            Hide();
    }

    private void Hide() => _bubbleText.gameObject.SetActive(false);
}
