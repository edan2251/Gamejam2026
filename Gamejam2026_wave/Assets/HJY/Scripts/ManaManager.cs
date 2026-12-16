using UnityEngine;
using DG.Tweening;

public class ManaManager : MonoBehaviour
{
    public event System.Action ManaChanged;

    [Header("Mana Settings")]
    public int maxMana = 6;
    public float currentMana = 6f;

    [Header("Regen Settings")]
    public float regenInterval = 2.0f;
    private float regenTimer = 0f;

    [Header("UI References")]
    public RectTransform waveRect;

    [Header("Position Settings")]
    public float introManaPosY = 260f;
    public float maxManaPosY = -70f;
    public float zeroManaPosY = -2340f;

    [Header("Animation Settings")]
    public float waveTransitionDuration = 0.8f;
    [Tooltip("살랑거리는 속도")]
    public float swaySpeed = 2f;
    [Tooltip("살랑거리는 높낮이")]
    public float swayHeight = 20f;

    private float currentBaseY;
    private Tweener moveTweener;

    void Start()
    {
        currentBaseY = introManaPosY;
    }

    public void PlayIntroWaveAnimation()
    {
        currentMana = maxMana;
        regenTimer = 0f;
        moveTweener?.Kill();
        moveTweener = DOTween.To(() => currentBaseY, x => currentBaseY = x, maxManaPosY, 0.85f)
                             .SetEase(Ease.InOutCubic);
    }

    void Update()
    {
        if (waveRect == null) return;

        float swayOffset = Mathf.Sin(Time.time * swaySpeed) * swayHeight;
        waveRect.anchoredPosition = new Vector2(waveRect.anchoredPosition.x, currentBaseY + swayOffset);

        HandleManaRegen();
    }

    private void HandleManaRegen()
    {
        if (currentMana < maxMana)
        {
            regenTimer += Time.deltaTime;

            if (regenTimer >= regenInterval)
            {
                regenTimer = 0f;
                currentMana += 1f;

                if (currentMana > maxMana)
                {
                    currentMana = maxMana;
                }
                UpdateWavePosition();
            }
        }
        else
        {
            regenTimer = 0f;
        }
    }

    public bool UseMana(int amount = 1)
    {
        if (amount <= 0 || currentMana < amount) return false;
        currentMana -= amount;
        UpdateWavePosition();
        return true;
    }

    public void ResetMana()
    {
        currentMana = maxMana;
        regenTimer = 0f;

        moveTweener?.Kill();

        moveTweener = DOTween.To(() => currentBaseY, x => currentBaseY = x, introManaPosY, waveTransitionDuration)
                             .SetEase(Ease.InOutCubic);
    }

    private void UpdateWavePosition()
    {
        ManaChanged?.Invoke();
        float manaRatio = currentMana / maxMana;
        float targetPosY = Mathf.Lerp(zeroManaPosY, maxManaPosY, manaRatio);

        moveTweener?.Kill();
        moveTweener = DOTween.To(() => currentBaseY, x => currentBaseY = x, targetPosY, waveTransitionDuration)
                             .SetEase(Ease.OutCubic);
    }
}
