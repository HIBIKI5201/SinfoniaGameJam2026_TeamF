using UnityEngine;

/// <summary>
///     自機の敵との接触・移動・ショット・ダッシュの設定。
/// </summary>
[CreateAssetMenu(fileName = "PlayerData", menuName = "DEEP BURST/自機")]
public class PlayerData : ScriptableObject
{
    [Header("敵との接触")]
    [SerializeField, Range(0f, 5f), Tooltip("敵に触れたあとの無敵時間（秒）")]
    private float _invincibleDuration = 1.5f;

    [SerializeField, Range(0f, 5f), Tooltip("敵に触れたあと、移動が遅くなる秒数")]
    private float _slowDuration = 1.2f;

    [SerializeField, Range(0.1f, 1f), Tooltip("敵に触れて遅くなっている間の移動速度の倍率")]
    private float _slowSpeedMultiplier = 0.5f;

    [Header("移動")]
    [SerializeField, Range(1f, 30f), Tooltip("自機の移動速度（ブロック/秒）")]
    private float _moveSpeed = 12f;

    [SerializeField, Range(0.1f, 1f), Tooltip("低速モード（Focus を押している間）の移動速度の倍率。1 なら遅くならない")]
    private float _focusSpeedMultiplier = 0.5f;

    [SerializeField, Range(0.2f, 2f), Tooltip("地面との当たり判定の1辺の長さ（ブロック）")]
    private float _hitBoxSize = 0.7f;

    [Header("ショット")]
    [SerializeField, Range(0.02f, 1f), Tooltip("ショットを撃つ間隔（秒）")]
    private float _shotInterval = 0.12f;

    [SerializeField, Range(1, 15), Tooltip("1回のショットで撃つ弾の数")]
    private int _bulletCount = 5;

    [SerializeField, Range(0f, 180f), Tooltip("扇状に広がる角度（端から端まで・度）")]
    private float _spreadAngle = 30f;

    [SerializeField, Range(0f, 2f), Tooltip("弾の発射位置の横幅（ブロック）")]
    private float _shotSpawnWidth = 0.5f;

    [SerializeField, Range(1f, 60f), Tooltip("弾の速さ（ブロック/秒）")]
    private float _bulletSpeed = 25f;

    [SerializeField, Range(1, 20), Tooltip("弾1発の威力（粒の耐久を減らす量）")]
    private int _bulletPower = 1;

    [SerializeField, Range(0.1f, 3f), Tooltip("弾1発で削る円の半径（ブロック）")]
    private float _digRadius = 0.7f;

    [SerializeField, Range(0f, 60f), Tooltip("左右に移動しているとき、扇の中心を傾ける最大の角度（度）。0 なら真下に固定")]
    private float _shotTiltAngle = 30f;

    [SerializeField, Range(30f, 3600f), Tooltip("扇の中心が傾く速さ（度/秒）")]
    private float _shotTiltSpeed = 360f;

    [Header("ダッシュ")]
    [SerializeField, Range(0.5f, 15f), Tooltip("1回のダッシュで進む距離（ブロック）")]
    private float _dashDistance = 6f;

    [SerializeField, Range(0.05f, 1f), Tooltip("ダッシュにかかる時間（秒）")]
    private float _dashDuration = 0.22f;

    [SerializeField, Range(0.5f, 6f), Tooltip("ダッシュで掘る幅（ブロック）")]
    private float _dashDigWidth = 2f;

    [SerializeField, Range(1, 50), Tooltip("ダッシュで掘る威力（岩を1回で壊すための値）")]
    private int _dashDigPower = 10;

    [SerializeField, Range(0f, 3f), Tooltip("ダッシュ開始からの無敵時間（秒）")]
    private float _dashInvincibleDuration = 0.27f;

    [SerializeField, Range(0.1f, 30f), Tooltip("ダッシュのクールタイム（秒・ダッシュ開始から数える）")]
    private float _dashCooldown = 3f;

    [SerializeField, Range(0f, 10f), Tooltip("鉱石のかたまり1個で縮むクールタイム（秒）")]
    private float _dashCooldownReductionPerOreLump = 0.5f;

    [Header("演出")]
    [SerializeField, Tooltip("敵に触れたときの演出")]
    private FeedbackData _damageFeedback;

    [SerializeField, Tooltip("敵に触れてためた鉱石を失ったときの演出")]
    private FeedbackData _oreLostFeedback;

    [SerializeField, Tooltip("ダッシュ開始時の演出")]
    private FeedbackData _dashFeedback;

    [SerializeField, Tooltip("ショットを1回撃ったときの演出（弾ごとではない）")]
    private FeedbackData _shotFeedback;

    public float InvincibleDuration => _invincibleDuration;
    public float SlowDuration => _slowDuration;
    public float SlowSpeedMultiplier => _slowSpeedMultiplier;
    public float MoveSpeed => _moveSpeed;
    public float FocusSpeedMultiplier => _focusSpeedMultiplier;
    public float HitBoxSize => _hitBoxSize;
    public float ShotInterval => _shotInterval;
    public int BulletCount => _bulletCount;
    public float SpreadAngle => _spreadAngle;
    public float ShotSpawnWidth => _shotSpawnWidth;
    public float BulletSpeed => _bulletSpeed;
    public int BulletPower => _bulletPower;
    public float DigRadius => _digRadius;
    public float ShotTiltAngle => _shotTiltAngle;
    public float ShotTiltSpeed => _shotTiltSpeed;
    public float DashDistance => _dashDistance;
    public float DashDuration => _dashDuration;
    public float DashDigWidth => _dashDigWidth;
    public int DashDigPower => _dashDigPower;
    public float DashInvincibleDuration => _dashInvincibleDuration;
    public float DashCooldown => _dashCooldown;
    public float DashCooldownReductionPerOreLump => _dashCooldownReductionPerOreLump;
    public FeedbackData DamageFeedback => _damageFeedback;
    public FeedbackData OreLostFeedback => _oreLostFeedback;
    public FeedbackData DashFeedback => _dashFeedback;
    public FeedbackData ShotFeedback => _shotFeedback;
}
