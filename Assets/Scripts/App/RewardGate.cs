using System.Threading;
using Cysharp.Threading.Tasks;

namespace Nyangjari.App
{
    public enum RewardPlacement { None, Revive, Hint, Double, PastDaily, BoxOpen }

    /// <summary>The only ad seam: every reward (▶) button goes through it.</summary>
    public interface IRewardGate
    {
        /// <summary>True when the reward was earned.</summary>
        UniTask<bool> ShowAsync(RewardPlacement placement, CancellationToken ct);
    }

    /// <summary>Monetization is deferred: every reward succeeds at once.</summary>
    public sealed class InstantRewardGate : IRewardGate
    {
        /// <summary>Test seam: the placement of the last reward shown.</summary>
        public RewardPlacement LastPlacement { get; private set; }

        public UniTask<bool> ShowAsync(RewardPlacement placement, CancellationToken ct)
        {
            LastPlacement = placement;
            return UniTask.FromResult(true);
        }
    }
}
