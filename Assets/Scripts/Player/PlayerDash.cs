using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
///     自機のダッシュ（移動しながらの掘削・無敵時間・クールタイム）を管理する。
///     上方向へはダッシュできない（斜め上は真横になり、真上はダッシュしない）。
///     PlayerMover より先に実行し、ダッシュを開始したフレームの通常移動も止める。
/// </summary>
[DefaultExecutionOrder(-10)]
public class PlayerDash : MonoBehaviour
{
    // 掘る間隔（ブロック）。0.25 以下にして、フレームレートで結果が変わらないようにする。
    private const float DigInterval = 0.25f;
    private const float DistanceEpsilon = 0.0001f;
    // この量以内の差なら、float の誤差とみなして進めた扱いにする（ブロック）。
    private const float AxisStopTolerance = 0.001f;
    // スティックを真上に倒したときの小さな横ぶれで、横へ飛ばないようにするための最小横入力。
    private const float MinHorizontalInputForUpwardDash = 0.3f;

    [SerializeField, Tooltip("ダッシュの距離・時間・幅・無敵時間・クールタイムの設定")]
    private PlayerData _playerData;

    [SerializeField, Tooltip("移動と当たり判定に使う自機の移動")]
    private PlayerMover _playerMover;

    [SerializeField, Tooltip("ダッシュ中に削る地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("掘った結果の反映と終了判定に使う進行管理")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("ダッシュ開始の演出を鳴らす演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    private InputAction _moveAction;
    private InputAction _dashAction;

    private bool _isDashing;
    private bool _dashedThisFrame;
    private Vector2 _dashDirection;
    private float _dashRemainingDistance;
    private float _distanceUntilNextDig;
    private float _dashInvincibleRemaining;
    private float _cooldownRemaining;

    /// <summary>いまダッシュ中か。</summary>
    public bool IsDashing => _isDashing;

    /// <summary>このフレームで通常移動を止めるべきか。</summary>
    public bool IsBlockingNormalMove => _isDashing || _dashedThisFrame;

    /// <summary>ダッシュによる無敵時間が残っているか。</summary>
    public bool IsDashInvincible => _dashInvincibleRemaining > 0f;

    /// <summary>クールタイムの残り秒数。</summary>
    public float CooldownRemaining => _cooldownRemaining;

    /// <summary>クールタイムのたまり具合（0〜1。1 で使える）。</summary>
    public float CooldownProgress
    {
        get
        {
            float cooldown = _playerData != null ? _playerData.DashCooldown : 0f;
            if (cooldown <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01(1f - _cooldownRemaining / cooldown);
        }
    }

    /// <summary>いまダッシュを使えるか。</summary>
    public bool CanDash => _playerData != null
        && !_isDashing
        && _cooldownRemaining <= 0f
        && (_gameSession == null || !_gameSession.IsEnded);

    private void Awake()
    {
        if (_playerMover == null)
        {
            _playerMover = GetComponent<PlayerMover>();
        }
    }

    private void OnEnable()
    {
        _moveAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
        if (_moveAction != null && !_moveAction.enabled)
        {
            _moveAction.Enable();
        }

        _dashAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Dash") : null;
        if (_dashAction != null && !_dashAction.enabled)
        {
            _dashAction.Enable();
        }
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        _dashedThisFrame = false;

        if (_gameSession != null && _gameSession.IsEnded)
        {
            StopDash();
            return;
        }

        if (_playerData == null || _playerMover == null)
        {
            return;
        }

        UpdateTimers(Time.deltaTime);

        if (!_isDashing && _dashAction != null && _dashAction.WasPressedThisFrame())
        {
            TryStartDash();
        }

        if (_isDashing)
        {
            StepDash(Time.deltaTime);
        }
    }

    /// <summary>
    ///     クールタイムを指定秒数だけ縮める。0 より下にはしない。
    /// </summary>
    public void ReduceCooldown(float seconds)
    {
        if (seconds <= 0f)
        {
            return;
        }

        _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - seconds);
    }

    /// <summary>
    ///     進行中のダッシュ移動を止める。
    /// </summary>
    public void StopDash()
    {
        _isDashing = false;
        _dashRemainingDistance = 0f;
    }

    private void UpdateTimers(float deltaTime)
    {
        if (_cooldownRemaining > 0f)
        {
            _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - deltaTime);
        }

        if (_dashInvincibleRemaining > 0f)
        {
            _dashInvincibleRemaining = Mathf.Max(0f, _dashInvincibleRemaining - deltaTime);
        }
    }

    private void TryStartDash()
    {
        if (!CanDash)
        {
            return;
        }

        Vector2 input = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
        if (!TryGetDashDirection(input, out Vector2 direction))
        {
            return;
        }

        if (!_playerMover.CanStartMoveThroughBreakables(direction))
        {
            return;
        }

        _isDashing = true;
        _dashDirection = direction;
        _dashRemainingDistance = _playerData.DashDistance;
        _distanceUntilNextDig = 0f;
        _cooldownRemaining = _playerData.DashCooldown;
        _dashInvincibleRemaining = _playerData.DashInvincibleDuration;

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_playerData.DashFeedback, transform.position);
        }
    }

    /// <summary>
    ///     移動入力からダッシュの向きを決める。
    ///     上向きの入力は上成分を落とし、横入力が小さければ真上とみなして false を返す。
    /// </summary>
    private bool TryGetDashDirection(Vector2 input, out Vector2 direction)
    {
        if (input.sqrMagnitude <= 0.0001f)
        {
            direction = Vector2.down;
            return true;
        }

        if (input.y > 0f)
        {
            if (Mathf.Abs(input.x) < MinHorizontalInputForUpwardDash)
            {
                direction = Vector2.zero;
                return false;
            }

            direction = input.x > 0f ? Vector2.right : Vector2.left;
            return true;
        }

        direction = input.normalized;
        return true;
    }

    private void StepDash(float deltaTime)
    {
        _dashedThisFrame = true;

        float speed = _playerData.DashDistance / Mathf.Max(0.001f, _playerData.DashDuration);
        float frameDistance = Mathf.Min(_dashRemainingDistance, speed * deltaTime);

        while (frameDistance > DistanceEpsilon && _dashRemainingDistance > DistanceEpsilon)
        {
            if (_distanceUntilNextDig <= DistanceEpsilon)
            {
                float lookAhead = Mathf.Min(DigInterval, _dashRemainingDistance);
                Vector2 digCenter = (Vector2)transform.position + _dashDirection * lookAhead;
                DigAt(digCenter);
                _distanceUntilNextDig = DigInterval;
            }

            float step = Mathf.Min(frameDistance, _distanceUntilNextDig);
            Vector2 stepDelta = _dashDirection * step;
            Vector2 moved = _playerMover.MoveBy(stepDelta);

            frameDistance -= step;
            _dashRemainingDistance -= step;
            _distanceUntilNextDig -= step;

            bool xCanContinue = Mathf.Abs(stepDelta.x) > 1e-5f
                && Mathf.Abs(stepDelta.x) - Mathf.Abs(moved.x) <= AxisStopTolerance;
            bool yCanContinue = Mathf.Abs(stepDelta.y) > 1e-5f
                && Mathf.Abs(stepDelta.y) - Mathf.Abs(moved.y) <= AxisStopTolerance;
            if (!xCanContinue && !yCanContinue)
            {
                StopDash();
                return;
            }
        }

        if (_dashRemainingDistance <= DistanceEpsilon)
        {
            StopDash();
        }
    }

    private void DigAt(Vector2 center)
    {
        if (_terrain == null || _playerData == null)
        {
            return;
        }

        float digRadius = _playerData.DashDigWidth * 0.5f;
        if (digRadius <= 0f)
        {
            return;
        }

        DigResult result = _terrain.Dig(center, digRadius, _playerData.DashDigPower);
        if (_gameSession != null)
        {
            _gameSession.ApplyDigResult(result, center);
        }
    }
}
