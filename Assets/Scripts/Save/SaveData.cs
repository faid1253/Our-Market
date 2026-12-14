using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Versioned save file (JSON via JsonUtility). Stores stable IDs and
/// plain values only, never GameObject references. Enums are stored as
/// names so reordering an enum cannot corrupt old saves.
///
/// Version history:
///   1 — first schema (2026-12-14).
/// </summary>
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public string savedAtUtc = "";

    public int money;
    public int cashOnCounter;
    public string onboardingStep = "";

    public List<ProjectSave> projects = new List<ProjectSave>();
    public List<UpgradeSave> upgrades = new List<UpgradeSave>();
    public List<GardenSave> gardens = new List<GardenSave>();
    public List<StackSave> shelves = new List<StackSave>();
    public StackSave carried = new StackSave();

    public bool hasPlayerPosition;
    public Vector3 playerPosition;
}

[Serializable]
public class ProjectSave
{
    public string id = "";
    public int paid;
    public string state = "";
}

[Serializable]
public class UpgradeSave
{
    public string id = "";
    public int level;
    public int paid;
}

[Serializable]
public class GardenSave
{
    public string id = "";
    public string state = "";
    public float growthElapsed;
    public int ready;
    public float[] regrowing = new float[0];
    public int yieldBonus;
}

[Serializable]
public class StackSave
{
    public string id = "";
    public List<string> items = new List<string>();
}
