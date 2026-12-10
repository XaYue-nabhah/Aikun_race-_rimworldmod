using UnityEngine;
using Verse;

namespace Aikun
{
    public static class AikunUtility
    {
        public static bool IsAikun(Pawn pawn) => pawn != null && pawn.def == AikunDefOf.Aikun_Race;
        public static bool IsAdult(Pawn pawn) => pawn?.ageTracker != null && pawn.ageTracker.CurLifeStage?.defName == "HumanlikeAdult";
        public static bool IsAikunAdult(Pawn pawn) => IsAikun(pawn) && IsAdult(pawn);
        public static CompAikunCore Core(Pawn pawn) => IsAikun(pawn) ? pawn.TryGetComp<CompAikunCore>() : null;
        public static void DebugLog(string message)
        {
            if (AikunSettings.Current.debugLogging)
                Log.Message("[IkunRace] " + message);
        }
    }
}
