using System.Collections.Generic;
using ThunderRoad;

namespace Arterial
{
    /// <summary>Entry point: passes the game's hits, cuts and deaths on to the bodies.</summary>
    public class ArterialScript : ThunderScript
    {
        [ModOption("Mod enabled", "Off: wounds bleed as they do in the normal game.", nameof(OnOff), saveValue = true)]
        public static bool ModEnabled = true;

        private static readonly List<Body> Bodies = new List<Body>();

        public static ModOptionBool[] OnOff() => new[] { new ModOptionBool("Off", false), new ModOptionBool("On", true) };

        public override void ScriptEnable()
        {
            EventManager.onCreatureHit += OnHit;
            EventManager.onCreatureKill += OnKill;
            EventManager.onRagdollSliced += OnSliced;
            EventManager.onCreatureDespawn += OnDespawn;
        }

        public override void ScriptDisable()
        {
            EventManager.onCreatureHit -= OnHit;
            EventManager.onCreatureKill -= OnKill;
            EventManager.onRagdollSliced -= OnSliced;
            EventManager.onCreatureDespawn -= OnDespawn;
            Bodies.Clear();
        }

        public override void ScriptUpdate()
        {
            if (!ModEnabled || !GameManager.CheckContentActive(BuildSettings.ContentFlag.Blood))
            {
                Bodies.Clear();
                return;
            }
            Bodies.RemoveAll(b => b.creature == null);
            foreach (Body body in Bodies) body.Update();
        }

        private static Body Of(Creature creature)
        {
            Body body = Bodies.Find(b => b.creature == creature);
            if (body == null) Bodies.Add(body = new Body(creature));
            return body;
        }

        // On start, because the game reports no end for a hit that kills.
        private static void OnHit(Creature creature, CollisionInstance hit, EventTime time)
        {
            if (time == EventTime.OnStart && !creature.isPlayer) Of(creature).Hit(hit);
        }

        // Starts the heart of someone killed without a wound, so that a head cut off right after still spurts.
        private static void OnKill(Creature creature, Player player, CollisionInstance hit, EventTime time)
        {
            if (time == EventTime.OnStart && !creature.isPlayer) Of(creature);
        }

        private static void OnSliced(RagdollPart part, EventTime time)
        {
            if (time == EventTime.OnEnd && !part.ragdoll.creature.isPlayer) Of(part.ragdoll.creature).Sliced(part);
        }

        private static void OnDespawn(Creature creature, EventTime time) => Bodies.RemoveAll(b => b.creature == creature);
    }
}
