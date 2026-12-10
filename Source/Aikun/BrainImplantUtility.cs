using System.Collections.Generic;
using Verse;

namespace Aikun
{
    /// <summary>Common effective-install checks for neural implants.</summary>
    public static class BrainImplantUtility
    {
        public static bool IsInstalled(Hediff hediff) => HediffComp_NeuralBrain.IsValidBrainImplant(hediff);

        public static IEnumerable<Hediff> Installed(Pawn pawn)
        {
            if (!AikunUtility.IsAikun(pawn) || pawn.health?.hediffSet == null) yield break;
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
                if (IsInstalled(hediff) && NeuralLoadUtility.IsNeuralImplant(hediff.def)
                    && hediff.def.GetModExtension<NeuralImplantExtension>()?.HasValidValues == true)
                    yield return hediff;
        }
    }
}
