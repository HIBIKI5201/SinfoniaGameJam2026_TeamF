using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     画面上端に「提出期限」の警告帯を表示し、DeadlineWarning.DangerRatio に合わせて動かす。
///     表示だけを受け持ち、ゲームの進行や判定は変えない。
/// </summary>
[DefaultExecutionOrder(120)]
public class DeadlineBandView : MonoBehaviour
{
    private const float MinScreenSize = 0.0001f;

    [Header("シーン内の参照")]
    [SerializeField, Tooltip("提出期限の線と画面上端の位置を読むスクロール")]
    private ScrollRig _scrollRig;

    [SerializeField, Tooltip("画面の縦横比と表示範囲を読むカメラ（位置は使わない）")]
    private Camera _camera;

    [SerializeField, Tooltip("提出期限への近づき具合（DangerRatio）を読む警告")]
    private DeadlineWarning _deadlineWarning;

    [SerializeField, Tooltip("プレイ終了時に動きを止めるための進行管理")]
    private GameSession _gameSession;

    [Header("帯のパーツ")]
    [SerializeField, Tooltip("帯全体の範囲を決める RectTransform")]
    private RectTransform _bandRoot;

    [SerializeField, Tooltip("文字と警告マークをまとめて拡大・震えさせる親 RectTransform")]
    private RectTransform _contentRoot;

    [SerializeField, Tooltip("上の縞を並べて横へ流す親 RectTransform")]
    private RectTransform _topStripeTrack;

    [SerializeField, Tooltip("下の縞を並べて横へ流す親 RectTransform")]
    private RectTransform _bottomStripeTrack;

    [Header("縞の設定")]
    [SerializeField, Tooltip("縞の黒い帯の色")]
    private Color _stripeColor = new Color(0.172549f, 0.172549f, 0.172549f, 1f);

    [SerializeField, Range(8f, 80f), Tooltip("縞1本ごとの横の間隔（px）")]
    private float _stripeSpacing = 32f;

    [SerializeField, Range(4f, 40f), Tooltip("斜めの黒い帯の幅（px）")]
    private float _stripeWidth = 14f;

    [SerializeField, Range(20f, 120f), Tooltip("斜めの黒い帯の長さ（px）")]
    private float _stripeLength = 48f;

    [SerializeField, Range(-80f, 80f), Tooltip("縞の傾き角度（度）")]
    private float _stripeAngle = -45f;

    [SerializeField, Range(10, 120), Tooltip("並べる縞の本数（横幅を十分に覆う数）")]
    private int _stripeCount = 68;

    [Header("動きの設定")]
    [SerializeField, Range(0f, 100f), Tooltip("通常時（DangerRatio = 0）の縞の流れる速さ（px/秒）")]
    private float _minStripeSpeed = 15f;

    [SerializeField, Range(10f, 400f), Tooltip("期限ぎりぎり（DangerRatio = 1）の縞の流れる速さ（px/秒）")]
    private float _maxStripeSpeed = 120f;

    [SerializeField, Range(0.5f, 1.5f), Tooltip("通常時（DangerRatio = 0）の文字と警告マークの大きさ倍率")]
    private float _minContentScale = 0.8f;

    [SerializeField, Range(0.5f, 1.5f), Tooltip("期限ぎりぎり（DangerRatio = 1）の文字と警告マークの大きさ倍率")]
    private float _maxContentScale = 1f;

    [SerializeField, Range(0f, 15f), Tooltip("期限ぎりぎり（DangerRatio = 1）の文字と警告マークの最大震え幅（px）")]
    private float _maxShakePixels = 3f;

    private Vector2 _contentBasePosition;
    private float _stripeOffset;

    private Vector2 _lastAnchorMin = new Vector2(-1f, -1f);
    private Vector2 _lastAnchorMax = new Vector2(-1f, -1f);

    private void Awake()
    {
        if (_contentRoot != null)
        {
            _contentBasePosition = _contentRoot.anchoredPosition;
        }

        BuildStripes(_topStripeTrack);
        BuildStripes(_bottomStripeTrack);
    }

    private void Start()
    {
        UpdateBandAnchors();
        ApplyVisualState(0f, 0f, isFrozen: true);
    }

