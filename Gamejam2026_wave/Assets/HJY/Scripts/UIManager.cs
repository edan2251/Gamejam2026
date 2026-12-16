using DG.Tweening;
using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Controllers")]
    public TweenController tweenController;
    public ManaManager manaManager;
    [SerializeField] private PersonSpawnManager spawnManager;
    [SerializeField] private WaveDragManager dragManager;
    private bool returningToTitle;
    public bool IsAiming => dragManager != null && dragManager.IsDragging;

    [Header("Data")]
    public int highScore = 0;
    public int currentScore = 0;

    public bool isGameActive { get; private set; } = false;

    [Header("Game Over Settings")]
    public int maxMisses = 10;
    private int currentMissedCount = 0;

    private float displayedScoreFloat = 0f;

    [Header("Spawners")]
    public GameObject[] personSpawners;

    [Header("UI")]
    public RectTransform titleRect;
    public CanvasGroup titleCanvasGroup;

    public RectTransform maxscoreTextRect;
    public CanvasGroup maxscoreTextCanvasGroup;

    public RectTransform gridRect;
    public CanvasGroup gridCanvasGroup;

    public RectTransform scoreRect;
    public TextMeshProUGUI scoreTxt;
    public TextMeshProUGUI startPromptTxt;

    public GameObject startButton;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        highScore = PlayerPrefs.GetInt("HighScore", 0);
    }

    void Start()
    {
        SetSpawnersActive(false);
        if (tweenController != null) tweenController.SetInitialState(this);
    }

    public void OnGameStart()
    {
        if (isGameActive || returningToTitle) return;

        dragManager.CancelDrag();
        isGameActive = true;

        StopAllCoroutines();
        Time.timeScale = 1f;

        if (SoundManager.Instance != null) SoundManager.Instance.RestoreBGM();

        currentScore = 0;
        currentMissedCount = 0;
        displayedScoreFloat = 0f;

        if (scoreTxt != null)
        {
            scoreTxt.transform.DOComplete();
            scoreTxt.DOComplete();
            scoreTxt.color = Color.white;
            scoreTxt.transform.localScale = Vector3.one;
            scoreTxt.text = "00";
        }

        if (startPromptTxt != null) startPromptTxt.gameObject.SetActive(false);
        if (startButton != null) startButton.SetActive(false);

        if (tweenController != null)
        {
            tweenController.PlayStartTransition(this);
        }

        if (manaManager != null) manaManager.PlayIntroWaveAnimation();
        spawnManager.BeginRound();
        SetSpawnersActive(true);

        if (DeathWallManager.Instance != null) DeathWallManager.Instance.StartGame();
    }

    public void AddScore(int amount)
    {
        if (!isGameActive) return;
        currentScore += amount;

        if (currentScore > highScore)
        {
            highScore = currentScore;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
        }

        UpdateScoreUI(amount);
    }

    public void OnPersonMissed()
    {
        if (!isGameActive) return;

        currentMissedCount++;
        Debug.Log($"놓친 사람 수: {currentMissedCount} / {maxMisses}");

        if (currentMissedCount >= maxMisses)
        {
            GameOver();
        }
    }

    public void GameOver()
    {
        if (!isGameActive) return;
        isGameActive = false;
        returningToTitle = true;
        Debug.Log("게임 오버!");

        dragManager.CancelDrag();
        SetSpawnersActive(false);
        if (DeathWallManager.Instance != null) DeathWallManager.Instance.EndGame();
        if (WavePoolManager.Instance != null) WavePoolManager.Instance.ReturnAll();
        for (int i = Person.ActivePersons.Count - 1; i >= 0; i--)
            Person.ActivePersons[i].Despawn();

        DOTween.Kill("ScoreRoll");
        if (scoreTxt != null) scoreTxt.text = currentScore.ToString("D2");
        if (manaManager != null) manaManager.ResetMana();
        if (GameFeelManager.Instance != null) GameFeelManager.Instance.TriggerGameOverFeel();
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayGameOverSound();
            SoundManager.Instance.DuckBGM();
            StartCoroutine(RestoreMusic());
        }

        if (tweenController != null) tweenController.PlayGameOverTransition(this);
        else ShowTitle();
    }

    public void ShowTitle()
    {
        if (!returningToTitle) return;

        returningToTitle = false;
        if (scoreTxt != null) scoreTxt.text = highScore.ToString();
        if (startPromptTxt != null) startPromptTxt.gameObject.SetActive(true);
        if (startButton != null) startButton.SetActive(true);
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        DOTween.Kill("ScoreRoll");
        Instance = null;
    }

    private void UpdateScoreUI(int gainedAmount)
    {
        if (scoreTxt == null) return;

        float pitch = 1f + (gainedAmount * 0.15f);
        SoundManager.Instance.PlaySFX(SoundManager.Instance.scoreChimeClip, 0.8f, pitch);

        float rollDuration = Mathf.Clamp(gainedAmount * 0.15f, 0.2f, 0.6f);

        DOTween.Kill("ScoreRoll");
        DOTween.To(() => displayedScoreFloat, x =>
        {
            displayedScoreFloat = x;
            scoreTxt.text = Mathf.FloorToInt(displayedScoreFloat).ToString("D2");
        }, currentScore, rollDuration)
        .SetId("ScoreRoll")
        .SetEase(Ease.OutQuad);

        int intensity = Mathf.Clamp(gainedAmount, 1, 5);
        float punchScale = 0.2f + (intensity * 0.15f);
        float punchDuration = 0.2f + (intensity * 0.05f);
        int vibrato = 3 + intensity;

        Color targetColor = Color.white;
        switch (intensity)
        {
            case 1: targetColor = Color.white; break;
            case 2: targetColor = new Color(1f, 0.9f, 0.2f); break;
            case 3: targetColor = new Color(1f, 0.5f, 0f); break;
            case 4: targetColor = new Color(1f, 0.2f, 0.2f); break;
            case 5: targetColor = new Color(0.8f, 0.2f, 1f); break;
        }

        scoreTxt.transform.DOComplete();
        scoreTxt.transform.localScale = Vector3.one;
        scoreTxt.transform.DOPunchScale(new Vector3(punchScale, punchScale, 0f), punchDuration, vibrato, 1f);

        scoreTxt.DOComplete();

        if (intensity == 1)
        {
            scoreTxt.color = new Color(0.8f, 0.8f, 0.8f);
        }
        else
        {
            scoreTxt.color = targetColor;
        }

        scoreTxt.DOColor(Color.white, punchDuration + 0.3f);
    }

    private void SetSpawnersActive(bool isActive)
    {
        if (personSpawners == null) return;
        foreach (GameObject spawner in personSpawners)
        {
            if (spawner != null) spawner.SetActive(isActive);
        }
    }

    private System.Collections.IEnumerator RestoreMusic()
    {
        yield return new WaitForSecondsRealtime(2.0f);
        if (SoundManager.Instance != null) SoundManager.Instance.RestoreBGM();
    }
}
