using UnityEngine;

/// <summary>
///     鉱石を集めたときのレベルアップとショット強化の設定。
/// </summary>
[CreateAssetMenu(fileName = "GrowthData", menuName = "DEEP BURST/成長")]
public class GrowthData : ScriptableObject
{
    [Header("レベルアップ")]
    [SerializeField, Range(1, 100), Tooltip("1レベル上がるのに必要な鉱石のかたまりの数")]
    private int _oreLumpsPerLevel = 10;

    [SerializeField, Range(1, 50), Tooltip("到達できる最大レベル")]
    private int _maxLevel = 10;

    [Header("強化1回で増える量")]
    [SerializeField, Range(0, 10), Tooltip("弾の数と扇の角度の強化1回で増える弾の数")]
    private int _bulletCountPerUpgrade = 1;

    [SerializeField, Range(0f, 60f), Tooltip("弾の数と扇の角度の強化1回で広がる扇の角度（度）")]
    private float _spreadAnglePerUpgrade = 5f;

    [SerializeField, Range(0f, 1f), Tooltip("削る半径の強化1回で増える半径（ブロック）")]
    private float _digRadiusPerUpgrade = 0.1f;

    [SerializeField, Range(0, 10), Tooltip("威力の強化1回で増える威力")]
    private int _bulletPowerPerUpgrade = 1;

    [Header("演出")]
    [SerializeField, Tooltip("レベルが上がったときの演出")]
    private FeedbackData _levelUpFeedback;

    public int OreLumpsPerLevel => _oreLumpsPerLevel;
    public int MaxLevel => _maxLevel;
    public int BulletCountPerUpgrade => _bulletCountPerUpgrade;
    public float SpreadAnglePerUpgrade => _spreadAnglePerUpgrade;
    public float DigRadiusPerUpgrade => _digRadiusPerUpgrade;
    public int BulletPowerPerUpgrade => _bulletPowerPerUpgrade;
    public FeedbackData LevelUpFeedback => _levelUpFeedback;
}
