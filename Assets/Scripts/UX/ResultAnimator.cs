using System.Collections;
using System.Collections.Generic;
using SymphonyFramework.Exceptions;
using SymphonyFramework.SonorityModule;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
///     リザルト画面の演出を順番に再生する。
///     1. 黒（クリアは白）から明け、掘った跡の帯と深さ・東京タワー換算を増やす
///     2. 到達したら小さく揺らし、見出しを判子のように押す（クリアは白い光と紙吹雪）
///     3. スコアを0から数え上げ、最後に弾ませる
///     4. ボタンを下から順に滑り込ませ、選択中のボタンをゆっくり拡大・縮小させる
/// </summary>
public class ResultAnimator : MonoBehaviour
{
    [Header("連携するコンポーネント")]
    [SerializeField, Tooltip("リザルトの表示とボタン管理")]
    private ResultView _resultView;

    [SerializeField, Tooltip("掘った跡の帯表示")]
    private DugTrailView _dugTrailView;

    [SerializeField, Tooltip("クリア時に帯の下からせり上がる地球の核（なくても動く）")]
    private ResultCoreView _resultCoreView;

    [Header("演出対象のUI")]
    [SerializeField, Tooltip("クリア時の惑星爆発アニメーション")]
    private SpriteSequencePlayer _planetExplosionPlayer;

    [SerializeField, Tooltip("画面全体を覆うフェード用Image（黒または白から明ける）")]
    private Image _fadeOverlay;

    [SerializeField, Tooltip("クリア時の白い光用Image")]
    private Image _clearFlashImage;

    [SerializeField, Tooltip("到達時に小さく揺らす対象（Canvas内のルートパネル）")]
    private RectTransform _shakeTarget;

    [SerializeField, Tooltip("判子のように押す見出しのRectTransform")]
    private RectTransform _headlineRect;

    [SerializeField, Tooltip("数え上げ後に弾ませるスコアのRectTransform")]
    private RectTransform _scoreRect;

    [SerializeField, Tooltip("下から滑り込ませるボタン（順番に並べる）")]
    private RectTransform[] _buttonRects;

    [SerializeField, Tooltip("クリア時に四角い紙吹雪を出す親RectTransform")]
    private RectTransform _confettiContainer;

    [Header("1. 明け＆帯スクロール")]
    [SerializeField, Range(0.1f, 2f), Tooltip("黒（クリアは白）から明ける秒数")]
    private float _fadeInDuration = 0.6f;

