using SymphonyFramework.Exceptions;
using SymphonyFramework.SonorityModule;
using UnityEngine;

/// <summary>
///     シーンが始まったときに、そのシーンの BGM を流す。
///     各シーンに1つ置き、流す曲を Inspector で指定する。曲が空なら BGM を止める。
///     音は Sonority の "BGM" グループで鳴らすので、シーンが変わっても途切れない。
/// </summary>
public class BgmPlayer : MonoBehaviour
{
    private const string BgmGroupName = "BGM";

    [SerializeField, Tooltip("このシーンで流す曲。空なら BGM を止める")]
    private AudioClip _clip;

    [SerializeField, Range(0f, 1f), Tooltip("曲の音量")]
    private float _volume = 0.6f;

    private void Start()
    {
        AudioSource source = GetBgmSource();
        if (source == null)
        {
            return;
        }

        if (_clip == null)
        {
            source.Stop();
            source.clip = null;
            return;
        }

        // 同じ曲が鳴っていれば、そのまま続ける。
        if (source.clip == _clip && source.isPlaying)
        {
            source.volume = _volume;
            return;
        }

        source.clip = _clip;
        source.loop = true;
        source.volume = _volume;
        source.Play();
    }

    private AudioSource GetBgmSource()
    {
        try
        {
            if (Sonority.TryGetSource(BgmGroupName, out AudioSource source))
            {
                return source;
            }
        }
        catch (NotInitializedException)
        {
            // Sonority の準備ができていなければ、BGM は鳴らさない。
        }

        Debug.LogWarning("BGM 用の AudioSource が取れなかったので、BGM を鳴らしません。");
        return null;
    }
}
