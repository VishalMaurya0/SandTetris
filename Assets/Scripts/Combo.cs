using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ComboUI : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text comboText;
    public RectTransform comboTextRect;

    public Image comboLine;
    public RectTransform comboLineRect;

    [Header("Combo Settings")]
    public int combo = 0;
    public float comboTimer = 0f;
    public float comboTime = 6f;


    [Header("Camera (optional)")]
    public Transform cameraTransform;

    [Header("Combo Animation Settings")]
    public float comboAnimTime = 0f;
    public float comboAnimDuration = 6f;
    public Vector3 comboStartScale;
    public Vector3 comboPeakScale;
    public float comboStartY = 0f;
    public float comboRise = 0.05f;
    public bool comboAnimating = false;

    public float comboLineAnimTime = 0f;
    public float comboLinePunch = 0f;
    public bool comboLineVisible = false;



    private void Awake()
    {

        if (comboText != null)
            comboText.enabled = false;

    }
    //void Update()
    //{
    //    UpdateComboAnimation();
    //    UpdateComboLineUI();
    //}

    // =====================================================
    // START COMBO ANIMATION (TEXT)
    // =====================================================
    public void StartComboAnimation()
    {
        comboText.enabled = true;

        string str1 = "COMBO x" + combo + "!\n";
        string str2 = "+" + (Mathf.Pow(2, combo) * 1000).ToString("0");

        comboText.text = combo > 1 ? str1 + str2 : str2;

        comboAnimTime = 0f;
        comboAnimating = true;

        //comboStartScale = Vector3.one;
        comboStartY = comboTextRect.localPosition.y;

        comboTextRect.localScale = comboStartScale;

        // Color based on combo
        if (combo < 3)
            comboText.color = new Color(1f, 1f, 0f, 1f);
        else if (combo < 6)
            comboText.color = new Color(1f, 0.5f, 0f, 1f);
        else
            comboText.color = new Color(1f, 0f, 0f, 1f);

        float punch = Mathf.Min(combo * 0.2f, 1.5f);
        comboPeakScale = new Vector3(1.4f + punch, 1.4f + punch, 1f);
    }

    // =====================================================
    // UPDATE TEXT ANIMATION
    // =====================================================
    public void UpdateComboAnimation()
    {
        if (!comboAnimating) return;

        comboAnimTime += Time.deltaTime;

        float t = Mathf.Min(comboAnimTime / comboAnimDuration, 1f);
        float easeOut = 1f - Mathf.Pow(1f - t, 3f);

        // Scale
        Vector3 scale = Vector3.Lerp(comboPeakScale, comboStartScale, easeOut);
        comboTextRect.localScale = scale;

        // Float up
        Vector3 pos = comboTextRect.localPosition;
        pos.y = comboStartY + easeOut * (0.1f + combo * 0.02f);
        comboTextRect.localPosition = pos;

        // Fade out
        float alpha = 1f - easeOut * 0.7f;

        Color color;
        if (combo < 3)
            color = new Color(1f, 1f, 0f, alpha);
        else if (combo < 6)
            color = new Color(1f, 0.5f, 0f, alpha);
        else
            color = new Color(1f, 0f, 0f, alpha);

        comboText.color = color;

        // Finish
        if (t >= 1f)
        {
            comboAnimating = false;
            comboText.enabled = false;
        }

        // Screen shake (same behavior)
        if (combo >= 4 && cameraTransform != null)
        {
            Vector3 shake = new Vector3(Mathf.Sin(Time.time * 40f) * 0.01f, 0f, 0f);
            cameraTransform.localPosition = shake;
        }
    }

    // =====================================================
    // UPDATE COMBO LINE UI
    // =====================================================
    public void UpdateComboLineUI()
    {
        if (comboLine == null || comboLineRect == null)
            return;

        if (comboTimer <= 0f)
        {
            comboLineRect.localScale = new Vector3(0f, 1f, 1f);
            comboLine.enabled = false;
            return;
        }

        comboLine.enabled = true;

        float t = Mathf.Max(comboTimer / comboTime, 0f)/6;

        // Punch decay
        comboLineAnimTime += Time.deltaTime;
        float punchDecay = Mathf.Exp(-comboLineAnimTime * 8f);
        float punch = comboLinePunch * punchDecay;

        float scaleX = Mathf.Max(0f, t + punch);
        comboLineRect.localScale = new Vector3(scaleX, punch + 1, 1f);

        // Base color
        Color color;
        if (combo < 3)
            color = new Color(1.0f, 0.82f, 0.45f, 1.0f);
        else if (combo < 6)
            color = new Color(1.0f, 0.55f, 0.35f, 1.0f);
        else
            color = new Color(0.95f, 0.35f, 0.55f, 1.0f);

        // Blink near expiry
        if (t < 0.3f)
        {
            float blink = 0.6f + 0.4f * Mathf.Sin(Time.time * 18f);
            color.a = blink;
        }

        // Beat pulse
        float baseFreq = 2f;
        float comboFreqBoost = 0.6f;
        float freq = baseFreq + combo * comboFreqBoost;

        float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * freq * Mathf.PI * 2f);
        float pulseStrength = Mathf.Min(0.35f, combo * 0.05f);

        color.r += beat * pulseStrength;
        color.g += beat * pulseStrength;
        color.b += beat * pulseStrength;

        if (combo >= 6)
        {
            float fastBeat = Mathf.Sin(Time.time * freq * 2.5f);
            color.r += fastBeat * 0.15f;
        }

        comboLine.color = color;
    }
}