using UnityEngine;

/// <summary>
///     破片・SE・ヒットストップ・画面の揺れ・光をまとめた演出1場面分の設定。
/// </summary>
[CreateAssetMenu(fileName = "FeedbackData", menuName = "DEEP BURST/演出")]
public class FeedbackData : ScriptableObject
{
    [Header("破片")]
    [SerializeField, Tooltip("再生する破片のプレハブ（空なら出さない）")]
    private ParticleSystem _particlePrefab;

    [SerializeField, Tooltip("破片とは別に出す、絵のパーティクル（爆発のアニメーションなど）。色と数は上書きしない。空なら出さない")]
    private ParticleSystem _sheetParticlePrefab;

    [SerializeField, Tooltip("オンにすると、下の色と数でプレハブの設定を上書きする")]
    private bool _overrideParticles = true;

    [SerializeField, Tooltip("破片の色（上書きがオンのとき）")]
    private Color _particleColor = Color.white;

    [SerializeField, Tooltip("オンにすると、1色目と2色目の間からランダムな色にする")]
    private bool _useTwoParticleColors;

    [SerializeField, Tooltip("破片の2色目（2色使いがオンのとき）")]
    private Color _particleSecondColor = Color.white;

    [SerializeField, Range(0, 200), Tooltip("1回に出す破片の数（上書きがオンのとき）")]
    private int _particleCount;

    [Header("効果音（SE）")]
    [SerializeField, Tooltip("鳴らすSE（空なら鳴らさない）")]
    private AudioClip _seClip;

    [SerializeField, Range(0f, 1f), Tooltip("SEの音量")]
    private float _seVolume = 1f;

    [SerializeField, Range(0f, 2f), Tooltip("同じSEを続けて鳴らせる最短間隔（秒）。0なら制限なし")]
    private float _seMinInterval;

    [Header("ヒットストップ")]
    [SerializeField, Range(0f, 1f), Tooltip("時間を一瞬止める秒数（実時間）。0なら止めない")]
    private float _hitStopDuration;

    [Header("画面の揺れ")]
    [SerializeField, Range(0f, 3f), Tooltip("画面を揺らす強さ（ブロック）。0なら揺らさない")]
    private float _shakeStrength;

    [SerializeField, Range(0f, 3f), Tooltip("画面を揺らす秒数。0なら揺らさない")]
    private float _shakeDuration;

    [Header("光")]
    [SerializeField, Tooltip("一瞬だけ光らせる色")]
    private Color _flashColor = Color.white;

    [SerializeField, Range(0f, 10f), Tooltip("光の強さ。0なら光らせない")]
    private float _flashIntensity;

    [SerializeField, Range(0f, 20f), Tooltip("光が届く外側の半径（ブロック）")]
    private float _flashRadius;

    [SerializeField, Range(0f, 3f), Tooltip("光が消えるまでの秒数。0なら光らせない")]
    private float _flashDuration;

    public ParticleSystem ParticlePrefab => _particlePrefab;
    public ParticleSystem SheetParticlePrefab => _sheetParticlePrefab;
    public bool OverrideParticles => _overrideParticles;
    public Color ParticleColor => _particleColor;
    public bool UseTwoParticleColors => _useTwoParticleColors;
    public Color ParticleSecondColor => _particleSecondColor;
    public int ParticleCount => _particleCount;
    public AudioClip SeClip => _seClip;
    public float SeVolume => _seVolume;
    public float SeMinInterval => _seMinInterval;
    public float HitStopDuration => _hitStopDuration;
    public float ShakeStrength => _shakeStrength;
    public float ShakeDuration => _shakeDuration;
    public Color FlashColor => _flashColor;
    public float FlashIntensity => _flashIntensity;
    public float FlashRadius => _flashRadius;
    public float FlashDuration => _flashDuration;

    /// <summary>
    ///     上書き時にパーティクルへ設定する開始色を返す。
    /// </summary>
    public ParticleSystem.MinMaxGradient GetParticleStartColor()
    {
        if (_useTwoParticleColors)
        {
            return new ParticleSystem.MinMaxGradient(_particleColor, _particleSecondColor);
        }

        return new ParticleSystem.MinMaxGradient(_particleColor);
    }
}
