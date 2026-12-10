using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Aikun
{
    /// <summary>Configuration for Phoenix brain repair. Brain HP multiplier is read from NeuralImplantExtension.</summary>
    public sealed class HediffCompProperties_NeuralBrain : HediffCompProperties
    {
        public float maxHealthFactor = 1f;
        public float healingPerTick;
        public bool clearScars;

        public HediffCompProperties_NeuralBrain() => compClass = typeof(HediffComp_NeuralBrain);

        public override IEnumerable<string> ConfigErrors(HediffDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef)) yield return error;
            if (float.IsNaN(maxHealthFactor) || float.IsInfinity(maxHealthFactor) || maxHealthFactor <= 0f)
                yield return "maxHealthFactor must be finite and greater than zero.";
            if (float.IsNaN(healingPerTick) || float.IsInfinity(healingPerTick) || healingPerTick < 0f)
                yield return "healingPerTick must be finite and non-negative.";
        }
    }

    /// <summary>Repairs only injuries on the installed implant's brain; no other body part or hediff is touched.</summary>
    public sealed class HediffComp_NeuralBrain : HediffComp
    {
        public HediffCompProperties_NeuralBrain Props => (HediffCompProperties_NeuralBrain)props;

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            if (Props.healingPerTick <= 0f || delta <= 0 || Pawn.Suspended || !IsValidBrainImplant(parent)) return;

            BodyPartRecord brain = parent.Part;
            float budget = Props.healingPerTick * delta;
            List<Hediff> hediffs = Pawn.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0 && budget > 0f; i--)
            {
                if (!(hediffs[i] is Hediff_Injury injury) || injury.Part != brain || injury.IsPermanent()) continue;
                float healed = Mathf.Min(budget, injury.Severity);
                injury.Heal(healed);
                budget -= healed;
            }

            // Scar removal is separate from the per-tick injury-healing budget.
            if (Props.clearScars)
                for (int i = hediffs.Count - 1; i >= 0; i--)
                    if (hediffs[i] is Hediff_Injury scar && scar.Part == brain && scar.IsPermanent())
                        Pawn.health.RemoveHediff(scar);
        }

        internal static bool IsValidBrainImplant(Hediff hediff)
        {
            return hediff?.pawn != null && AikunUtility.IsAikun(hediff.pawn) && hediff.Part != null
                && hediff.Part.def == DefDatabase<BodyPartDef>.GetNamedSilentFail("Brain")
                && !hediff.pawn.health.hediffSet.PartIsMissing(hediff.Part)
                && hediff.def.GetModExtension<NeuralImplantExtension>()?.HasValidValues == true;
        }
    }

    [HarmonyPatch(typeof(BodyPartDef), nameof(BodyPartDef.GetMaxHealth))]
    internal static class Patch_NeuralBrainMaxHealth
    {
        private static void Postfix(BodyPartDef __instance, Pawn pawn, ref float __result)
        {
            BodyPartDef brainDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Brain");
            if (__instance != brainDef || !AikunUtility.IsAikun(pawn) || pawn.health?.hediffSet == null) return;

            float multiplier = 1f;
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            {
                if (!HediffComp_NeuralBrain.IsValidBrainImplant(hediff)) continue;
                HediffComp_NeuralBrain comp = hediff.TryGetComp<HediffComp_NeuralBrain>();
                if (comp != null && comp.Props.maxHealthFactor > 0f
                    && !float.IsNaN(comp.Props.maxHealthFactor) && !float.IsInfinity(comp.Props.maxHealthFactor))
                    multiplier *= comp.Props.maxHealthFactor;
            }

            if (!float.IsNaN(multiplier) && !float.IsInfinity(multiplier) && multiplier > 0f)
                __result *= multiplier;
        }
    }
}
