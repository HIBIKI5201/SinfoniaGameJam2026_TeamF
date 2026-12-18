using SymphonyFramework.Attribute;
using UnityEngine;

/// <summary>
///     ステージの長さと、深さに応じたスクロール速度の設定。
/// </summary>
[CreateAssetMenu(fileName = "ScrollData", menuName = "DEEP BURST/スクロール")]
public class ScrollData : ScriptableObject
{
    public const float GoalDepthKm = 6400f;
    public const float MinSpeed = 0.1f;

    // 想定秒数を計算するときに、ステージを何等分して足し合わせるか。
    private const int EstimateSteps = 200;

    [SerializeField, Range(100, 2000), Tooltip("地表から地球の中心までの長さ（ブロック）")]
    private int _stageLengthInBlocks = 900;

    [SerializeField, Tooltip("進み具合（横軸 0〜1）ごとのスクロール速度（縦軸 ブロック/秒）")]
    private AnimationCurve _speedCurve = AnimationCurve.Linear(0f, 3f, 1f, 8f);

    [SerializeField, Range(0.1f, 1f), Tooltip("自機が下へ行ける限界の位置（画面の上端から測った割合）")]
    private float _playerBottomLimitRatio = 0.667f;

    [SerializeField, Range(1f, 2f), Tooltip("自機が下の限界にいるときの、スクロール速度の倍率。1 なら加速しない")]
    private float _maxBoostMultiplier = 1.3f;

    [SerializeField, Range(0f, 1f), Tooltip("倍率が上がり始める自機の位置（画面の上端から測った割合）。これより上では 1 倍")]
    private float _boostStartRatio = 0.333f;

    [SerializeField, Range(0f, 4f), Tooltip("画面上端に表示する提出期限の帯の高さ（ブロック）")]
    private float _deadlineBandHeight = 1.5f;

    [SerializeField, Range(0f, 12f), Tooltip("自機の上の辺から提出期限の線までの距離がこれ以下になったら警告を始める（ブロック）")]
    private float _warningDistanceBlocks = 5f;

    [Header("タイムボーナス")]
    [SerializeField, Range(0, 1000), Tooltip("クリアしたとき、想定秒数より1秒早いごとに足す点数。0 ならボーナスなし")]
    private int _timeBonusPerSecond = 100;

    [SerializeField, ReadOnly, Tooltip("今の設定でクリアまでにかかる想定秒数（自動計算）。タイムボーナスの目標秒数にも使う")]
    private float _estimatedClearSeconds;

    public int StageLengthInBlocks => _stageLengthInBlocks;
    public AnimationCurve SpeedCurve => _speedCurve;
    public float PlayerBottomLimitRatio => _playerBottomLimitRatio;
    public float MaxBoostMultiplier => _maxBoostMultiplier;
    public float BoostStartRatio => _boostStartRatio;
    public float DeadlineBandHeight => _deadlineBandHeight;
    public float WarningDistanceBlocks => _warningDistanceBlocks;
    public float EstimatedClearSeconds => _estimatedClearSeconds;
    public int TimeBonusPerSecond => _timeBonusPerSecond;

    private void OnValidate()
    {
        _estimatedClearSeconds = CalculateEstimatedClearSeconds();
    }

    /// <summary>
    ///     クリアにかかった秒数から、タイムボーナスの点数を返す。
    ///     想定秒数より早いほど多く、想定秒数より遅ければ 0。
    /// </summary>
    public int GetTimeBonus(float clearSeconds)
    {
        // 実行中も今の設定の値を使うため、想定秒数はここで計算し直す。
        float targetSeconds = CalculateEstimatedClearSeconds();
        float fasterSeconds = targetSeconds - clearSeconds;
        if (fasterSeconds <= 0f)
        {
            return 0;
        }

        return Mathf.RoundToInt(fasterSeconds * _timeBonusPerSecond);
    }

    /// <summary>
    ///     進み具合（0〜1）に応じたスクロール速度（ブロック/秒）を返す。
    /// </summary>
    public float GetSpeed(float progress)
    {
        if (_speedCurve == null || _speedCurve.length == 0)
        {
            return MinSpeed;
        }

        float speed = _speedCurve.Evaluate(Mathf.Clamp01(progress));
        return Mathf.Max(MinSpeed, speed);
    }

    /// <summary>
    ///     自機の位置（画面の上端から測った割合。0 が上端、1 が下端）に応じた、スクロール速度の倍率を返す。
    ///     上がり始める位置より上は 1 倍、下の限界の位置で最大倍率。間はなめらかにつなぐ。
    /// </summary>
    public float GetBoostMultiplier(float positionRatio)
    {
        // 上がり始める位置が限界より下に設定されても壊れないようにする。
        float startRatio = Mathf.Min(_boostStartRatio, _playerBottomLimitRatio);
        float t = Mathf.InverseLerp(startRatio, _playerBottomLimitRatio, positionRatio);
        return Mathf.Lerp(1f, _maxBoostMultiplier, Mathf.SmoothStep(0f, 1f, t));
    }

    /// <summary>
    ///     進んだブロック数を深さ（km）に直す。6400km を超えないようにする。
    /// </summary>
    public float BlocksToDepthKm(float blocks)
    {
        if (_stageLengthInBlocks <= 0)
        {
            return 0f;
        }

        float depthKm = Mathf.Max(0f, blocks) / _stageLengthInBlocks * GoalDepthKm;
        return Mathf.Min(GoalDepthKm, depthKm);
    }

    /// <summary>
    ///     深さ（km）をブロック数に直す。
    /// </summary>
    public float DepthKmToBlocks(float depthKm)
    {
        return Mathf.Max(0f, depthKm) / GoalDepthKm * _stageLengthInBlocks;
    }

    /// <summary>
    ///     ステージを細かく区切って、各区間の「距離 ÷ 速さ」を足し合わせて想定秒数を求める。
    /// </summary>
    private float CalculateEstimatedClearSeconds()
    {
        float stepBlocks = (float)_stageLengthInBlocks / EstimateSteps;
        float totalSeconds = 0f;

        for (int i = 0; i < EstimateSteps; i++)
        {
            float progress = (i + 0.5f) / EstimateSteps;
            totalSeconds += stepBlocks / GetSpeed(progress);
        }

        return totalSeconds;
    }
}