    [SerializeField, Tooltip("帯と深さの進み方（最後は減速して止める）")]
    private AnimationCurve _scrollCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 1.8f, 1.8f),
        new Keyframe(0.75f, 0.92f, 0.5f, 0.5f),
        new Keyframe(1f, 1f, 0f, 0f));

    [Header("2. 揺れ＆見出し判子")]
    [SerializeField, Range(0.05f, 0.6f), Tooltip("到達時の揺れの秒数")]
    private float _shakeDuration = 0.22f;

    [SerializeField, Range(0f, 40f), Tooltip("到達時の揺れの大きさ（px）")]
    private float _shakeMagnitude = 12f;

    [SerializeField, Range(0.1f, 1f), Tooltip("見出しの判子アニメーション秒数")]
    private float _stampDuration = 0.28f;

    [SerializeField, Range(1.2f, 4f), Tooltip("見出し判子の開始スケール")]
    private float _stampStartScale = 2.6f;

    [SerializeField, Tooltip("見出し判子の縮み方")]
    private AnimationCurve _stampScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [SerializeField, Range(-15f, 15f), Tooltip("提出期限切れ時の見出しの傾き（度）")]
    private float _deadlineHeadlineAngle = -4f;

    [SerializeField, Range(0.1f, 1.5f), Tooltip("クリア時の白い光が消える秒数")]
    private float _clearFlashDuration = 0.6f;

    [SerializeField, Range(10, 80), Tooltip("クリア時の紙吹雪の粒の数")]
    private int _confettiCount = 36;

    [Header("3. スコアカウントアップ")]
    [SerializeField, Range(0.2f, 2.5f), Tooltip("スコアを0から数え上げる秒数")]
    private float _scoreCountDuration = 0.9f;

    [SerializeField, Range(0.02f, 0.2f), Tooltip("数え上げSEを鳴らす最小間隔（秒）")]
    private float _countSeInterval = 0.06f;

    [SerializeField, Range(0.1f, 0.6f), Tooltip("スコアが最後に弾む秒数")]
    private float _scoreBounceDuration = 0.25f;

    [SerializeField, Range(1f, 1.5f), Tooltip("スコアが弾むときの最大スケール")]
    private float _scoreBounceScale = 1.22f;

    [Header("3.5. 惑星爆発（クリア時のみ）")]
    [SerializeField, Range(0f, 80f), Tooltip("惑星爆発時の揺れの大きさ（px）")]
    private float _explosionShakeMagnitude = 40f;

    [SerializeField, Range(0.05f, 2f), Tooltip("惑星爆発時の揺れの秒数")]
    private float _explosionShakeDuration = 0.5f;

    [Header("4. ボタン登場＆選択中パルス")]
    [SerializeField, Range(0.1f, 0.8f), Tooltip("ボタン1つが滑り込む秒数")]
    private float _buttonSlideDuration = 0.28f;

    [SerializeField, Range(0f, 0.4f), Tooltip("ボタン同士の滑り込み開始のずれ（秒）")]
    private float _buttonSlideDelay = 0.1f;

    [SerializeField, Range(20f, 300f), Tooltip("ボタンが下から滑り込む距離（px）")]
    private float _buttonSlideOffsetY = 120f;

    [SerializeField, Range(0.5f, 5f), Tooltip("選択中ボタンの拡大・縮小の速さ")]
    private float _pulseSpeed = 2.6f;

    [SerializeField, Range(0f, 0.15f), Tooltip("選択中ボタンの拡大・縮小の幅")]
    private float _pulseAmplitude = 0.045f;

    [Header("SE（空でも動作する）")]
    [SerializeField, Tooltip("SE再生用のAudioSource（未設定なら自動追加）")]
    private AudioSource _audioSource;

    [SerializeField, Tooltip("スコア数え上げ時のSE")]
    private AudioClip _countUpSe;

    [SerializeField, Tooltip("見出しの判子を押すときのSE")]
    private AudioClip _stampSe;

    [SerializeField, Tooltip("期限切れのときに判子を押すSE。空ならクリアと同じ _stampSe を使う")]
    private AudioClip _deadlineStampSe;

    [SerializeField, Tooltip("ボタン決定時のSE")]
    private AudioClip _submitSe;

    [SerializeField, Tooltip("惑星爆発時のSE")]
    private AudioClip _explosionSe;

    [SerializeField, Range(0f, 1f), Tooltip("SEの音量")]
    private float _seVolume = 0.8f;

    private bool _isAnimating;
    private bool _canAcceptSkip;
    private bool _isClear;
    private float _targetDepthKm;
    private int _targetScore;
    private Vector2 _shakeOriginPos;
    private Vector2[] _buttonTargetPositions;
    private Coroutine _sequenceCoroutine;
    private readonly List<ConfettiPiece> _confettiPieces = new List<ConfettiPiece>();

    private class ConfettiPiece
    {
        public RectTransform Rect;
        public Vector2 Velocity;
        public float AngularVelocity;
    }

    private void Awake()
    {
        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
            }
        }

        if (_shakeTarget != null)
        {
            _shakeOriginPos = _shakeTarget.anchoredPosition;
        }

        if (_buttonRects != null)
        {
            _buttonTargetPositions = new Vector2[_buttonRects.Length];
            for (int i = 0; i < _buttonRects.Length; i++)
            {
                if (_buttonRects[i] != null)
                {
                    _buttonTargetPositions[i] = _buttonRects[i].anchoredPosition;
                }
            }
        }
    }

    /// <summary>
    ///     リザルト演出を開始する。ResultView.Start から呼ばれる。
    /// </summary>
    public void Play(bool isClear, float depthKm, int score)
    {
        _isClear = isClear;
        _targetDepthKm = Mathf.Max(0f, depthKm);
        _targetScore = Mathf.Max(0, score);

        if (_sequenceCoroutine != null)
        {
            StopCoroutine(_sequenceCoroutine);
        }

        PrepareInitialState();
        _sequenceCoroutine = StartCoroutine(PlaySequenceRoutine());
    }

    /// <summary>
    ///     ボタン決定時のSEを鳴らす。
    /// </summary>
    public void PlaySubmitSe()
    {
        PlaySe(_submitSe);
    }

    /// <summary>
    ///     演出を即座に最終状態へ飛ばす（テストやスキップ入力から呼ぶ）。
    /// </summary>
    public void SkipToEnd()
    {
        if (!_isAnimating) return;

        // 惑星・光・揺れを含め、動いている演出コルーチンをすべて止める。
        StopAllCoroutines();
        _sequenceCoroutine = null;

        ApplyFinalState();
        StartCoroutine(EnableButtonsNextFrameRoutine());
    }

    private void Update()
    {
        if (_isAnimating)
        {
            if (_canAcceptSkip && WasSkipPressedThisFrame())
            {
                SkipToEnd();
            }
        }
        else
        {
            UpdateSelectedButtonPulse();
        }

        UpdateConfetti();
    }

    private void PrepareInitialState()
    {
        _isAnimating = true;
        _canAcceptSkip = false;

        if (_resultView != null)
        {
            _resultView.SetButtonsInteractable(false);
            _resultView.SetHeadline(_isClear);
            _resultView.SetDepthDisplay(0f);
            _resultView.SetScoreDisplay(0);
        }

        if (_dugTrailView != null)
        {
            _dugTrailView.Build();
            _dugTrailView.SetDepth(0f);
        }

        if (_fadeOverlay != null)
        {
            _fadeOverlay.gameObject.SetActive(true);
            _fadeOverlay.color = _isClear ? Color.white : Color.black;
        }

        if (_clearFlashImage != null)
        {
            _clearFlashImage.gameObject.SetActive(false);
        }

        if (_planetExplosionPlayer != null)
        {
            _planetExplosionPlayer.StopAndHide();
        }

        if (_resultCoreView != null)
        {
            _resultCoreView.Hide();
        }

        if (_headlineRect != null)
        {
            _headlineRect.gameObject.SetActive(false);
            _headlineRect.localScale = Vector3.one * _stampStartScale;
            _headlineRect.localRotation = Quaternion.Euler(0f, 0f, _isClear ? 0f : _deadlineHeadlineAngle);
        }

        if (_scoreRect != null)
        {
            _scoreRect.localScale = Vector3.one;
        }

        if (_buttonRects != null)
        {
            for (int i = 0; i < _buttonRects.Length; i++)
            {
                if (_buttonRects[i] == null) continue;
                _buttonRects[i].gameObject.SetActive(false);
                _buttonRects[i].anchoredPosition = _buttonTargetPositions[i] + new Vector2(0f, -_buttonSlideOffsetY);
                _buttonRects[i].localScale = Vector3.one;
            }
        }
    }

    private IEnumerator PlaySequenceRoutine()
    {
        // 前シーンからの入力残りで即スキップされないよう1フレーム待つ。
        yield return null;
        _canAcceptSkip = true;

        // 1. 黒（クリアは白）から明け、帯と深さ・東京タワーを流す
        float scrollDuration = _dugTrailView != null
            ? _dugTrailView.GetScrollDuration(_targetDepthKm)
            : 3f;
        float totalPhase1 = Mathf.Max(_fadeInDuration, scrollDuration);
        float elapsed = 0f;
        float depthSeTimer = 0f;

        while (elapsed < totalPhase1)
        {
            elapsed += Time.unscaledDeltaTime;
            depthSeTimer += Time.unscaledDeltaTime;

            if (_fadeOverlay != null)
            {
                float fadeT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _fadeInDuration));
                Color c = _isClear ? Color.white : Color.black;
                c.a = 1f - fadeT;
                _fadeOverlay.color = c;
                if (fadeT >= 1f)
                {
                    _fadeOverlay.gameObject.SetActive(false);
                }
            }

            float scrollT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, scrollDuration));
            float easedT = _scrollCurve != null && _scrollCurve.length > 0
                ? _scrollCurve.Evaluate(scrollT)
                : scrollT;
            float currentDepth = _targetDepthKm * easedT;

            if (_dugTrailView != null)
            {
                _dugTrailView.SetDepth(currentDepth);
            }

            if (_resultView != null)
            {
                _resultView.SetDepthDisplay(currentDepth);
            }

            if (scrollT < 1f && depthSeTimer >= _countSeInterval)
            {
                depthSeTimer = 0f;
                PlaySe(_countUpSe);
            }

            yield return null;
        }

        if (_dugTrailView != null)
        {
            _dugTrailView.SetDepth(_targetDepthKm);
            _dugTrailView.ShowReachedMarker(_targetDepthKm, true);
        }

        if (_resultView != null)
        {
            _resultView.SetDepthDisplay(_targetDepthKm);
        }

        // 1.5. クリア時のみ、帯の下から核がせり上がり、線に触れて光る（核は帯に残る）
        if (_isClear && _resultCoreView != null && _dugTrailView != null && _dugTrailView.ReachedMarker != null)
        {
            yield return StartCoroutine(_resultCoreView.PlayRoutine(_dugTrailView.ReachedMarker));
        }

        // 2. 到達したら小さく揺らし、見出しを判子のように押す
        StartCoroutine(ShakeRoutine(_shakeMagnitude, _shakeDuration));

        if (_headlineRect != null)
        {
            _headlineRect.gameObject.SetActive(true);
            float stampElapsed = 0f;
            while (stampElapsed < _stampDuration)
            {
                stampElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(stampElapsed / Mathf.Max(0.01f, _stampDuration));
                float eased = _stampScaleCurve != null && _stampScaleCurve.length > 0
                    ? _stampScaleCurve.Evaluate(t)
                    : t;
                float scale = Mathf.Lerp(_stampStartScale, 1f, eased);
                _headlineRect.localScale = Vector3.one * scale;
                yield return null;
            }

            _headlineRect.localScale = Vector3.one;
        }

        AudioClip stampClip = !_isClear && _deadlineStampSe != null ? _deadlineStampSe : _stampSe;
        PlaySe(stampClip);

        if (_isClear)
        {
            StartCoroutine(ClearFlashRoutine());
            SpawnConfetti();
        }

        // 3. スコアを0から数え上げ、最後に弾ませる
        float scoreElapsed = 0f;
        int lastShownScore = -1;

        while (scoreElapsed < _scoreCountDuration)
        {
            scoreElapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(scoreElapsed / Mathf.Max(0.01f, _scoreCountDuration));
            int shownScore = Mathf.RoundToInt(Mathf.Lerp(0f, _targetScore, t));
            if (shownScore != lastShownScore)
            {
                lastShownScore = shownScore;
                if (_resultView != null)
                {
                    _resultView.SetScoreDisplay(shownScore);
                }
            }

            yield return null;
        }

        if (_resultView != null)
        {
            _resultView.SetScoreDisplay(_targetScore);
        }

        if (_scoreRect != null)
        {
            float bounceElapsed = 0f;
            while (bounceElapsed < _scoreBounceDuration)
            {
                bounceElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(bounceElapsed / Mathf.Max(0.01f, _scoreBounceDuration));
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * (_scoreBounceScale - 1f);
                _scoreRect.localScale = Vector3.one * scale;
                yield return null;
            }

            _scoreRect.localScale = Vector3.one;
        }

        // 3.5. クリア時のみ、惑星が爆発する演出を再生する
        if (_isClear && _planetExplosionPlayer != null)
        {
            yield return StartCoroutine(_planetExplosionPlayer.PlayRoutine(() =>
            {
                PlaySe(_explosionSe);
                StartCoroutine(ClearFlashRoutine());
                StartCoroutine(ShakeRoutine(_explosionShakeMagnitude, _explosionShakeDuration));
            }));
        }

        // 4. ランキングを出し、ボタンを下から順に滑り込ませる
        if (_resultView != null)
        {
            _resultView.ShowRanking();
        }

        if (_buttonRects != null && _buttonRects.Length > 0)
        {
            for (int i = 0; i < _buttonRects.Length; i++)
            {
                if (_buttonRects[i] != null)
                {
                    StartCoroutine(SlideButtonRoutine(_buttonRects[i], _buttonTargetPositions[i]));
                }

                if (i < _buttonRects.Length - 1 && _buttonSlideDelay > 0f)
                {
                    yield return new WaitForSecondsRealtime(_buttonSlideDelay);
                }
            }

            yield return new WaitForSecondsRealtime(_buttonSlideDuration);
        }

        _isAnimating = false;
        _canAcceptSkip = false;
        _sequenceCoroutine = null;

        if (_resultView != null)
        {
            _resultView.SetButtonsInteractable(true);
            _resultView.SelectInitialButton();
        }
    }

    private void ApplyFinalState()
    {
        _isAnimating = false;
        _canAcceptSkip = false;

        if (_fadeOverlay != null)
        {
            _fadeOverlay.gameObject.SetActive(false);
        }

        if (_clearFlashImage != null)
        {
            _clearFlashImage.gameObject.SetActive(false);
        }

        if (_planetExplosionPlayer != null)
        {
            _planetExplosionPlayer.StopAndHide();
        }

        if (_shakeTarget != null)
        {
            _shakeTarget.anchoredPosition = _shakeOriginPos;
        }

        if (_dugTrailView != null)
        {
            _dugTrailView.SetDepth(_targetDepthKm);
            _dugTrailView.ShowReachedMarker(_targetDepthKm, true);
        }

        if (_resultView != null)
        {
            _resultView.SetHeadline(_isClear);
            _resultView.SetDepthDisplay(_targetDepthKm);
            _resultView.SetScoreDisplay(_targetScore);
        }

        if (_headlineRect != null)
        {
            _headlineRect.gameObject.SetActive(true);
            _headlineRect.localScale = Vector3.one;
            _headlineRect.localRotation = Quaternion.Euler(0f, 0f, _isClear ? 0f : _deadlineHeadlineAngle);
        }

        if (_scoreRect != null)
        {
            _scoreRect.localScale = Vector3.one;
        }

        if (_buttonRects != null)
        {
            for (int i = 0; i < _buttonRects.Length; i++)
            {
                if (_buttonRects[i] == null) continue;
                _buttonRects[i].gameObject.SetActive(true);
                _buttonRects[i].anchoredPosition = _buttonTargetPositions[i];
                _buttonRects[i].localScale = Vector3.one;
            }
        }

        if (_resultView != null)
        {
            _resultView.ShowRanking();
        }

        if (_isClear && _confettiPieces.Count == 0)
        {
            SpawnConfetti();
        }
    }

    private IEnumerator EnableButtonsNextFrameRoutine()
    {
        // スキップに使った決定・クリック入力でボタンまで押されないように1フレーム待つ。
        yield return null;

        if (_resultView != null)
        {
            _resultView.SetButtonsInteractable(true);
            _resultView.SelectInitialButton();
        }
    }

    private IEnumerator ShakeRoutine(float magnitude, float duration)
    {
        if (_shakeTarget == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float decay = 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            Vector2 offset = Random.insideUnitCircle * (magnitude * decay);
            _shakeTarget.anchoredPosition = _shakeOriginPos + offset;
            yield return null;
        }

        _shakeTarget.anchoredPosition = _shakeOriginPos;
    }

    private IEnumerator ClearFlashRoutine()
    {
        if (_clearFlashImage == null) yield break;

        _clearFlashImage.gameObject.SetActive(true);
        float elapsed = 0f;
        while (elapsed < _clearFlashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _clearFlashDuration));
            _clearFlashImage.color = new Color(1f, 1f, 1f, (1f - t) * 0.75f);
            yield return null;
        }

        _clearFlashImage.gameObject.SetActive(false);
    }

    private IEnumerator SlideButtonRoutine(RectTransform rect, Vector2 targetPos)
    {
        rect.gameObject.SetActive(true);
        Vector2 startPos = targetPos + new Vector2(0f, -_buttonSlideOffsetY);
        float elapsed = 0f;

        while (elapsed < _buttonSlideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _buttonSlideDuration));
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, eased);
            yield return null;
        }

        rect.anchoredPosition = targetPos;
    }

    private void SpawnConfetti()
    {
        if (_confettiContainer == null) return;

        Color[] palette =
        {
            new Color(1f, 0.85f, 0.25f, 1f),
            new Color(1f, 0.45f, 0.55f, 1f),
            new Color(0.4f, 0.85f, 1f, 1f),
            new Color(0.55f, 1f, 0.6f, 1f),
            Color.white,
        };

        for (int i = 0; i < _confettiCount; i++)
        {
            GameObject pieceObj = new GameObject($"Confetti_{i}", typeof(RectTransform), typeof(Image));
            pieceObj.transform.SetParent(_confettiContainer, false);

            RectTransform rt = pieceObj.GetComponent<RectTransform>();
            float size = Random.Range(10f, 20f);
            rt.sizeDelta = new Vector2(size, size * Random.Range(0.6f, 1.3f));
            rt.anchoredPosition = new Vector2(Random.Range(-900f, 900f), Random.Range(520f, 900f));

            Image img = pieceObj.GetComponent<Image>();
            img.color = palette[i % palette.Length];
            img.raycastTarget = false;

            _confettiPieces.Add(new ConfettiPiece
            {
                Rect = rt,
                Velocity = new Vector2(Random.Range(-90f, 90f), Random.Range(-280f, -120f)),
                AngularVelocity = Random.Range(-240f, 240f),
            });
        }
    }

    private void UpdateConfetti()
    {
        if (_confettiPieces.Count == 0) return;

        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < _confettiPieces.Count; i++)
        {
            ConfettiPiece piece = _confettiPieces[i];
            if (piece.Rect == null) continue;

            Vector2 pos = piece.Rect.anchoredPosition;
            pos += piece.Velocity * dt;
            if (pos.y < -600f)
            {
                pos.y = 600f;
                pos.x = Random.Range(-900f, 900f);
            }

            piece.Rect.anchoredPosition = pos;
            piece.Rect.Rotate(0f, 0f, piece.AngularVelocity * dt);
        }
    }

    private void UpdateSelectedButtonPulse()
    {
        if (_buttonRects == null || EventSystem.current == null) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        float pulseScale = 1f + Mathf.Sin(Time.unscaledTime * _pulseSpeed) * _pulseAmplitude;

        for (int i = 0; i < _buttonRects.Length; i++)
        {
            RectTransform rt = _buttonRects[i];
            if (rt == null || !rt.gameObject.activeInHierarchy) continue;

            bool isSelected = selected != null && rt.gameObject == selected;
            rt.localScale = isSelected ? Vector3.one * pulseScale : Vector3.one;
        }
    }

    private bool WasSkipPressedThisFrame()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        if (Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame ||
             Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
             Keyboard.current.spaceKey.wasPressedThisFrame))
        {
            return true;
        }

        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    private void PlaySe(AudioClip clip)
    {
        if (clip == null || _seVolume <= 0f)
        {
            return;
        }

        try
        {
            if (Sonority.TryGetSource(AudioGroupTypeEnum.SE.ToString(), out AudioSource source) && source != null)
            {
                source.PlayOneShot(clip, _seVolume);
                return;
            }
        }
        catch (NotInitializedException)
        {
            return;
        }

        if (_audioSource != null)
        {
            _audioSource.PlayOneShot(clip, _seVolume);
        }
    }
}
