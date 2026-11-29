using System;

namespace ShadowTan.Core.Save
{
    public static class SaveMigrator
    {
        public static SaveData Migrate(SaveData data)
        {
            if (data == null || data.version < 1 || data.version > SaveData.CurrentVersion)
                throw new FormatException("Unsupported save version.");
            if (data.version == 1)
            {
                data.checkpoint = new CheckpointData();
                data.version = 2;
            }
            if (string.IsNullOrEmpty(data.createdAt) || data.defeatedSeasons == null || data.completedBeats == null || data.checkpoint == null)
                throw new FormatException("Incomplete save.");
            if (double.IsNaN(data.playTimeSeconds) || double.IsInfinity(data.playTimeSeconds) || data.playTimeSeconds < 0)
                throw new FormatException("Invalid play time.");
            return data;
        }
    }
}
