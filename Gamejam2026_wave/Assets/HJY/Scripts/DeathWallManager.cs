using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

[System.Serializable]
public struct WallDifficulty
{
    public int targetScore;
    public int wallCount;
}

public class DeathWallManager : MonoBehaviour
{
    public static DeathWallManager Instance { get; private set; }

    [Header("Red Wall UI Objects (12개 테두리)")]
    public List<GameObject> allWalls;

    [Header("Difficulty Settings")]
    public List<WallDifficulty> difficultyStages;

    [Header("Transition Settings (연출 타이밍)")]
    public float delayBeforeTransition = 0.5f; // 점수 확인을 위해 대기하는 시간
    public float scaleOutDuration = 0.3f;      // 벽이 사라지는 시간
    public float scaleInDuration = 0.4f;       // 새 벽이 나타나는 시간

    private readonly List<GameObject> activeWalls = new();
    private readonly List<GameObject> choices = new();
    private readonly Dictionary<SpawnEdge, GameObject[]> destinations = new();
    [SerializeField, Min(1)] private int rescuesPerShuffle = 4;
    private readonly Dictionary<GameObject, GameObject> opposites = new();
    private Coroutine transition;
    private int lastLayoutScore;
    private int latestScore;
    private bool isGameActive;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CacheDestinations(SpawnEdge.Top, "Bottom_");
        CacheDestinations(SpawnEdge.Bottom, "Top_");
        CacheDestinations(SpawnEdge.Left, "Right_");
        CacheDestinations(SpawnEdge.Right, "Left_");
        PairSides(SpawnEdge.Top, SpawnEdge.Bottom);
        PairSides(SpawnEdge.Left, SpawnEdge.Right);
    }

    private void CacheDestinations(SpawnEdge edge, string oppositeSide)
    {
        var lanes = new GameObject[3];
        for (int i = 0; i < lanes.Length; i++)
        {
            string wallName = oppositeSide + i;
            lanes[i] = allWalls.Find(wall => wall.name == wallName);
            if (lanes[i] == null) Debug.LogError($"벽 연결 누락 {wallName}", this);
        }
        destinations.Add(edge, lanes);
    }

    private void PairSides(SpawnEdge a, SpawnEdge b)
    {
        for (int i = 0; i < 3; i++)
        {
            var first = destinations[a][i];
            var second = destinations[b][i];
            opposites[first] = second;
            opposites[second] = first;
        }
    }

    public bool HitsWall(WaveInputData wave, Vector2 position)
    {
        if (activeWalls.Count == 0) return false;

        // 비활성 칸도 포함해 도착 지점에서 가장 가까운 칸을 먼저 고른다.
        GameObject closest = null;
        float minDistance = float.MaxValue;
        var lanes = destinations[wave.edge];
        for (int i = wave.laneIndex; i < wave.laneIndex + wave.waveSize; i++)
        {
            GameObject wall = lanes[i];
            if (wall == null) continue;
            float distance = (position - (Vector2)wall.transform.position).sqrMagnitude;
            if (distance >= minDistance) continue;
            minDistance = distance;
            closest = wall;
        }

        if (!activeWalls.Contains(closest)) return false;
        Debug.Log($"사람이 {closest.name} 벽에 닿았습니다.");
        return true;
    }

    public void StartGame()
    {
        isGameActive = true;
        PlaceWalls(0);
    }

    public void EndGame()
    {
        isGameActive = false;
        if (transition != null) StopCoroutine(transition);
        transition = null;
        ClearWalls();
    }

    public void TriggerWallTransition(int currentTotalScore)
    {
        if (!isGameActive) return;
        latestScore = currentTotalScore;
        if (WallCountAt(latestScore) == activeWalls.Count &&
            (activeWalls.Count == 0 || latestScore - lastLayoutScore < rescuesPerShuffle)) return;
        if (transition == null) transition = StartCoroutine(TransitionRoutine());
    }

    private IEnumerator TransitionRoutine()
    {
        yield return new WaitForSeconds(delayBeforeTransition);
        if (activeWalls.Count > 0)
        {
            foreach (var wall in activeWalls)
                wall.transform.DOScale(Vector3.one * 0.8f, scaleOutDuration).SetEase(Ease.InBack);
            yield return new WaitForSeconds(scaleOutDuration);
        }

        // 조준부터 도착까지는 보이는 위험 칸을 그대로 유지한다.
        while ((WavePoolManager.Instance != null && WavePoolManager.Instance.HasTravellingWave()) ||
               (UIManager.Instance != null && UIManager.Instance.IsAiming))
            yield return null;
        PlaceWalls(latestScore);
        transition = null;
    }

    private void ClearWalls()
    {
        activeWalls.Clear();
        foreach (var wall in allWalls)
        {
            wall.transform.DOKill();
            wall.SetActive(false);
            wall.transform.localScale = Vector3.zero;
        }
    }

    private int WallCountAt(int score)
    {
        int targetCount = 0;
        foreach (var stage in difficultyStages)
            if (score >= stage.targetScore) targetCount = stage.wallCount;

        return targetCount;
    }

    private void PlaceWalls(int score)
    {
        ClearWalls();
        lastLayoutScore = score;
        int targetCount = WallCountAt(score);
        choices.Clear();
        choices.AddRange(allWalls);
        while (activeWalls.Count < targetCount && choices.Count > 0)
        {
            int index = Random.Range(0, choices.Count);
            GameObject wall = choices[index];
            choices.RemoveAt(index);
            // 같은 줄 양 끝을 동시에 막지 않는다.
            choices.Remove(opposites[wall]);
            activeWalls.Add(wall);
            wall.transform.localScale = Vector3.one * 0.7f;
            wall.SetActive(true);
            wall.transform.DOScale(Vector3.one, scaleInDuration).SetEase(Ease.OutBack);
        }
        Debug.Log($"점수 {score}점, 벽 {activeWalls.Count}개 배치");
    }
}
