using System.Collections.Generic;
using UnityEngine;

public class PersonSpawnManager : MonoBehaviour
{
    [SerializeField, Min(0f)] private float initialDelay = 2.2f;
    [SerializeField] private List<PersonSpawnStage> stages = new();

    private readonly List<PersonSpawner> spawners = new();
    private readonly Dictionary<PathDot, Stack<PathDot>> availableDots = new();
    private PersonSpawner lastSpawner;
    private float gameTime;
    private float nextSpawn;
    private float lastSpawn;
    private int stageIndex;

    private void Start()
    {
        if (UIManager.Instance == null) BeginRound();
    }

    public void Register(PersonSpawner spawner)
    {
        if (!spawners.Contains(spawner)) spawners.Add(spawner);
    }

    public void Unregister(PersonSpawner spawner)
    {
        spawners.Remove(spawner);
        if (lastSpawner == spawner) lastSpawner = null;
    }

    public void BeginRound()
    {
        stageIndex = 0;
        gameTime = 0f;
        nextSpawn = initialDelay;
        lastSpawn = 0f;
        lastSpawner = null;
    }

    private void Update()
    {
        if (UIManager.Instance != null && !UIManager.Instance.isGameActive) return;
        if (spawners.Count == 0 || stages.Count == 0 || Time.deltaTime <= 0f) return;

        gameTime += Time.deltaTime;
        while (stageIndex + 1 < stages.Count && gameTime >= stages[stageIndex + 1].startTime)
            stageIndex++;

        var stage = stages[stageIndex];
        int count = Person.ActivePersons.Count;
        if (count >= stage.maxActivePersons || gameTime < stage.startTime) return;

        // 모든 방향이 한 시계를 공유한다. 빈칸을 채울 때도 한 번에 한 명만 보낸다.
        float due = lastSpawner != null && count < stage.minActivePersons
            ? Mathf.Min(nextSpawn, lastSpawn + stage.refillInterval)
            : nextSpawn;
        if (gameTime < due) return;

        lastSpawn = gameTime;
        nextSpawn = gameTime + Random.Range(stage.minSpawnInterval, stage.maxSpawnInterval);
        Person prefab = GetRandomPersonFromStage(stage);
        if (prefab == null) return;

        // 직전 출발 방향을 제외하고 나머지를 같은 확률로 선택한다.
        int previous = spawners.IndexOf(lastSpawner);
        bool skip = previous >= 0 && spawners.Count > 1;
        int index = Random.Range(0, spawners.Count - (skip ? 1 : 0));
        if (skip && index >= previous) index++;
        lastSpawner = spawners[index];
        lastSpawner.SpawnPerson(prefab, stage.speedMultiplier);
    }

    private static Person GetRandomPersonFromStage(PersonSpawnStage stage)
    {
        float total = 0f;
        foreach (var entry in stage.persons)
            if (entry.personPrefab != null && entry.spawnWeight > 0f) total += entry.spawnWeight;

        float pick = Random.value * total;
        foreach (var entry in stage.persons)
        {
            if (entry.personPrefab == null || entry.spawnWeight <= 0f) continue;
            pick -= entry.spawnWeight;
            if (pick <= 0f) return entry.personPrefab;
        }
        return null;
    }

    public PathDot GetDot(PathDot prefab, Transform parent, Vector2 point, float progress, Quaternion rotation)
    {
        if (!availableDots.TryGetValue(prefab, out var dots))
        {
            dots = new Stack<PathDot>();
            availableDots.Add(prefab, dots);
        }

        PathDot dot = dots.Count > 0 ? dots.Pop() : Instantiate(prefab, parent);
        if (dot.transform.parent != parent) dot.transform.SetParent(parent, false);
        dot.transform.SetAsFirstSibling();
        dot.Place(prefab, point, progress, rotation);
        return dot;
    }

    public void ReturnDot(PathDot dot)
    {
        dot.gameObject.SetActive(false);
        availableDots[dot.Prefab].Push(dot);
    }
}
