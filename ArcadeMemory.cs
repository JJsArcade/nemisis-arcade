namespace Nemesis.Boxing
{
    // Only Seal() mutates the policy. Pending observations cannot affect this round.
    public sealed class ArcadeMemory
    {
        public static readonly string[] Names = { "Jab", "Cross", "Low kick", "High kick", "Heat rush", "Rage hook" };
        public sealed class RoundData
        {
            public readonly int[] Used = new int[6], Hits = new int[6], Blocks = new int[6],
                Slips = new int[6], Misses = new int[6];
            public readonly int[,] Pairs = new int[6,6];
            public int Previous = -1, Total, Landed, Defended, Whiffs;
            public float Seconds;
            public string Pace {
                get {
                    if (Landed == 0) return "No clean hits";
                    return (Seconds / Landed).ToString("F1") + " s per clean hit";
                }
            }
            public string Result;
            public int Top {
                get {
                    int i = 0;
                    for (int j = 1; j < Names.Length; j++) if (Used[j] > Used[i]) i = j;
                    return i;
                }
            }
            public void Record(int move, int outcome)
            {
                Used[move]++;
                Total++;
                if (Previous >= 0) Pairs[Previous,move]++;
                Previous = move;
                if (outcome == 0) { Hits[move]++; Landed++; }
                if (outcome == 1) { Blocks[move]++; Defended++; }
                if (outcome == 2) { Slips[move]++; Defended++; }
                if (outcome == 3) { Misses[move]++; Whiffs++; }
            }
            public string Advice {
                get {
                    if (Total == 0) return "Step in with D and tap J to start attacking.";
                    if (Whiffs * 3 >= Total) return "Close the gap before striking. Use I for extra reach.";
                    if (Defended * 3 >= Total || Used[Top] * 2 >= Total)
                        return "Break the " + Names[Top].ToLowerInvariant() + " pattern. " +
                            (Top < 2 ? "Mix in a low kick with I." : "Open with J, then K.");
                    return "Block the windup, then use J and K during recovery.";
                }
            }
        }

        public readonly RoundData[] History = new RoundData[3];
        public RoundData Current = new RoundData();
        readonly int[] seen = new int[6], landed = new int[6];
        readonly int[,] pairs = new int[6,6];
        public int Completed { get; private set; }
        int total;

        public float Chance(int move)
        {
            if (Completed == 0 || seen[move] == 0) return 0;
            int prev = Current.Previous;
            int repeats = prev < 0 ? 0 : pairs[prev,move];
            float frequency = seen[move] / (float)total;
            float confidence = System.Math.Min(1f, (seen[move] + landed[move]) / 8f);
            float chance = .08f + .48f * confidence + .37f * frequency
                + (repeats >= 2 ? .14f : 0f) + (Completed == 2 ? .22f : 0f);
            return System.Math.Min(Completed == 1 ? .92f : .99f, chance);
        }

        public void Seal(float duration, string result)
        {
            Current.Seconds = duration;
            Current.Result = result;
            History[Completed++] = Current;
            total += Current.Total;
            for (int i = 0; i < Names.Length; i++)
            {
                seen[i] += Current.Used[i];
                landed[i] += Current.Hits[i];
                for (int j = 0; j < Names.Length; j++) pairs[i,j] += Current.Pairs[i,j];
            }
            Current = new RoundData();
        }
    }
}
