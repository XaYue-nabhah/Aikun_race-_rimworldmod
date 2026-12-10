using System.Collections.Generic;
using Verse;

namespace Aikun
{
    /// <summary>Neural-load contribution and topology metadata for an installed implant Hediff.</summary>
    public sealed class NeuralImplantExtension : DefModExtension
    {
        public bool isTopologyUnit;
        public bool requiresTopology = true;
        public float occupancy;
        public float capacityOffset;
        public float lizhiRecoveryOffsetPerSecond;
        public float brainHealthMultiplier = 1f;

        public bool HasValidValues => IsFinite(occupancy) && occupancy >= 0f &&
                                      IsFinite(capacityOffset) && IsFinite(lizhiRecoveryOffsetPerSecond) &&
                                      IsFinite(brainHealthMultiplier) && brainHealthMultiplier > 0f;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (!HasValidValues) yield return "NeuralImplantExtension values must be finite; occupancy must be non-negative.";
            if (isTopologyUnit && requiresTopology) yield return "A topology unit cannot require a topology unit.";
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
