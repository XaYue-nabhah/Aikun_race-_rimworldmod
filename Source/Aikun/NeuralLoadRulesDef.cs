using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Aikun
{
    public sealed class NeuralLoadRulesDef : Def
    {
        public StatDef loadStat;
        public StatDef capacityStat;
        public float baseCapacity;
        public int overloadCheckIntervalTicks = 60000;
        public int overloadDurationTicks = 30000;
        public List<NeuralLoadOverloadEffect> overloadEffects = new List<NeuralLoadOverloadEffect>();
        private bool validationComplete;
        private bool usable;

        public bool IsUsable => validationComplete && usable;

        public override void ResolveReferences()
        {
            base.ResolveReferences();
            usable = ValidateOnce();
            validationComplete = true;
        }

        private bool ValidateOnce()
        {
            if (loadStat == null || capacityStat == null || loadStat == capacityStat ||
                loadStat.workerClass != typeof(StatWorker_NeuralLoad) || capacityStat.workerClass != typeof(StatWorker_NeuralLoad) ||
                overloadCheckIntervalTicks <= 0 || overloadDurationTicks <= 0 || baseCapacity < 0f || !Finite(baseCapacity) ||
                overloadEffects == null || overloadEffects.Count == 0) return false;
            var seen = new HashSet<HediffDef>();
            foreach (NeuralLoadOverloadEffect effect in overloadEffects)
                if (effect?.hediff == null || !Finite(effect.weight) || effect.weight <= 0f || !seen.Add(effect.hediff)
                    || effect.hediff.CompProps<HediffCompProperties_Disappears>() == null) return false;
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (!IsUsable) yield return "NeuralLoadRulesDef has invalid or incomplete settings; neural-load scheduling is disabled.";
        }
    }

    public sealed class NeuralLoadOverloadEffect
    {
        public HediffDef hediff;
        public float weight = 1f;
    }
}
