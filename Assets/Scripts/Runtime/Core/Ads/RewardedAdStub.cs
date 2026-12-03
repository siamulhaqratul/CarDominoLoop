using System;
using UnityEngine;

namespace CarDominoLoop
{
    public class RewardedAdStub : IRewardedAdService
    {
        // =========================== PROPERTIES ==========================

        public bool IsReady => true;

        // ========================= PUBLIC METHODS ========================

        public void ShowRewarded(string placement, Action<bool> onComplete)
        {
            Debug.Log($"[RewardedAdStub] Rewarded ad '{placement}' requested; granting reward (no ad SDK yet).");
            onComplete?.Invoke(true);
        }
    }
}
