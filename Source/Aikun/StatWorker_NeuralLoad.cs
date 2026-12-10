using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>Uncached worker for both Aikun neural-load stats; XML configures load or capacity.</summary>
    public sealed class StatWorker_NeuralLoad : StatWorker
    {
        public override string GetExplanationUnfinalized(StatRequest req, ToStringNumberSense numberSense)
        {
            if (!(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn) || pawn.health == null)
                return base.GetExplanationUnfinalized(req, numberSense);
            NeuralLoadRulesDef rules = NeuralLoadUtility.Rules;
            if (rules == null || (stat != rules.loadStat && stat != rules.capacityStat))
                return base.GetExplanationUnfinalized(req, numberSense);
            float val = stat == rules.loadStat ? NeuralLoadUtility.Load(pawn) : NeuralLoadUtility.Capacity(pawn);
            string key = stat == rules.loadStat ? "Aikun_NeuralBrainLoad" : "Aikun_NeuralBrainCapacity";
            return key.Translate() + ": " + ValueToString(val, true) + "\n";
        }

        public override float GetValueUnfinalized(StatRequest req, bool applyPostProcess = true)
        {
            NeuralLoadRulesDef rules = NeuralLoadUtility.Rules;
            if (rules == null || (stat != rules.loadStat && stat != rules.capacityStat))
                return base.GetValueUnfinalized(req, applyPostProcess);
            if (!(req.Thing is Pawn pawn)) return 0f;
            if (!AikunUtility.IsAikun(pawn) || pawn.health == null) return 0f;

            if (stat == rules.loadStat) return NeuralLoadUtility.Load(pawn);
            if (stat == rules.capacityStat) return NeuralLoadUtility.Capacity(pawn);
            return base.GetValueUnfinalized(req, applyPostProcess);
        }

    }
}
