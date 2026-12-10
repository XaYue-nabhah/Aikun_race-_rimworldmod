using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>Legacy stat part; current StatDefs use the uncached StatWorker_NeuralLoad.</summary>
    public sealed class StatPart_NeuralLoad : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!(req.Thing is Pawn pawn) || !AikunUtility.IsAikun(pawn) || pawn.health == null) return;
            NeuralLoadRulesDef rules = NeuralLoadUtility.Rules;
            if (rules == null) return;
            if (parentStat == rules.loadStat) val = NeuralLoadUtility.Load(pawn);
            else if (parentStat == rules.capacityStat) val = NeuralLoadUtility.Capacity(pawn);
        }

        public override string ExplanationPart(StatRequest req)
        {
            return req.Thing is Pawn pawn && AikunUtility.IsAikun(pawn) && pawn.health != null && NeuralLoadUtility.Rules != null
                ? "Aikun_NeuralLoad".Translate()
                : null;
        }
    }
}
