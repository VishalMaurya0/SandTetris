using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Clips")]
    public AudioClip combo;
    public AudioClip clear;
    public AudioClip sandFall;
    public AudioClip gameOver;

    [Header("Pool Sizes")]
    public int comboPoolSize = 6;
    public int clearPoolSize = 8;
    public int sandPoolSize = 8;

    private AudioSource[] comboAudios;
    private AudioSource[] clearAudios;
    private AudioSource[] sandAudios;

    private AudioSource gameOverAudio;

    private int comboIndex = 0;
    private int clearIndex = 0;
    private int sandIndex = 0;

    void Awake()
    {
        Instance = this;

        // 🔊 CLEAR pool
        clearAudios = CreatePool(clear, clearPoolSize);

        // 🏖️ SAND pool
        sandAudios = CreatePool(sandFall, sandPoolSize);

        // ⭐ COMBO pool
        comboAudios = CreatePool(combo, comboPoolSize);

        // 💀 GAME OVER (single)
        gameOverAudio = gameObject.AddComponent<AudioSource>();
        gameOverAudio.clip = gameOver;
        gameOverAudio.playOnAwake = false;
    }

    // ===============================
    // POOL CREATION
    // ===============================
    AudioSource[] CreatePool(AudioClip clip, int size)
    {
        AudioSource[] pool = new AudioSource[size];

        for (int i = 0; i < size; i++)
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.clip = clip;
            a.playOnAwake = false;
            pool[i] = a;
        }

        return pool;
    }

    // ===============================
    // COMBO
    // ===============================
    public void PlayCombo(int n)
    {
        if (n <= 0) return;

        StartCoroutine(ComboRoutine(n));
    }

    IEnumerator ComboRoutine(int n)
    {
        float totalTime = 1f;
        float interval = totalTime / n;

        for (int i = 0; i < n; i++)
        {
            AudioSource a = comboAudios[comboIndex];

            a.volume = Random.Range(0.7f, 1f);
            a.Play();

            comboIndex = (comboIndex + 1) % comboAudios.Length;

            yield return new WaitForSeconds(interval);
        }
    }

    // ===============================
    // CLEAR
    // ===============================
    public void PlayClear()
    {
        AudioSource a = clearAudios[clearIndex];

        a.volume = Random.Range(0.8f, 0.95f);
        a.Play();

        clearIndex = (clearIndex + 1) % clearAudios.Length;
    }

    // ===============================
    // SAND
    // ===============================
    public void PlaySand()
    {
        AudioSource a = sandAudios[sandIndex];

        a.volume = Random.Range(0.1f, 0.8f);
        a.Play();

        sandIndex = (sandIndex + 1) % sandAudios.Length;
    }

    // ===============================
    // GAME OVER
    // ===============================
    public void PlayGameOver()
    {
        gameOverAudio.volume = 1f;
        gameOverAudio.Play();
    }
}