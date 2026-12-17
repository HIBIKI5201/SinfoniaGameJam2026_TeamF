using SymphonyFramework.AttaccaModule;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
///     タイトル画面。スタートボタンで Game シーンへ移る。
/// </summary>
public class TitleView : MonoBehaviour
{
    private bool _isLoading;

    // スタートボタンの On Click () に登録する。
    public async void OnStartClicked()
    {
        // 連打しても、読み込みは1回だけにする。
        if (_isLoading) return;
        _isLoading = true;

        await Attacca.LoadAsync("Game", mode: LoadSceneMode.Single);
    }
}
