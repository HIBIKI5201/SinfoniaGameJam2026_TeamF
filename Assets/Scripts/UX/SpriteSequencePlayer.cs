using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Image に Sprite の配列を順番に表示して1回だけ再生する。
///     処理落ちしても長さを保つため、経過時間から表示するコマを決める。
/// </summary>
public class SpriteSequencePlayer : MonoBehaviour
{
    [Header("表示先とコマ")]
    [SerializeField, Tooltip("コマを表示するImage")]
    private Image _targetImage;

    [SerializeField, Tooltip("順番に表示するSpriteの配列")]
    private Sprite[] _frames;

    [Header("再生設定")]
    [SerializeField, Range(1f, 120f), Tooltip("1秒あたりの表示枚数")]
    private float _framesPerSecond = 30f;

    [SerializeField, Range(0f, 1f), Tooltip("最後の何秒かけて透明にするか")]
    private float _fadeOutDuration = 0.3f;

    [SerializeField, Min(0), Tooltip("光るタイミングを知らせる配列の番号（初期値31＝シートの39番）")]
    private int _flashFrameIndex = 31;

    /// <summary>
    ///     配列の先頭から最後まで1回だけ再生するコルーチン。
    ///     配列が空なら何もせずすぐ終わる。
    /// </summary>
    public IEnumerator PlayRoutine(Action onFlashFrame = null)
    {
        if (_targetImage == null || _frames == null || _frames.Length == 0)
        {
            yield break;
        }

        float fps = Mathf.Max(1f, _framesPerSecond);
        float totalDuration = _frames.Length / fps;
        float fadeStart = Mathf.Max(0f, totalDuration - Mathf.Max(0f, _fadeOutDuration));

        _targetImage.gameObject.SetActive(true);
        _targetImage.sprite = _frames[0];
        _targetImage.color = Color.white;

        bool flashNotified = false;
        int lastIndex = 0;
        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            int index = Mathf.Min(_frames.Length - 1, Mathf.FloorToInt(elapsed * fps));
            if (index != lastIndex)
            {
                lastIndex = index;
                _targetImage.sprite = _frames[index];
            }

            // 処理落ちで光るコマを飛ばしても、過ぎた時点で必ず1回だけ知らせる。
            if (!flashNotified && index >= _flashFrameIndex)
            {
                flashNotified = true;
                onFlashFrame?.Invoke();
            }

            if (_fadeOutDuration > 0f && elapsed >= fadeStart)
            {
                float fadeT = Mathf.Clamp01((elapsed - fadeStart) / _fadeOutDuration);
                _targetImage.color = new Color(1f, 1f, 1f, 1f - fadeT);
            }

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        // もし配列長より大きい値が指定されていなければ念のため最後にも確認する。
        if (!flashNotified && _flashFrameIndex < _frames.Length)
        {
            onFlashFrame?.Invoke();
        }

        StopAndHide();
    }

    /// <summary>
    ///     表示を止めて非表示にし、透明度を元に戻す。
    /// </summary>
    public void StopAndHide()
    {
        if (_targetImage == null) return;
        _targetImage.color = Color.white;
        _targetImage.gameObject.SetActive(false);
    }
}
