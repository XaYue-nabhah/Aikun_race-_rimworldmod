using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Aikun
{
    [HarmonyPatch(typeof(MentalStateHandler), nameof(MentalStateHandler.TryStartMentalState))]
    internal static class Patch_MentalStateHandler_TryStartMentalState
    {
        // Only the implant's own call may override the ordinary blockNormalThoughts filter.
        [System.ThreadStatic] private static Pawn implantPawn;
        [System.ThreadStatic] private static MentalStateDef implantState;
        [System.ThreadStatic] private static bool implantAllowsInterception;

        internal static bool TryStartImplantState(Pawn pawn, MentalStateDef state, bool allowInterception)
        {
            var handler = pawn?.mindState?.mentalStateHandler;
            if (handler == null || state == null || pawn.InMentalState) return false;

            var previousPawn = implantPawn;
            var previousState = implantState;
            bool previousPolicy = implantAllowsInterception;
            implantPawn = pawn;
            implantState = state;
            implantAllowsInterception = allowInterception;
            try { return handler.TryStartMentalState(state); }
            finally
            {
                implantPawn = previousPawn;
                implantState = previousState;
                implantAllowsInterception = previousPolicy;
            }
        }

        private static bool Prefix(Pawn ___pawn, MentalStateDef stateDef, bool forced, bool forceWake,
            bool transitionSilently, ref bool __result)
        {
            if (___pawn == null || ___pawn.def != AikunDefOf.Aikun_Race || forced || forceWake || transitionSilently
                || !AikunSettings.Current.mentalStateInterception || !AikunUtility.IsAdult(___pawn)
                || stateDef == null || ___pawn.InMentalState || !___pawn.Awake()
                || ___pawn.mindState.mentalStateHandler.CurStateDef == stateDef
                || ___pawn.Faction == Faction.OfPlayer && TutorSystem.TutorialMode)
                return true;

            bool fromImplant = ___pawn == implantPawn && stateDef == implantState;
            if ((fromImplant ? !implantAllowsInterception : stateDef.blockNormalThoughts)
                || ___pawn.Dead || ___pawn.Downed
                || ___pawn.mindState.mentalStateHandler.MentalBreaksBlocked()
                || (___pawn.IsMutant && ___pawn.mutant.Def.preventsMentalBreaks))
                return true;

            CompAikunCore core = AikunUtility.Core(___pawn);
            if (core == null || !LizhiService.CanAfford(core, core.Ruleset.mentalStateInterceptionCost)
                || !stateDef.Worker.StateCanOccur(___pawn))
                return true;
            if (!LizhiService.TrySpend(core, core.Ruleset.mentalStateInterceptionCost))
                return true;

            Messages.Message("Aikun_MentalStateIntercepted".Translate(___pawn.LabelShort), ___pawn, MessageTypeDefOf.PositiveEvent);
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(InspirationHandler), nameof(InspirationHandler.TryStartInspiration))]
    internal static class Patch_InspirationHandler_TryStartInspiration
    {
        private static void Postfix(InspirationHandler __instance, bool __result)
        {
            if (!__result || __instance.CurState == null || !AikunUtility.IsAikunAdult(__instance.pawn))
                return;

            CompAikunCore core = AikunUtility.Core(__instance.pawn);
            if (core == null || core.MingLearned)
                return;

            __instance.EndInspiration(__instance.CurState);
            core.LearnMing();
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
    internal static class Patch_Pawn_PostApplyDamage
    {
        private static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
        {
            if (!AikunSettings.Current.psychicDamageHook || totalDamageDealt <= 0f
                || !(dinfo.Instigator is Pawn attacker) || !AikunUtility.IsAikunAdult(attacker))
                return;

            CompAikunCore core = AikunUtility.Core(attacker);
            if (core == null || !core.ShuActive || dinfo.Def == core.Ruleset.psychicBurstDamageDef)
                return;

            PsychicDamage.TryApply(attacker, __instance, core, totalDamageDealt * core.ShuPsychicFraction);
        }
    }
}
