using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Aikun
{
    public static class PsychicDamage
    {
        private const float MinimumAmount = 0.0001f;

        public static bool TryApply(Pawn attacker, Pawn target, CompAikunCore core, float amount)
        {
            if (attacker == null || target == null || attacker == target || core == null || core.parent != attacker
                || attacker.Dead || target.Dead || amount <= MinimumAmount
                || !attacker.Spawned || !target.Spawned || target.health?.hediffSet == null)
                return false;

            float sensitivity = target.GetStatValue(StatDefOf.PsychicSensitivity);
            if (sensitivity <= float.Epsilon || float.IsNaN(sensitivity) || float.IsInfinity(sensitivity))
                return false;

            LizhiDef ruleset = core.Ruleset;
            if (ruleset == null || !ruleset.HasPsychicDamageDefs || ruleset.psychicImmunityTicks <= 0) return false;
            if (ruleset.psychicImmunityHediff != null && target.health.hediffSet.HasHediff(ruleset.psychicImmunityHediff))
            {
                Messages.Message("Aikun_PsychicImmune".Translate(), target, MessageTypeDefOf.NeutralEvent);
                return false;
            }

            HediffDef buildupDef = ruleset.psychicBuildupHediff;
            if (buildupDef == null || ruleset.psychicBurstDamageDef == null || ruleset.psychicImmunityHediff == null || ruleset.psychicImmunityTicks <= 0)
                return false;

            float capacity = Mathf.Clamp(ruleset.psychicBaseCapacity / sensitivity,
                ruleset.psychicCapacityMin, ruleset.psychicCapacityMax);
            float scaledAmount = amount * sensitivity;
            if (scaledAmount <= MinimumAmount || float.IsNaN(scaledAmount) || float.IsInfinity(scaledAmount))
                return false;

            Hediff buildup = target.health.hediffSet.GetFirstHediffOfDef(buildupDef);
            float newSeverity = (buildup?.Severity ?? 0f) + scaledAmount;
            if (newSeverity < capacity)
            {
                if (!LizhiService.TrySpend(core, ruleset.shuPsychicCost))
                {
                    core.StopShu();
                    return false;
                }

                if (buildup == null)
                {
                    buildup = HediffMaker.MakeHediff(buildupDef, target);
                    target.health.AddHediff(buildup);
                }
                buildup.Severity = Mathf.Clamp(newSeverity, 0f, capacity);
                AikunUtility.DebugLog("Aikun_PsychicCharge".Translate(newSeverity.ToString("0.##"), capacity.ToString("0.##")));
                return true;
            }

            List<BodyPartRecord> outerParts = target.health.hediffSet.GetNotMissingParts()
                .Where(part => part.depth == BodyPartDepth.Outside && !part.IsCorePart
                    && target.health.hediffSet.GetPartHealth(part) > 0f)
                .ToList();
            if (outerParts.Count == 0)
                return false;
            if (!LizhiService.TrySpend(core, ruleset.shuPsychicCost))
            {
                core.StopShu();
                return false;
            }

            if (buildup != null)
                target.health.RemoveHediff(buildup);

            Hediff cooldown = HediffMaker.MakeHediff(ruleset.psychicImmunityHediff, target);
            target.health.AddHediff(cooldown);
            cooldown.TryGetComp<HediffComp_Disappears>()?.SetDuration(ruleset.psychicImmunityTicks);
            Messages.Message("Aikun_PsychicDamageBurst".Translate(target.LabelShort), target,
                MessageTypeDefOf.NegativeEvent);
            ApplyBurst(attacker, target, outerParts, ruleset);
            return true;
        }

        private static void ApplyBurst(Pawn attacker, Pawn target, List<BodyPartRecord> outerParts, LizhiDef ruleset)
        {
            float damagePerPart = target.health.LethalDamageThreshold
                * ruleset.psychicBurstHealthFraction / outerParts.Count;
            if (damagePerPart <= 0f)
                return;

            foreach (BodyPartRecord part in outerParts)
            {
                DamageInfo damage = new DamageInfo(ruleset.psychicBurstDamageDef,
                    damagePerPart, instigator: attacker, hitPart: part, intendedTarget: target,
                    preventCascade: true);
                damage.SetIgnoreArmor(true);
                damage.SetAllowDamagePropagation(false);
                target.TakeDamage(damage);
                if (target.Dead)
                    break;
            }
        }
    }
}
