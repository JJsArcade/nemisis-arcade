namespace Nemesis.Boxing
{
    public sealed class PowerMeter
    {
        public int Heat { get; private set; }
        public bool Spent { get; private set; }
        public void Clear() { Heat = 0; Spent = false; }
        public void Hit() => Heat = System.Math.Min(100, Heat + 20);
        public bool Rage(float hp) => !Spent && hp > 0 && hp <= 30;
        public bool Can(int move, float hp) => move == 4 ? Heat == 100 : move == 5 ? Rage(hp) : true;
        public void Spend(int move)
        {
            if (move == 4) Heat = 0;
            if (move == 5) Spent = true;
        }
    }
}
