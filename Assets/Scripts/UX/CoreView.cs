using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
///     ゴール地点に置く「地球の核」の見た目を動かす。
///     普段はゆっくり脈打ち、Explode() が呼ばれると一瞬大きく光ってから消える。
/// </summary>
public class CoreView : MonoBehaviour
{
    [Header("配置の基準")]
    [SerializeField, Tooltip("地表の位置の基準にする地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("ステージの長さ（ゴール深さ）を読むスクロール設定")]
    private ScrollData _scrollData;

    [SerializeField, Range(0f, 20f), Tooltip("ゴールの深さよりどれだけ下に核の中心を置くか（ブロック）")]
    private float _offsetBelowGoalBlocks = 5f;

    [Header("見た目と光")]
    [SerializeField, Tooltip("脈打ちや爆発で動かす円の画像（外側から内側など複数指定可）")]
    private SpriteRenderer[] _circleRenderers;

    [SerializeField, Tooltip("近づいたときに周りを赤く照らす Point の Light 2D")]
    private Light2D _pointLight;

    [Header("脈打ちのアニメーション")]
    [SerializeField, Range(0.1f, 10f), Tooltip("脈打ちの速さ")]
    private float _pulseSpeed = 2.5f;

    [SerializeField, Range(0f, 0.3f), Tooltip("脈打ちで大きさが上下する割合")]
    private float _pulseScaleAmount = 0.05f;

    [SerializeField, Range(0f, 0.5f), Tooltip("脈打ちで明るさが上下する割合")]
    private float _pulseBrightnessAmount = 0.2f;

    [Header("爆発時のアニメーション")]
    [SerializeField, Range(0.05f, 1f), Tooltip("爆発で一瞬大きく白く光る秒数")]
    private float _explodeFlashDuration = 0.2f;

    [SerializeField, Range(0.05f, 1f), Tooltip("光ったあとに消えるまでにかける秒数")]
    private float _explodeFadeDuration = 0.25f;

    [SerializeField, Range(1f, 3f), Tooltip("爆発で一瞬膨らむ大きさの倍率")]
    private float _explodeScaleMultiplier = 1.5f;

    [SerializeField, Range(1f, 5f), Tooltip("爆発で一瞬強くなる光の倍率")]
    private float _explodeLightMultiplier = 2.5f;

    private Vector3 _baseScale;
    private Color[] _baseColors;
    private float _baseLightIntensity;

    private float _pulseTime;
    private bool _isExploding;
    private bool _isDisappeared;
    private float _explodeTimer;

    private void Awake()
    {
        _baseScale = transform.localScale;

        if (_circleRenderers != null)
        {
            _baseColors = new Color[_circleRenderers.Length];
            for (int i = 0; i < _circleRenderers.Length; i++)
            {
                if (_circleRenderers[i] != null)
                {
                    _baseColors[i] = _circleRenderers[i].color;
                }
            }
        }

        if (_pointLight != null)
        {
            _baseLightIntensity = _pointLight.intensity;
        }
    }

    private void Start()
    {
        PlaceAtGoal();
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>() || _isDisappeared)
        {
            return;
        }

        if (_isExploding)
        {
            UpdateExplosion();
        }
        else
        {
            UpdatePulse();
        }
    }

    /// <summary>
    ///     ゴールに到達したときに呼び、核を一瞬大きく光らせてから消す。
    /// </summary>
    public void Explode()
    {
        if (_isExploding || _isDisappeared)
        {
            return;
        }

        _isExploding = true;
        _explodeTimer = 0f;
    }

    /// <summary>
    ///     TerrainGrid と ScrollData の計算を使って、ゴールの少し下に核を配置する。
    /// </summary>
    private void PlaceAtGoal()
    {
        if (_terrain == null || _scrollData == null)
        {
            return;
        }

        Vector3 surface = _terrain.transform.position;
        transform.position = new Vector3(
            surface.x,
            surface.y - _scrollData.StageLengthInBlocks - _offsetBelowGoalBlocks,
            transform.position.z);
    }

    private void UpdatePulse()
    {
        _pulseTime += Time.deltaTime;
        float wave = Mathf.Sin(_pulseTime * _pulseSpeed);

        float scaleFactor = 1f + wave * _pulseScaleAmount;
        transform.localScale = _baseScale * scaleFactor;

        float brightnessFactor = 1f + wave * _pulseBrightnessAmount;
        ApplyColorBrightness(brightnessFactor, 1f);

        if (_pointLight != null)
        {
            _pointLight.intensity = _baseLightIntensity * brightnessFactor;
        }
    }

    private void UpdateExplosion()
    {
        _explodeTimer += Time.deltaTime;
        float flashDuration = Mathf.Max(0.01f, _explodeFlashDuration);
        float fadeDuration = Mathf.Max(0.01f, _explodeFadeDuration);

        if (_explodeTimer < flashDuration)
        {
            float t = _explodeTimer / flashDuration;
            float scaleFactor = Mathf.Lerp(1f, _explodeScaleMultiplier, t);
            transform.localScale = _baseScale * scaleFactor;

            ApplyFlashColor(t, 1f);

            if (_pointLight != null)
            {
                _pointLight.intensity = _baseLightIntensity * Mathf.Lerp(1f, _explodeLightMultiplier, t);
            }

            return;
        }

        float fadeElapsed = _explodeTimer - flashDuration;
        if (fadeElapsed < fadeDuration)
        {
            float t = fadeElapsed / fadeDuration;
            float alpha = 1f - t;
            transform.localScale = _baseScale * _explodeScaleMultiplier;

            ApplyFlashColor(1f, alpha);

            if (_pointLight != null)
            {
                _pointLight.intensity = _baseLightIntensity * _explodeLightMultiplier * alpha;
            }

            return;
        }

        HideCore();
    }

    private void ApplyColorBrightness(float brightnessFactor, float alphaMultiplier)
    {
        if (_circleRenderers == null || _baseColors == null)
        {
            return;
        }

        for (int i = 0; i < _circleRenderers.Length; i++)
        {
            SpriteRenderer renderer = _circleRenderers[i];
            if (renderer == null)
            {
                continue;
            }

            Color baseColor = _baseColors[i];
            renderer.color = new Color(
                Mathf.Clamp01(baseColor.r * brightnessFactor),
                Mathf.Clamp01(baseColor.g * brightnessFactor),
                Mathf.Clamp01(baseColor.b * brightnessFactor),
                baseColor.a * alphaMultiplier);
        }
    }

    private void ApplyFlashColor(float whiteBlend, float alphaMultiplier)
    {
        if (_circleRenderers == null || _baseColors == null)
        {
            return;
        }

        for (int i = 0; i < _circleRenderers.Length; i++)
        {
            SpriteRenderer renderer = _circleRenderers[i];
            if (renderer == null)
            {
                continue;
            }

            Color baseColor = _baseColors[i];
            Color flashed = Color.Lerp(baseColor, Color.white, whiteBlend);
            flashed.a = baseColor.a * alphaMultiplier;
            renderer.color = flashed;
        }
    }

    private void HideCore()
    {
        _isDisappeared = true;
        ApplyFlashColor(1f, 0f);

        if (_circleRenderers != null)
        {
            for (int i = 0; i < _circleRenderers.Length; i++)
            {
                if (_circleRenderers[i] != null)
                {
                    _circleRenderers[i].enabled = false;
                }
            }
        }

        if (_pointLight != null)
        {
            _pointLight.intensity = 0f;
            _pointLight.enabled = false;
        }
    }
}
