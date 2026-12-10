using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>Blocks normal surgery paths from invalidating active topology prerequisites.</summary>
    internal static class NeuralTopologyRemovalGuard
    {
        private static bool IsProtectedPawn(Pawn pawn) => AikunUtility.IsAikun(pawn) && pawn.health?.hediffSet != null;
        private static NeuralImplantExtension Extension(Hediff h) => h?.def?.GetModExtension<NeuralImplantExtension>();
        private static bool IsNeuralDef(HediffDef def) => NeuralLoadUtility.IsNeuralImplant(def);
        private static bool IsValidImplant(Hediff h) => Extension(h)?.HasValidValues == true && h.Part != null
            && h.pawn?.health?.hediffSet != null && !h.pawn.health.hediffSet.PartIsMissing(h.Part);


        internal static bool HasTopologyDependents(Pawn pawn, Hediff topology)
        {
            NeuralImplantExtension ext = Extension(topology);
            return IsProtectedPawn(pawn) && ext?.isTopologyUnit == true && IsValidImplant(topology)
                && pawn.health.hediffSet.hediffs.Any(h => h != topology && IsValidImplant(h) && Extension(h).requiresTopology);
        }

        internal static bool CanRemove(Pawn pawn, Hediff target)
        {
            if (!IsProtectedPawn(pawn) || !IsValidImplant(target)) return true;
            // Vanilla Recipe_RemoveImplant removes the first matching HediffDef globally.
            // If any same-Def instance is a topology unit with dependents, never dispatch that ambiguous recipe.
            if (IsNeuralDef(target.def))
                return !pawn.health.hediffSet.hediffs.Any(h => h.def == target.def && HasTopologyDependents(pawn, h));
            return !HasTopologyDependents(pawn, target);
        }

        internal static bool CanRestorePart(Pawn pawn, BodyPartRecord part)
        {
            if (!IsProtectedPawn(pawn) || part == null) return true;
            return !pawn.health.hediffSet.hediffs.Any(h => IsValidImplant(h) && IsDescendantOrSelf(h.Part, part)
                && IsNeuralDef(h.def) && HasTopologyDependents(pawn, h));
        }

        private static bool IsDescendantOrSelf(BodyPartRecord part, BodyPartRecord ancestor)
        {
            for (BodyPartRecord current = part; current != null; current = current.parent)
                if (current == ancestor) return true;
            return false;
        }

        internal static void NotifyBlocked(Pawn pawn)
        {
            if (pawn != null) Messages.Message("Aikun_TopologyDependentsRemain".Translate(), pawn, MessageTypeDefOf.RejectInput, false);
        }
    }

    [HarmonyPatch(typeof(Recipe_RemoveImplant), nameof(Recipe_RemoveImplant.GetPartsToApplyOn))]
    internal static class Patch_RemoveImplant_GetPartsToApplyOn
    {
        private static IEnumerable<BodyPartRecord> Postfix(IEnumerable<BodyPartRecord> __result, Pawn pawn, RecipeDef recipe)
        {
            foreach (BodyPartRecord part in __result)
            {
                Hediff target = pawn?.health?.hediffSet?.hediffs.FirstOrDefault(h => h.def == recipe.removesHediff && h.Part == part && h.Visible);
                if (NeuralTopologyRemovalGuard.CanRemove(pawn, target)) yield return part;
            }
        }
    }

    [HarmonyPatch(typeof(Recipe_RemoveImplant), nameof(Recipe_RemoveImplant.ApplyOnPawn))]
    internal static class Patch_RemoveImplant_ApplyOnPawn
    {
        private static bool Prefix(Recipe_RemoveImplant __instance, Pawn pawn, BodyPartRecord part)
        {
            Hediff target = pawn?.health?.hediffSet?.hediffs.FirstOrDefault(h => h.def == __instance.recipe.removesHediff && h.Part == part && h.Visible);
            if (NeuralTopologyRemovalGuard.CanRemove(pawn, target)) return true;
            NeuralTopologyRemovalGuard.NotifyBlocked(pawn);
            return false;
        }
    }

    [HarmonyPatch(typeof(Recipe_RemoveHediff), nameof(Recipe_RemoveHediff.GetPartsToApplyOn))]
    internal static class Patch_RemoveHediff_GetPartsToApplyOn
    {
        private static IEnumerable<BodyPartRecord> Postfix(IEnumerable<BodyPartRecord> __result, Pawn pawn, RecipeDef recipe)
        {
            foreach (BodyPartRecord part in __result)
            {
                Hediff target = pawn?.health?.hediffSet?.hediffs.FirstOrDefault(h => h.def == recipe.removesHediff && h.Part == part && h.Visible);
                if (NeuralTopologyRemovalGuard.CanRemove(pawn, target)) yield return part;
            }
        }
    }

    [HarmonyPatch(typeof(Recipe_RemoveHediff), nameof(Recipe_RemoveHediff.ApplyOnPawn))]
    internal static class Patch_RemoveHediff_ApplyOnPawn
    {
        private static bool Prefix(Recipe_RemoveHediff __instance, Pawn pawn, BodyPartRecord part)
        {
            if (pawn?.health?.hediffSet == null) return true;
            List<Hediff> targets = pawn.health.hediffSet.hediffs.Where(h => h.def == __instance.recipe.removesHediff && h.Visible
                && (!__instance.recipe.targetsBodyPart || h.Part == part)).ToList();
            foreach (Hediff target in targets)
                if (!NeuralTopologyRemovalGuard.CanRemove(pawn, target))
                {
                    NeuralTopologyRemovalGuard.NotifyBlocked(pawn);
                    return false;
                }
            return true;
        }
    }

    [HarmonyPatch(typeof(Recipe_RemoveBodyPart), nameof(Recipe_RemoveBodyPart.GetPartsToApplyOn))]
    internal static class Patch_RemoveBodyPart_GetPartsToApplyOn
    {
        private static IEnumerable<BodyPartRecord> Postfix(IEnumerable<BodyPartRecord> __result, Pawn pawn)
        {
            // External loss of a brain is explicitly allowed; existing implants remain as Hediffs.
            foreach (BodyPartRecord part in __result) yield return part;
        }
    }

    [HarmonyPatch(typeof(Recipe_RemoveBodyPart), nameof(Recipe_RemoveBodyPart.ApplyOnPawn))]
    internal static class Patch_RemoveBodyPart_ApplyOnPawn
    {
        private static bool Prefix(Pawn pawn, BodyPartRecord part) => true;
    }

    // Body-part replacement restores the selected body tree directly, bypassing RemoveHediff.
    [HarmonyPatch(typeof(Recipe_InstallArtificialBodyPart), nameof(Recipe_InstallArtificialBodyPart.ApplyOnPawn))]
    internal static class Patch_RestorePart_ArtificialImplant
    {
        private static bool Prefix(Pawn pawn, BodyPartRecord part)
        {
            if (NeuralTopologyRemovalGuard.CanRestorePart(pawn, part)) return true;
            NeuralTopologyRemovalGuard.NotifyBlocked(pawn);
            return false;
        }
    }

    [HarmonyPatch(typeof(Recipe_InstallNaturalBodyPart), nameof(Recipe_InstallNaturalBodyPart.ApplyOnPawn))]
    internal static class Patch_RestorePart_NaturalImplant
    {
        private static bool Prefix(Pawn pawn, BodyPartRecord part)
        {
            if (NeuralTopologyRemovalGuard.CanRestorePart(pawn, part)) return true;
            NeuralTopologyRemovalGuard.NotifyBlocked(pawn);
            return false;
        }
    }

}
