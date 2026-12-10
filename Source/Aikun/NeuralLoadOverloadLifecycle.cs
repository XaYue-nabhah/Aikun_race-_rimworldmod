using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>Schedules overload checks and owns the non-stacking lifecycle for its temporary penalties.</summary>
    internal static class NeuralLoadOverloadLifecycle
    {
        internal static void Tick(Pawn pawn, ref int elapsedTicks, int delta)
        {
            if (delta <= 0 || pawn == null || pawn.Suspended || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.health == null)
                return;

            NeuralLoadRulesDef rules = NeuralLoadUtility.Rules;
            if (rules == null)
            {
                elapsedTicks = 0;
                return;
            }

            // A safe interval breaks the continuous-overload streak; active penalties expire naturally.
            if (pawn.GetStatValue(rules.loadStat) <= pawn.GetStatValue(rules.capacityStat))
            {
                elapsedTicks = 0;
                return;
            }

            int threshold = rules.overloadCheckIntervalTicks;
            int remaining = threshold - elapsedTicks;
            if (delta < remaining)
            {
                elapsedTicks += delta;
                return;
            }
            delta -= remaining;
            elapsedTicks = delta % threshold;
            int elapsedPeriods = 1 + delta / threshold;

            // Keep only one live penalty; an existing timer expires by its own HediffComp.
            if (HasPenalty(pawn, rules))
                return;

            // A long tick delta still yields one roll per elapsed period until a single effect is applied.
            for (int i = 0; i < elapsedPeriods; i++)
            {
                NeuralLoadOverloadEffect selected = SelectWeighted(rules.overloadEffects);
                if (selected?.hediff == null) return;
                Hediff penalty = HediffMaker.MakeHediff(selected.hediff, pawn);
                HediffComp_Disappears disappears = penalty.TryGetComp<HediffComp_Disappears>();
                if (disappears == null) continue;
                pawn.health.AddHediff(penalty);
                disappears.SetDuration(rules.overloadDurationTicks);
                return;
            }
        }

        private static bool HasPenalty(Pawn pawn, NeuralLoadRulesDef rules)
        {
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
                if (IsConfiguredPenalty(hediffs[i], rules)) return true;
            return false;
        }

        private static bool IsConfiguredPenalty(Hediff hediff, NeuralLoadRulesDef rules)
        {
            if (hediff == null) return false;
            for (int i = 0; i < rules.overloadEffects.Count; i++)
                if (rules.overloadEffects[i] != null && hediff.def == rules.overloadEffects[i].hediff) return true;
            return false;
        }

        private static NeuralLoadOverloadEffect SelectWeighted(List<NeuralLoadOverloadEffect> effects)
        {
            if (effects == null || effects.Count == 0) return null;
            float total = 0f;
            for (int i = 0; i < effects.Count; i++)
                if (effects[i] != null && effects[i].hediff != null && effects[i].weight > 0f) total += effects[i].weight;
            if (total <= 0f) return null;
            float choice = Rand.Value * total;
            for (int i = 0; i < effects.Count; i++)
            {
                NeuralLoadOverloadEffect effect = effects[i];
                if (effect == null || effect.hediff == null || effect.weight <= 0f) continue;
                choice -= effect.weight;
                if (choice < 0f) return effect;
            }
            return effects[effects.Count - 1];
        }
    }
}
