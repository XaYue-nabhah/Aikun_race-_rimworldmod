using UnityEngine;
using Verse;

namespace Aikun
{
    public sealed class Gizmo_LizhiBar : Gizmo
    {
        private readonly CompAikunCore core;

        public Gizmo_LizhiBar(CompAikunCore core)
        {
            this.core = core;
            Order = -21f;
        }

        public override float GetWidth(float maxWidth) => Mathf.Min(150f, maxWidth);

        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            var rect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), Height);
            Widgets.DrawMenuSection(rect);
            var oldFont = Text.Font;
            var oldAnchor = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(new Rect(rect.x + 6f, rect.y + 4f, rect.width - 12f, 20f), "Aikun_LizhiBar".Translate());
            var bar = new Rect(rect.x + 6f, rect.y + 26f, rect.width - 12f, 22f);
            Widgets.FillableBar(bar, core.Lizhi / core.Ruleset.maxPoints);
            Widgets.Label(bar, $"{core.Lizhi:0.#} / {core.Ruleset.maxPoints:0}");
            var status = core.Lizhi >= core.Ruleset.maxPoints ? "Aikun_LizhiFull".Translate()
                : core.CanRecover && core.EffectiveRecoveryRate > 0f
                    ? "Aikun_LizhiRate".Translate(core.EffectiveRecoveryRate.ToString("0.##"))
                    : "Aikun_LizhiPaused".Translate();
            Widgets.Label(new Rect(rect.x + 6f, rect.y + 50f, rect.width - 12f, 20f), status);
            Text.Anchor = oldAnchor;
            Text.Font = oldFont;
            TooltipHandler.TipRegion(rect, "AikunLizhiTip".Translate(core.Ruleset.EffectiveMoodThreshold.ToStringPercent(), core.EffectiveRecoveryRate.ToString("0.##")));
            return new GizmoResult(GizmoState.Clear);
        }
    }
}
