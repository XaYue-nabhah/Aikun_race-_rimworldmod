namespace Aikun
{
    public static class LizhiService
    {
        public static bool CanAfford(CompAikunCore core, float baseCost) =>
            core != null && baseCost >= 0f && core.Lizhi >= Cost(core, baseCost);

        private static float Cost(CompAikunCore core, float baseCost) => baseCost * core.Ruleset.EffectiveCostMultiplier * NeuralLoadUtility.LizhiCostFactor(core.parent as Verse.Pawn);

        public static bool TrySpend(CompAikunCore core, float baseCost)
        {
            if (!CanAfford(core, baseCost))
                return false;
            core.ChangeLizhi(-Cost(core, baseCost));
            return true;
        }
    }
}
