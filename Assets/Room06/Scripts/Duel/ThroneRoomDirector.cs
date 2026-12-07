using UnityEngine;

namespace Room06Duel
{
    // Context only: no finale story, hard-coded room coordinates, or duplicate UI.
    public sealed class ThroneRoomDirector : MonoBehaviour
    {
        public enum ChapterStage { Preparation, BossFight, FinalDialogue }
        public Room06Combat Combat;
        public Room06Story Story;
        public Room06Motion player => Combat ? Combat.Motion : null;
        public Room06DuelTarget boss => Combat && Combat.Target ? Combat.Target.GetComponent<Room06DuelTarget>() : null;
        public ChapterStage stage => Combat && Combat.CameraEncounterActive ? ChapterStage.BossFight : ChapterStage.Preparation;
        public bool InteractionLocksPlayer => !Combat || Combat.InputBlocked || Combat.ChannelActive;
        public bool StanceChosen => Story && Story.State.altar != 0;
        public bool AcceptedPower => Story && (Story.State.altar == 2 || Story.Fallen);
        public bool IsEnding => false;
        public int EliasDialogueCue => -1;
        public void ShowMessage(string text) { if (Story) Story.Notify(text); }
        public void AddPendingCorruption(float amount) { if (Story) Story.AddCorruption(Mathf.RoundToInt(amount)); }
        public void HandlePlayerDefeated(Room06Motion hero) { if (Combat) Combat.CommitPlayerDamage(0); }
    }
}
