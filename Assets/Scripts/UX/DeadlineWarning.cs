using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
///     自機が画面上端（提出期限）に近づいたとき、赤い Vignette を点滅させて警告音を鳴らす。
///     共有の VolumeProfile アセットを書き換えないよう、再生中に専用のプロファイルを作って使う。
/// </summary>
public class DeadlineWarning : MonoBehaviour
{
    // 体に負担がかかる速い赤点滅を防ぐための上限（回/秒）。
    private const float MaxSafeBlinksPerSecond = 3f;

    [Header("データ")]
    [SerializeField, Tooltip("警告を始める距離を読むスクロール設定")]
    private ScrollData _scrollData;

    [SerializeField, Tooltip("点滅1回ごとに鳴らす警告の演出")]
    private FeedbackData _warningFeedback;

    [Header("シーン内の参照")]
    [SerializeField, Tooltip("画面上端の位置を読むスクロール")]
    private ScrollRig _scrollRig;

    [SerializeField, Tooltip("自機の当たり判定の上の辺を読むための移動")]
    private PlayerMover _playerMover;

    [SerializeField, Tooltip("プレイ終了時に警告を消すための進行管理")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("警告音を鳴らす演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    [SerializeField, Tooltip("赤い Vignette を掛けるための Volume（未設定ならこのオブジェクトに付ける）")]
    private Volume _volume;

    [Header("赤い縁（Vignette）の設定")]
    [SerializeField, Tooltip("警告の色")]
    private Color _warningColor = new Color(1f, 0.05f, 0.05f, 1f);

    [SerializeField, Tooltip("Vignette の中心位置。y を 0.5 より下げると上端側がよく赤くなる")]
    private Vector2 _vignetteCenter = new Vector2(0.5f, 0.15f);

    [SerializeField, Range(0f, 1f), Tooltip("点滅がいちばん暗いときの強さ")]
    private float _minIntensity = 0.08f;

    [SerializeField, Range(0f, 1f), Tooltip("警告に入った直後の点滅ピークの強さ")]
    private float _nearMaxIntensity = 0.55f;

    [SerializeField, Range(0f, 1f), Tooltip("上端ぎりぎりのときの点滅ピークの強さ")]
    private float _closestMaxIntensity = 0.75f;

    [SerializeField, Range(0.05f, 1f), Tooltip("Vignette のぼかし具合")]
    private float _smoothness = 0.55f;

    [Header("点滅の速さ")]
    [SerializeField, Range(0.5f, 3f), Tooltip("警告を始めた直後の点滅の速さ（回/秒）")]
    private float _minBlinksPerSecond = 1f;

    [SerializeField, Range(1f, 3f), Tooltip("上端ぎりぎりのときの点滅の速さ（回/秒・最大3回）")]
    private float _maxBlinksPerSecond = 3f;

    private VolumeProfile _runtimeProfile;
    private Vignette _vignette;

    private bool _isWarningActive;
    private float _blinkPhase;
    private float _currentIntensity;
    private float _dangerRatio;

    /// <summary>いま警告が表示されているか。</summary>
    public bool IsWarningActive => _isWarningActive;

    /// <summary>現在の Vignette の強さ（0 なら消えている）。</summary>
    public float CurrentIntensity => _currentIntensity;

    /// <summary>提出期限への近づき具合（警告していなければ 0、提出期限の線で 1）。</summary>
    public float DangerRatio => _dangerRatio;

    private void Awake()
    {
        SetupRuntimeVolume();
        HideWarning();
    }

    private void OnDestroy()
    {
        if (_runtimeProfile != null)
        {
            Destroy(_runtimeProfile);
            _runtimeProfile = null;
        }
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            HideWarning();
            return;
        }

        if (_scrollData == null || _scrollRig == null || _playerMover == null)
        {
            HideWarning();
            return;
        }

        float warningDistance = _scrollData.WarningDistanceBlocks;
        if (warningDistance <= 0f)
        {
            HideWarning();
            return;
        }

        float distanceToTop = _scrollRig.DeadlineY - _playerMover.HitBoxTopY;
        if (distanceToTop > warningDistance)
        {
            HideWarning();
            return;
        }

        // 提出期限の線に近づくほど 0 → 1 へ大きくなる。
        _dangerRatio = Mathf.Clamp01(1f - distanceToTop / warningDistance);
        UpdateWarningBlink(_dangerRatio, Time.deltaTime);
    }

    private void SetupRuntimeVolume()
    {
        if (_volume == null)
        {
            _volume = GetComponent<Volume>();
        }

        if (_volume == null)
        {
            _volume = gameObject.AddComponent<Volume>();
        }

        _volume.isGlobal = true;
        _volume.priority = 10f;
        _volume.weight = 1f;

        // 共有アセットは触らず、再生中だけのプロファイルを作る。
        _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        _vignette = _runtimeProfile.Add<Vignette>(true);
        _vignette.color.Override(_warningColor);
        _vignette.center.Override(_vignetteCenter);
        _vignette.intensity.Override(0f);
        _vignette.smoothness.Override(_smoothness);
        _vignette.rounded.Override(false);
        _vignette.active = false;

        _volume.profile = _runtimeProfile;
    }

    private void UpdateWarningBlink(float dangerRatio, float deltaTime)
    {
        if (!_isWarningActive)
        {
            _isWarningActive = true;
            _blinkPhase = 0f;
            PlayWarningSound();
        }

        float minRate = Mathf.Clamp(_minBlinksPerSecond, 0.5f, MaxSafeBlinksPerSecond);
        float maxRate = Mathf.Clamp(_maxBlinksPerSecond, minRate, MaxSafeBlinksPerSecond);
        float blinksPerSecond = Mathf.Lerp(minRate, maxRate, dangerRatio);

        _blinkPhase += blinksPerSecond * deltaTime;
        if (_blinkPhase >= 1f)
        {
            _blinkPhase -= Mathf.Floor(_blinkPhase);
            PlayWarningSound();
        }

        // cos 波で 0 → 1 → 0 となめらかに明るさを変える。
        float wave = 0.5f - 0.5f * Mathf.Cos(_blinkPhase * Mathf.PI * 2f);
        float peakIntensity = Mathf.Lerp(_nearMaxIntensity, _closestMaxIntensity, dangerRatio);
        float intensity = Mathf.Lerp(_minIntensity, peakIntensity, wave);

        ApplyVignette(intensity, active: true);
    }

    private void HideWarning()
    {
        _isWarningActive = false;
        _blinkPhase = 0f;
        _dangerRatio = 0f;
        ApplyVignette(0f, active: false);
    }

    private void ApplyVignette(float intensity, bool active)
    {
        _currentIntensity = active ? intensity : 0f;

        if (_vignette == null)
        {
            return;
        }

        _vignette.color.value = _warningColor;
        _vignette.center.value = _vignetteCenter;
        _vignette.smoothness.value = _smoothness;
        _vignette.intensity.value = _currentIntensity;
        _vignette.active = active;
    }

    private void PlayWarningSound()
    {
        if (_feedbackPlayer == null || _warningFeedback == null)
        {
            return;
        }

        Vector3 position = _playerMover != null ? _playerMover.transform.position : transform.position;
        _feedbackPlayer.Play(_warningFeedback, position);
    }
}
