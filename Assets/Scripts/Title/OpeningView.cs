using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
///     スタート後に表示するオープニング（短い文のスライド）を制御する。
/// </summary>
public class OpeningView : MonoBehaviour
{
    /// <summary>
    ///     オープニング1ページ分のデータ。
    /// </summary>
    [Serializable]
    public class OpeningPage
    {
        [TextArea(2, 5), Tooltip("このページに表示する文")]
        public string text;

        [Tooltip("このページでイラスト（地球）を表示するかどうか")]
        public bool showImage;
    }

    private enum State
    {
        None,
        FadingInPanel,
        FadingInPage,
        Typing,
        WaitingNext,
        FadingOutPage
    }

    [Header("UI参照")]
    [SerializeField, Tooltip("パネル全体の CanvasGroup（フェードインに使用）")]
    private CanvasGroup _panelGroup;

    [SerializeField, Tooltip("ページ内容（イラストと文章）の CanvasGroup（ページ切り替えのフェードに使用）")]
    private CanvasGroup _contentGroup;

    [SerializeField, Tooltip("文章を表示する TextMeshPro")]
    private TMP_Text _storyText;

    [SerializeField, Tooltip("3ページ目などで表示するイラスト（地球）")]
    private Image _illustrationImage;

    [SerializeField, Tooltip("右下の操作ガイドを表示する TextMeshPro")]
    private TMP_Text _guideText;

    [SerializeField, Tooltip("タイトルのボタン群の CanvasGroup（再生中は操作不可にする）")]
    private CanvasGroup _titleButtonsGroup;

    [Header("ページ設定")]
    [SerializeField, Tooltip("順番に表示するオープニングのページ一覧")]
    private OpeningPage[] _pages =
    {
        new OpeningPage { text = "テストとレポートに追われた限界学生。", showImage = false },
        new OpeningPage { text = "提出期限は、もうすぐそこ。", showImage = false },
        new OpeningPage { text = "「地球がなくなれば、提出しなくていい！」", showImage = true },
        new OpeningPage { text = "撃って、掘って、地球の核を壊せ！", showImage = false }
    };

    [Header("演出設定")]
    [SerializeField, Range(1f, 120f), Tooltip("1秒あたりに表示する文字数")]
    private float _charactersPerSecond = 25f;

    [SerializeField, Range(0f, 1f), Tooltip("パネルやページ切り替え時のフェード秒数")]
    private float _fadeDuration = 0.2f;

    private State _state = State.None;
    private int _currentIndex;
    private float _fadeTimer;
    private float _typingTimer;
    private int _openedFrame;
    private TaskCompletionSource<bool> _completionSource;

    /// <summary>
    ///     オープニングを最初から再生し、終わるまで待機する。
    /// </summary>
    public Task Play()
    {
        if (_pages == null || _pages.Length == 0)
        {
            return Task.CompletedTask;
        }

        gameObject.SetActive(true);

        if (_titleButtonsGroup != null)
        {
            _titleButtonsGroup.interactable = false;
            _titleButtonsGroup.blocksRaycasts = false;
        }

        if (_guideText != null)
        {
            _guideText.text = "Space / A：次へ　Esc / Start：スキップ";
        }

        _currentIndex = 0;
        _openedFrame = Time.frameCount;
        _completionSource = new TaskCompletionSource<bool>();

        PreparePage(_currentIndex);

        if (_fadeDuration > 0f && _panelGroup != null)
        {
            _panelGroup.alpha = 0f;
            if (_contentGroup != null) _contentGroup.alpha = 1f;
            _fadeTimer = 0f;
            _state = State.FadingInPanel;
        }
        else
        {
            if (_panelGroup != null) _panelGroup.alpha = 1f;
            if (_contentGroup != null) _contentGroup.alpha = 1f;
            _state = State.Typing;
        }

        return _completionSource.Task;
    }

