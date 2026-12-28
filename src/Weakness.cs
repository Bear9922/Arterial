using ThunderRoad;
using UnityEngine;
using Effect = ThunderRoad.BrainModuleHitReaction.PushBehaviour.Effect;

namespace Arterial
{
    /// <summary>What blood loss does to a living enemy: slower, staggering, down, dead. With a cut neck: hands on it, down on the knees.</summary>
    internal class Weakness
    {
        private const float Dizzy = 0.3f, Reeling = 0.55f, Collapse = 0.8f; // share of the blood lost
        private const float DizzySpeed = 0.7f, ReelingSpeed = 0.45f;
        // One of the game's deaths: down on both knees, then on the face. It is slowed, and stopped on the knees after sagging a little.
        private const string KneelClip = "Bas.Animation.Death_KneelForward";
        private const float KneelDelay = 1f, KneelSpeed = 0.4f, SagSpeed = 0.03f;
        private const float KneesDown = 1.65f, Sagged = 1.85f; // seconds into the clip
        private const float RaiseSeconds = 0.4f; // for the hands to get to the neck
        private const float SpareSeconds = 0.5f, SpareHealth = 0.5f; // one swing makes many hits, and together they may not take more than this

        private readonly Creature creature;
        private float strength = 1f; // of the heart, at the last look
        private int stage;
        private float cutAt = -100f, clutchedAt;
        private bool kneeling;
        private float kneelTime;
        private Transform leftSpot, rightSpot; // where the wrists go

        private static bool requested;
        private static AnimationClip kneel;

        /// <summary>Whether both hands are on the neck.</summary>
        public bool Clutching { get; private set; }

        public Weakness(Creature creature)
        {
            this.creature = creature;
            if (requested) return;
            requested = true;
            Catalog.LoadAssetAsync<AnimationClip>(KneelClip, clip => kneel = clip, "Arterial");
        }

        public void Update(float heartStrength, bool neckOpen)
        {
            float lost = strength - heartStrength;
            strength = heartStrength;
            if (creature.isKilled) return;
            float damage = Settings.Damage * creature.GetDamageMultiplier(); // the game makes some people unhurtable with this
            Clutch(neckOpen && damage > 0f && HasHand(creature.handLeft) && HasHand(creature.handRight));
            if (damage <= 0f) return;

            float weak = (1f - strength) * damage;
            if (Clutching) Kneel(); // a stagger would pull them back up
            else if (stage == 0 && weak >= Dizzy) Weaken(DizzySpeed, Effect.StaggerMedium);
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

        /// <summary>Call when the neck is cut open: the swing that does it leaves them alive to bleed out.</summary>
        public void NeckCut()
        {
            if (!Clutching && !creature.isKilled) cutAt = Time.time;
        }

        /// <summary>Lowers the damage of a hit that belongs to the swing that cut the neck.</summary>
        public void Spare(CollisionInstance hit)
        {
            float multiplier = creature.GetDamageMultiplier();
            if (Time.time - cutAt > SpareSeconds || Settings.Damage * multiplier <= 0f) return;
            float most = (creature.currentHealth - creature.maxHealth * SpareHealth) / multiplier;
            // Not zero, because then the game skips its reaction to the hit.
            hit.damageStruct.damage = Mathf.Min(hit.damageStruct.damage, Mathf.Max(0.01f, most));
        }

        /// <summary>Gives the enemy back to the game. Bodies are reused for later enemies, so nothing may stay behind.</summary>
        public void Release(bool dying = false)
        {
            if (creature == null) return;
            // Limp, or the game plays a death that starts on their feet.
            if (dying && kneeling) creature.ragdoll.SetState(Ragdoll.State.Inert);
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
                    clutchedAt = Time.time;
                    if (brain.instance != null)
                    {
                        brain.instance.StopModuleUsingAnyBodyPart();
                        brain.instance.tree?.Reset();
                    }
                    leftSpot = new GameObject("Arterial left hand").transform;
                    rightSpot = new GameObject("Arterial right hand").transform;
                    Debug.Log("[Arterial] clutches the neck");
                }
                // Every frame, because a weapon may be halfway out, and being let go or a scare resets the rest.
                if (creature.handLeft.grabbedHandle != null) creature.handLeft.TryRelease();
                if (creature.handRight.grabbedHandle != null) creature.handRight.TryRelease();
                Pause(brain, true);
                Place(leftSpot, -0.07f, -0.09f);
                Place(rightSpot, 0.07f, -0.12f);
                Raise(Side.Left, leftSpot, creature.ragdoll.ik.handLeftTarget);
                Raise(Side.Right, rightSpot, creature.ragdoll.ik.handRightTarget);
            }
            else if (Clutching)
            {
                Clutching = false;
                if (kneeling)
                {
                    kneeling = false;
                    kneelTime = 0f;
                    creature.StopAnimation(true);
                    if (stage < 3) creature.brain.RemoveNoStandUpModifier(this);
                }
                Pause(brain, false);
                Lower(Side.Left, leftSpot, creature.ragdoll.ik.handLeftTarget);
                Lower(Side.Right, rightSpot, creature.ragdoll.ik.handRightTarget);
            }
        }

