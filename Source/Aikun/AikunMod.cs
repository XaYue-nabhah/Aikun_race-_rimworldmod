using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Aikun
{
    public sealed class AikunMod : Mod
    {
        public static AikunSettings Settings;

        public AikunMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<AikunSettings>();
            new Harmony("ikunrace.core").PatchAll();
            LongEventHandler.ExecuteWhenFinished(InstallStatParts);
        }

        public static void InstallStatParts()
        {
            AddPart("IncomingDamageFactor", new StatPart_MingPassive());
            string[] shuStats = { "MeleeDamageFactor", "MeleeCooldownFactor", "ShootingAccuracyPawn", "AimingDelayFactor", "RangedCooldownFactor" };
            foreach (string name in shuStats)
                AddPart(name, new StatPart_ShuPassive());
            AddPart("ArmorRating_Sharp", new StatPart_MingArmor());
            AddPart("ArmorRating_Blunt", new StatPart_MingArmor());
            string[] bionicStats = { "WorkSpeedGlobal", "MeleeDamageFactor", "MeleeCooldownFactor", "ShootingAccuracyPawn", "ToxicResistance", "MentalBreakThreshold" };
            foreach (string name in bionicStats) AddPart(name, new StatPart_AikunBionicFactors());
            AddPart("ArmorRating_Heat", new StatPart_MingArmor());
            StatDef moveSpeed = DefDatabase<StatDef>.GetNamedSilentFail("MoveSpeed");
            if (moveSpeed != null)
            {
                AddPart(moveSpeed, new StatPart_TailFeathers());
                AddPart(moveSpeed, new StatPart_AikunMoveFactor());
            }
        }

        private static void AddPart(string name, StatPart part) => AddPart(DefDatabase<StatDef>.GetNamedSilentFail(name), part);

        private static void AddPart(StatDef stat, StatPart part)
        {
            if (stat == null)
                return;
            if (stat.parts == null)
                stat.parts = new List<StatPart>();
            if (stat.parts.Exists(existing => existing.GetType() == part.GetType()))
                return;
            part.parentStat = stat;
            stat.parts.Add(part);
        }

        public override string SettingsCategory() => "IkunRace";

        public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
        {
            var list = new Listing_Standard();
            list.Begin(inRect);
            list.Label("AikunSettingsOffsets".Translate());
            AikunSettings.DrawOffsets(list);
            list.GapLine();
            AikunSettings settings = AikunSettings.Current;
            list.CheckboxLabeled("AikunSettingsMentalStateIntercept".Translate(), ref settings.mentalStateInterception);
            list.CheckboxLabeled("AikunSettingsPsychicHook".Translate(), ref settings.psychicDamageHook);
            list.CheckboxLabeled("AikunSettingsDebug".Translate(), ref settings.debugLogging);
            if (list.ButtonText("AikunSettingsReset".Translate()))
                settings.ResetToVanilla();
            list.End();
        }
    }

}
