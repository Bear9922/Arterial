using System.Collections.Generic;
using ThunderRoad;

namespace Arterial
{
    /// <summary>Entry point: passes the game's hits, cuts and deaths on to the bodies.</summary>
    public class ArterialScript : ThunderScript
    {
        private static readonly List<Body> Bodies = new List<Body>();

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
            Clear();
        }

        public override void ScriptUpdate()
        {
            if (!Settings.ModEnabled || !GameManager.CheckContentActive(BuildSettings.ContentFlag.Blood))
            {
                Clear();
                return;
            }
            Bodies.RemoveAll(b => b.creature == null);
            // Backwards, because someone who bleeds to death may be removed on the spot.
            for (int i = Bodies.Count - 1; i >= 0; i--) if (i < Bodies.Count) Bodies[i].Update();
        }

        private static void Clear()
        {
            foreach (Body body in Bodies) body.Release();
            Bodies.Clear();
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
            if (time != EventTime.OnStart || creature.isPlayer) return;
            Body body = Of(creature);
            body.Hit(hit);
            body.Spare(hit); // the game takes the damage off right after this
        }

        // Starts the heart of someone killed without a wound, so that a head cut off right after still spurts.
        private static void OnKill(Creature creature, Player player, CollisionInstance hit, EventTime time)
        {
            if (time == EventTime.OnStart && !creature.isPlayer) Of(creature).Release(dying: true);
        }

        private static void OnSliced(RagdollPart part, EventTime time)
        {
            if (time == EventTime.OnEnd && !part.ragdoll.creature.isPlayer) Of(part.ragdoll.creature).Sliced(part);
        }

        private static void OnDespawn(Creature creature, EventTime time)
        {
            Bodies.Find(b => b.creature == creature)?.Release();
            Bodies.RemoveAll(b => b.creature == creature);
        }
    }
}
