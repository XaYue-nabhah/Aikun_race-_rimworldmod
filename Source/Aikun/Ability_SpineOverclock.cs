using System.Linq;using RimWorld;using Verse;
namespace Aikun{public static class BionicAbilityUtility{public static void EnsureAbility(Pawn p,Hediff h){if(p?.abilities==null||h==null)return;string n=h.def.defName=="Aikun_WandererPowerSpine"?"Aikun_SpineOverclockV1":h.def.defName=="Aikun_StandardBoostSpine"?"Aikun_SpineOverclockV2":null;if(n==null)return;var d=DefDatabase<AbilityDef>.GetNamedSilentFail(n);if(d!=null&&!p.abilities.abilities.Any(a=>a.def==d))p.abilities.GainAbility(d);}}
 [HarmonyLib.HarmonyPatch(typeof(Pawn_AbilityTracker),"ExposeData")]static class Patch_BionicAbilitySave{static void PostLoad(){}}
}
