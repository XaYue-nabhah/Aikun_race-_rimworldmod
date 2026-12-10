using UnityEngine;
using Verse;

namespace Aikun
{
    // Presence represents learning; severity stores the displayed 1–100% mastery.
    public sealed class Hediff_OmenStatus : Hediff
    {
        private bool IsMing => def == AikunDefOf.Aikun_OmenMing;
        private CompAikunCore Core => AikunUtility.Core(pawn);
        private bool IsActive(CompAikunCore core) => IsMing ? core.MingActive : core.ShuActive;

        public const float MinimumMastery = 0.01f;
        internal static float ToProgress(float mastery) => Mathf.InverseLerp(MinimumMastery, 1f, mastery);
        internal static float FromProgress(float progress) => Mathf.Lerp(MinimumMastery, 1f, progress);
        internal int PracticeTicks(int maxTicks) => (int)System.Math.Round(((double)Severity - MinimumMastery) / (1d - MinimumMastery) * maxTicks);

        internal void Practice(int delta, int maxTicks)
        {
            if (delta <= 0 || maxTicks <= 0 || Severity >= 1f) return;
            // Recover the nearest tick before adding progress to avoid per-frame float drift.
            var ticks = System.Math.Min((long)PracticeTicks(maxTicks) + delta, maxTicks);
            Severity = (float)(MinimumMastery + (1d - MinimumMastery) * ticks / maxTicks);
        }

        public override bool Visible => Core != null;
        public override bool ShouldRemove => Core == null;

        public override float Severity
        {
            get => float.IsNaN(base.Severity) ? MinimumMastery : Mathf.Clamp(base.Severity, MinimumMastery, 1f);
            set => base.Severity = float.IsNaN(value) ? MinimumMastery : value;
        }

        public override void PostAdd(DamageInfo? dinfo)
        {
            Part = null;
            base.PostAdd(dinfo);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.PostLoadInit) Part = null;
        }

        public override bool TryMergeWith(Hediff other)
        {
            // Regranting never adds the percentages together or downgrades an existing omen.
            if (other == null || other.def != def) return false;
            Severity = Mathf.Max(Severity, other.Severity);
            return true;
        }

        public override void PostRemoved()
        {
            base.PostRemoved();
            Core?.OnOmenRemoved(IsMing);
        }

        public override string LabelInBrackets
        {
            get
            {
                var core = Core;
                if (core == null) return null;
                return (IsActive(core) ? "Aikun_OmenStatusActive" : "Aikun_OmenStatusLearned").Translate();
            }
        }

        public override string TipStringExtra
        {
            get
            {
                var core = Core;
                if (core == null) return null;
                string tip = "Aikun_OmenStatusMastery".Translate(Severity.ToStringPercent());
                if (IsMing)
                {
                    tip += "\n" + "Aikun_MingDamageReduction".Translate((core.MingDamageReduction * 100f).ToString("0.#"));
                    if (IsActive(core)) tip += "\n" + "Aikun_MingArmor".Translate((core.MingArmorBonus * 100f).ToString("0.#"));
                }
                else if (IsActive(core))
                {
                    tip += "\n" + "Aikun_OmenShuPsychicFraction".Translate(core.ShuPsychicFraction.ToStringPercent());
                }
                return tip;
            }
        }
    }
}
