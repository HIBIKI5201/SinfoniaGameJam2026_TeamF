using UnityEngine;

/// <summary>
///     敵1種類分の設定。
/// </summary>
[CreateAssetMenu(fileName = "EnemyData", menuName = "DEEP BURST/敵")]
public class EnemyData : ScriptableObject
{
    [Header("基本")]
    [SerializeField, Range(1, 50), Tooltip("敵のHP")]
    private int _maxHp = 5;

    [SerializeField, Range(0.5f, 20f), Tooltip("画面を横切る速さ（ブロック/秒）")]
    private float _moveSpeed = 6f;

    [SerializeField, Range(0f, 10f), Tooltip("画面の中で上へ流れる速さ（ブロック/秒）")]
    private float _upwardSpeedInScreen = 2f;

    [SerializeField, Range(1, 10), Tooltip("自機に体当たりしたときのダメージ")]
    private int _contactDamage = 1;

    [SerializeField, Range(0, 10000), Tooltip("倒したときに増えるスコア")]
    private int _score = 500;

    [Header("移動中の掘削")]
    [SerializeField, Range(0f, 3f), Tooltip("進みながら掘る円の半径（ブロック）。0 なら掘らない")]
    private float _digRadius = 0.6f;

    [SerializeField, Range(1, 20), Tooltip("進みながら掘る威力（粒の耐久を減らす量）")]
    private int _digPower = 1;

    [SerializeField, Range(0.05f, 2f), Tooltip("何ブロック進むごとに地面を掘るか")]
    private float _digIntervalDistance = 0.25f;

    [Header("倒れたときの爆発")]
    [SerializeField, Range(0f, 6f), Tooltip("倒れたときに爆発で掘る円の半径（ブロック）。0 なら爆発しない")]
    private float _explosionRadius = 2f;

    [SerializeField, Range(1, 20), Tooltip("爆発の威力（粒の耐久を減らす量）")]
    private int _explosionPower = 3;

    [Header("演出")]
    [SerializeField, Tooltip("弾が当たったときの演出")]
    private FeedbackData _hitFeedback;

    [SerializeField, Tooltip("倒れて爆発したときの演出")]
    private FeedbackData _explodeFeedback;

    [SerializeField, Range(0.01f, 0.3f), Tooltip("弾が当たったときに白く光って大きくなる秒数")]
    private float _hitFlashDuration = 0.06f;

    [SerializeField, Range(1f, 1.5f), Tooltip("弾が当たったときに見た目を大きくする倍率")]
    private float _hitFlashScaleMultiplier = 1.15f;

    public int MaxHp => _maxHp;
    public float MoveSpeed => _moveSpeed;
    public float UpwardSpeedInScreen => _upwardSpeedInScreen;
    public int ContactDamage => _contactDamage;
    public int Score => _score;
    public float DigRadius => _digRadius;
    public int DigPower => _digPower;
    public float DigIntervalDistance => _digIntervalDistance;
    public float ExplosionRadius => _explosionRadius;
    public int ExplosionPower => _explosionPower;
    public FeedbackData HitFeedback => _hitFeedback;
    public FeedbackData ExplodeFeedback => _explodeFeedback;
    public float HitFlashDuration => _hitFlashDuration;
    public float HitFlashScaleMultiplier => _hitFlashScaleMultiplier;
}
