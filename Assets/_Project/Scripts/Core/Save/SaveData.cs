using System;
using System.Collections.Generic;

namespace ShadowTan.Core.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        public string createdAt;
        public string updatedAt;
        public List<string> defeatedSeasons = new List<string>();
        public List<string> completedBeats = new List<string>();
        public string currentSeasonId;
        public double playTimeSeconds;
        public CheckpointData checkpoint = new CheckpointData();
    }
}
