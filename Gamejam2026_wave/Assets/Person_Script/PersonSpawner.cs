using System.Collections.Generic;
using UnityEngine;

public enum SpawnDirection { Left, Right, Top, Bottom }

public class PersonSpawner : MonoBehaviour
{
    [SerializeField] private PersonSpawnManager spawnManager;
    [SerializeField] private RectTransform personContainer;
    [SerializeField] private RectTransform spawnPoint;
    [SerializeField] private float spawnRange = 350f;
    [SerializeField] private SpawnDirection spawnDirection;
    [SerializeField] private List<RectTransform> targets;

    private void OnEnable() => spawnManager.Register(this);

    private void OnDisable()
    {
        if (spawnManager != null) spawnManager.Unregister(this);
    }

    public void SpawnPerson(Person prefab, float speedMultiplier)
    {
        bool fromSide = spawnDirection == SpawnDirection.Left || spawnDirection == SpawnDirection.Right;
        Vector2 alongEdge = fromSide ? Vector2.up : Vector2.right;
        Vector2 start = spawnPoint.anchoredPosition + alongEdge * Random.Range(-spawnRange, spawnRange);
        RectTransform target = targets[Random.Range(0, targets.Count)];

        Person person = Instantiate(prefab, personContainer);
        person.rectTransform.anchoredPosition = start;
        person.rectTransform.localScale = Vector3.one;
        person.SetTarget(target, spawnManager, speedMultiplier * Random.Range(0.95f, 1.05f));
    }
}
