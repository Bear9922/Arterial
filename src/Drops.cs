using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace Arterial
{
    /// <summary>All flying blood: one particle system made from the drops of the game's own bleeding effect.</summary>
    public class Drops : MonoBehaviour
    {
        private const string Prefab = "Bas.Particle.Bleeding.Flesh";
        private const float StainDelay = 0.1f, MaxFloorAngle = 45f;

        private static bool requested;
        private static ParticleSystem system;

        private readonly List<ParticleCollisionEvent> landed = new List<ParticleCollisionEvent>();
        private EffectData stain;
        private float nextStain;

        /// <summary>Lets out this many drops per second for the current frame.</summary>
        public static void Emit(Vector3 position, Vector3 direction, float perSecond, float speed, float spread)
        {
            if (!requested)
            {
                requested = true;
                Catalog.LoadAssetAsync<GameObject>(Prefab, Create, "Arterial");
            }
            if (system == null) return;
            int count = Mathf.FloorToInt(perSecond * Time.deltaTime + Random.value);
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = (direction + Random.insideUnitSphere * spread) * (speed * Random.Range(0.8f, 1f));
                system.Emit(new ParticleSystem.EmitParams
                {
                    // Spread along the path of this frame, or the stream shows as clumps.
                    position = position + velocity * (Random.value * Time.deltaTime),
                    velocity = velocity,
                    startSize = Random.Range(0.008f, 0.022f),
                    startLifetime = 2f
                }, 1);
            }
        }

        private static void Create(GameObject prefab)
        {
            Transform drop = prefab != null ? prefab.transform.Find("Drop") : null;
            if (drop == null)
            {
                Debug.LogError($"[Arterial] The game's '{Prefab}' effect has no 'Drop' part, so there is no blood to show.");
                return;
            }
            GameObject copy = Instantiate(drop.gameObject);
            copy.name = "Arterial drops";
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.transform.localScale = Vector3.one;
            DontDestroyOnLoad(copy);
            Destroy(copy.GetComponent<EffectParticleChild>());

            var particles = copy.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;
            main.maxParticles = 3000;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = false;
            ParticleSystem.CollisionModule collision = particles.collision;
            collision.collidesWith = 1; // only the level: on bodies, drops would die on the wound they came from
            collision.quality = ParticleSystemCollisionQuality.Low;
            collision.sendCollisionMessages = true;
            var look = copy.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.035f;
            look.lengthScale = 1.2f;

            copy.AddComponent<Drops>();
            particles.Play();
            system = particles;
            Debug.Log("[Arterial] Blood drops ready.");
        }

        private void OnParticleCollision(GameObject other)
        {
            if (Time.time < nextStain) return;
            int count = system.GetCollisionEvents(other, landed);
            for (int i = 0; i < count; i++)
            {
                Vector3 normal = landed[i].normal;
                if (Vector3.Angle(normal, Vector3.up) > MaxFloorAngle) continue;
                stain = stain ?? Catalog.GetData<EffectData>("DropBlood");
                if (stain == null) return;
                nextStain = Time.time + StainDelay;
                EffectInstance effect = stain.Spawn(landed[i].intersection, Quaternion.AngleAxis(Random.Range(0f, 360f), normal) * Quaternion.LookRotation(normal), null, null, true, null, false, 1f, 1f);
                effect.SetIntensity(Random.value);
                effect.Play();
                return;
            }
        }
    }
}
