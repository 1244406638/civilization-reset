using System;

namespace CivilizationReset
{
    // M1 local prototype. Never writes account rewards, ranking or campaign progress.
    public sealed class LocalRound
    {
        public const float Duration = 300f;
        public float Remaining { get; private set; } = Duration;
        public int Collected { get; private set; }
        public bool Finished { get; private set; }
        public bool Abandoned { get; private set; }
        private readonly bool[] collected = new bool[3];
        public void Tick(float seconds)
        {
            if (Finished || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            Remaining = Math.Max(0, Remaining - seconds);
            if (Remaining == 0) Finished = true;
        }
        public bool Collect(int index)
        {
            if (Finished || index < 0 || index >= collected.Length || collected[index]) return false;
            collected[index] = true; Collected++; return true;
        }
        public bool IsCollected(int index) { return index >= 0 && index < 3 && collected[index]; }
        public void Abandon() { if (!Finished) { Abandoned = true; Finished = true; } }
    }
}
