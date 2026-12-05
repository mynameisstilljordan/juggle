using UnityEngine;

public class SoundManagerScript : MonoBehaviour
{
    static AudioClip _pop, _tap, _button;
    static AudioSource _source;

    void Awake()
    {
        _pop = Resources.Load<AudioClip>("pop");
        _tap = Resources.Load<AudioClip>("tap");
        _button = Resources.Load<AudioClip>("button");
        _source = GetComponent<AudioSource>();
    }

    public static void PlaySound(string clip)
    {
        if (_source == null) return;
        switch (clip)
        {
            case "pop": _source.PlayOneShot(_pop); break;
            case "tap": _source.PlayOneShot(_tap); break;
            case "button": _source.PlayOneShot(_button); break;
        }
    }
}
