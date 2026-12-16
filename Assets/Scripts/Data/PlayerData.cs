using UnityEngine;

/// <summary>
///     自機の移動とショットの設定。
/// </summary>
[CreateAssetMenu(fileName = "PlayerData", menuName = "DEEP BURST/自機")]
public class PlayerData : ScriptableObject
{
    [Header("体力")]
    [SerializeField, Range(1, 20), Tooltip("自機の最大HP")]
    private int _maxHp = 3;

    [SerializeField, Range(0f, 5f), Tooltip("ダメージを受けたあとの無敵時間（秒）")]
    private float _invincibleDuration = 1.5f;

    [SerializeField, Range(1, 30), Tooltip("HPが1回復するのに必要な鉱石のかたまりの数")]
    private int _oreLumpsPerHeal = 5;

    [Header("移動")]
    [SerializeField, Range(1f, 30f), Tooltip("自機の移動速度（ブロック/秒）")]
    private float _moveSpeed = 12f;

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

    public int MaxHp => _maxHp;
    public float InvincibleDuration => _invincibleDuration;
    public int OreLumpsPerHeal => _oreLumpsPerHeal;
    public float MoveSpeed => _moveSpeed;
    public float HitBoxSize => _hitBoxSize;
    public float ShotInterval => _shotInterval;
    public int BulletCount => _bulletCount;
    public float SpreadAngle => _spreadAngle;
    public float ShotSpawnWidth => _shotSpawnWidth;
    public float BulletSpeed => _bulletSpeed;
    public int BulletPower => _bulletPower;
    public float DigRadius => _digRadius;
}
