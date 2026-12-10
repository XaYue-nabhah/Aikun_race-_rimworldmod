namespace Aikun
{
    public static class LizhiService
    {
        public static bool CanAfford(CompAikunCore core, float baseCost) =>
            core != null && baseCost >= 0f && core.Lizhi >= baseCost * core.Ruleset.EffectiveCostMultiplier;

        public static bool TrySpend(CompAikunCore core, float baseCost)
        {
            if (!CanAfford(core, baseCost))
                return false;
            core.ChangeLizhi(-baseCost * core.Ruleset.EffectiveCostMultiplier);
            return true;
        }
    }
}
