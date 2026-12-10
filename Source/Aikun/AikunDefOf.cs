using RimWorld;
using Verse;

namespace Aikun
{
    [DefOf]
    public static class AikunDefOf
    {
        public static ThingDef Aikun_Race;
        public static BodyPartDef Aikun_TailFeathers;
        public static HediffDef Aikun_OmenMing;
        public static HediffDef Aikun_OmenShu;
        
        // 派系
        public static FactionDef Aikun_OrbitalColony;
        public static FactionDef Aikun_GroundStation;
        public static FactionDef Aikun_Wanderers;

        static AikunDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(AikunDefOf));
        }
    }
}
