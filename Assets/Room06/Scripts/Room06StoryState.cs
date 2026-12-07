using System;
using System.IO;
using System.Text;
using UnityEngine;

// These named fields are stable chapter object IDs in the JSON. They never depend on
// scene paths, object names, instance IDs or their order in the hierarchy.
[Serializable]
public sealed class Room06StoryState
{
    public const int CurrentVersion = 2;
    public const int AllEncounters = (1 << 4) - 1;
    public int schemaVersion = CurrentVersion;
    public string chapter = "ruined-chapel";

    // Standalone entry represents the infected hunter arriving from Room 05.
    public int hp = 76;
    public int bp = 20;
    public int committedC = 38;
    public int potions = 2;
    public bool permanentFallen;
    public bool bloodA = true;
    public bool bloodB;
    public bool arrivalSeen;
    public bool checkpointActive;
    public bool fontUsed;
    public int altar; // 0 unclaimed, 1 Vigil (holy), 2 Chalice (blood)
    public bool recordRead;
    public bool mistUnlocked;
    public bool sealBroken;
    public bool towerDiscovered;
    public bool chapterComplete;
    public bool legacyChapterComplete;
    // Bit (id - 1): 1 forecourt, 2 archive, 3 vestry, 4 north guardian.
    public int clearedEncounters;
    public int activeEncounter;
    public bool archiveRead;
    public bool vestryRead;
    public bool cacheWestTaken;
    public bool cacheSouthTaken;
    public bool combatInProgress;
    public bool combatCleared; // Compatibility mirror of encounter 4, never the old optional trial.
    public bool killRewardTaken;
    public bool essencePresent;
    public int essenceEncounter; // 0 = preserved legacy reward, 1-4 = encounter identity.
    public Vector3 essencePosition;
    public bool essenceConsumed;
    public bool essenceExpired;
}

internal sealed class Room06StorySave
{
    private readonly string path;
    private bool primaryKnownBad;

    internal Room06StorySave(string directory)
    {
        path = Path.Combine(directory, "room06-chapel.json");
    }

    internal Room06StoryState Load()
    {
        if (TryRead(path, out var state)) return state;
        primaryKnownBad = File.Exists(path);
        if (TryRead(path + ".bak", out state)) return state;
        return new Room06StoryState();
    }

    private static bool TryRead(string source, out Room06StoryState state)
    {
        state = null;
        if (!File.Exists(source)) return false;
        try
        {
            var candidate = new Room06StoryState { schemaVersion = 0, chapter = null };
            JsonUtility.FromJsonOverwrite(File.ReadAllText(source, Encoding.UTF8), candidate);
            if ((candidate.schemaVersion != 1 && candidate.schemaVersion != Room06StoryState.CurrentVersion) ||
                candidate.chapter != "ruined-chapel" || candidate.altar < 0 || candidate.altar > 2 ||
                candidate.hp < 0 || candidate.bp < 0 || candidate.committedC < 0 ||
                candidate.committedC > Room06Story.CorruptionMax || candidate.potions < 0 ||
                candidate.clearedEncounters < 0 || (candidate.clearedEncounters & ~Room06StoryState.AllEncounters) != 0 ||
                candidate.activeEncounter < 0 || candidate.activeEncounter > 4 ||
                candidate.essenceEncounter < 0 || candidate.essenceEncounter > 4)
                throw new InvalidDataException("Unrecognized or invalid chapel snapshot.");
            if (candidate.schemaVersion == 1) MigrateLegacy(candidate);
            candidate.combatCleared = (candidate.clearedEncounters & (1 << 3)) != 0;
            if (!candidate.combatCleared) candidate.chapterComplete = false;
            state = candidate;
            return true;
        }
        catch (Exception error) when (error is IOException || error is InvalidDataException || error is UnauthorizedAccessException ||
                                      error is ArgumentException)
        {
            Debug.LogWarning("Could not read chapel save " + source + ". " + error.Message);
            return false;
        }
    }

    private static void MigrateLegacy(Room06StoryState state)
    {
        state.legacyChapterComplete = state.chapterComplete;
        // Preserve an already understood confession and learned traversal rather
        // than making a returning hunter repeat the old chapter's exploration.
        bool explored = state.recordRead || state.mistUnlocked || state.sealBroken || state.chapterComplete;
        state.archiveRead = state.vestryRead = explored;
        state.clearedEncounters = explored ? 7 : 0;
        state.activeEncounter = 0;
        // A saved old trial is still an interrupted transaction: Awake/Respawn
        // restores its checkpoint resources. It cannot award the new guardian.
        state.combatCleared = false;
        state.chapterComplete = false;
        state.schemaVersion = Room06StoryState.CurrentVersion;
    }

    internal void Write(Room06StoryState state)
    {
        state.schemaVersion = Room06StoryState.CurrentVersion;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + ".tmp";
        byte[] json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(state, true));
        using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            file.Write(json, 0, json.Length);
            file.Flush(true);
        }
        if (File.Exists(path))
            File.Replace(temporary, path, primaryKnownBad ? null : path + ".bak");
        else
            File.Move(temporary, path);
        primaryKnownBad = false;
    }
}
