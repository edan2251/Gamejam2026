using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PersonSpawnStage
{
    [Min(0)] public float startTime;

    [Header("Spawn Interval")]
    [Min(0.1f)] public float minSpawnInterval = 1f;
    [Min(0.1f)] public float maxSpawnInterval = 3f;

    [Header("Population Limits")]
    [Tooltip("이 인원보다 적을 때만 보충 간격을 적용합니다.")]
    [Min(0)] public int minActivePersons = 1;
    [Min(1)] public int maxActivePersons = 5;
    [Min(0.1f)] public float refillInterval = 1.7f;

    [Header("Walking")]
    [Min(0.1f)] public float speedMultiplier = 1f;
    public List<PersonSpawnData> persons = new();
}
