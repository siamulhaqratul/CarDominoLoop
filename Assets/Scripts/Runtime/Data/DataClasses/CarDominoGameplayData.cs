using System.Collections.Generic;

public partial class GameplayData
{
    // =================== PRIVATE/PROTECTED FIELDS ====================

    public List<string> celebratedMilestones = new List<string>();
    public List<int> clearedLevelIndices = new List<int>();

    // ========================= PUBLIC METHODS ========================

    public bool HasSeenMilestone(string milestoneKey)
    {
        return celebratedMilestones != null && celebratedMilestones.Contains(milestoneKey);
    }

    public void MarkMilestoneSeen(string milestoneKey)
    {
        if (celebratedMilestones == null)
        {
            celebratedMilestones = new List<string>();
        }

        if (!celebratedMilestones.Contains(milestoneKey))
        {
            celebratedMilestones.Add(milestoneKey);
        }
    }

    public bool IsLevelCleared(int levelIndex)
    {
        return clearedLevelIndices != null && clearedLevelIndices.Contains(levelIndex);
    }

    public void MarkLevelCleared(int levelIndex)
    {
        if (clearedLevelIndices == null)
        {
            clearedLevelIndices = new List<int>();
        }

        if (!clearedLevelIndices.Contains(levelIndex))
        {
            clearedLevelIndices.Add(levelIndex);
        }
    }
}
