using RimWorld;
using Verse;

namespace Aikun
{
    /// <summary>
    /// 尾羽移速加成：有尾羽时 MoveSpeed ×1.10
    /// </summary>
    public sealed class StatPart_TailFeathers : StatPart
    {
        private static bool HasTail(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn))
                return false;

            if (pawn.def != AikunDefOf.Aikun_Race || pawn.health == null)
                return false;

            var parts = pawn.health.hediffSet.GetNotMissingParts();
            foreach (var part in parts)
            {
                if (part.def == AikunDefOf.Aikun_TailFeathers)
                    return true;
            }
            return false;
        }

        public override void TransformValue(StatRequest req, ref float val)
        {
            if (HasTail(req))
                val *= 1.10f;
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (HasTail(req))
                return "Aikun_TailSpeedFactor".Translate();
            return null;
        }
    }
}
