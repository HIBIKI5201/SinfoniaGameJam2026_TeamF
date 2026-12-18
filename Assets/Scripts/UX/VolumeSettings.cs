using SymphonyFramework.Exceptions;
using SymphonyFramework.SonorityModule;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     ポーズメニューの「BGM」「SE」の音量スライダー。
///     スライダーは 0〜1（0〜100%）。動かすとすぐに音量を変え、PlayerPrefs に保存する。
///     保存した音量をゲームの起動時に反映する処理（ApplySavedVolumes）も、ここにまとめている。
/// </summary>
public class VolumeSettings : MonoBehaviour
{
    // AudioConfig に登録されているグループ名。
    private const string BgmGroupName = "BGM";
    private const string SeGroupName = "SE";

    // PlayerPrefs に保存するときの名前。
    private const string BgmKey = "Volume_BGM";
    private const string SeKey = "Volume_SE";

    // AudioMixer でいちばん小さい音量（無音）。
    private const float MinDecibel = -80f;

    [Header("スライダー")]
    [SerializeField, Tooltip("BGM の音量スライダー（Min 0 / Max 1）")]
    private Slider _bgmSlider;

    [SerializeField, Tooltip("SE の音量スライダー（Min 0 / Max 1）")]
    private Slider _seSlider;

    [Header("％の表示（なくてもよい）")]
    [SerializeField, Tooltip("BGM の「100%」などを出すテキスト")]
    private TMP_Text _bgmValueText;

    [SerializeField, Tooltip("SE の「100%」などを出すテキスト")]
    private TMP_Text _seValueText;

    [Header("SE の試し音")]
    [SerializeField, Tooltip("SE のスライダーを動かしたときに鳴らす音。空なら鳴らさない")]
    private AudioClip _seTestClip;

    [SerializeField, Tooltip("試し音を鳴らす最短の間隔（秒）。連打で鳴りすぎないようにする")]
    private float _seTestInterval = 0.15f;

    // 最後に試し音を鳴らした時刻。ポーズ中も進む realtimeSinceStartup を使う。
    private float _lastSeTestTime = -100f;

    private void Awake()
    {
        if (_bgmSlider != null)
        {
            // SetValueWithoutNotify なら、読み込んだだけで試し音が鳴ったりしない。
            _bgmSlider.SetValueWithoutNotify(LoadVolume(BgmKey));
            _bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        }

        if (_seSlider != null)
        {
            _seSlider.SetValueWithoutNotify(LoadVolume(SeKey));
            _seSlider.onValueChanged.AddListener(OnSeChanged);
        }

        UpdateValueTexts();
    }

    private void OnBgmChanged(float value)
    {
        SaveVolume(BgmKey, value);
        SetGroupVolume(BgmGroupName, value);
        UpdateValueTexts();
    }

    private void OnSeChanged(float value)
    {
        SaveVolume(SeKey, value);
        SetGroupVolume(SeGroupName, value);
        UpdateValueTexts();
        PlaySeTest();
    }

    private void UpdateValueTexts()
    {
        if (_bgmValueText != null && _bgmSlider != null)
        {
            _bgmValueText.text = Mathf.RoundToInt(_bgmSlider.value * 100f) + "%";
        }

        if (_seValueText != null && _seSlider != null)
        {
            _seValueText.text = Mathf.RoundToInt(_seSlider.value * 100f) + "%";
        }
    }

    private void PlaySeTest()
    {
        if (_seTestClip == null)
        {
            return;
        }

        // ポーズ中は Time.time が止まることがあるので、止まらない時間で間隔を測る。
        float now = Time.realtimeSinceStartup;
        if (now - _lastSeTestTime < _seTestInterval)
        {
            return;
        }

        _lastSeTestTime = now;

        try
        {
            if (Sonority.TryGetSource(SeGroupName, out AudioSource source) && source != null)
            {
                source.PlayOneShot(_seTestClip);
            }
        }
        catch (NotInitializedException)
        {
            // Sonority の準備ができていなければ鳴らさない。
        }
    }

    /// <summary>
    ///     保存してある BGM と SE の音量を、AudioMixer に反映する。
    ///     RuntimeInitializeOnLoadMethod をつけているので、ゲームを起動して最初のシーンを読み込んだあとに
    ///     Unity が自動で1回呼ぶ。どのシーンから始めても（タイトルでも）効く。
    ///     起動した直後は AudioMixer への設定が効かないので、1フレーム待ってから反映する。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static async void ApplySavedVolumes()
    {
        await Awaitable.NextFrameAsync();

        SetGroupVolume(BgmGroupName, LoadVolume(BgmKey));
        SetGroupVolume(SeGroupName, LoadVolume(SeKey));
    }

    /// <summary>保存した音量を読む。保存がなければ 1（100%、今の聞こえ方のまま）。</summary>
    private static float LoadVolume(string key)
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));
    }

    private static void SaveVolume(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    /// <summary>
    ///     0〜1 の音量を、Sonority でグループに設定する。
    ///     耳で聞いた大きさがスライダーと合うように、いったん dB に直してから渡す。
    /// </summary>
    private static void SetGroupVolume(string groupName, float value)
    {
        // 0〜1 を dB に直す。0 のときは -80dB（無音）にする。
        float decibel = MinDecibel;
        if (value > 0.0001f)
        {
            decibel = Mathf.Log10(value) * 20f;
        }

        // Sonority.SetVolume は「0 = -80dB、1 = 元の音量（0dB）」の割合を受け取るので、dB を割合に戻す。
        float ratio = Mathf.Clamp01((decibel - MinDecibel) / -MinDecibel);

        try
        {
            Sonority.SetVolume(groupName, ratio);
        }
        catch (NotInitializedException)
        {
            // Sonority の準備ができていなければ何もしない。
        }
    }
}
