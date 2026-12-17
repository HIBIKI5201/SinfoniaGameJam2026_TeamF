using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
///     Point の Light 2D を、指定した強さから 0 まで指定した秒数で弱める。
///     爆発などの一瞬の強い光に使い、FeedbackPlayer から ObjectPool で使い回す。
/// </summary>
public class FlashLight : MonoBehaviour
{
    [SerializeField, Tooltip("強さを弱める Point の Light 2D（未設定ならこのオブジェクトから取得）")]
    private Light2D _light;

    private float _startIntensity;
    private float _duration;
    private float _remaining;
    private bool _isPlaying;

    /// <summary>いま光っている途中か。</summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>現在の光の強さ。</summary>
    public float CurrentIntensity => _light != null ? _light.intensity : 0f;

    private void Awake()
    {
        ResolveLight();
    }

    /// <summary>
    ///     指定した色・強さ・半径・秒数で光を再生し始める。
    /// </summary>
    public void Play(Color color, float intensity, float outerRadius, float duration)
    {
        ResolveLight();
        if (_light == null || intensity <= 0f || duration <= 0f)
        {
            Stop();
            return;
        }

        _startIntensity = intensity;
        _duration = duration;
        _remaining = duration;
        _isPlaying = true;

        _light.lightType = Light2D.LightType.Point;
        _light.shadowsEnabled = false;
        _light.color = color;
        _light.pointLightInnerRadius = 0f;
        _light.pointLightOuterRadius = Mathf.Max(0f, outerRadius);
        _light.intensity = intensity;
        _light.enabled = true;
    }

    /// <summary>
    ///     光を止めて強さを 0 に戻す。プールへ戻すときにも呼ぶ。
    /// </summary>
    public void Stop()
    {
        _isPlaying = false;
        _startIntensity = 0f;
        _duration = 0f;
        _remaining = 0f;

        if (_light != null)
        {
            _light.intensity = 0f;
            _light.enabled = false;
        }
    }

    private void Update()
    {
        if (!_isPlaying)
        {
            return;
        }

        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        // ヒットストップ中も画面の揺れと同じように実時間で進める。
        _remaining -= Time.unscaledDeltaTime;
        if (_remaining <= 0f)
        {
            Stop();
            return;
        }

        if (_light != null)
        {
            float ratio = _duration > 0f ? _remaining / _duration : 0f;
            _light.intensity = _startIntensity * ratio;
        }
    }

    private void ResolveLight()
    {
        if (_light == null)
        {
            _light = GetComponent<Light2D>();
        }
    }
}