    private void Update()
    {
        UpdateBandAnchors();

        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        float dangerRatio = _deadlineWarning != null ? Mathf.Clamp01(_deadlineWarning.DangerRatio) : 0f;
        ApplyVisualState(dangerRatio, Time.deltaTime, isFrozen: false);
    }

    private void UpdateBandAnchors()
    {
        if (_bandRoot == null || _scrollRig == null)
        {
            return;
        }

        Camera targetCamera = _camera != null ? _camera : Camera.main;
        if (targetCamera == null)
        {
            return;
        }

        float screenHeight = Mathf.Max(MinScreenSize, _scrollRig.ScreenTopY - _scrollRig.ScreenBottomY);
        float bandHeight = Mathf.Max(0f, _scrollRig.ScreenTopY - _scrollRig.DeadlineY);
        float heightRatio = Mathf.Clamp01(bandHeight / screenHeight);

        float aspect = targetCamera.aspect;
        if (aspect <= 0f)
        {
            aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
        }

        float screenWidth = Mathf.Max(MinScreenSize, screenHeight * aspect);
        float widthRatio = Mathf.Clamp01(TerrainGrid.WidthInBlocks / screenWidth);

        Vector2 anchorMin = new Vector2(0.5f - widthRatio * 0.5f, 1f - heightRatio);
        Vector2 anchorMax = new Vector2(0.5f + widthRatio * 0.5f, 1f);

        if (anchorMin != _lastAnchorMin || anchorMax != _lastAnchorMax)
        {
            _lastAnchorMin = anchorMin;
            _lastAnchorMax = anchorMax;
            _bandRoot.anchorMin = anchorMin;
            _bandRoot.anchorMax = anchorMax;
            _bandRoot.offsetMin = Vector2.zero;
            _bandRoot.offsetMax = Vector2.zero;
        }
    }

    private void ApplyVisualState(float dangerRatio, float deltaTime, bool isFrozen)
    {
        if (!isFrozen && _stripeSpacing > 0f)
        {
            float speed = Mathf.Lerp(_minStripeSpeed, _maxStripeSpeed, dangerRatio);
            _stripeOffset += speed * deltaTime;
            if (_stripeOffset >= _stripeSpacing)
            {
                _stripeOffset -= Mathf.Floor(_stripeOffset / _stripeSpacing) * _stripeSpacing;
            }
        }

        if (_topStripeTrack != null)
        {
            _topStripeTrack.anchoredPosition = new Vector2(_stripeOffset, 0f);
        }

        if (_bottomStripeTrack != null)
        {
            _bottomStripeTrack.anchoredPosition = new Vector2(-_stripeOffset, 0f);
        }

        if (_contentRoot != null)
        {
            float scale = Mathf.Lerp(_minContentScale, _maxContentScale, dangerRatio);
            _contentRoot.localScale = new Vector3(scale, scale, 1f);

            float shakeAmplitude = _maxShakePixels * dangerRatio;
            if (!isFrozen && shakeAmplitude > 0f)
            {
                float shakeX = Random.Range(-shakeAmplitude, shakeAmplitude);
                float shakeY = Random.Range(-shakeAmplitude, shakeAmplitude);
                _contentRoot.anchoredPosition = new Vector2(
                    _contentBasePosition.x + shakeX,
                    _contentBasePosition.y + shakeY);
            }
            else
            {
                _contentRoot.anchoredPosition = _contentBasePosition;
            }
        }
    }

    private void BuildStripes(RectTransform track)
    {
        if (track == null || _stripeSpacing <= 0f || _stripeCount <= 0)
        {
            return;
        }

        // 既存の縞が残っていれば消してから作り直す。
        for (int i = track.childCount - 1; i >= 0; i--)
        {
            Destroy(track.GetChild(i).gameObject);
        }

        float startX = -(_stripeCount - 1) * _stripeSpacing * 0.5f;
        Quaternion rotation = Quaternion.Euler(0f, 0f, _stripeAngle);
        Vector2 size = new Vector2(_stripeWidth, _stripeLength);

        for (int i = 0; i < _stripeCount; i++)
        {
            GameObject stripeObject = new GameObject("Stripe");
            RectTransform rect = stripeObject.AddComponent<RectTransform>();
            rect.SetParent(track, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(startX + i * _stripeSpacing, 0f);
            rect.localRotation = rotation;

            Image image = stripeObject.AddComponent<Image>();
            image.color = _stripeColor;
            image.raycastTarget = false;
        }
    }
}
