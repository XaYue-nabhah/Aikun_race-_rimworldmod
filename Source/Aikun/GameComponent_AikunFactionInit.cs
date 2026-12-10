using RimWorld;
using System.Linq;
using Verse;

namespace Aikun
{
    public class GameComponent_AikunFactionInit : GameComponent
    {
        private bool initialized;

        public GameComponent_AikunFactionInit(Game game)
        {
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            if (initialized)
                return;

            InitializeFactionRelations();
            initialized = true;
            AlignPlayerRelations();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            AlignPlayerRelations();
        }

        private static void AlignPlayerRelations()
        {
            AikunFactionDiplomacy.Sync(AikunFactionDiplomacy.FirstStation(), Faction.OfPlayerSilentFail);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref initialized, "initialized", false);
        }

        private void InitializeFactionRelations()
        {
            var allFactions = Find.FactionManager.AllFactionsListForReading;

            var wanderers = allFactions.Where(f => f.def == AikunDefOf.Aikun_Wanderers).ToList();
            var groundStations = allFactions.Where(f => f.def == AikunDefOf.Aikun_GroundStation).ToList();
            var orbitals = allFactions.Where(f => f.def == AikunDefOf.Aikun_OrbitalColony).ToList();

            foreach (var w in wanderers)
            {
                foreach (var g in groundStations)
                {
                    SetHostile(w, g);
                }
                foreach (var o in orbitals)
                {
                    SetHostile(w, o);
                }
            }
        }

        private static void SetHostile(Faction a, Faction b)
        {
            if (a == null || b == null || a == b || a.IsPlayer || b.IsPlayer)
                return;

            var forward = a.RelationWith(b, allowNull: true);
            var reverse = b.RelationWith(a, allowNull: true);
            if (forward == null || reverse == null)
            {
                forward = new FactionRelation(b, FactionRelationKind.Hostile);
                a.SetRelation(forward);
                reverse = b.RelationWith(a);
            }

            forward.kind = reverse.kind = FactionRelationKind.Hostile;
            forward.baseGoodwill = reverse.baseGoodwill = -80;
        }
    }
}
