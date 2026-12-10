using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Aikun
{
    public sealed class HediffCompProperties_NeuralInstability : HediffCompProperties
    {
        public int intervalTicks = 120000;
        public float chance = 0.30f;
        public MentalStateDef mentalState;
        public bool allowInterception = true;
        public HediffCompProperties_NeuralInstability() => compClass = typeof(HediffComp_NeuralInstability);

        public override IEnumerable<string> ConfigErrors(HediffDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef)) yield return error;
            if (intervalTicks <= 0) yield return "intervalTicks must be greater than zero.";
            if (float.IsNaN(chance) || float.IsInfinity(chance) || chance < 0f || chance > 1f)
                yield return "chance must be between zero and one.";
            if (mentalState == null) yield return "mentalState is null.";
        }
    }

    /// <summary>One persisted roll per full interval, starting two days after valid installation.</summary>
    public sealed class HediffComp_NeuralInstability : HediffComp
    {
        private int ticksUntilCheck;
        private HediffCompProperties_NeuralInstability Props => (HediffCompProperties_NeuralInstability)props;

        public override void CompPostMake()
        {
            base.CompPostMake();
            ticksUntilCheck = Props.intervalTicks;
        }

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            base.CompPostTickInterval(ref severityAdjustment, delta);
            if (delta <= 0 || Pawn.Suspended || Props.intervalTicks <= 0 || !HediffComp_NeuralBrain.IsValidBrainImplant(parent)) return;
            ticksUntilCheck -= delta;
            if (ticksUntilCheck > 0) return;
            ticksUntilCheck = Props.intervalTicks;
            if (Rand.Value >= Props.chance || Props.mentalState == null) return;
            Patch_MentalStateHandler_TryStartMentalState.TryStartImplantState(Pawn, Props.mentalState, Props.allowInterception);
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref ticksUntilCheck, "ticksUntilNeuralInstabilityCheck", Props.intervalTicks);
        }
    }
}
