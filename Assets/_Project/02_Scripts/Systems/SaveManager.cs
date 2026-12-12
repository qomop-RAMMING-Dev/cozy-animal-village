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
    [SerializeField] private QuestManager _questManager;
    [SerializeField] private AffinitySystem _affinitySystem;
    [SerializeField] private GameEventLog _gameEventLog;

    [Tooltip("세이브의 itemId로 ItemData를 찾기 위한 목록. 플레이어가 얻을 수 있는 아이템을 모두 넣어야 함.")]
    [SerializeField] private ItemData[] _knownItems;

    [Tooltip("저장할 이삿짐 상자(MovingBox)들의 부모. 이 오브젝트 아래(자식, 비활성 포함)의 상자를 모두 저장함.")]
    [SerializeField] private Transform _movingBoxesRoot;

    private readonly Dictionary<string, ItemData> _itemsById = new Dictionary<string, ItemData>();
    private readonly Dictionary<string, MovingBox> _boxesById = new Dictionary<string, MovingBox>();

    // Awake에서 읽고 Start에서 적용할 데이터. 새 게임이면 null.
    private SaveData _loadedData;
    
    // 이어하기로 불러온 시각. 서버 대화 기록을 되돌리는 기준이며, 새 게임이면 _hasLoadedSave가 false.
    private bool _hasLoadedSave;
    private int _loadedDay;
    private int _loadedElapsedMinutes;

    /// <summary> 서버 대화 기록과 이 세이브를 묶는 키. Awake 이후부터 사용할 수 있음. </summary>
    public string SaveId { get; private set; }

    private void Awake()
    {
        if (_timeManager == null || _sleepController == null
            || _playerInventory == null || _resourceRespawner == null
            || _questManager == null || _affinitySystem == null
            || _movingBoxesRoot == null || _gameEventLog == null)
        {
            Debug.LogError($"[{nameof(SaveManager)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        BuildItemLookup();
        BuildBoxLookup();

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
        
        // 대화 턴도 TimeManager 시각으로 저장되므로, 파일 값이 아닌 복원된 시각을 기준으로 씀.
        _hasLoadedSave = true;
        _loadedDay = _timeManager.Day;
        _loadedElapsedMinutes = _timeManager.ElapsedMinutes;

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

        // Restore는 null을 빈 목록으로 처리하므로 옛 세이브도 그대로 넘김.
        _questManager.Restore(data.CompletedQuestIds);
        _affinitySystem.Restore(data.Affinity, data.LastTalkDay, data.LastGiftDay);
        _gameEventLog.Restore(data.RecentEvents);

        // 상자는 퀘스트보다 먼저 복원해도 됨.
        // 꺼져 있는 상자는 열림 상태만 기억했다가 QuestActivator가 켤 때 반영함.
        if (data.OpenedBoxIds != null)
        {
            foreach (string boxId in data.OpenedBoxIds)
            {
                if (boxId != null && _boxesById.TryGetValue(boxId, out MovingBox box))
                    box.RestoreOpened();
                else
                    Debug.LogWarning($"[{nameof(SaveManager)}] 알 수 없는 상자라 건너뜁니다: '{boxId}'", this);
            }
        }

        _sleepController.MovePlayerToWakePoint();
    }

    /// <summary>
    /// 이어하기로 불러온 시각을 돌려줌 (새 게임이면 false).
    /// 잠으로 다시 저장해도 바뀌지 않으며, 서버에서 저장하지 않은 대화를 지우는 기준으로 씀.
    /// </summary>
    public bool TryGetLoadedSavePoint(out int day, out int elapsedMinutes)
    {
        day = _loadedDay;
        elapsedMinutes = _loadedElapsedMinutes;
        return _hasLoadedSave;
    }
    
    private void Save()
    {
        var data = new SaveData
        {
            SaveId = SaveId,
            Day = _timeManager.Day,
            ElapsedMinutes = _timeManager.ElapsedMinutes,
            DepletedResources = _resourceRespawner.GetDepletedIndices(),
            CompletedQuestIds = _questManager.GetCompletedQuestIds(),
            Affinity = _affinitySystem.Value,
            LastTalkDay = _affinitySystem.LastTalkDay,
            LastGiftDay = _affinitySystem.LastGiftDay,
            RecentEvents = _gameEventLog.GetEvents(),
        };

        foreach (KeyValuePair<ItemData, int> pair in _playerInventory.Inventory.Counts)
        {
            // 목록에 없는 아이템은 저장은 되지만 불러올 때 사라지므로, 불러오기 전에 미리 알림.
            if (!_itemsById.ContainsKey(pair.Key.ItemId ?? string.Empty))
                Debug.LogWarning($"[{nameof(SaveManager)}] '{pair.Key.name}'이(가) Known Items에 없어 불러올 때 사라집니다.", this);

            data.Items.Add(new SavedItem(pair.Key.ItemId, pair.Value));
        }

        foreach (MovingBox box in _boxesById.Values)
        {
            // 게임 도중 상자 오브젝트가 파괴되었을 수 있음.
            if (box != null && box.IsOpened)
                data.OpenedBoxIds.Add(box.BoxId);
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

    private void BuildBoxLookup()
    {
        // 상자는 게임 중에 새로 생기지 않으므로 시작할 때 1번만 모아 둠.
        // QuestActivator가 꺼 둔 상자도 빠지지 않도록 includeInactive를 true로 넘김.
        foreach (MovingBox box in _movingBoxesRoot.GetComponentsInChildren<MovingBox>(true))
        {
            if (string.IsNullOrWhiteSpace(box.BoxId))
            {
                Debug.LogWarning($"[{nameof(SaveManager)}] '{box.name}'에 Box Id가 없어 저장되지 않습니다.", box);
                continue;
            }

            if (!_boxesById.TryAdd(box.BoxId, box))
                Debug.LogWarning($"[{nameof(SaveManager)}] Box Id가 중복됩니다: '{box.BoxId}'", box);
        }
    }

    // 테스트용: 플레이 중 Inspector에서 컴포넌트 메뉴(:)로 실행함. 타이틀 메뉴 전까지 사용.
    [ContextMenu("Debug/지금 저장")]
    private void DebugSave() => Save();

    [ContextMenu("Debug/세이브 파일 삭제")]
    private void DebugDelete() => SaveFile.TryDelete();
}