    private void Update()
    {
        if (_state == State.None) return;

        // スタートボタンを押した同じフレームの入力で1ページ目が飛ばないようにする。
        if (Time.frameCount <= _openedFrame) return;

        if (IsSkipPressed())
        {
            Finish();
            return;
        }

        switch (_state)
        {
            case State.FadingInPanel:
                UpdateFadeInPanel();
                break;

            case State.FadingInPage:
                UpdateFadeInPage();
                break;

            case State.Typing:
                UpdateTyping();
                break;

            case State.WaitingNext:
                if (IsDecidePressed())
                {
                    GoToNextOrFinish();
                }
                break;

            case State.FadingOutPage:
                UpdateFadeOutPage();
                break;
        }
    }

    private void OnDestroy()
    {
        _completionSource?.TrySetCanceled();
    }

    private void PreparePage(int index)
    {
        OpeningPage page = _pages[index];

        if (_illustrationImage != null)
        {
            _illustrationImage.gameObject.SetActive(page.showImage);
        }

        if (_storyText != null)
        {
            _storyText.text = page.text ?? string.Empty;
            _storyText.maxVisibleCharacters = 0;
            _storyText.ForceMeshUpdate();
        }

        _typingTimer = 0f;
    }

    private void UpdateFadeInPanel()
    {
        _fadeTimer += Time.deltaTime;
        float t = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.01f, _fadeDuration));
        if (_panelGroup != null) _panelGroup.alpha = t;

        if (t >= 1f)
        {
            _state = State.Typing;
        }
    }

    private void UpdateFadeInPage()
    {
        _fadeTimer += Time.deltaTime;
        float t = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.01f, _fadeDuration));
        if (_contentGroup != null) _contentGroup.alpha = t;

        if (t >= 1f)
        {
            _state = State.Typing;
        }
    }

    private void UpdateTyping()
    {
        if (_storyText == null)
        {
            _state = State.WaitingNext;
            return;
        }

        int totalChars = _storyText.textInfo.characterCount;

        // 決定が押されたら、残りの文字を一度に全部出す。
        if (IsDecidePressed())
        {
            _storyText.maxVisibleCharacters = totalChars;
            _state = State.WaitingNext;
            return;
        }

        _typingTimer += Time.deltaTime * _charactersPerSecond;
        int visibleCount = Mathf.Min(Mathf.FloorToInt(_typingTimer), totalChars);
        _storyText.maxVisibleCharacters = visibleCount;

        if (visibleCount >= totalChars)
        {
            _state = State.WaitingNext;
        }
    }

    private void UpdateFadeOutPage()
    {
        _fadeTimer += Time.deltaTime;
        float t = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.01f, _fadeDuration));
        if (_contentGroup != null) _contentGroup.alpha = 1f - t;

        if (t >= 1f)
        {
            _currentIndex++;
            PreparePage(_currentIndex);
            _fadeTimer = 0f;
            _state = State.FadingInPage;
        }
    }

    private void GoToNextOrFinish()
    {
        if (_currentIndex >= _pages.Length - 1)
        {
            Finish();
            return;
        }

        if (_fadeDuration > 0f && _contentGroup != null)
        {
            _fadeTimer = 0f;
            _state = State.FadingOutPage;
        }
        else
        {
            _currentIndex++;
            PreparePage(_currentIndex);
            _state = State.Typing;
        }
    }

    private void Finish()
    {
        _state = State.None;
        _completionSource?.TrySetResult(true);
    }

    private static bool IsDecidePressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.spaceKey.wasPressedThisFrame ||
             keyboard.enterKey.wasPressedThisFrame ||
             keyboard.numpadEnterKey.wasPressedThisFrame))
        {
            return true;
        }

        var gamepad = Gamepad.current;
        if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    private static bool IsSkipPressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            return true;
        }

        var gamepad = Gamepad.current;
        if (gamepad != null && gamepad.startButton.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }
}
