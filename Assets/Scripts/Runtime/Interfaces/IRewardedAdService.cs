using System;

namespace CarDominoLoop
{
    public interface IRewardedAdService
    {
        bool IsReady { get; }

        void ShowRewarded(string placement, Action<bool> onComplete);
    }
}
