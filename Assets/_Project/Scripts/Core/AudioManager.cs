// ============================================================================
//  AudioManager.cs  —  Musique et bruitages (tous originaux, générés pour le projet)
//  Musique : thème de 16 s en la mineur (Am–F–C–G–Am–F–G–Am), variante rapide pour la poursuite.
//  Volumes du GDD : musique −12 dB, effets −4 dB.
//  Usage : AudioManager.Play(Sfx.Saut);
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Sfx { Saut, DoubleSaut, Phase, Ramasser, Cle, Page, Blessure, Evanoui, Porte, Cloche, PasLourd, Alerte, Victoire, Clic, ChuteLivres, Ecriture }

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] float musicVolume = 0.25f;   // ≈ −12 dB
    [SerializeField] float sfxVolume = 0.63f;     // ≈ −4 dB
    [SerializeField] bool playThemeOnStart = true;

    AudioSource music, sfx;
    readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    AudioClip theme, chase;
    Coroutine fade;

    void Awake()
    {
        Instance = this;
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.volume = 0f;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        // Les sons sont rangés dans Resources/Audio : on les charge par leur nom
        foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
        {
            AudioClip c = Resources.Load<AudioClip>("Audio/SFX_" + s);
            if (c != null) clips[s] = c;
        }
        theme = Resources.Load<AudioClip>("Audio/Musique_Theme");
        chase = Resources.Load<AudioClip>("Audio/Musique_Poursuite");
    }

    void Start()
    {
        if (playThemeOnStart) PlayTheme();
    }

    // ---------- Bruitages ----------
    public static void Play(Sfx s, float volume = 1f, float pitchVariation = 0.05f)
    {
        if (Instance == null || !Instance.clips.TryGetValue(s, out AudioClip clip)) return;
        Instance.sfx.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);   // jamais deux fois pareil
        Instance.sfx.PlayOneShot(clip, volume * Instance.sfxVolume);
    }

    // ---------- Musique (avec fondu enchaîné) ----------
    public static void PlayTheme() { if (Instance != null) Instance.SwitchMusic(Instance.theme, 1.5f); }
    public static void PlayChase() { if (Instance != null) Instance.SwitchMusic(Instance.chase, 0.6f); }
    public static void StopMusic(float duration = 2f) { if (Instance != null) Instance.SwitchMusic(null, duration); }

    void SwitchMusic(AudioClip clip, float duration)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(FadeTo(clip, duration));
    }

    IEnumerator FadeTo(AudioClip clip, float duration)
    {
        // 1. on baisse le volume de la musique actuelle
        while (music.isPlaying && music.volume > 0.01f && music.clip != clip)
        {
            music.volume = Mathf.MoveTowards(music.volume, 0f, Time.unscaledDeltaTime * musicVolume / (duration * 0.5f));
            yield return null;
        }
        if (clip == null) { music.Stop(); yield break; }

        // 2. on change de morceau et on remonte le volume
        if (music.clip != clip || !music.isPlaying)
        {
            music.clip = clip;
            music.Play();
        }
        while (music.volume < musicVolume)
        {
            music.volume = Mathf.MoveTowards(music.volume, musicVolume, Time.unscaledDeltaTime * musicVolume / (duration * 0.5f));
            yield return null;
        }
    }
}
