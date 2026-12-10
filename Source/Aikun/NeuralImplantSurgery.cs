using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Aikun
{
    public static class NeuralTopologySurgery
    {
        private static IEnumerable<Hediff> Implants(Pawn pawn) => pawn.health.hediffSet.hediffs.Where(h =>
            h.Part != null && !pawn.health.hediffSet.PartIsMissing(h.Part) &&
            h.def.GetModExtension<NeuralImplantExtension>()?.HasValidValues == true);

        public static AcceptanceReport ValidateInstall(Pawn pawn, BodyPartRecord part, HediffDef implantDef)
        {
            if (pawn == null || pawn.health?.hediffSet == null)
                return "Aikun_SurgeryRace".Translate();
            var requested = implantDef?.GetModExtension<NeuralImplantExtension>();
            if (requested?.HasValidValues != true) return "Aikun_SurgeryConfig".Translate();
            if (!AikunUtility.IsAikun(pawn))
                return "Aikun_SurgeryRace".Translate();
            var set = pawn.health.hediffSet;
            var brain = set.GetBrain();
            if (brain == null || (requested.isTopologyUnit && part != brain)) return "Aikun_SurgeryBrain".Translate();
            if (!set.GetNotMissingParts().Contains(part)) return "Aikun_SurgeryPart".Translate();
            bool hasUnit = Implants(pawn).Any(h => h.Part == brain && h.def.GetModExtension<NeuralImplantExtension>().isTopologyUnit);
            if (requested.isTopologyUnit && hasUnit) return "Aikun_SurgeryDuplicate".Translate();
            if (!requested.isTopologyUnit && requested.requiresTopology && !hasUnit) return "Aikun_SurgeryRequiresUnit".Translate();
            return true;
        }

        public static AcceptanceReport ValidateRemoval(Pawn pawn, BodyPartRecord part, HediffDef implantDef)
        {
            if (!AikunUtility.IsAikun(pawn) || pawn.health?.hediffSet == null) return "Aikun_SurgeryRace".Translate();
            var ext = implantDef?.GetModExtension<NeuralImplantExtension>();
            if (ext?.HasValidValues != true) return "Aikun_SurgeryConfig".Translate();
            if (!pawn.health.hediffSet.GetNotMissingParts().Contains(part) || !pawn.health.hediffSet.hediffs.Any(h => h.Part == part && h.def == implantDef))
                return "Aikun_SurgeryPart".Translate();
            if (ext.isTopologyUnit && Implants(pawn).Any(h => h.def.GetModExtension<NeuralImplantExtension>().requiresTopology))
                return "Aikun_SurgeryDependents".Translate();
            return true;
        }

        internal static string Preview(string label, Pawn pawn, HediffDef implant, int direction)
        {
            var ext = implant?.GetModExtension<NeuralImplantExtension>();
            var rules = NeuralLoadUtility.Rules;
            if (rules == null || ext == null || pawn?.health == null) return label;
            float load = NeuralLoadUtility.Load(pawn) + direction * ext.occupancy;
            float rawCapacity = rules.baseCapacity + Implants(pawn).Sum(h => h.def.GetModExtension<NeuralImplantExtension>().capacityOffset);
            float capacity = System.Math.Max(0f, rawCapacity + direction * ext.capacityOffset);
            string key = load > capacity ? "Aikun_SurgeryPreviewOver" : "Aikun_SurgeryPreview";
            return key.Translate(label, load.ToString("0.##"), capacity.ToString("0.##"));
        }
    }

    public class RecipeWorker_InstallNeuralImplant : Recipe_InstallImplant
    {
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!(thing is Pawn pawn) || !base.AvailableOnNow(thing, part)) return false;
            if (part == null) return GetPartsToApplyOn(pawn, recipe).Any();
            return NeuralTopologySurgery.ValidateInstall(pawn, part, recipe.addsHediff);
        }

        public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe) =>
            base.GetPartsToApplyOn(pawn, recipe).Where(part => NeuralTopologySurgery.ValidateInstall(pawn, part, recipe.addsHediff));

        public override string GetLabelWhenUsedOn(Pawn pawn, BodyPartRecord part) =>
            NeuralTopologySurgery.Preview(base.GetLabelWhenUsedOn(pawn, part), pawn, recipe.addsHediff, 1);

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            if (!base.AvailableOnNow(pawn, part) || !GetPartsToApplyOn(pawn, recipe).Contains(part)) return;
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);
        }
    }

    public class RecipeWorker_RemoveNeuralImplant : Recipe_RemoveImplant
    {
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!(thing is Pawn pawn) || !base.AvailableOnNow(thing, part)) return false;
            if (part == null) return GetPartsToApplyOn(pawn, recipe).Any();
            return NeuralTopologySurgery.ValidateRemoval(pawn, part, recipe.removesHediff);
        }

        public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe) =>
            base.GetPartsToApplyOn(pawn, recipe).Where(part => NeuralTopologySurgery.ValidateRemoval(pawn, part, recipe.removesHediff));

        public override string GetLabelWhenUsedOn(Pawn pawn, BodyPartRecord part) =>
            NeuralTopologySurgery.Preview(base.GetLabelWhenUsedOn(pawn, part), pawn, recipe.removesHediff, -1);

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            if (!base.AvailableOnNow(pawn, part) || !GetPartsToApplyOn(pawn, recipe).Contains(part)) return;
            if (billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill)) return;
            // Vanilla removes the first matching def, which can be on the other limb.
            var target = pawn.health.hediffSet.hediffs.First(h => h.def == recipe.removesHediff && h.Part == part);
            bool violation = IsViolationOnPawn(pawn, part, Faction.OfPlayer);
            if (billDoer != null) TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
            pawn.health.RemoveHediff(target);
            var location = billDoer ?? pawn;
            if (target.def.spawnThingOnRemoved != null && location.Spawned)
                GenSpawn.Spawn(target.def.spawnThingOnRemoved, location.Position, location.Map);
            if (violation) ReportViolation(pawn, billDoer, pawn.HomeFaction, -70);
        }
    }
}
