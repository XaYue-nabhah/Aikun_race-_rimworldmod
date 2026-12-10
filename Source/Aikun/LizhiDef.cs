using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Aikun
{
    /// <summary>
    /// XML-configurable behavior and balance values for one Lizhi resource pool.
    /// Reference it from CompProperties_AikunCore to bind a race to this ruleset.
    /// </summary>
    public sealed class LizhiDef : Def
    {
        public float maxPoints = 100f;
        public float initialPoints = 50f;
        public float mentalStateInterceptionCost = 50f;
        public float moodThresholdForRecovery = 0.60f;
        public float recoveryPerSecond = 1f;
        public int recoveryIntervalTicks = 150;
        public bool pauseRecoveryDuringMentalState = true;
        public bool mingRequiresDraftedPawn = true;

        public int masteryTicksMax = 9_000_000;
        public float mingCostPerSecondAtZeroMastery = 10f;
        public float mingCostPerSecondAtFullMastery = 1f;
        public float mingDamageReductionAtZeroMastery = 0.01f;
        public float mingDamageReductionAtFullMastery = 0.25f;
        public float mingArmorBonusAtZeroMastery = 0.10f;
        public float mingArmorBonusAtFullMastery = 0.50f;

        public float shuPsychicCost = 15f;
        public float shuPsychicFractionAtZeroMastery = 0.10f;
        public float shuPsychicFractionAtFullMastery = 0.30f;
        public float shuInitialDailyLearningChance = 0.01f;
        public int shuFlatChanceDays = 50;
        public float shuChanceIncreasePerDay = 0.01f;
        public int shuLearningCheckIntervalTicks = 1000;
        public float shuMeleeDamageFactorAtZeroMastery = 1.10f;
        public float shuMeleeDamageFactorAtFullMastery = 1.20f;
        public float shuMeleeCooldownFactorAtZeroMastery = 0.90f;
        public float shuMeleeCooldownFactorAtFullMastery = 0.80f;
        public float shuShootingAccuracyAtZeroMastery = 1.10f;
        public float shuShootingAccuracyAtFullMastery = 1.20f;
        public float shuAimingDelayFactorAtZeroMastery = 0.90f;
        public float shuAimingDelayFactorAtFullMastery = 0.70f;
        public float shuRangedCooldownFactorAtZeroMastery = 0.90f;
        public float shuRangedCooldownFactorAtFullMastery = 0.70f;

        public float psychicBaseCapacity = 100f;
        public float psychicCapacityMin = 10f;
        public float psychicCapacityMax = 300f;
        public float psychicBurstHealthFraction = 0.50f;
        public int psychicImmunityTicks = 1200;
        public HediffDef psychicBuildupHediff;
        public HediffDef psychicImmunityHediff;
        public DamageDef psychicBurstDamageDef;

        public float EffectiveMoodThreshold => Mathf.Clamp01(moodThresholdForRecovery + AikunSettings.Current.moodThresholdOffset);
        public float EffectiveRecoveryPerSecond => Mathf.Max(0f, recoveryPerSecond + AikunSettings.Current.recoveryPerSecondOffset);
        public float EffectiveCostMultiplier => Mathf.Max(0f, 1f + AikunSettings.Current.costMultiplierOffset);
        public bool HasPsychicDamageDefs => psychicBuildupHediff != null && psychicImmunityHediff != null && psychicBurstDamageDef != null;

        public float Mastery01(int practiceTicks) => Mathf.Clamp01((float)practiceTicks / Mathf.Max(1, masteryTicksMax));

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
                yield return error;
            if (label.NullOrEmpty())
                yield return defName + " must define a label for the Lizhi resource.";
            if (maxPoints <= 0f)
                yield return defName + " must have maxPoints greater than zero.";
            if (initialPoints < 0f || initialPoints > maxPoints)
                yield return defName + " initialPoints must be between zero and maxPoints.";
            if (recoveryIntervalTicks <= 0)
                yield return defName + " recoveryIntervalTicks must be greater than zero.";
            if (masteryTicksMax <= 0)
                yield return defName + " masteryTicksMax must be greater than zero.";
            if (shuLearningCheckIntervalTicks <= 0)
                yield return defName + " shuLearningCheckIntervalTicks must be greater than zero.";
            if (shuInitialDailyLearningChance < 0f || shuInitialDailyLearningChance > 1f)
                yield return defName + " shuInitialDailyLearningChance must be between zero and one.";
            if (HasPsychicDamageDefs && psychicImmunityTicks <= 0)
                yield return defName + " psychicImmunityTicks must be greater than zero.";
            if (psychicCapacityMin <= 0f || psychicCapacityMax < psychicCapacityMin)
                yield return defName + " psychic capacity bounds are invalid.";
            if (recoveryPerSecond < 0f || mentalStateInterceptionCost < 0f || shuPsychicCost < 0f)
                yield return defName + " recovery and Shu cost cannot be negative.";
            if (psychicBurstHealthFraction < 0f || psychicBurstHealthFraction > 1f)
                yield return defName + " psychicBurstHealthFraction must be between zero and one.";
            bool hasAnyPsychicDef = psychicBuildupHediff != null || psychicImmunityHediff != null || psychicBurstDamageDef != null;
            bool hasAllPsychicDefs = psychicBuildupHediff != null && psychicImmunityHediff != null && psychicBurstDamageDef != null;
            if (hasAnyPsychicDef && !hasAllPsychicDefs)
                yield return defName + " must either omit all psychic Def references or provide buildup Hediff, immunity Hediff, and burst Damage Def together.";
        }
    }
}
