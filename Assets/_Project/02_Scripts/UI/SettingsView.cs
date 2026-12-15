using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 화면의 탭 전환과, 닫힐 때 설정 저장을 담당하는 UI 컴포넌트.
/// 각 탭의 값 표시와 변경은 ControlSettingsTab, DisplaySettingsTab, SoundSettingsTab이 담당함.
/// 열고 닫기는 이 오브젝트를 켜고 끄는 쪽(TitleMenuView 등)이 담당함.
/// </summary>
public class SettingsView : MonoBehaviour
{
    [Tooltip("탭 버튼. 같은 ToggleGroup에 묶여 있어야 하며, 순서가 Tab Pages와 같아야 함.")]
    [SerializeField] private Toggle[] _tabToggles;

    [Tooltip("탭별 내용. 선택된 탭의 페이지만 켜짐.")]
    [SerializeField] private GameObject[] _tabPages;

    [Tooltip("현재 탭 이름을 보여줄 텍스트. 탭 버튼의 글자를 그대로 씀.")]
    [SerializeField] private TMP_Text _tabTitleText;

    private void Awake()
    {
        if (_tabToggles == null || _tabPages == null || _tabTitleText == null
            || _tabToggles.Length == 0 || _tabToggles.Length != _tabPages.Length)
        {
            Debug.LogError($"[{nameof(SettingsView)}] 탭 참조가 비어 있거나 버튼과 페이지 수가 다릅니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        foreach (Toggle toggle in _tabToggles)
            toggle.onValueChanged.AddListener(HandleTabToggled);

        // 열 때마다 첫 탭부터 보여줌. 이미 켜져 있으면 이벤트가 오지 않으므로 직접 갱신함.
        _tabToggles[0].isOn = true;
        RefreshPages();
    }

    private void OnDisable()
    {
        foreach (Toggle toggle in _tabToggles)
        {
            if (toggle != null)
                toggle.onValueChanged.RemoveListener(HandleTabToggled);
        }

        // 값은 바꾸는 즉시 적용되고, 파일 저장은 닫을 때 한 번만 함.
        GameSettings.Save();
    }

    private void HandleTabToggled(bool isOn)
    {
        // ToggleGroup은 꺼지는 탭과 켜지는 탭 모두 이벤트를 보내므로 켜질 때만 갱신함.
        if (isOn)
            RefreshPages();
    }

    private void RefreshPages()
    {
        for (int i = 0; i < _tabToggles.Length; i++)
        {
            bool isSelected = _tabToggles[i].isOn;
            _tabPages[i].SetActive(isSelected);

            if (isSelected)
            {
                TMP_Text label = _tabToggles[i].GetComponentInChildren<TMP_Text>(true);
                _tabTitleText.SetText(label != null ? label.text : string.Empty);
            }
        }
    }
}