        // Sinks to the knees and stays there. Starts over when a hit has broken it off.
        private void Kneel()
        {
            if (kneel == null || Time.time - clutchedAt < KneelDelay || creature.state != Creature.State.Alive || creature.ragdoll.standingUp) return;
            if (!kneeling || !creature.isPlayingDynamicAnimation)
            {
                if (!kneeling) Debug.Log("[Arterial] sinks to the knees");
                kneeling = true;
                kneelTime = 0f;
                creature.brain.AddNoStandUpModifier(this); // knocked over from here, they stay down
                creature.PlayAnimation(kneel, false, KneelSpeed);
            }
            else
            {
                float speed = kneelTime < KneesDown ? KneelSpeed : kneelTime < Sagged ? SagSpeed : 0f;
                kneelTime += Time.deltaTime * speed;
                creature.animator.SetFloat(Creature.hashDynamicSpeedMultiplier, speed);
            }
        }

        // The thinking stops, as when the game makes someone cower.
        private static void Pause(Brain brain, bool on)
        {
            brain.isIncapacitated = on;
            if (brain.instance != null) brain.instance.updateTree = !on && !brain.isUnconscious;
        }

        // Puts a wrist in front of the throat. On the knees the head hangs forward, so the hands go higher up the neck.
        private void Place(Transform spot, float right, float up)
        {
            Transform neck = creature.ragdoll.GetPart(RagdollPart.Type.Neck).bone.animation, head = creature.ragdoll.headPart.bone.animation;
            Vector3 upward = (head.position - neck.position).normalized, rightward = Vector3.ProjectOnPlane(creature.transform.right, upward).normalized;
            up += 0.04f * Mathf.Clamp01(kneelTime / KneesDown);
            spot.position = neck.position + Vector3.Cross(rightward, upward) * 0.1f + rightward * right + upward * up;
        }

        // The game steers the hand itself while someone holds that arm, and lets go of it afterwards.
        private void Raise(Side side, Transform spot, Transform target)
        {
            IkController ik = creature.ragdoll.ik;
            if (target == null)
            {
                ik.SetHandAnchor(side, spot);
                ik.SetHandState(side, true, false);
            }
            else if (target != spot) return;
            ik.SetHandWeight(side, Mathf.Clamp01((Time.time - clutchedAt) / RaiseSeconds), 0f);
        }

        private void Lower(Side side, Transform spot, Transform target)
        {
            if (target == spot) creature.ragdoll.ik.SetHandAnchor(side, null);
            if (spot != null) Object.Destroy(spot.gameObject);
        }

        private static bool HasHand(RagdollHand hand) => hand != null && !hand.isSliced && !hand.lowerArmPart.isSliced && !hand.upperArmPart.isSliced;
    }
}
