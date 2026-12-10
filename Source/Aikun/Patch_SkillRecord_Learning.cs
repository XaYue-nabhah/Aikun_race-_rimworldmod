using HarmonyLib;
using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>
    /// GlobalLearningFactor is applied only when SkillRecord.Learn is not direct.
    /// Some vanilla and modded callers grant XP with direct:true, so explicitly
    /// suppress positive direct XP while cognitive-collapse overload is present.
    /// Negative direct XP is deliberately left unchanged.
    /// </summary>
    [HarmonyPatch(typeof(SkillRecord), nameof(SkillRecord.Learn), typeof(float), typeof(bool), typeof(bool))]
    internal static class Patch_SkillRecord_Learn_CognitionCollapse
    {
        private static void Prefix(SkillRecord __instance, ref float xp, bool direct)
        {
            if (xp <= 0f || !direct || __instance?.Pawn?.health?.hediffSet == null)
                return;

            HediffDef collapse = DefDatabase<HediffDef>.GetNamedSilentFail("Aikun_NeuralCognitionCollapse");
            if (collapse != null && __instance.Pawn.health.hediffSet.HasHediff(collapse))
                xp = 0f;
        }
    }
}
