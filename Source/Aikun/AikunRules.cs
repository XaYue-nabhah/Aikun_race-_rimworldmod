using Verse;

namespace Aikun
{
    /// <summary>Look up the default Lizhi ruleset by its DefName.</summary>
    public static class AikunRules
    {
        public static LizhiDef Default => DefDatabase<LizhiDef>.GetNamedSilentFail("Aikun_Lizhi");
    }
}
