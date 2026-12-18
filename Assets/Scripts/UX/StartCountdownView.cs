using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     開始前のカウントダウン（3 → 2 → 1 → GO!）を画面中央に表示する。
///     GameSession の CountdownNumber と IsStarted を読むだけで、進行そのものは変えない。
/// </summary>
[DefaultExecutionOrder(110)]
public class StartCountdownView : MonoBehaviour
{
    private const int MinNumberFontSize = 60;

    [Header("参照")]
    [SerializeField, Tooltip("カウントダウンの進み具合を読む進行管理")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("数字と GO! を表示する文字")]
    private Text _countdownText;

    [SerializeField, Tooltip("表示のオン・オフを切り替える Canvas")]
    private Canvas _canvas;

    [SerializeField, Tooltip("音を鳴らす演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    [SerializeField, Tooltip("3・2・1 の数字が出たときの演出")]
    private FeedbackData _numberFeedback;

    [SerializeField, Tooltip("GO! が出たときの演出")]
    private FeedbackData _goFeedback;

    [Header("表示設定")]
    [SerializeField, Tooltip("カウントダウンが終わったときに出す文字")]
    private string _goText = "GO!";

    [SerializeField, Range(0.1f, 2f), Tooltip("GO! を出して薄くなりながら消えるまでの秒数")]
    private float _goDuration = 0.5f;

    [SerializeField, Range(1f, 3f), Tooltip("数字が変わった直後の大きさの倍率")]
    private float _popStartScale = 1.5f;

    [SerializeField, Range(0.05f, 1f), Tooltip("大きめから普通の大きさへ縮む秒数")]
    private float _popDuration = 0.2f;

    [SerializeField, Range(0.1f, 2f), Tooltip("数字をはっきり見せる秒数（縮む動きの時間も含む）")]
    private float _numberVisibleDuration = 0.65f;

    [SerializeField, Range(0f, 1f), Tooltip("数字をはっきり見せたあと、薄くなって消える秒数")]
    private float _numberFadeDuration = 0.15f;

    [SerializeField, Range(60, 400), Tooltip("最後の数字（1）の文字サイズ")]
    private int _lastNumberFontSize = 220;

    [SerializeField, Range(0, 150), Tooltip("1つ前の数字ごとに小さくするサイズ")]
    private int _fontSizeStep = 50;

    [SerializeField, Range(60, 500), Tooltip("GO! の文字サイズ")]
    private int _goFontSize = 320;

    [SerializeField, Range(0.2f, 2f), Tooltip("GO! が出た直後の大きさの倍率")]
    private float _goStartScale = 0.7f;

    [SerializeField, Range(0.5f, 3f), Tooltip("GO! が消えるときの大きさの倍率")]
    private float _goEndScale = 1.3f;

    private Color _baseColor = Color.white;
    private int _lastCountdownNumber = -1;
    private float _numberElapsed;
    private bool _isShowingGo;
    private float _goTimer;
    private bool _isFinished;

    private void Awake()
    {
        if (_canvas == null)
        {
            _canvas = GetComponent<Canvas>();
        }

        if (_countdownText != null)
        {
            _baseColor = _countdownText.color;
        }
    }

    private void Start()
    {
        if (_gameSession == null || _countdownText == null)
        {
            FinishDisplay();
            return;
        }

        // _countdownFrom が 0 のときは GameSession.Awake で既に開始済みなので、GO! も出さずに隠す。
        if (_gameSession.IsStarted)
        {
            FinishDisplay();
            return;
        }

        SetCanvasVisible(true);
        ShowNumber(_gameSession.CountdownNumber);
    }

    private void Update()
    {
        if (_isFinished || _gameSession == null || _countdownText == null)
        {
            return;
        }

        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_isShowingGo)
        {
            UpdateGoFade(Time.deltaTime);
            return;
        }

        if (_gameSession.IsStarted)
        {
            StartGoFade();
            return;
        }

        int currentNumber = _gameSession.CountdownNumber;
        if (currentNumber != _lastCountdownNumber)
        {
            ShowNumber(currentNumber);
            return;
        }

        UpdateNumberDisplay(Time.deltaTime);
    }

    private void ShowNumber(int number)
    {
        _lastCountdownNumber = number;
        _countdownText.text = number > 0 ? number.ToString() : string.Empty;
        _countdownText.fontSize = GetNumberFontSize(number);
        _numberElapsed = 0f;
        _countdownText.rectTransform.localScale = Vector3.one * _popStartScale;
        SetTextAlpha(1f);

        if (number > 0 && _feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_numberFeedback, Vector2.zero);
        }
    }

    private int GetNumberFontSize(int number)
    {
        int size = _lastNumberFontSize - (number - 1) * _fontSizeStep;
        return Mathf.Max(MinNumberFontSize, size);
    }

    private void UpdateNumberDisplay(float deltaTime)
    {
        _numberElapsed += deltaTime;
        UpdatePopScale();

        if (_numberElapsed <= _numberVisibleDuration)
        {
            SetTextAlpha(1f);
            return;
        }

        if (_numberFadeDuration <= 0f)
        {
            SetTextAlpha(0f);
            return;
        }

        float fadeElapsed = _numberElapsed - _numberVisibleDuration;
        if (fadeElapsed >= _numberFadeDuration)
        {
            SetTextAlpha(0f);
            return;
        }

        float alpha = 1f - (fadeElapsed / _numberFadeDuration);
        SetTextAlpha(alpha);
    }

    private void UpdatePopScale()
    {
        float duration = Mathf.Max(0.01f, _popDuration);
        float t = Mathf.Clamp01(_numberElapsed / duration);
        float scale = Mathf.Lerp(_popStartScale, 1f, t);
        _countdownText.rectTransform.localScale = Vector3.one * scale;
    }

    private void StartGoFade()
    {
        _isShowingGo = true;
        _goTimer = 0f;
        _countdownText.text = _goText;
        _countdownText.fontSize = _goFontSize;
        _countdownText.rectTransform.localScale = Vector3.one * _goStartScale;
        SetTextAlpha(1f);

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_goFeedback, Vector2.zero);
        }
    }

    private void UpdateGoFade(float deltaTime)
    {
        float duration = Mathf.Max(0.01f, _goDuration);
        _goTimer += deltaTime;

        if (_goTimer >= duration)
        {
            FinishDisplay();
            return;
        }

        float t = Mathf.Clamp01(_goTimer / duration);
        float easedT = 1f - (1f - t) * (1f - t);
        float scale = Mathf.Lerp(_goStartScale, _goEndScale, easedT);
        _countdownText.rectTransform.localScale = Vector3.one * scale;

        // 前半ははっきり見せ、後半で薄くして消す。
        float alpha = t <= 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
        SetTextAlpha(alpha);
    }

    private void FinishDisplay()
    {
        _isFinished = true;
        SetTextAlpha(0f);
        SetCanvasVisible(false);
    }

    private void SetTextAlpha(float alpha)
    {
        if (_countdownText == null)
        {
            return;
        }

        Color color = _baseColor;
        color.a = _baseColor.a * Mathf.Clamp01(alpha);
        _countdownText.color = color;
    }

    private void SetCanvasVisible(bool visible)
    {
        if (_canvas != null)
        {
            _canvas.enabled = visible;
        }
    }
}
