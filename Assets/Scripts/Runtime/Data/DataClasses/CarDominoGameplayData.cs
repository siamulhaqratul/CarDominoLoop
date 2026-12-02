using System.Collections.Generic;

public partial class GameplayData
{
    // =================== PRIVATE/PROTECTED FIELDS ====================

    public List<string> celebratedMilestones = new List<string>();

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
}
