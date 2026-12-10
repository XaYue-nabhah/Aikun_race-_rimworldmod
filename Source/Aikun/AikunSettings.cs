using Verse;

namespace Aikun
{
    public sealed class AikunSettings : ModSettings
    {
        public float moodThresholdOffset;
        public float recoveryPerSecondOffset;
        public float costMultiplierOffset;
        public bool mentalStateInterception = true;
        public bool psychicDamageHook = true;
        public bool debugLogging;

        public static AikunSettings Current => AikunMod.Settings ?? (AikunMod.Settings = new AikunSettings());

        public override void ExposeData()
        {
            Scribe_Values.Look(ref moodThresholdOffset, "moodThresholdOffset", 0f);
            Scribe_Values.Look(ref recoveryPerSecondOffset, "recoveryPerSecondOffset", 0f);
            Scribe_Values.Look(ref costMultiplierOffset, "costMultiplierOffset", 0f);
            Scribe_Values.Look(ref mentalStateInterception, "mentalStateInterception", true);
            Scribe_Values.Look(ref psychicDamageHook, "psychicDamageHook", true);
            Scribe_Values.Look(ref debugLogging, "debugLogging", false);
        }

        public void ResetToVanilla()
        {
            moodThresholdOffset = recoveryPerSecondOffset = costMultiplierOffset = 0f;
            mentalStateInterception = psychicDamageHook = true;
            debugLogging = false;
        }

        public static void DrawOffsets(Listing_Standard list)
        {
            AikunSettings settings = Current;
            LizhiDef rules = DefDatabase<LizhiDef>.GetNamedSilentFail("Aikun_Lizhi");
            if (rules == null)
            {
                list.Label("Aikun_Lizhi Def is not configured; cannot display settings.");
                return;
            }
            list.Label("LizhiMoodThresholdLabel".Translate() + ": " + (rules.EffectiveMoodThreshold * 100f).ToString("0") + "%");
            settings.moodThresholdOffset = list.Slider(settings.moodThresholdOffset, 0f, 0.4f);
            list.Label("LizhiRecoveryLabel".Translate() + ": " + rules.EffectiveRecoveryPerSecond.ToString("0.##"));
            settings.recoveryPerSecondOffset = list.Slider(settings.recoveryPerSecondOffset, 0f, 5f);
            list.Label("LizhiCostLabel".Translate() + ": " + (rules.EffectiveCostMultiplier * 100f).ToString("0") + "%");
            settings.costMultiplierOffset = list.Slider(settings.costMultiplierOffset, -0.5f, 0f);
        }
    }
}
