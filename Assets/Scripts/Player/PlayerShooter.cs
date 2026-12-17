using System;
using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

/// <summary>
///     Shot 入力を押している間、下向きの扇状に弾を撃つ。
///     左右の移動入力に合わせて扇の中心を傾ける。弾は ObjectPool で使い回す。
/// </summary>
public class PlayerShooter : MonoBehaviour
{
    // キーボードの斜め入力は x が約 0.7 になるため、斜めでも最大まで傾くようにする基準値。
    private const float FullTiltInputX = 0.7f;

    // 弾が横や上へ飛ばないようにする最大の角度（度）。
    private const float MaxBulletAngle = 80f;

    [SerializeField, Tooltip("連射間隔・弾数・扇の角度などの設定")]
    private PlayerData _playerData;

    [SerializeField, Tooltip("発射する弾のプレハブ")]
    private Bullet _bulletPrefab;

    [SerializeField, Tooltip("弾が削る地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("画面下端の位置を読むためのスクロール")]
    private ScrollRig _scrollRig;

    [SerializeField, Tooltip("掘った結果を渡す進行管理")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("ショットの演出を鳴らす演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    [SerializeField, Tooltip("レベルに応じた弾数・扇の角度・削る半径・威力を読む成長管理")]
    private PlayerGrowth _playerGrowth;

    private InputAction _moveAction;
    private InputAction _shotAction;
    private InputAction _focusAction;
    private ObjectPool<Bullet> _bulletPool;
    private Action<Bullet> _releaseBulletAction;
    private float _shotTimer;
    private float _currentTiltAngle;

    /// <summary>いま飛んでいる弾の数。</summary>
    public int ActiveBulletCount => _bulletPool != null ? _bulletPool.CountActive : 0;

    /// <summary>プールで作られた弾の合計数（待機中を含む）。</summary>
    public int TotalPooledBulletCount => _bulletPool != null ? _bulletPool.CountAll : 0;

    /// <summary>現在の扇の中心の傾き（度。右が正、左が負）。</summary>
    public float CurrentTiltAngle => _currentTiltAngle;

    private void Awake()
    {
        if (_playerGrowth == null)
        {
            _playerGrowth = GetComponent<PlayerGrowth>();
        }

        _releaseBulletAction = ReleaseBullet;
        _bulletPool = new ObjectPool<Bullet>(
            createFunc: CreateBullet,
            actionOnGet: OnGetBullet,
            actionOnRelease: OnReleaseBullet,
            actionOnDestroy: OnDestroyBullet,
            collectionCheck: true,
            defaultCapacity: 30,
            maxSize: 100);

        // 最初の入力ですぐ撃てるようにしておく。
        _shotTimer = _playerData != null ? _playerData.ShotInterval : 0f;
    }

    private void OnEnable()
    {
        _moveAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
        if (_moveAction != null && !_moveAction.enabled)
        {
            _moveAction.Enable();
        }

        _shotAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Shot") : null;
        if (_shotAction != null && !_shotAction.enabled)
        {
            _shotAction.Enable();
        }

        _focusAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Focus") : null;
        if (_focusAction != null && !_focusAction.enabled)
        {
            _focusAction.Enable();
        }
    }

    private void OnDestroy()
    {
        _bulletPool?.Dispose();
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_playerData == null || _bulletPrefab == null)
        {
            return;
        }

        UpdateTiltAngle(Time.deltaTime);

        float interval = _playerData.ShotInterval;
        _shotTimer += Time.deltaTime;

        if (_shotAction != null && _shotAction.IsPressed())
        {
            if (_shotTimer >= interval)
            {
                FireFan();
                // 連射中は余った時間を繰り越して、フレームレートで遅くならないようにする。
                _shotTimer = Mathf.Min(_shotTimer - interval, interval);
            }
        }
        else if (_shotTimer > interval)
        {
            // 撃っていない間は、次にすぐ撃てる上限で止める。
            _shotTimer = interval;
        }
    }

    private bool IsFocusing => _focusAction != null && _focusAction.IsPressed();

    private void UpdateTiltAngle(float deltaTime)
    {
        if (IsFocusing)
        {
            // 低速中は傾きを 0 にする。離したあとは 0 から普段の傾きへ戻る。
            _currentTiltAngle = 0f;
            return;
        }

        Vector2 moveInput = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
        float tiltRatio = Mathf.Clamp(moveInput.x / FullTiltInputX, -1f, 1f);
        float targetTiltAngle = tiltRatio * _playerData.ShotTiltAngle;
        _currentTiltAngle = Mathf.MoveTowards(
            _currentTiltAngle,
            targetTiltAngle,
            _playerData.ShotTiltSpeed * deltaTime);
    }

    private void FireFan()
    {
        int bulletCount = _playerGrowth != null ? _playerGrowth.BulletCount : _playerData.BulletCount;
        float spreadAngle = _playerGrowth != null ? _playerGrowth.SpreadAngle : _playerData.SpreadAngle;
        if (IsFocusing)
        {
            // 低速中は扇にせず、全弾を真下へ平行に撃つ（発射位置の横幅はそのまま）。
            spreadAngle = 0f;
        }
        float digRadius = _playerGrowth != null ? _playerGrowth.DigRadius : _playerData.DigRadius;
        int bulletPower = _playerGrowth != null ? _playerGrowth.BulletPower : _playerData.BulletPower;
        float spawnWidth = _playerData.ShotSpawnWidth;
        Vector2 center = transform.position;

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_playerData.ShotFeedback, center);
        }

        for (int i = 0; i < bulletCount; i++)
        {
            float t = bulletCount == 1 ? 0.5f : (float)i / (bulletCount - 1);
            float fanAngle = Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, t);
            float angle = Mathf.Clamp(fanAngle + _currentTiltAngle, -MaxBulletAngle, MaxBulletAngle);
            float offsetX = bulletCount == 1 ? 0f : Mathf.Lerp(-spawnWidth * 0.5f, spawnWidth * 0.5f, t);

            float radians = angle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
            Vector2 origin = new Vector2(center.x + offsetX, center.y);

            Bullet bullet = _bulletPool.Get();
            bullet.Launch(origin, direction, digRadius, bulletPower, _playerData, _terrain, _scrollRig, _gameSession, _releaseBulletAction);
        }
    }

    private Bullet CreateBullet()
    {
        return Instantiate(_bulletPrefab);
    }

    private void OnGetBullet(Bullet bullet)
    {
        bullet.gameObject.SetActive(true);
    }

    private void OnReleaseBullet(Bullet bullet)
    {
        bullet.gameObject.SetActive(false);
    }

    private void OnDestroyBullet(Bullet bullet)
    {
        if (bullet != null)
        {
            Destroy(bullet.gameObject);
        }
    }

    private void ReleaseBullet(Bullet bullet)
    {
        _bulletPool.Release(bullet);
    }
}
