using System;

namespace Arterial
{
    /// <summary>One victim's heartbeat. Plain maths with no game types, so tests can run it.</summary>
    public class Heart
    {
        private const float FastBpm = 120f, SlowBpm = 35f;
        private const float LossPerBeat = 0.05f; // share of the blood left that one open artery loses each beat
        private const float DeathSeconds = 12f; // how long a full heart keeps going after a killing blow
        private const float Empty = 0.1f; // the heart stops here
        private const float Squeeze = 0.35f; // share of each beat that pushes blood out

        private float blood = 1f, phase;

        public bool Stopped => blood <= Empty;

        /// <summary>1 with all blood left, 0 when the heart stops.</summary>
        public float Strength => Math.Max(0f, (blood - Empty) / (1f - Empty));

        public float Bpm => Stopped ? 0f : SlowBpm + (FastBpm - SlowBpm) * Strength;

        public void Stop() => blood = 0f;

        /// <summary>
        /// Moves on by some seconds. Arteries: how many are open, where a pressed one counts as part of one.
        /// Duration: how many times longer the blood lasts. Returns how hard blood is pushed out right now, 0 to 1.
        /// </summary>
        public float Tick(float seconds, float arteries, bool dead, float duration = 1f)
        {
            if (dead) blood -= seconds / (DeathSeconds * duration);
            if (Stopped) return 0f;
            phase += seconds * Bpm / 60f;
            if (phase >= 1f)
            {
                phase %= 1f;
                blood *= (float)Math.Pow(1f - LossPerBeat, arteries / duration);
            }
            return phase < Squeeze ? (float)Math.Sin(Math.PI * phase / Squeeze) * (0.35f + 0.65f * Strength) : 0f;
        }
    }
}
