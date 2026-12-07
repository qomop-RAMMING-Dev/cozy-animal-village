using System.Collections.Specialized;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 도구 휠의 칸 하나를 표시하는 UI 컴포넌트.
/// 도구 이름과 아이콘을 보여 주고, 선택 여부에 따라 배경색과 크기를 바꿈.
/// </summary>
public class ToolWheelSlotView : MonoBehaviour
{
    [SerializeField] private Image _background;

    [Tooltip("도구 아이콘. 도구에 아이콘이 없으면 숨김.")]
    [SerializeField] private Image _iconImage;

    [SerializeField] private TMP_Text _nameText;

    [Header("Highlight")]
    [SerializeField] private Color _normalColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] private Color _highlightColor = new Color(1f, 0.85f, 0.4f, 1f);
    [SerializeField, Min(1f)] private float _highlightScale = 1.15f;

    /// <summary>
    /// 칸에 표시할 도구를 설정함. 참조가 빠져 있으면 false를 반환함.
    /// </summary>
    public bool Setup(ToolData tool)
    {
        // 칸은 비활성 패널 아래에 생성되어 Awake가 바로 호출되지 않으므로, 검사를 여기서 함.
        if (_background == null || _iconImage == null || _nameText == null)
        {
            Debug.LogError($"[{nameof(ToolWheelSlotView)}] 필요한 참조가 할당되지 않았습니다.", this);
            return false;
        }

        _nameText.SetText(tool.DisplayName);

        bool hasIcon = tool.Icon != null;
        _iconImage.sprite = tool.Icon;
        _iconImage.gameObject.SetActive(hasIcon);

        SetHighlighted(false);
        return true;
    }

    /// <summary> 선택된 칸이면 강조 색과 크기로, 아니면 기본 상태로 표시함. </summary>
    public void SetHighlighted(bool highlighted)
    {
        _background.color = highlighted ? _highlightColor : _normalColor;
        transform.localScale = Vector3.one * (highlighted ? _highlightScale : 1f);
    }
}
