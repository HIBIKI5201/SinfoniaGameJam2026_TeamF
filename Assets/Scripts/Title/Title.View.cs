using SymphonyFramework.AttaccaModule;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
///     タイトル画面。スタートボタンで Game シーンへ移り、終了ボタンでゲームを終了する。
/// </summary>
public class TitleView : MonoBehaviour
{
    [SerializeField, Tooltip("最初に選択状態にするボタン（スタート）")]
    private Button _firstSelectedButton;

    [SerializeField, Tooltip("操作方法パネル")]
    private HowToPlayView _howToPlayView;

    [SerializeField, Tooltip("スタート後に再生するオープニングパネル")]
    private OpeningView _openingView;

    private bool _isLoading;

    private void Start()
    {
        if (_firstSelectedButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_firstSelectedButton.gameObject);
        }
    }

    // スタートボタンの On Click () に登録する。
    public async void OnStartClicked()
    {
        // 連打しても、読み込みは1回だけにする。
        if (_isLoading) return;
        _isLoading = true;

        if (_openingView != null)
        {
            try
            {
                await _openingView.Play();
            }
            catch (System.OperationCanceledException)
            {
                return;
            }
        }

        await Attacca.LoadAsync("Game", mode: LoadSceneMode.Single);
    }

    // 操作方法ボタンの On Click () に登録する。
    public void OnHowToPlayClicked()
    {
        if (_isLoading || _howToPlayView == null) return;
        _howToPlayView.Open();
    }

    // ゲーム終了ボタンの On Click () に登録する。
    public void OnQuitClicked()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
