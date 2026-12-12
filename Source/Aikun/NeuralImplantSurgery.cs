using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
namespace Aikun
{
 public static class NeuralTopologySurgery
 {
  private static IEnumerable<Hediff> Implants(Pawn p)=>p?.health?.hediffSet?.hediffs.Where(h=>h?.Part!=null&&!p.health.hediffSet.PartIsMissing(h.Part)&&h.def.GetModExtension<NeuralImplantExtension>()?.HasValidValues==true)??Enumerable.Empty<Hediff>();
  public static AcceptanceReport ValidateInstall(Pawn p,BodyPartRecord part,HediffDef def){
   if(p?.health?.hediffSet==null||!AikunUtility.IsAikun(p))return "Aikun_SurgeryRace".Translate(); var e=def?.GetModExtension<NeuralImplantExtension>();if(e?.HasValidValues!=true)return "Aikun_SurgeryConfig".Translate(); var hs=p.health.hediffSet; if(part==null||!hs.GetNotMissingParts().Contains(part))return "Aikun_SurgeryPart".Translate();
   var same=Implants(p).Where(h=>h.def==def).ToList(); if(same.Count>=e.maxInstallCount)return "Aikun_SurgeryDuplicate".Translate();
   var brain=hs.GetBrain();
   // Brain implants and topology units must target the actual Brain record.
   if((e.isTopologyUnit||def.defaultInstallPart?.defName=="Brain")&&(part.def.defName!="Brain"||part!=brain))return "Aikun_SurgeryPart".Translate();
   if(same.Count>0)return "Aikun_SurgeryDuplicate".Translate();
   if(!string.IsNullOrEmpty(e.exclusiveGroup)&&Implants(p).Any(h=>h.def!=def&&h.def.GetModExtension<NeuralImplantExtension>().exclusiveGroup==e.exclusiveGroup))return "Aikun_SurgeryDuplicate".Translate();
   bool topology=brain!=null&&Implants(p).Any(h=>h.Part==brain&&h.def.GetModExtension<NeuralImplantExtension>().isTopologyUnit);
   if(e.isTopologyUnit&&topology)return "Aikun_SurgeryDuplicate".Translate();
   if(e.requiresTopology&&!e.isTopologyUnit&&!topology)return "Aikun_SurgeryRequiresUnit".Translate();
   if(same.Any(h=>h.Part==part))return "Aikun_SurgeryDuplicate".Translate();
   if(def.defaultInstallPart!=null&&part.def!=def.defaultInstallPart&&!(def.defaultInstallPart.defName=="Eye"&&part.def.defName=="Eye"))return "Aikun_SurgeryPart".Translate(); return true;
  }
  public static AcceptanceReport ValidateRemoval(Pawn p,BodyPartRecord part,HediffDef def){if(p?.health?.hediffSet==null||!AikunUtility.IsAikun(p))return "Aikun_SurgeryRace".Translate();var e=def?.GetModExtension<NeuralImplantExtension>();if(e?.HasValidValues!=true||part==null||!p.health.hediffSet.GetNotMissingParts().Contains(part)||!p.health.hediffSet.hediffs.Any(h=>h.def==def&&h.Part==part))return "Aikun_SurgeryPart".Translate();if(e.isTopologyUnit&&Implants(p).Any(h=>h.def.GetModExtension<NeuralImplantExtension>().requiresTopology))return "Aikun_SurgeryDependents".Translate();return true;}
  public static string Preview(string label,Pawn p,HediffDef d,int direction){var e=d?.GetModExtension<NeuralImplantExtension>();if(e==null)return label;float l=NeuralLoadUtility.Load(p)+direction*e.occupancy;float c=NeuralLoadUtility.Capacity(p)+direction*e.capacityOffset;return (l>c?"Aikun_SurgeryPreviewOver":"Aikun_SurgeryPreview").Translate(label,l.ToString("0.##"),c.ToString("0.##"));}
 }
 public class RecipeWorker_InstallNeuralImplant:Recipe_InstallImplant{
  public override bool AvailableOnNow(Thing thing,BodyPartRecord part=null){if(!(thing is Pawn p)||!base.AvailableOnNow(thing,part))return false;return part==null?GetPartsToApplyOn(p,recipe).Any():NeuralTopologySurgery.ValidateInstall(p,part,recipe.addsHediff);}
  public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn p,RecipeDef r)=>base.GetPartsToApplyOn(p,r).Where(x=>NeuralTopologySurgery.ValidateInstall(p,x,r.addsHediff));
  public override string GetLabelWhenUsedOn(Pawn p,BodyPartRecord part)=>NeuralTopologySurgery.Preview(base.GetLabelWhenUsedOn(p,part),p,recipe.addsHediff,1);
  public override void ApplyOnPawn(Pawn p,BodyPartRecord part,Pawn doer,List<Thing> ingredients,Bill bill){if(!NeuralTopologySurgery.ValidateInstall(p,part,recipe.addsHediff).Accepted)return;base.ApplyOnPawn(p,part,doer,ingredients,bill);var added=p.health.hediffSet.GetFirstHediffOfDef(recipe.addsHediff);BionicAbilityUtility.EnsureAbility(p,added);}
 }
 public class RecipeWorker_InstallAikunArtificialBodyPart:Recipe_InstallArtificialBodyPart{
  public override bool AvailableOnNow(Thing thing,BodyPartRecord part=null){if(!(thing is Pawn p)||!base.AvailableOnNow(thing,part))return false;return part==null?GetPartsToApplyOn(p,recipe).Any():NeuralTopologySurgery.ValidateInstall(p,part,recipe.addsHediff);}
  public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn p,RecipeDef r)=>base.GetPartsToApplyOn(p,r).Where(x=>NeuralTopologySurgery.ValidateInstall(p,x,r.addsHediff));
  public override string GetLabelWhenUsedOn(Pawn p,BodyPartRecord part)=>NeuralTopologySurgery.Preview(base.GetLabelWhenUsedOn(p,part),p,recipe.addsHediff,1);
  public override void ApplyOnPawn(Pawn p,BodyPartRecord part,Pawn doer,List<Thing> ingredients,Bill bill){if(!NeuralTopologySurgery.ValidateInstall(p,part,recipe.addsHediff).Accepted)return;base.ApplyOnPawn(p,part,doer,ingredients,bill);BionicAbilityUtility.EnsureAbility(p,p.health.hediffSet.GetFirstHediffOfDef(recipe.addsHediff));}
 }
 public class RecipeWorker_RemoveAikunArtificialBodyPart:Recipe_RemoveImplant{
  public override bool AvailableOnNow(Thing thing,BodyPartRecord part=null){if(!(thing is Pawn p)||!base.AvailableOnNow(thing,part))return false;return part==null?GetPartsToApplyOn(p,recipe).Any():Valid(p,part);}
  private bool Valid(Pawn p,BodyPartRecord part)=>part!=null&&p.health?.hediffSet!=null&&p.health.hediffSet.GetNotMissingParts().Contains(part)&&p.health.hediffSet.hediffs.Any(h=>h.def==recipe.removesHediff&&h.Part==part);
  public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn p,RecipeDef r)=>base.GetPartsToApplyOn(p,r).Where(x=>Valid(p,x));
  public override void ApplyOnPawn(Pawn p,BodyPartRecord part,Pawn doer,List<Thing> ingredients,Bill bill){if(Valid(p,part))base.ApplyOnPawn(p,part,doer,ingredients,bill);}
 }
 public class RecipeWorker_RemoveNeuralImplant:Recipe_RemoveImplant{
  public override bool AvailableOnNow(Thing thing,BodyPartRecord part=null){if(!(thing is Pawn p)||!base.AvailableOnNow(thing,part))return false;return part==null?GetPartsToApplyOn(p,recipe).Any():NeuralTopologySurgery.ValidateRemoval(p,part,recipe.removesHediff);}
  public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn p,RecipeDef r)=>base.GetPartsToApplyOn(p,r).Where(x=>NeuralTopologySurgery.ValidateRemoval(p,x,r.removesHediff));
  public override void ApplyOnPawn(Pawn p,BodyPartRecord part,Pawn doer,List<Thing> ingredients,Bill bill){if(!NeuralTopologySurgery.ValidateRemoval(p,part,recipe.removesHediff).Accepted)return;base.ApplyOnPawn(p,part,doer,ingredients,bill);}
 }
}
