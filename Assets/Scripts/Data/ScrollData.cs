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

    [SerializeField, Range(0f, 4f), Tooltip("画面上端に表示する提出期限の帯の高さ（ブロック）")]
    private float _deadlineBandHeight = 1.5f;

    [SerializeField, Range(0f, 12f), Tooltip("自機の上の辺から提出期限の線までの距離がこれ以下になったら警告を始める（ブロック）")]
    private float _warningDistanceBlocks = 5f;

    [SerializeField, ReadOnly, Tooltip("今の設定でクリアまでにかかる想定秒数（自動計算）")]
    private float _estimatedClearSeconds;

    public int StageLengthInBlocks => _stageLengthInBlocks;
    public AnimationCurve SpeedCurve => _speedCurve;
    public float PlayerBottomLimitRatio => _playerBottomLimitRatio;
    public float DeadlineBandHeight => _deadlineBandHeight;
    public float WarningDistanceBlocks => _warningDistanceBlocks;
    public float EstimatedClearSeconds => _estimatedClearSeconds;

    private void OnValidate()
    {
        _estimatedClearSeconds = CalculateEstimatedClearSeconds();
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
