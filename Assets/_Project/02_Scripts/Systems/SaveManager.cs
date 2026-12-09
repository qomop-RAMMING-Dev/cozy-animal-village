using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Village 씬에서 게임 상태를 SaveData로 모아 저장하고, 불러온 SaveData를 게임에 적용하는 컴포넌트.
/// 세이브 파일이 있으면 이어하고, 없으면 새 세이브 ID로 새 게임을 시작함.
/// 잠에서 깰 때마다(SleepController.WokeUp) 자동 저장하며, 파일 입출력은 SaveFile이 담당함.
/// </summary>
[DisallowMultipleComponent]
public class SaveManager : MonoBehaviour
{
    [SerializeField] private TimeManager _timeManager;
    [SerializeField] private SleepController _sleepController;
    [SerializeField] private PlayerInventory _playerInventory;
    [SerializeField] private ResourceRespawner _resourceRespawner;

    [Tooltip("세이브의 itemId로 ItemData를 찾기 위한 목록. 플레이어가 얻을 수 있는 아이템을 모두 넣어야 함.")]
    [SerializeField] private ItemData[] _knownItems;

    private readonly Dictionary<string, ItemData> _itemsById = new Dictionary<string, ItemData>();

    // Awake에서 읽고 Start에서 적용할 데이터. 새 게임이면 null.
    private SaveData _loadedData;

    /// <summary> 서버 대화 기록과 이 세이브를 묶는 키. Awake 이후부터 사용할 수 있음. </summary>
    public string SaveId { get; private set; }

    private void Awake()
    {
        if (_timeManager == null || _sleepController == null
            || _playerInventory == null || _resourceRespawner == null)
        {
            Debug.LogError($"[{nameof(SaveManager)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        BuildItemLookup();

        // 파일은 Awake에서 읽어 SaveId를 먼저 정함.
        // 다른 컴포넌트가 Start 이전에 SaveId를 읽어도 비어 있지 않게 하기 위함.
        if (SaveFile.TryLoad(out _loadedData) && !string.IsNullOrWhiteSpace(_loadedData.SaveId))
        {
            SaveId = _loadedData.SaveId;
        }
        else
        {
            _loadedData = null;
            SaveId = Guid.NewGuid().ToString("N");
        }
    }

    private void OnEnable()
    {
        _sleepController.WokeUp += Save;
    }

    private void OnDisable()
    {
        if (_sleepController != null)
            _sleepController.WokeUp -= Save;
    }

    private void Start()
    {
        // 모든 컴포넌트의 Awake와 OnEnable(이벤트 구독)이 끝난 뒤 적용해야 시계 UI와 조명이 불러온 시각을 받음.
        if (_loadedData != null)
        {
            Apply(_loadedData);
            _loadedData = null;
        }
        else
        {
            // 새 게임도 바로 저장해 세이브 ID를 유지하고, 타이틀에서 이어하기를 쓸 수 있게 함.
            Save();
        }
    }

    private void Apply(SaveData data)
    {
        _timeManager.Restore(data.Day, data.ElapsedMinutes);

        if (data.Items != null)
        {
            foreach (SavedItem saved in data.Items)
            {
                if (saved == null || saved.Count <= 0) continue;

                if (saved.ItemId != null && _itemsById.TryGetValue(saved.ItemId, out ItemData item))
                    _playerInventory.Inventory.Add(item, saved.Count);

                else
                    Debug.LogWarning($"[{nameof(SaveManager)}] 알 수 없는 아이템이라 건너뜁니다: '{saved.ItemId}'", this);
            }
        }

        if (data.DepletedResources != null)
            _resourceRespawner.RestoreDepleted(data.DepletedResources);

        _sleepController.MovePlayerToWakePoint();
    }

    private void Save()
    {
        var data = new SaveData
        {
            SaveId = SaveId,
            Day = _timeManager.Day,
            ElapsedMinutes = _timeManager.ElapsedMinutes,
            DepletedResources = _resourceRespawner.GetDepletedIndices(),
        };

        foreach (KeyValuePair<ItemData, int> pair in _playerInventory.Inventory.Counts)
        {
            // 목록에 없는 아이템은 저장은 되지만 불러올 때 사라지므로, 불러오기 전에 미리 알림.
            if (!_itemsById.ContainsKey(pair.Key.ItemId ?? string.Empty))
                Debug.LogWarning($"[{nameof(SaveManager)}] '{pair.Key.name}'이(가) Known Items에 없어 불러올 때 사라집니다.", this);

            data.Items.Add(new SavedItem(pair.Key.ItemId, pair.Value));
        }

        if (SaveFile.TrySave(data))
            Debug.Log($"[{nameof(SaveManager)}] 저장 완료: {data.Day}일차", this);
    }

    private void BuildItemLookup()
    {
        if (_knownItems == null) return;

        foreach (ItemData item in _knownItems)
        {
            if (item == null) continue;

            if (string.IsNullOrWhiteSpace(item.ItemId))
            {
                Debug.LogWarning($"[{nameof(SaveManager)}] '{item.name}'에 Item Id가 없습니다.", item);
                continue;
            }

            if (!_itemsById.TryAdd(item.ItemId, item))
                Debug.LogWarning($"[{nameof(SaveManager)}] Item Id가 중복됩니다: '{item.ItemId}'", item);
        }
    }

    // 테스트용: 플레이 중 Inspector에서 컴포넌트 메뉴(:)로 실행함. 타이틀 메뉴 전까지 사용.
    [ContextMenu("Debug/지금 저장")]
    private void DebugSave() => Save();

    [ContextMenu("Debug/세이브 파일 삭제")]
    private void DebugDelete() => SaveFile.TryDelete();
}
