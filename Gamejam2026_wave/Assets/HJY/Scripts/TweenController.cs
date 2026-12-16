using UnityEngine;
using DG.Tweening;

public class TweenController : MonoBehaviour
{
    [Header("Transition Settings")]
    public float transitionDuration = 1.0f;

    [Header("Grid Animation")]
    public Vector3 gridInitialScale = new Vector3(0.7f, 0.7f, 1f);
    public float gridInitialAlpha = 0.5f;

    [Header("Title Animation")]
    public float titleTargetScale = 0.5f;

    [Header("Score Animation")]
    public float scoreTargetPosY = 400f;
    [HideInInspector] public float scoreInitialPosY; // 시작 전 원래 위치 저장용

    [Header("Blinking Prompt")]
    public float blinkDuration = 0.8f;
    public float blinkMinAlpha = 0.2f;

    private Sequence transition;

    private void StartPromptBlink(UIManager ui)
    {
        ui.startPromptTxt.DOKill();
        ui.startPromptTxt.alpha = 1f;
        ui.startPromptTxt.DOFade(blinkMinAlpha, blinkDuration)
            .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
    }

    public void SetInitialState(UIManager ui)
    {
        // 원래 위치 저장해두기 (나중에 돌아오기 위해)
        scoreInitialPosY = ui.scoreRect.anchoredPosition.y;

        ui.titleRect.localScale = Vector3.one;
        ui.titleCanvasGroup.alpha = 1f;

        ui.maxscoreTextRect.localScale = Vector3.one;
        ui.maxscoreTextCanvasGroup.alpha = 1f;

        ui.gridRect.localScale = gridInitialScale;
        ui.gridCanvasGroup.alpha = gridInitialAlpha;

        StartPromptBlink(ui);
        ui.scoreTxt.text = ui.highScore.ToString();
    }

    public void PlayStartTransition(UIManager ui)
    {
        transition?.Kill();
        transition = DOTween.Sequence().SetLink(gameObject);

        ui.startPromptTxt.DOKill();

        transition.Join(ui.gridRect.DOScale(1f, transitionDuration).SetEase(Ease.OutBack));
        transition.Join(ui.gridCanvasGroup.DOFade(1f, transitionDuration * 0.9f));

        transition.Join(ui.titleRect.DOScale(titleTargetScale, transitionDuration).SetEase(Ease.InBack));
        transition.Join(ui.titleCanvasGroup.DOFade(0f, transitionDuration * 0.5f));

        transition.Join(ui.maxscoreTextRect.DOScale(titleTargetScale, transitionDuration).SetEase(Ease.InBack));
        transition.Join(ui.maxscoreTextCanvasGroup.DOFade(0f, transitionDuration * 0.5f));

        transition.Join(ui.scoreRect.DOAnchorPosY(scoreTargetPosY, transitionDuration * 0.7f).SetEase(Ease.InOutCubic));

        int currentDisplayScore = ui.highScore;
        transition.Join(DOTween.To(
            () => currentDisplayScore,
            x => {
                currentDisplayScore = x;
                ui.scoreTxt.text = currentDisplayScore.ToString("D2");
            },
            0,
            transitionDuration * 0.35f
        ).SetEase(Ease.OutQuad));
    }

    public void PlayGameOverTransition(UIManager ui)
    {
        transition?.Kill();
        transition = DOTween.Sequence().SetLink(gameObject);

        // 1. 점수 텍스트 원래 자리로 내리기
        transition.Join(ui.scoreRect.DOAnchorPosY(scoreInitialPosY, transitionDuration * 0.7f).SetEase(Ease.InOutCubic));

        // 2. 타이틀 & 최대 점수 텍스트 다시 커지면서 등장
        transition.Join(ui.titleRect.DOScale(1f, transitionDuration).SetEase(Ease.OutBack));
        transition.Join(ui.titleCanvasGroup.DOFade(1f, transitionDuration * 0.5f));

        transition.Join(ui.maxscoreTextRect.DOScale(1f, transitionDuration).SetEase(Ease.OutBack));
        transition.Join(ui.maxscoreTextCanvasGroup.DOFade(1f, transitionDuration * 0.5f));

        // 3. 그리드 다시 작아지고 투명해지기
        transition.Join(ui.gridRect.DOScale(gridInitialScale, transitionDuration).SetEase(Ease.InBack));
        transition.Join(ui.gridCanvasGroup.DOFade(gridInitialAlpha, transitionDuration * 0.9f));

        // 연출이 모두 끝나면
        transition.OnComplete(() =>
        {
            ui.ShowTitle();
            StartPromptBlink(ui);
        });
    }
}
