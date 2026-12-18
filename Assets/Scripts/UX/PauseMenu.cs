using System.Collections;
using SymphonyFramework.AttaccaModule;
using SymphonyFramework.Exceptions;
using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
///     ポーズメニューの開閉と、「続ける」「リスタート」「タイトルへ」の処理を行う。
///     このスクリプトは、非表示にならない親オブジェクトに付ける。
///     開閉で切り替えるのは、子の「メニュー」だけ。
///     ポーズは Fermata で行い、Time.timeScale は変えない。
/// </summary>
public class PauseMenu : MonoBehaviour
{
    /// <summary>「続ける」を決めたあと、ボタンが離されるのを待つ最大の秒数。</summary>
    private const float MaxReleaseWaitSeconds = 0.5f;

    [Header("参照")]
    [SerializeField, Tooltip("開閉するメニュー本体（Hub.Option）。最初は非表示にしておく")]
    private GameObject _menu;

    [SerializeField, Tooltip("終了判定を読むための進行管理")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("シーンを移る前に、ヒットストップを解除するための演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    [Header("ボタン")]
    [SerializeField, Tooltip("「続ける」ボタン。開いたときに最初に選択される")]
    private Button _resumeButton;

    [SerializeField, Tooltip("右上の「×」ボタン。「続ける」と同じ動き")]
    private Button _closeButton;

    [SerializeField, Tooltip("プレイ中に右上に出ているポーズボタン。押すとメニューを開く")]
    private Button _pauseButton;

    [SerializeField, Tooltip("「リスタート」ボタン")]
    private Button _restartButton;

    [SerializeField, Tooltip("「タイトルへ」ボタン")]
    private Button _titleButton;

    [Header("シーン名")]
    [SerializeField, Tooltip("リスタートで読み込むシーン名")]
    private string _gameSceneName = "Game";

    [SerializeField, Tooltip("タイトルへ戻るときに読み込むシーン名")]
    private string _titleSceneName = "Cabbage.title";

    private InputAction _pauseAction;
    private InputAction _shotAction;
    private InputAction _dashAction;

    private bool _isOpen;
    private bool _isResuming;
    private bool _isPausedByMe;
    private bool _isLoading;

    private void Awake()
    {
        if (InputSystem.actions != null)
        {
            _pauseAction = InputSystem.actions.FindAction("Player/Pause");
            _shotAction = InputSystem.actions.FindAction("Player/Shot");
            _dashAction = InputSystem.actions.FindAction("Player/Dash");
        }

        if (_menu != null)
        {
            _menu.SetActive(false);
        }

        AddClickListener(_resumeButton, Close);
        AddClickListener(_closeButton, Close);
        AddClickListener(_pauseButton, Open);
        AddClickListener(_restartButton, OnRestartClicked);
        AddClickListener(_titleButton, OnTitleClicked);
    }

    private void Update()
    {
        if (_isLoading || _isResuming)
        {
            return;
        }

        if (_pauseAction == null || !_pauseAction.WasPressedThisFrame())
        {
            return;
        }

        if (_isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void OnDestroy()
    {
        // 壊されるときに、ポーズが残らないようにする。
        SetGamePause(false);
    }

    private void AddClickListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
        {
            button.onClick.AddListener(action);
        }
    }

    private void Open()
    {
        // すでに開いている・閉じている途中・シーン移動中なら何もしない（ポーズボタンの連打など）。
        if (_isOpen || _isResuming || _isLoading)
        {
            return;
        }

        // 終わったあとは開けない。カウントダウン中は開いてよい。
        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        _isOpen = true;
        SetGamePause(true);

        if (_menu != null)
        {
            _menu.SetActive(true);
        }

        SelectButton(_resumeButton);
    }

    private void Close()
    {
        if (!_isOpen || _isResuming || _isLoading)
        {
            return;
        }

        _isOpen = false;
        _isResuming = true;

        if (_menu != null)
        {
            _menu.SetActive(false);
        }

        // 選択を外しておく。外さないと、再開後の決定ボタンで押されてしまう。
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        StartCoroutine(ResumeAfterRelease());
    }

    /// <summary>
    ///     画面を消した次のフレーム以降、ショットとダッシュのボタンが離されてから再開する。
    ///     「続ける」を決めたボタン（ゲームパッドの A など）で、ショットやダッシュが出ないようにするため。
    /// </summary>
    private IEnumerator ResumeAfterRelease()
    {
        yield return null;

        float waited = 0f;
        while (IsShotOrDashHeld() && waited < MaxReleaseWaitSeconds)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        SetGamePause(false);
        _isResuming = false;
    }

    private bool IsShotOrDashHeld()
    {
        bool shot = _shotAction != null && _shotAction.IsPressed();
        bool dash = _dashAction != null && _dashAction.IsPressed();
        return shot || dash;
    }

    private void OnRestartClicked()
    {
        if (!PrepareToLeave())
        {
            return;
        }

        // Attacca は開いているシーンと同じ名前を読み込めないので、SceneManager で読み直す。
        SceneManager.LoadScene(_gameSceneName, LoadSceneMode.Single);
    }

    private void OnTitleClicked()
    {
        if (!PrepareToLeave())
        {
            return;
        }

        _ = Attacca.LoadAsync(_titleSceneName, mode: LoadSceneMode.Single);
    }

    /// <summary>
    ///     シーンを移る前の後始末。ポーズとヒットストップを解除する。
    ///     すでに移動を始めていたら false を返し、2回目の読み込みを防ぐ。
    /// </summary>
    private bool PrepareToLeave()
    {
        if (_isLoading)
        {
            return false;
        }

        _isLoading = true;
        _isOpen = false;
        StopAllCoroutines();

        SetGamePause(false);

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.ClearHitStop();
        }

        Time.timeScale = 1f;
        return true;
    }

    private void SelectButton(Button button)
    {
        if (button == null || EventSystem.current == null)
        {
            return;
        }

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private void SetGamePause(bool paused)
    {
        // 自分がポーズしていないのに、解除だけ呼ばないようにする。
        if (!paused && !_isPausedByMe)
        {
            return;
        }

        try
        {
            Fermata.SetPause<IGameplayPausable>(paused);
            _isPausedByMe = paused;
        }
        catch (NotInitializedException)
        {
            // Play Mode 終了時など、Fermata が先に片付いていたら何もしない。
            _isPausedByMe = false;
        }
    }
}
