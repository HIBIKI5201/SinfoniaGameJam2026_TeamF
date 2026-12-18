using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
///     タイトル画面の「操作方法」パネル（スライドショー形式）を制御する。
/// </summary>
public class HowToPlayView : MonoBehaviour
{
    [Header("ページ")]
    [SerializeField, Tooltip("切り替えて表示するページ（順番に並べる）")]
    private GameObject[] _pages;

    [Header("フッターUI")]
    [SerializeField, Tooltip("「← 前へ」ボタン")]
    private Button _prevButton;

    [SerializeField, Tooltip("「次へ →」ボタン")]
    private Button _nextButton;

    [SerializeField, Tooltip("「閉じる」ボタン")]
    private Button _closeButton;

    [SerializeField, Tooltip("ページ番号を表示するテキスト（例: 1 / 4）")]
    private TMP_Text _pageText;

    [Header("フォーカス・操作制御")]
    [SerializeField, Tooltip("タイトルのボタン群の CanvasGroup（開いている間は操作不可にする）")]
    private CanvasGroup _titleButtonsGroup;

    [SerializeField, Tooltip("閉じたあとに選択状態に戻すボタン（操作方法ボタン）")]
    private Button _returnFocusButton;

    private int _currentIndex;

    private void Awake()
    {
        if (_prevButton != null)
        {
            _prevButton.onClick.AddListener(PrevPage);
        }

        if (_nextButton != null)
        {
            _nextButton.onClick.AddListener(NextPage);
        }

        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(Close);
        }
    }

    private void Update()
    {
        // キーボード入力
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                PrevPage();
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                NextPage();
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
        }

        // ゲームパッド入力
        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            if (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftShoulder.wasPressedThisFrame)
            {
                PrevPage();
            }
            else if (gamepad.dpad.right.wasPressedThisFrame || gamepad.rightShoulder.wasPressedThisFrame)
            {
                NextPage();
            }
            else if (gamepad.buttonEast.wasPressedThisFrame)
            {
                Close();
            }
        }
    }

    /// <summary>
    ///     操作方法パネルを開く（1ページ目から表示する）。
    /// </summary>
    public void Open()
    {
        gameObject.SetActive(true);

        if (_titleButtonsGroup != null)
        {
            _titleButtonsGroup.interactable = false;
            _titleButtonsGroup.blocksRaycasts = false;
        }

        _currentIndex = 0;
        UpdatePageView();

        if (_closeButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_closeButton.gameObject);
        }
    }

    /// <summary>
    ///     操作方法パネルを閉じ、タイトルの操作方法ボタンにフォーカスを戻す。
    /// </summary>
    public void Close()
    {
        gameObject.SetActive(false);

        if (_titleButtonsGroup != null)
        {
            _titleButtonsGroup.interactable = true;
            _titleButtonsGroup.blocksRaycasts = true;
        }

        if (_returnFocusButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_returnFocusButton.gameObject);
        }
    }

    /// <summary>
    ///     前のページへ戻る（1ページ目では何もしない）。
    /// </summary>
    public void PrevPage()
    {
        if (_pages == null || _pages.Length == 0) return;
        if (_currentIndex <= 0) return;

        _currentIndex--;
        UpdatePageView();
    }

    /// <summary>
    ///     次のページへ進む（最後のページでは何もしない）。
    /// </summary>
    public void NextPage()
    {
        if (_pages == null || _pages.Length == 0) return;
        if (_currentIndex >= _pages.Length - 1) return;

        _currentIndex++;
        UpdatePageView();
    }

    private void UpdatePageView()
    {
        if (_pages == null || _pages.Length == 0)
        {
            if (_pageText != null) _pageText.text = "0 / 0";
            if (_prevButton != null) _prevButton.interactable = false;
            if (_nextButton != null) _nextButton.interactable = false;
            return;
        }

        for (int i = 0; i < _pages.Length; i++)
        {
            if (_pages[i] != null)
            {
                _pages[i].SetActive(i == _currentIndex);
            }
        }

        if (_pageText != null)
        {
            _pageText.text = $"{_currentIndex + 1} / {_pages.Length}";
        }

        if (_prevButton != null)
        {
            _prevButton.interactable = _currentIndex > 0;
        }

        if (_nextButton != null)
        {
            _nextButton.interactable = _currentIndex < _pages.Length - 1;
        }
    }
}
