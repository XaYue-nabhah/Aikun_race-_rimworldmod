using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Aikun
{
    [HarmonyPatch(typeof(FactionGenerator), nameof(FactionGenerator.NewGeneratedFaction), typeof(PlanetLayer), typeof(FactionGeneratorParms))]
    internal static class AikunInitialSettlement
    {
        // In 1.7 this overload reads Hidden once, at the initial settlement branch.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getter = AccessTools.PropertyGetter(typeof(Faction), nameof(Faction.Hidden));
            int matches = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(getter))
                {
                    matches++;
                    yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
                    yield return CodeInstruction.Call(typeof(AikunInitialSettlement), nameof(SkipSettlement));
                }
                else yield return instruction;
            }
            if (matches != 1) throw new InvalidOperationException("Expected one initial settlement visibility check in FactionGenerator.NewGeneratedFaction");
        }

        private static bool SkipSettlement(Faction faction, PlanetLayer layer) => faction.Hidden ||
            (layer.IsRootSurface && faction.def == AikunDefOf.Aikun_OrbitalColony);
    }

    internal static class AikunChildren
    {
        public static string KindFor(Faction faction)
        {
            if (faction?.def == null) return null;
            if (faction.def == AikunDefOf.Aikun_OrbitalColony) return "Aikun_OrbitalChild";
            if (faction.def == AikunDefOf.Aikun_GroundStation) return "Aikun_StationChild";
            if (faction.def == AikunDefOf.Aikun_Wanderers) return "Aikun_WandererChild";
            return null;
        }

        public static bool IsCivilianGroup(PawnGroupMakerParms parms) => ModsConfig.BiotechActive && Find.Storyteller.difficulty.ChildrenAllowed && parms?.faction != null &&
            (parms.groupKind == PawnGroupKindDefOf.Peaceful || parms.groupKind == PawnGroupKindDefOf.Settlement) &&
            parms.raidStrategy == null && parms.raidAgeRestriction == null && !parms.faction.HostileTo(Faction.OfPlayer);
    }

    [HarmonyPatch(typeof(PawnGroupMakerUtility), "CanUseOption")]
    internal static class AikunCivilianChildOption
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getter = AccessTools.PropertyGetter(typeof(Difficulty), nameof(Difficulty.ChildRaidersAllowed));
            int matches = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(getter))
                {
                    matches++;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldarg_0); // PawnGenOption o
                    yield return new CodeInstruction(OpCodes.Ldarg_2); // PawnGroupMakerParms groupParms
                    yield return CodeInstruction.Call(typeof(AikunCivilianChildOption), nameof(AllowChildOption));
                }
                else yield return instruction;
            }
            if (matches != 1) throw new InvalidOperationException("Expected one child difficulty check in PawnGroupMakerUtility.CanUseOption");
        }

        private static bool AllowChildOption(bool vanilla, PawnGenOption option, PawnGroupMakerParms parms) => vanilla ||
            (option.kind.pawnGroupDevelopmentStage == DevelopmentalStage.Child && AikunChildren.IsCivilianGroup(parms) &&
             option.kind.defName == AikunChildren.KindFor(parms.faction));
    }

    [HarmonyPatch(typeof(PawnGenerator), nameof(PawnGenerator.GeneratePawn), typeof(PawnGenerationRequest))]
    internal static class AikunCivilianChildRequest
    {
        // Group generation sets the stage, but RandomPawnKind/direct spawning may leave the default Adult.
        // These three dedicated civilian kinds can never satisfy an adult generation request.
        private static void Prefix(ref PawnGenerationRequest request)
        {
            if (!ModsConfig.BiotechActive || request.KindDef?.pawnGroupDevelopmentStage != DevelopmentalStage.Child) return;
            switch (request.KindDef.defName)
            {
                case "Aikun_OrbitalChild": case "Aikun_StationChild": case "Aikun_WandererChild":
                    request.AllowedDevelopmentalStages = DevelopmentalStage.Child;
                    request.MustBeCapableOfViolence = false;
                    request.DontGiveWeapon = true;
                    break;
            }
        }
    }

    [HarmonyPatch(typeof(PawnGenerator), "IsValidCandidateToRedress")]
    internal static class AikunRosterRedress
    {
        // HAR intentionally keeps humanlike pawns' existing kind on redress. Let vanilla reuse
        // same-kind world pawns, not a soldier/colonist with the wrong identity and backstory.
        private static bool Prefix(Pawn pawn, PawnGenerationRequest request, ref bool __result)
        {
            var kind = request.KindDef;
            if (kind == null || pawn.kindDef == kind || kind.race != AikunDefOf.Aikun_Race ||
                kind.defaultFactionDef == null || (kind.defaultFactionDef != AikunDefOf.Aikun_OrbitalColony &&
                kind.defaultFactionDef != AikunDefOf.Aikun_GroundStation && kind.defaultFactionDef != AikunDefOf.Aikun_Wanderers)) return true;
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(PawnGroupKindWorker_Trader), "GeneratePawns", typeof(PawnGroupMakerParms), typeof(PawnGroupMaker), typeof(List<Pawn>), typeof(bool))]
    internal static class AikunCaravanChild
    {
        private const float AccompanyChance = 0.25f;

        private static void Postfix(PawnGroupMakerParms parms, List<Pawn> outPawns)
        {
            if (!ModsConfig.BiotechActive || !Find.Storyteller.difficulty.ChildrenAllowed || parms?.faction?.def != AikunDefOf.Aikun_OrbitalColony ||
                parms.groupKind != PawnGroupKindDefOf.Trader || outPawns.Count == 0 ||
                outPawns[0].Faction != parms.faction || outPawns[0].TraderKind == null || parms.faction.HostileTo(Faction.OfPlayer)) return;
            var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(AikunChildren.KindFor(parms.faction));
            if (kind == null || outPawns.Exists(p => p.kindDef == kind) || !Rand.Chance(AccompanyChance)) return;
            outPawns.Add(PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, parms.faction, tile: parms.tile,
                forceGenerateNewPawn: true, fixedIdeo: parms.ideo, inhabitant: parms.inhabitants,
                developmentalStages: DevelopmentalStage.Child, dontGiveWeapon: true)));
        }
    }
}
