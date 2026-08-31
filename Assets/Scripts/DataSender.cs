using System;
using System.Collections;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class DataSender : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The Input Field where the player pastes their auth code")]
    public TMP_InputField loginCodeInputField;
    public Button sendButton;
    public SandManager sandManager;

    [Header("Server & Game Configuration")]
    public string baseUrl = "https://www.cgsiitkgp.org/api";
    public string gameId = "Sand-Tetris";
    public string gameSecret = "hamaigayhu6769";

    private const string AUTH_CODE_PREF_KEY = "SavedAuthCode";

    private void Start()
    {
        if (sendButton != null)
        {
            sendButton.onClick.AddListener(OnSendButtonClicked);
        }

        // Load the saved code when the scene starts
        if (loginCodeInputField != null && PlayerPrefs.HasKey(AUTH_CODE_PREF_KEY))
        {
            loginCodeInputField.text = PlayerPrefs.GetString(AUTH_CODE_PREF_KEY);
        }
    }

    public void OnSendButtonClicked()
    {
        // FIX APPLIED HERE: Added .Trim() to strip out invisible WebGL newline characters
        string authCode = loginCodeInputField != null ? loginCodeInputField.text.Trim() : "";

        if (string.IsNullOrEmpty(authCode))
        {
            Debug.LogWarning("Login code is empty! Please type the code before sending.");
            return;
        }

        sendButton.interactable = false; // Prevent spam clicking
        StartCoroutine(ProcessLoginAndSendScore(authCode));
    }

    private IEnumerator ProcessLoginAndSendScore(string authCode)
    {
        // ---------------------------------------------------------
        // 1. FETCH SCORE DIRECTLY FROM SANDMANAGER
        // ---------------------------------------------------------
        // Casting to int just in case your SandManager.score is a float
        int currentScore = (int)sandManager.score;

        Debug.Log($"[DataSender] Attempting to login with code and send Score: {currentScore}...");

        // ---------------------------------------------------------
        // 2. PHASE ONE: EXCHANGE AUTH CODE FOR TOKEN
        // ---------------------------------------------------------
        string exchangeEndpoint = $"{baseUrl}/game/session/exchange";
        string exchangeJson = JsonUtility.ToJson(new ExchangeRequest { gameAuthCode = authCode });

        string userId = "";
        string gameToken = "";

        using (UnityWebRequest authRequest = new UnityWebRequest(exchangeEndpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(exchangeJson);
            authRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            authRequest.downloadHandler = new DownloadHandlerBuffer();
            authRequest.SetRequestHeader("Content-Type", "application/json");

            yield return authRequest.SendWebRequest();

            if (authRequest.result == UnityWebRequest.Result.Success)
            {
                ExchangeResponse res = JsonUtility.FromJson<ExchangeResponse>(authRequest.downloadHandler.text);
                if (res != null && res.action && res.data != null)
                {
                    userId = res.data.userId;
                    gameToken = res.data.gameToken;
                    Debug.Log($"[DataSender] Login Successful! UserID: {userId}");

                    // Save the successfully verified code so it persists!
                    PlayerPrefs.SetString(AUTH_CODE_PREF_KEY, authCode);
                    PlayerPrefs.Save();
                }
                else
                {
                    Debug.LogError($"[DataSender] Login Rejected: {(res != null ? res.message : "No message")}");
                    sendButton.interactable = true;
                    yield break; // Stop execution
                }
            }
            else
            {
                Debug.LogError($"[DataSender] Network Error during login: {authRequest.error}");
                sendButton.interactable = true;
                yield break; // Stop execution
            }
        }

        // ---------------------------------------------------------
        // 3. PHASE TWO: SECURE AND SUBMIT THE SCORE
        // ---------------------------------------------------------
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string matchSeed = System.Guid.NewGuid().ToString();

        // Generate SHA256 Signature
        string signaturePayload = $"{userId}:{currentScore}:{timestamp}:{gameSecret}";
        string signature = ComputeSha256(signaturePayload);

        ScoreRequest scorePayload = new ScoreRequest
        {
            gameId = this.gameId,
            score = currentScore,
            scoreStr = currentScore.ToString(),
            seed = matchSeed,
            timestamp = timestamp,
            gameToken = gameToken,
            signature = signature
        };

        string scoreEndpoint = $"{baseUrl}/game/score";
        string scoreJson = JsonUtility.ToJson(scorePayload);

        using (UnityWebRequest scoreRequest = new UnityWebRequest(scoreEndpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(scoreJson);
            scoreRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            scoreRequest.downloadHandler = new DownloadHandlerBuffer();
            scoreRequest.SetRequestHeader("Content-Type", "application/json");

            yield return scoreRequest.SendWebRequest();

            if (scoreRequest.result == UnityWebRequest.Result.Success)
            {
                BaseResponse res = JsonUtility.FromJson<BaseResponse>(scoreRequest.downloadHandler.text);

                if (res != null && res.action)
                {
                    Debug.Log($"[DataSender] ✅ Score of {currentScore} submitted successfully!");

                    // ---------------------------------------------------------
                    // 4. RELOAD SCENE ON SUCCESS
                    // ---------------------------------------------------------
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
                else
                {
                    Debug.LogError($"[DataSender] Score upload rejected: {res?.message}");
                    sendButton.interactable = true;
                }
            }
            else
            {
                Debug.LogError($"[DataSender] Network error during score submission: {scoreRequest.error}");
                sendButton.interactable = true;
            }
        }
    }

    // Helper function to create the security hash
    private static string ComputeSha256(string rawData)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }

    #region Data Transfer Classes
    [Serializable] private class ExchangeRequest { public string gameAuthCode; }
    [Serializable] private class ExchangeResponse { public bool action; public ExchangeData data; public string message; }
    [Serializable] private class ExchangeData { public string userId; public string username; public string gameToken; }
    [Serializable] private class ScoreRequest { public string gameId; public int score; public string scoreStr; public string seed; public long timestamp; public string gameToken; public string signature; }
    [Serializable] private class BaseResponse { public bool action; public string message; public string[] errors; }
    #endregion
}