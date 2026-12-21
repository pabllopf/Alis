namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Small deterministic xorshift64* generator stored by value.</summary>
    public struct Rng
    {
        /// <summary>
        /// The state
        /// </summary>
        private ulong _state;

        /// <summary>Initializes the generator with a non-zero seed.</summary>
        /// <param name="seed">Seed value.</param>
        public Rng(ulong seed)
        {
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        /// <summary>Gets the current state so it can be persisted or restored.</summary>
        public ulong State => _state;

        /// <summary>Creates a generator from a previously persisted state.</summary>
        /// <param name="state">Raw xorshift state.</param>
        /// <returns>The restored generator.</returns>
        public static Rng FromState(ulong state)
        {
            Rng rng = new Rng(1UL);
            rng._state = state == 0UL ? 0x9E3779B97F4A7C15UL : state;
            return rng;
        }

        /// <summary>Returns a non-negative random integer.</summary>
        public ulong NextULong()
        {
            ulong x = _state;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            _state = x;
            return x * 2685821657736338717UL;
        }

        /// <summary>Returns a random float in [0, 1).</summary>
        public float NextFloat() => (NextULong() >> 40) / (float) (1UL << 24);

        /// <summary>Returns a random float in [min, max).</summary>
        /// <param name="min">Inclusive minimum.</param>
        /// <param name="max">Exclusive maximum.</param>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>Returns a random integer in [min, maxExclusive).</summary>
        /// <param name="min">Inclusive minimum.</param>
        /// <param name="maxExclusive">Exclusive maximum.</param>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min)
            {
                return min;
            }

            return min + (int) (NextULong() % (ulong) (maxExclusive - min));
        }
    }
}