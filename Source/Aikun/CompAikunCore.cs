using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Aikun
{
    public sealed class CompAikunCore : ThingComp
    {
        private Pawn Pawn => (Pawn)parent;
        private float lizhi;
        private const int OmenSaveVersion = 1;
        private int loadedOmenSaveVersion, legacyMingTicks, legacyShuTicks;
        private bool legacyMingLearned, legacyShuLearned;
        private bool mingActive, shuActive;
        private int lastShuCheckDay = -1, shuAttempts;
        private int overloadCheckTicks;
        private Gizmo bar;
        private LizhiDef ConfiguredRuleset => (props as CompProperties_AikunCore)?.lizhiDef ?? DefDatabase<LizhiDef>.GetNamedSilentFail("Aikun_Lizhi");
        private float ConfiguredInitialPoints => ConfiguredRuleset?.initialPoints ?? 50f;

        public LizhiDef Ruleset => ConfiguredRuleset ?? throw new System.InvalidOperationException("LizhiDef must be assigned in CompProperties_AikunCore or Aikun_Lizhi must exist.");
        public float Lizhi => lizhi;

        public override void Initialize(CompProperties props)
        {
            base.Initialize(props);
            lizhi = Mathf.Clamp(Ruleset.initialPoints, 0f, Ruleset.maxPoints);
        }
        private Hediff_OmenStatus GetOmen(HediffDef def) => def == null ? null
            : Pawn.health?.hediffSet.GetFirstHediffOfDef(def) as Hediff_OmenStatus;
        public bool MingLearned => GetOmen(AikunDefOf.Aikun_OmenMing) != null;
        public bool ShuLearned => GetOmen(AikunDefOf.Aikun_OmenShu) != null;
        internal float MingDamageReduction => Mathf.Lerp(Ruleset.mingDamageReductionAtZeroMastery, Ruleset.mingDamageReductionAtFullMastery, MingProgress);
        internal float MingArmorBonus => Mathf.Lerp(Ruleset.mingArmorBonusAtZeroMastery, Ruleset.mingArmorBonusAtFullMastery, MingProgress);
        internal float ShuPsychicFraction => Mathf.Lerp(Ruleset.shuPsychicFractionAtZeroMastery, Ruleset.shuPsychicFractionAtFullMastery, ShuProgress);
        private bool CanUseOmen => Pawn.Spawned && Pawn.IsColonistPlayerControlled
            && !Pawn.Downed && !Pawn.Suspended && AikunUtility.IsAdult(Pawn);
        private bool IsPlaying => Pawn.Spawned && Pawn.Map != null && Pawn.Faction == Faction.OfPlayer && !Pawn.Dead;
        public bool MingActive => mingActive && MingLearned && CanUseOmen && (!Ruleset.mingRequiresDraftedPawn || Pawn.Drafted);
        public bool ShuActive => shuActive && ShuLearned && CanUseOmen && AikunSettings.Current.psychicDamageHook;
        public int MingPracticeTicks => GetOmen(AikunDefOf.Aikun_OmenMing)?.PracticeTicks(Ruleset.masteryTicksMax) ?? 0;
        public int ShuPracticeTicks => GetOmen(AikunDefOf.Aikun_OmenShu)?.PracticeTicks(Ruleset.masteryTicksMax) ?? 0;
        public float MingMastery => GetOmen(AikunDefOf.Aikun_OmenMing)?.Severity ?? 0f;
        public float ShuMastery => GetOmen(AikunDefOf.Aikun_OmenShu)?.Severity ?? 0f;
        private float MingProgress => Hediff_OmenStatus.ToProgress(MingMastery);
        internal float ShuProgress => Hediff_OmenStatus.ToProgress(ShuMastery);
        private float MingCost => Mathf.Lerp(Ruleset.mingCostPerSecondAtZeroMastery, Ruleset.mingCostPerSecondAtFullMastery, MingProgress);
        public bool CanRecover => Pawn.Spawned && !Pawn.Dead && !Pawn.Suspended && (!Ruleset.pauseRecoveryDuringMentalState || !Pawn.InMentalState)
            && Pawn.needs?.mood?.CurLevelPercentage > Ruleset.EffectiveMoodThreshold;
        internal float EffectiveRecoveryRate => Ruleset.EffectiveRecoveryPerSecond
            + (Pawn.Spawned && Pawn.Map != null ? NeuralLoadUtility.RecoveryOffset(Pawn) : 0f);
        internal float CurrentMingCost => MingCost;

        internal void ChangeLizhi(float amount) => lizhi = Mathf.Clamp(lizhi + amount, 0f, Ruleset.maxPoints);

        public override void CompTickInterval(int delta)
        {
            EnsureNeuralLoadStatus();
            if (CanRecover && Ruleset.recoveryIntervalTicks > 0 && Pawn.IsHashIntervalTick(Ruleset.recoveryIntervalTicks, delta))
                ChangeLizhi(EffectiveRecoveryRate * Ruleset.recoveryIntervalTicks / 60f);
            NeuralLoadOverloadLifecycle.Tick(Pawn, ref overloadCheckTicks, delta);
            if (!IsPlaying || Pawn.Suspended || !AikunUtility.IsAdult(Pawn))
                return;

            GetOmen(AikunDefOf.Aikun_OmenMing)?.Practice(delta, Ruleset.masteryTicksMax);
            var shu = GetOmen(AikunDefOf.Aikun_OmenShu);
            if (shu != null)
                shu.Practice(delta, Ruleset.masteryTicksMax);
            else if (Ruleset.shuLearningCheckIntervalTicks > 0 && Pawn.IsHashIntervalTick(Ruleset.shuLearningCheckIntervalTicks, delta) && GenDate.DaysPassed != lastShuCheckDay)
            {
                lastShuCheckDay = GenDate.DaysPassed;
                float chance = Ruleset.shuInitialDailyLearningChance + Mathf.Max(0, ++shuAttempts - Ruleset.shuFlatChanceDays) * Ruleset.shuChanceIncreasePerDay;
                if (Rand.Chance(Mathf.Min(1f, chance)))
                {
                    LearnOmen(AikunDefOf.Aikun_OmenShu, "Aikun_ShuLearned");
                }
            }

            if (mingActive && !MingActive)
                mingActive = false;
            if (mingActive && !LizhiService.TrySpend(this, MingCost * delta / 60f))
            {
                mingActive = false;
                Notify("Aikun_MingNotEnoughLizhi", MessageTypeDefOf.NegativeEvent);
            }
            if (shuActive && !ShuActive)
                shuActive = false;
        }

        private void EnsureNeuralLoadStatus()
        {
            if (Pawn.Dead || Pawn.health?.hediffSet == null || !AikunUtility.IsAikun(Pawn)) return;
            var def = DefDatabase<HediffDef>.GetNamedSilentFail("Aikun_NeuralLoadStatus");
            if (def != null && Pawn.health.hediffSet.GetFirstHediffOfDef(def) == null) Pawn.health.AddHediff(def);
        }

        private void LearnOmen(HediffDef def, string message)
        {
            if (def == null || Pawn.health == null || Pawn.Dead || GetOmen(def) != null) return;
            Pawn.health.AddHediff(def);
            if (GetOmen(def) != null) Notify(message);
        }

        internal void LearnMing() => LearnOmen(AikunDefOf.Aikun_OmenMing, "Aikun_MingLearned");

        internal void OnOmenRemoved(bool isMing)
        {
            if (isMing) mingActive = false;
            else shuActive = false;
        }

        private void MigrateLegacyOmen(HediffDef def, bool learned, int practiceTicks)
        {
            if (!learned || def == null || Pawn.health == null) return;
            var omen = GetOmen(def);
            if (omen == null)
            {
                var migrated = HediffMaker.MakeHediff(def, Pawn);
                migrated.Severity = Hediff_OmenStatus.FromProgress(Ruleset.Mastery01(practiceTicks));
                Pawn.health.AddHediff(migrated);
            }
            else
            {
                // Older versions used the same Def as a display-only marker. Its severity was not progress.
                omen.Severity = Hediff_OmenStatus.FromProgress(Ruleset.Mastery01(practiceTicks));
            }
        }

        internal void StopShu()
        {
            shuActive = false;
            Notify("Aikun_ShuNotEnoughLizhi", MessageTypeDefOf.NegativeEvent);
        }

        private void Notify(string key, MessageTypeDef type = null)
        {
            if (PawnUtility.ShouldSendNotificationAbout(Pawn))
                Messages.Message(key.Translate(Pawn.LabelShort), Pawn, type ?? MessageTypeDefOf.PositiveEvent);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            mingActive = shuActive = false;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (!Pawn.Spawned || Pawn.Dead || Find.Selector.SingleSelectedThing != Pawn)
                yield break;
            yield return bar ??= new Gizmo_LizhiBar(this);
            if (!CanUseOmen)
                yield break;
            if (MingLearned)
            {
                var command = new Command_Toggle
                {
                    defaultLabel = "Aikun_MingToggle".Translate(), defaultDesc = "Aikun_MingToggleDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/Draft", false) ?? TexUI.Placeholder,
                    isActive = () => MingActive, toggleAction = () => mingActive = MingActive ? false : CanUseOmen && (!Ruleset.mingRequiresDraftedPawn || Pawn.Drafted) && LizhiService.CanAfford(this, MingCost)
                };
                command.defaultDesc += "\n\n" + "Aikun_MingCost".Translate(MingCost.ToString("0.##"), MingMastery.ToStringPercent());
                if (!MingActive && Ruleset.mingRequiresDraftedPawn && !Pawn.Drafted)
                    command.Disable("Aikun_MingRequiresDraft".Translate());
                else if (!MingActive && !LizhiService.CanAfford(this, MingCost))
                    command.Disable("Aikun_NotEnoughLizhi".Translate());
                yield return command;
            }
            if (ShuLearned)
            {
                var command = new Command_Toggle
                {
                    defaultLabel = "Aikun_ShuToggle".Translate(), defaultDesc = "Aikun_ShuToggleDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/Attack", false) ?? TexUI.Placeholder,
                    isActive = () => ShuActive, toggleAction = () => shuActive = ShuActive ? false : CanUseOmen
                        && AikunSettings.Current.psychicDamageHook
                        && LizhiService.CanAfford(this, Ruleset.shuPsychicCost)
                };
                if (!AikunSettings.Current.psychicDamageHook)
                    command.Disable("Aikun_ShuDisabled".Translate());
                else if (!ShuActive && !LizhiService.CanAfford(this, Ruleset.shuPsychicCost))
                    command.Disable("Aikun_NotEnoughLizhi".Translate());
                yield return command;
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref lizhi, "lizhiPoints", ConfiguredInitialPoints);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                int version = OmenSaveVersion;
                Scribe_Values.Look(ref version, "omenSaveVersion");
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Scribe_Values.Look(ref loadedOmenSaveVersion, "omenSaveVersion");
                if (loadedOmenSaveVersion < OmenSaveVersion)
                {
                    Scribe_Values.Look(ref legacyMingTicks, "mingPracticeTicks");
                    Scribe_Values.Look(ref legacyShuTicks, "shuPracticeTicks");
                    Scribe_Values.Look(ref legacyMingLearned, "mingLearned");
                    Scribe_Values.Look(ref legacyShuLearned, "shuLearned");
                }
            }
            // Ignore the legacy firstMingInspirationSeen flag: a failed attempt could set it.
            Scribe_Values.Look(ref mingActive, "mingOmenActive");
            Scribe_Values.Look(ref shuActive, "shuOmenActive");
            Scribe_Values.Look(ref lastShuCheckDay, "lastShuCheckDay", -1);
            Scribe_Values.Look(ref shuAttempts, "shuLearnDaysWithoutLearning");
            Scribe_Values.Look(ref overloadCheckTicks, "neuralOverloadCheckTicks");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureNeuralLoadStatus();
                lizhi = Mathf.Clamp(lizhi, 0f, Ruleset.maxPoints);
                if (loadedOmenSaveVersion < OmenSaveVersion)
                {
                    MigrateLegacyOmen(AikunDefOf.Aikun_OmenMing, legacyMingLearned, legacyMingTicks);
                    MigrateLegacyOmen(AikunDefOf.Aikun_OmenShu, legacyShuLearned, legacyShuTicks);
                    loadedOmenSaveVersion = OmenSaveVersion;
                }
                if (!MingLearned) mingActive = false;
                if (!ShuLearned) shuActive = false;
            }
        }
    }

    public sealed class CompProperties_AikunCore : CompProperties
    {
        public LizhiDef lizhiDef;

        public CompProperties_AikunCore() => compClass = typeof(CompAikunCore);

        public override System.Collections.Generic.IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
                yield return error;
            if (lizhiDef == null && DefDatabase<LizhiDef>.GetNamedSilentFail("Aikun_Lizhi") == null)
                yield return parentDef.defName + " has AikunCore comp but no LizhiDef is assigned or registered as Aikun_Lizhi.";
        }
    }
}
