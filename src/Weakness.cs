using ThunderRoad;
using UnityEngine;
using Effect = ThunderRoad.BrainModuleHitReaction.PushBehaviour.Effect;

namespace Arterial
{
    /// <summary>What blood loss does to a living enemy: slower, staggering, down, dead. Also their hands on a cut neck.</summary>
    internal class Weakness
    {
        private const float Dizzy = 0.3f, Reeling = 0.55f, Collapse = 0.8f; // share of the blood lost
        private const float DizzySpeed = 0.7f, ReelingSpeed = 0.45f;

        private readonly Creature creature;
        private float strength = 1f; // of the heart, at the last look
        private int stage;

        /// <summary>Whether both hands are on the neck.</summary>
        public bool Clutching { get; private set; }

        public Weakness(Creature creature) => this.creature = creature;

        public void Update(float heartStrength, bool neckOpen)
        {
            float lost = strength - heartStrength;
            strength = heartStrength;
            if (creature.isKilled) return;
            float damage = Settings.Damage * creature.GetDamageMultiplier(); // the game makes some people unhurtable with this
            Clutch(neckOpen && damage > 0f && HasHand(creature.handLeft) && HasHand(creature.handRight));
            if (damage <= 0f) return;

            float weak = (1f - strength) * damage;
            if (stage == 0 && weak >= Dizzy) Weaken(DizzySpeed, Effect.StaggerMedium);
            else if (stage == 1 && weak >= Reeling) Weaken(ReelingSpeed, Effect.StaggerFull);
            else if (stage == 2 && weak >= Collapse)
            {
                creature.brain.AddNoStandUpModifier(this);
                Weaken(ReelingSpeed, Effect.Destabilize);
            }

            if (lost <= 0f) return;
            // Straight off the health: the game's own damage call counts as a hit, with a flinch and a cry each time.
            float health = creature.currentHealth - lost * damage * creature.maxHealth;
            if (health > creature.maxHealth * 0.01f) creature.currentHealth = health;
            else
            {
                Debug.Log("[Arterial] bled to death");
                creature.Kill();
            }
        }

        /// <summary>Gives the enemy back to the game. Bodies are reused for later enemies, so nothing may stay behind.</summary>
        public void Release()
        {
            if (creature == null) return;
            Clutch(false);
            if (stage == 0) return;
            stage = 0;
            creature.locomotion.RemoveSpeedModifier(this);
            creature.brain.RemoveNoStandUpModifier(this);
        }

        private void Weaken(float speed, Effect effect)
        {
            stage++;
            creature.locomotion.SetAllSpeedModifiers(this, speed);
            if (creature.state == Creature.State.Alive && !creature.ragdoll.standingUp) creature.ForceStagger(-creature.transform.forward, effect);
            Debug.Log($"[Arterial] weak from blood loss: {effect}");
        }

        private void Clutch(bool on)
        {
            Brain brain = creature.brain;
            if (on)
            {
                if (!Clutching)
                {
                    Clutching = true;
                    if (brain.instance != null)
                    {
                        brain.instance.StopModuleUsingAnyBodyPart();
                        brain.instance.tree?.Reset();
                    }
                    // The game picks one or both hands for this pose by what they hold.
                    creature.handLeft.TryRelease();
                    creature.handRight.TryRelease();
                    Debug.Log("[Arterial] clutches the neck");
                }
                // Every frame, because getting up, being let go or a scare resets these.
                Hold(brain, true);
            }
            else if (Clutching)
            {
                Clutching = false;
                Hold(brain, false);
            }
        }

        // The pose of being strangled, with the thinking paused as when the game makes someone cower.
        private void Hold(Brain brain, bool on)
        {
            if (creature.animator != null && creature.animator.GetBool(Brain.hashChoke) != (on || brain.isChoke)) creature.animator.SetBool(Brain.hashChoke, on || brain.isChoke);
            brain.isIncapacitated = on;
            if (brain.instance != null) brain.instance.updateTree = !on && !brain.isUnconscious;
        }

        private static bool HasHand(RagdollHand hand) => hand != null && !hand.isSliced && !hand.lowerArmPart.isSliced && !hand.upperArmPart.isSliced;
    }
}
