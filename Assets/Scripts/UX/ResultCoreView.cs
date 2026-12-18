using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     リザルトの帯に出す「地球の核」。クリアのときだけ使う。
///     帯の下からせり上がり、到達点の線に触れたら光ってふくらむ。
///     そのあと元の大きさに戻り、核まで着いたことがわかるように帯に残って脈打ち続ける。
///     時間は Time.unscaledDeltaTime で進める（リザルトに合わせる）。
/// </summary>
public class ResultCoreView : MonoBehaviour
{
    [Header("見た目")]
    [SerializeField, Tooltip("核全体の RectTransform（帯の表示枠の中に置く。ピボットは中央。このスクリプトとは別のオブジェクトにする）")]
    private RectTransform _coreRoot;

    [SerializeField, Tooltip("重ねる円の Image（外側の赤 → 内側の黄の順に並べる）")]
    private Image[] _circleImages;

    [Header("せり上がり")]
    [SerializeField, Range(0.1f, 3f), Tooltip("帯の下から線に触れるまでせり上がる秒数")]
    private float _riseDuration = 1.0f;

    [SerializeField, Tooltip("せり上がりはじめる位置（核の親から見た Y 座標。表示枠の下の外にする）")]
    private float _startLocalY = -400f;

    [Header("脈打ち")]
    [SerializeField, Range(0.1f, 10f), Tooltip("脈打ちの速さ")]
    private float _pulseSpeed = 2.5f;

    [SerializeField, Range(0f, 0.3f), Tooltip("脈打ちで大きさが上下する割合")]
    private float _pulseScaleAmount = 0.05f;

    [Header("線に触れたとき")]
    [SerializeField, Range(0.05f, 1f), Tooltip("線に触れて白く光りながらふくらむ秒数")]
    private float _flashDuration = 0.2f;

    [SerializeField, Range(1f, 3f), Tooltip("ふくらんだときの大きさ（倍）")]
    private float _flashScale = 1.5f;

    [SerializeField, Range(0.05f, 1f), Tooltip("ふくらんだあと、元の大きさと色に戻るまでの秒数（核はそのまま残る）")]
    private float _settleDuration = 0.3f;

    private Color[] _baseColors;
    private bool _isPulsing;
    private float _pulseScale = 1f;

    private void Awake()
    {
        RememberColors();
        Hide();
    }

    private void RememberColors()
    {
        if (_baseColors != null) return;

        // 元の色を覚えておく
        _baseColors = new Color[_circleImages.Length];
        for (int i = 0; i < _circleImages.Length; i++)
        {
            _baseColors[i] = _circleImages[i].color;
        }
    }

    private void Update()
    {
        if (!_isPulsing) return;

        // ゆっくり大きくなったり小さくなったりする
        float wave = Mathf.Sin(Time.unscaledTime * _pulseSpeed);
        _pulseScale = 1f + wave * _pulseScaleAmount;
        _coreRoot.localScale = Vector3.one * _pulseScale;
    }

    /// <summary>核を隠す。</summary>
    public void Hide()
    {
        _isPulsing = false;
        _coreRoot.gameObject.SetActive(false);
    }

    /// <summary>
    ///     核をせり上げ、到達点の線（marker）に触れたらはじけさせる。終わるまで待てるコルーチン。
    /// </summary>
    public IEnumerator PlayRoutine(RectTransform marker)
    {
        // 色と大きさを元に戻して表示する
        RememberColors();
        SetColors(0f, 1f);
        _coreRoot.localScale = Vector3.one;
        _coreRoot.gameObject.SetActive(true);
        _isPulsing = true;

        // 線の高さを、核の親から見た座標に直す。核の上のふちが線に届く所がゴール
        RectTransform parent = (RectTransform)_coreRoot.parent;
        float markerLocalY = parent.InverseTransformPoint(marker.position).y;
        float targetY = markerLocalY - _coreRoot.rect.height * 0.5f;

        // 1. 下からせり上がる（最後はゆっくり止まる）
        float elapsed = 0f;
        while (elapsed < _riseDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / _riseDuration);
            float eased = 1f - (1f - t) * (1f - t);
            SetLocalY(Mathf.Lerp(_startLocalY, targetY, eased));
            yield return null;
        }

        SetLocalY(targetY);
        _isPulsing = false;

        // 2. 白く光りながらふくらむ
        float startScale = _pulseScale;
        elapsed = 0f;
        while (elapsed < _flashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / _flashDuration);
            _coreRoot.localScale = Vector3.one * Mathf.Lerp(startScale, _flashScale, t);
            SetColors(t, 1f);
            yield return null;
        }

        // 3. 元の大きさと色に戻る
        elapsed = 0f;
        while (elapsed < _settleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / _settleDuration);
            _coreRoot.localScale = Vector3.one * Mathf.Lerp(_flashScale, 1f, t);
            SetColors(1f - t, 1f);
            yield return null;
        }

        // 4. 核は帯に残し、また脈打たせる
        SetColors(0f, 1f);
        _isPulsing = true;
    }

    private void SetLocalY(float y)
    {
        Vector3 pos = _coreRoot.localPosition;
        pos.y = y;
        _coreRoot.localPosition = pos;
    }

    /// <summary>white：白に寄せる割合、alpha：不透明さ。</summary>
    private void SetColors(float white, float alpha)
    {
        for (int i = 0; i < _circleImages.Length; i++)
        {
            Color c = Color.Lerp(_baseColors[i], Color.white, white);
            c.a = _baseColors[i].a * alpha;
            _circleImages[i].color = c;
        }
    }
}
