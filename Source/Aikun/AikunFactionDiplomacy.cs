using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Aikun
{
    internal static class AikunFactionDiplomacy
    {
        [ThreadStatic] private static bool copying;

        internal static bool Member(Faction faction) => faction?.def != null && !faction.temporary && !faction.defeated &&
            (faction.def == AikunDefOf.Aikun_OrbitalColony || faction.def == AikunDefOf.Aikun_GroundStation);

        internal static Faction FirstStation()
        {
            Faction first = null;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
                if (Member(f) && f.def == AikunDefOf.Aikun_GroundStation && (first == null || f.loadID < first.loadID)) first = f;
            return first;
        }

        internal static void Sync(Faction source, Faction player)
        {
            if (copying || !Member(source) || player == null || !player.IsPlayer) return;
            var relation = source.RelationWith(player, allowNull: true);
            if (relation == null) return;
            copying = true;
            try
            {
                foreach (var peer in Find.FactionManager.AllFactionsListForReading)
                {
                    if (peer == source || !Member(peer)) continue;
                    var forward = peer.RelationWith(player, allowNull: true);
                    var reverse = player.RelationWith(peer, allowNull: true);
                    if (forward == null || reverse == null) continue;
                    var oldForward = forward.kind;
                    var oldReverse = reverse.kind;
                    forward.baseGoodwill = reverse.baseGoodwill = relation.baseGoodwill;
                    forward.kind = reverse.kind = relation.kind;
                    if (oldForward != forward.kind)
                        peer.Notify_RelationKindChanged(player, oldForward, false, null, GlobalTargetInfo.Invalid, out _);
                    if (oldReverse != reverse.kind)
                        player.Notify_RelationKindChanged(peer, oldReverse, false, null, GlobalTargetInfo.Invalid, out _);
                }
            }
            finally { copying = false; }
        }

        internal static void AfterChange(Faction a, Faction b)
        {
            if (a == null || b == null || Current.ProgramState != ProgramState.Playing) return;
            if (a.IsPlayer) Sync(b, a);
            else if (b.IsPlayer) Sync(a, b);
        }
    }

    [HarmonyPatch]
    internal static class AikunPlayerRelationChanged
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Faction), nameof(Faction.TryAffectGoodwillWith));
            yield return AccessTools.Method(typeof(Faction), nameof(Faction.Notify_GoodwillSituationsChanged));
            yield return AccessTools.Method(typeof(Faction), nameof(Faction.SetRelationDirect));
            yield return AccessTools.Method(typeof(Faction), nameof(Faction.ChangeGoodwill_Debug));
        }

        private static void Postfix(Faction __instance, Faction other) => AikunFactionDiplomacy.AfterChange(__instance, other);
    }

    [HarmonyPatch(typeof(Faction), nameof(Faction.SetRelation))]
    internal static class AikunSetPlayerRelation
    {
        private static void Postfix(Faction __instance, FactionRelation relation)
        {
            // SetRelation copies the kind, but initializes the reverse baseGoodwill to its default.
            if (relation?.other == null || !(relation.other.IsPlayer && AikunFactionDiplomacy.Member(__instance) ||
                __instance.IsPlayer && AikunFactionDiplomacy.Member(relation.other))) return;
            var reverse = relation.other.RelationWith(__instance, allowNull: true);
            if (reverse != null) reverse.baseGoodwill = relation.baseGoodwill;
            AikunFactionDiplomacy.AfterChange(__instance, relation.other);
        }
    }

    [HarmonyPatch(typeof(GoodwillSituationManager), nameof(GoodwillSituationManager.GetMaxGoodwill))]
    internal static class AikunSharedGoodwillCap
    {
        private static void Postfix(Faction other, ref int __result,
            Dictionary<Faction, List<GoodwillSituationManager.CachedSituation>> ___cachedData)
        {
            if (!AikunFactionDiplomacy.Member(other)) return;
            // Read existing vanilla caches. Calling GetSituations on a peer during its initial recache can trigger another relation check.
            foreach (var pair in ___cachedData)
            {
                if (pair.Key == other || !AikunFactionDiplomacy.Member(pair.Key)) continue;
                foreach (var situation in pair.Value) __result = Math.Min(__result, situation.maxGoodwill);
            }
        }
    }

    [HarmonyPatch(typeof(Faction), "CheckReachNaturalGoodwill")]
    internal static class AikunSharedGoodwillRecovery
    {
        private static bool Prefix(Faction __instance)
        {
            if (!AikunFactionDiplomacy.Member(__instance)) return true;
            var primary = AikunFactionDiplomacy.FirstStation();
            return primary == null || primary == __instance;
        }
    }
}
