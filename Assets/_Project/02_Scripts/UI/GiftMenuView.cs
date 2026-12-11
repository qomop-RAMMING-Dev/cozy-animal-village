using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 대화창의 선물하기 버튼과 선물 목록을 표시하는 UI 컴포넌트.
/// DialoguePanel의 자식에 붙이므로, 대화가 시작되고 끝날 때 함께 켜지고 꺼짐.
/// 선물 규칙은 포함하지 않으며 GiftController가 담당함.
/// </summary>
public class GiftMenuView : MonoBehaviour
{
    private const string GIFT_LABEL = "선물하기";
    private const string GIFTED_LABEL = "오늘은 선물했어";

    [SerializeField] private PlayerDialogueController _dialogueController;
    [SerializeField] private GiftController _giftController;

    [Header("Button")]
    [SerializeField] private Button _giftButton;
    [SerializeField] private TMP_Text _giftButtonLabel;

    [Header("List")]
    [Tooltip("선물 목록 패널. 칸도 이 아래에 생성됨. VerticalLayoutGroup이 있어야 함.")]
    [SerializeField] private GameObject _listPanel;
    [SerializeField] private GiftSlotView _slotPrefab;

    [Tooltip("줄 수 있는 아이템이 없을 때 표시되는 문구.")]
    [SerializeField] private GameObject _emptyText;

    // 목록을 열 때마다 만들지 않고, 필요한 만큼만 늘려 재사용함.
    private readonly List<GiftSlotView> _slots = new List<GiftSlotView>();
    private readonly List<KeyValuePair<ItemData, int>> _items = new List<KeyValuePair<ItemData, int>>();

    private void Awake()
    {
        if (_dialogueController == null || _giftController == null
            || _giftButton == null || _giftButtonLabel == null 
            || _listPanel == null || _slotPrefab == null || _emptyText == null)
        {
            Debug.LogError($"[{nameof(GiftMenuView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _dialogueController.StateChanged += OnStateChanged;

        _giftButton.onClick.AddListener(ToggleList);
        Refresh();
    }

    private void OnDisable()
    {
        if (_dialogueController != null)
            _dialogueController.StateChanged -= OnStateChanged;

        if (_giftButton != null)
            _giftButton.onClick.RemoveListener(ToggleList);
    }

    private void OnStateChanged(DialogueState _) => Refresh();

    /// <summary> 버튼 상태를 갱신하고 목록을 닫음. </summary>
    private void Refresh()
    {
        _listPanel.SetActive(false);

        _giftButton.gameObject.SetActive(_giftController.IsGiftTarget);
        _giftButton.interactable = _giftController.CanGift;

        _giftButtonLabel.SetText(_giftController.HasGiftedToday ? GIFTED_LABEL : GIFT_LABEL);
    }

    private void ToggleList()
    {
        if (_listPanel.activeSelf)
        {
            _listPanel.SetActive(false);
            return;
        }

        _giftController.GetGiftableItems(_items);

        while (_slots.Count < _items.Count)
        {
            GiftSlotView slot = Instantiate(_slotPrefab, _listPanel.transform);
            slot.Initialize(OnSlotClicked);
            _slots.Add(slot);
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            bool isUsed = i < _items.Count;

            _slots[i].gameObject.SetActive(isUsed);

            if (isUsed)
                _slots[i].SetItem(_items[i].Key, _items[i].Value);
        }

        _emptyText.SetActive(_items.Count == 0);
        _listPanel.SetActive(true);
    }

    private void OnSlotClicked(ItemData item)
    {
        _giftController.TryGift(item);

        // 선물은 대화 상태를 바꾸지 않아 StateChanged가 오지 않으므로 직접 갱신함.
        Refresh();
    }
}
