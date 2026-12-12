using System.Collections.Generic;
using RimWorld;
using Verse;
namespace Aikun
{
 public sealed class CompProperties_AikunThingDisplayStats:CompProperties
 {
  public HediffDef implantHediff;
  public bool showNeuralLoad,showCapacityOffset,showLizhiRecovery,showLizhiCostMultiplier;
  public float neuralLoad,capacityOffset,lizhiRecoveryPerSecond,lizhiCostMultiplier=1f;
  public CompProperties_AikunThingDisplayStats(){compClass=typeof(CompAikunThingDisplayStats);}
  public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
  {
   var h=implantHediff?.GetModExtension<NeuralImplantExtension>();
   float load=h?.occupancy??neuralLoad, capacity=h?.capacityOffset??capacityOffset, recovery=h?.lizhiRecoveryOffsetPerSecond??lizhiRecoveryPerSecond, cost=h?.lizhiCostMultiplier??lizhiCostMultiplier;
   if(showNeuralLoad)yield return new StatDrawEntry(StatCategoryDefOf.Basics,"Aikun_ItemNeuralLoad".Translate(),load.ToString("0.##"),"Aikun_ItemNeuralLoadDesc".Translate(),9999);
   if(showCapacityOffset)yield return new StatDrawEntry(StatCategoryDefOf.Basics,"Aikun_ItemNeuralCapacity".Translate(),capacity.ToString("+0.##;-0.##;0"),"Aikun_ItemNeuralCapacityDesc".Translate(),9998);
   if(showLizhiRecovery)yield return new StatDrawEntry(StatCategoryDefOf.Basics,"Aikun_ItemLizhiRecovery".Translate(),recovery.ToString("+0.##;-0.##;0")+"/s","Aikun_ItemLizhiRecoveryDesc".Translate(),9997);
   if(showLizhiCostMultiplier){float pct=(cost-1f)*100f;string change=pct==0f?"0%":(pct>0?"+":"")+pct.ToString("0.##")+"%";yield return new StatDrawEntry(StatCategoryDefOf.Basics,"Aikun_ItemLizhiCost".Translate(),"×"+cost.ToString("0.##")+"（"+change+"）","Aikun_ItemLizhiCostDesc".Translate(),9996);}
  }
 }
 public sealed class CompAikunThingDisplayStats:ThingComp{}
}
