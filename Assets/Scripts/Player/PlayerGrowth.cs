using UnityEngine;

/// <summary>
///     鉱石のかたまりを集めてレベルを上げ、ショットの強さを計算する。
///     レベルが上がるたびに (1)弾の数と扇の角度 → (2)削る半径 → (3)威力 の順で1つずつ強くなる。
/// </summary>
public class PlayerGrowth : MonoBehaviour
{
    [SerializeField, Tooltip("レベル1の基本値を読む自機設定")]
    private PlayerData _playerData;

    [SerializeField, Tooltip("必要鉱石数・最大レベル・強化量・演出の成長設定")]
    private GrowthData _growthData;

    [SerializeField, Tooltip("レベルアップの演出を再生する演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    private int _level = 1;
    private int _oreProgress;

    /// <summary>現在のレベル（1 から始まる）。</summary>
    public int CurrentLevel => _level;

    /// <summary>到達できる最大レベル。</summary>
    public int MaxLevel => _growthData != null ? _growthData.MaxLevel : 1;

    /// <summary>最大レベルに達しているか。</summary>
    public bool IsMaxLevel => _level >= MaxLevel;

    /// <summary>次のレベルまでにためた鉱石のかたまりの数（最大レベルでは 0）。</summary>
    public int CurrentOreProgress => IsMaxLevel ? 0 : _oreProgress;

    /// <summary>1レベル上がるのに必要な鉱石のかたまりの数。</summary>
    public int OreLumpsPerLevel => _growthData != null ? _growthData.OreLumpsPerLevel : 0;

    /// <summary>次のレベルまでのたまり具合（0〜1。最大レベルでは 1）。</summary>
    public float LevelProgress
    {
        get
        {
            if (IsMaxLevel)
            {
                return 1f;
            }

            int required = OreLumpsPerLevel;
            if (required <= 0)
            {
                return 1f;
            }

            return Mathf.Clamp01((float)_oreProgress / required);
        }
    }

    /// <summary>現在の1回のショットで撃つ弾の数。</summary>
    public int BulletCount
    {
        get
        {
            int baseCount = _playerData != null ? _playerData.BulletCount : 0;
            int bonus = _growthData != null ? GetBulletAndSpreadUpgradeCount() * _growthData.BulletCountPerUpgrade : 0;
            return baseCount + bonus;
        }
    }

    /// <summary>現在の扇状に広がる角度（度）。</summary>
    public float SpreadAngle
    {
        get
        {
            float baseAngle = _playerData != null ? _playerData.SpreadAngle : 0f;
            float bonus = _growthData != null ? GetBulletAndSpreadUpgradeCount() * _growthData.SpreadAnglePerUpgrade : 0f;
            return baseAngle + bonus;
        }
    }

    /// <summary>現在の弾1発で削る円の半径（ブロック）。</summary>
    public float DigRadius
    {
        get
        {
            float baseRadius = _playerData != null ? _playerData.DigRadius : 0f;
            float bonus = _growthData != null ? GetDigRadiusUpgradeCount() * _growthData.DigRadiusPerUpgrade : 0f;
            return baseRadius + bonus;
        }
    }

    /// <summary>現在の弾1発の威力。</summary>
    public int BulletPower
    {
        get
        {
            int basePower = _playerData != null ? _playerData.BulletPower : 0;
            int bonus = _growthData != null ? GetBulletPowerUpgradeCount() * _growthData.BulletPowerPerUpgrade : 0;
            return basePower + bonus;
        }
    }

    /// <summary>
    ///     集めた鉱石のかたまりの数を足し、必要数に達したらレベルを上げる。
    ///     余りは次のレベルへ繰り越し、最大レベルに達したあとはためない。
    /// </summary>
    public void AddOreLumps(int count)
    {
        if (count <= 0 || _growthData == null)
        {
            return;
        }

        int maxLevel = _growthData.MaxLevel;
        if (_level >= maxLevel)
        {
            _oreProgress = 0;
            return;
        }

        int required = _growthData.OreLumpsPerLevel;
        if (required <= 0)
        {
            return;
        }

        _oreProgress += count;
        int previousLevel = _level;

        while (_level < maxLevel && _oreProgress >= required)
        {
            _oreProgress -= required;
            _level++;
        }

        if (_level >= maxLevel)
        {
            _oreProgress = 0;
        }

        if (_level > previousLevel)
        {
            if (_feedbackPlayer != null)
            {
                _feedbackPlayer.Play(_growthData.LevelUpFeedback, transform.position);
            }

            Debug.Log($"レベルアップ！ Lv.{_level}（弾 {BulletCount} / 扇 {SpreadAngle:0.#}度 / 半径 {DigRadius:0.##} / 威力 {BulletPower}）");
        }
    }

    /// <summary>
    ///     次のレベルまでにためた鉱石を 0 にする。レベルは下げない。
    ///     失った鉱石のかたまりの数を返す。
    /// </summary>
    public int ClearOreProgress()
    {
        int lost = _oreProgress;
        _oreProgress = 0;
        return lost;
    }

    // 総強化回数のうち、1番目（レベル2・5・8…）の強化が何回起きたかを返す。
    private int GetBulletAndSpreadUpgradeCount()
    {
        int totalUpgrades = Mathf.Max(0, _level - 1);
        return (totalUpgrades + 2) / 3;
    }

    // 総強化回数のうち、2番目（レベル3・6・9…）の強化が何回起きたかを返す。
    private int GetDigRadiusUpgradeCount()
    {
        int totalUpgrades = Mathf.Max(0, _level - 1);
        return (totalUpgrades + 1) / 3;
    }

    // 総強化回数のうち、3番目（レベル4・7・10…）の強化が何回起きたかを返す。
    private int GetBulletPowerUpgradeCount()
    {
        int totalUpgrades = Mathf.Max(0, _level - 1);
        return totalUpgrades / 3;
    }
}
