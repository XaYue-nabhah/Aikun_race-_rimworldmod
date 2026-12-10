using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>Uncached aggregation of valid neural implant Hediff extensions.</summary>
    public static class NeuralLoadUtility
    {
        public static NeuralLoadRulesDef Rules
        {
            get
            {
                NeuralLoadRulesDef rules = DefDatabase<NeuralLoadRulesDef>.GetNamedSilentFail("Aikun_NeuralLoadRules");
                return rules != null && rules.IsUsable ? rules : null;
            }
        }

        public static float Load(Pawn pawn)
        {
            float load = 0f;
            ForEachValidImplant(pawn, extension => load += extension.occupancy);
            return load;
        }

        public static float Capacity(Pawn pawn)
        {
            NeuralLoadRulesDef rules = Rules;
            if (!AikunUtility.IsAikun(pawn) || pawn.health == null || rules == null) return 0f;
            float capacity = rules.baseCapacity;
            ForEachValidImplant(pawn, extension => capacity += extension.capacityOffset);
            return UnityEngine.Mathf.Max(0f, capacity);
        }

        public static bool IsNeuralImplant(HediffDef def) => def?.GetModExtension<NeuralImplantExtension>() != null;

        public static float RecoveryOffset(Pawn pawn)
        {
            float offset = 0f;
            ForEachValidImplant(pawn, extension => offset += extension.lizhiRecoveryOffsetPerSecond);
            return offset;
        }

        private static void ForEachValidImplant(Pawn pawn, System.Action<NeuralImplantExtension> action)
        {
            if (!AikunUtility.IsAikun(pawn) || pawn.health == null || pawn.health.hediffSet == null) return;
            var hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff hediff = hediffs[i];
                if (hediff == null || hediff.Part == null || pawn.health.hediffSet.PartIsMissing(hediff.Part)) continue;
                NeuralImplantExtension extension = hediff.def.GetModExtension<NeuralImplantExtension>();
                if (extension != null && extension.HasValidValues) action(extension);
            }
        }
    }
}
