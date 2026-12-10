using RimWorld;
using UnityEngine;
using Verse;

namespace Aikun
{
    public sealed class StatPart_MingPassive : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn))
                return;
            CompAikunCore core = AikunUtility.Core(pawn);
            if (core == null || !core.MingLearned)
                return;
            float reduction = core.MingDamageReduction;
            val *= 1f - reduction;
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn))
                return null;
            CompAikunCore core = AikunUtility.Core(pawn);
            if (core == null || !core.MingLearned)
                return null;
            float reduction = core.MingDamageReduction;
            return parentStat?.defName == "IncomingDamageFactor" ? "Aikun_MingDamageReduction".Translate((reduction * 100f).ToString("0.#")) : null;
        }
    }

    public sealed class StatPart_MingArmor : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn))
                return;
            CompAikunCore core = AikunUtility.Core(pawn);
            if (core == null || !core.MingActive)
                return;
            val += core.MingArmorBonus;
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn))
                return null;
            CompAikunCore core = AikunUtility.Core(pawn);
            if (core == null || !core.MingActive)
                return null;
            float amount = core.MingArmorBonus;
            return "Aikun_MingArmor".Translate((amount * 100f).ToString("0.#"));
        }
    }

    public sealed class StatPart_ShuPassive : StatPart
    {
        private float Factor(CompAikunCore core)
        {
            float mastery = core.ShuProgress;
            switch (parentStat?.defName)
            {
                case "MeleeDamageFactor": return Mathf.Lerp(core.Ruleset.shuMeleeDamageFactorAtZeroMastery, core.Ruleset.shuMeleeDamageFactorAtFullMastery, mastery);
                case "MeleeCooldownFactor": return Mathf.Lerp(core.Ruleset.shuMeleeCooldownFactorAtZeroMastery, core.Ruleset.shuMeleeCooldownFactorAtFullMastery, mastery);
                case "ShootingAccuracyPawn": return Mathf.Lerp(core.Ruleset.shuShootingAccuracyAtZeroMastery, core.Ruleset.shuShootingAccuracyAtFullMastery, mastery);
                case "AimingDelayFactor": return Mathf.Lerp(core.Ruleset.shuAimingDelayFactorAtZeroMastery, core.Ruleset.shuAimingDelayFactorAtFullMastery, mastery);
                case "RangedCooldownFactor": return Mathf.Lerp(core.Ruleset.shuRangedCooldownFactorAtZeroMastery, core.Ruleset.shuRangedCooldownFactorAtFullMastery, mastery);
                default: return 1f;
            }
        }

        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn))
                return;
            CompAikunCore core = AikunUtility.Core(pawn);
            if (core != null && core.ShuLearned)
                val *= Factor(core);
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn))
                return null;
            CompAikunCore core = AikunUtility.Core(pawn);
            if (core == null || !core.ShuLearned)
                return null;
            return "Aikun_ShuFactor".Translate(parentStat?.toStringStyle == ToStringStyle.PercentZero
                ? Factor(core).ToStringPercent("F0") : Factor(core).ToString("0.##"));
        }
    }
}
