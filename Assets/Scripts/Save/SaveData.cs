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
///   2 — expansion (2026-12-14): processing stations, animal pens, the
///       helper. A version-1 file loads as-is (the new lists are empty).
/// </summary>
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 2;
    public const int OldestSupportedVersion = 1;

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

    public List<StationSave> stations = new List<StationSave>();
    public List<PenSave> pens = new List<PenSave>();
    public HelperSave helper = new HelperSave();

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
public class StationSave
{
    public string id = "";
    public string selectedRecipe = "";
    public List<string> input = new List<string>();
    public List<string> output = new List<string>();
    public string activeRecipe = "";
    public float progress;
}

[Serializable]
public class PenSave
{
    public string id = "";
    public List<string> trough = new List<string>();
    public int feedPortions;
    public float[] cycles = new float[0];
    public List<string> output = new List<string>();
}

[Serializable]
public class HelperSave
{
    public bool present;
    public string job = "";
    public List<string> carried = new List<string>();
    public int trips;
}

[Serializable]
public class StackSave
{
    public string id = "";
    public List<string> items = new List<string>();
}
