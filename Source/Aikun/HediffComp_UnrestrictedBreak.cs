using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>Unrestricted unit instability; uses ordinary mental-state entry and preserves interception.</summary>
    public sealed class HediffCompProperties_UnrestrictedBreak : HediffCompProperties
    {
        public int intervalTicks = 120000;
        public float chance = 0.30f;
        public MentalStateDef mentalState;

        public HediffCompProperties_UnrestrictedBreak() => compClass = typeof(HediffComp_UnrestrictedBreak);

        public override IEnumerable<string> ConfigErrors(HediffDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef)) yield return error;
            if (intervalTicks <= 0) yield return "intervalTicks must be greater than zero.";
            if (float.IsNaN(chance) || float.IsInfinity(chance) || chance < 0f || chance > 1f)
                yield return "chance must be between zero and one.";
            if (mentalState == null) yield return "mentalState is null.";
        }
    }

    public sealed class HediffComp_UnrestrictedBreak : HediffComp
    {
        private int ticksUntilCheck;
        private HediffCompProperties_UnrestrictedBreak Props => (HediffCompProperties_UnrestrictedBreak)props;

        public override void CompPostMake()
        {
            base.CompPostMake();
            ticksUntilCheck = Props.intervalTicks;
        }

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            base.CompPostTickInterval(ref severityAdjustment, delta);
            if (delta <= 0 || Pawn.Suspended || Props.intervalTicks <= 0 || !BrainImplantUtility.IsInstalled(parent)) return;
            ticksUntilCheck -= delta;
            if (ticksUntilCheck > 0) return;
            ticksUntilCheck = Props.intervalTicks;
            if (Rand.Value >= Props.chance || Props.mentalState == null) return;
            Pawn.mindState?.mentalStateHandler?.TryStartMentalState(Props.mentalState);
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref ticksUntilCheck, "ticksUntilUnrestrictedBreakCheck", Props.intervalTicks);
        }
    }
}
