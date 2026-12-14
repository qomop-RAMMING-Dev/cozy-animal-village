using UnityEngine;

/// <summary>
/// 호감도 단계 구간과 증가량을 담는 설정 데이터.
/// 현재 호감도는 AffinitySystem이 관리함.
/// </summary>
[CreateAssetMenu(fileName = "AffinitySettings", menuName = "CozyAnimalVillage/Systems/Affinity Settings")]
public class AffinitySettings : ScriptableObject
{
    [Header("Stage")]
    [Tooltip("친근 단계가 시작되는 호감도.")]
    [SerializeField, Range(1, AffinitySystem.MAX_AFFINITY)] private int _friendlyThreshold = 30;

    [Tooltip("절친 단계가 시작되는 호감도.")]
    [SerializeField, Range(1, AffinitySystem.MAX_AFFINITY)] private int _bestFriendThreshold = 70;

    [Header("Gain")]
    [Tooltip("하루 첫 대화에서 오르는 호감도.")]
    [SerializeField, Min(0)] private int _dailyTalkGain = 4;

    [Tooltip("보통 선물에서 오르는 호감도.")]
    [SerializeField, Min(0)] private int _normalGiftGain = 3;

    [Tooltip("좋아하는 선물에서 오르는 호감도.")]
    [SerializeField, Min(0)] private int _likedGiftGain = 6;

    public int FriendlyThreshold => _friendlyThreshold;
    public int BestFriendThreshold => _bestFriendThreshold;
    public int DailyTalkGain => _dailyTalkGain;

    /// <summary> 선물 등급에 따라 오르는 호감도. </summary>
    public int GetGiftGain(GiftGrade grade)
    {
        switch (grade)
        {
            case GiftGrade.Liked: return _likedGiftGain;
            case GiftGrade.Normal: return _normalGiftGain;
            default: return 0;
        }
    }

    /// <summary> 호감도 값에 해당하는 관계 단계. </summary>
    public RelationshipStage GetStage(int affinity)
    {
        if (affinity >= _bestFriendThreshold)
            return RelationshipStage.BestFriend;
        if (affinity >= _friendlyThreshold)
            return RelationshipStage.Friendly;
        return RelationshipStage.Stranger;
    }

    private void OnValidate()
    {
        // 절친 기준이 친근보다 낮으면 친근 단계가 사라짐.
        _bestFriendThreshold = Mathf.Max(_bestFriendThreshold, _friendlyThreshold);
    }
}
