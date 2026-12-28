using UnityEngine;

namespace Nemesis.Boxing
{
    public partial class MatchManager
    {
        public bool Arcade { get; private set; }
        internal ArcadeMemory Memory { get; private set; }
        internal string Readout { get; private set; }
        internal bool Reviewing => Arcade && _phase == MatchState.RoundBreak && !intro.Showing;
        static readonly KeyCode[] Buttons = { KeyCode.J, KeyCode.K, KeyCode.I, KeyCode.O, KeyCode.U, KeyCode.P };
        static readonly float[] Reach = { 1.24f, 1.42f, 1.56f, 1.68f, 1.86f, 1.54f };
        static readonly float[] Damage = { 6, 11, 9, 16, 19, 28 };
        static readonly float[] Startup = { .10f, .17f, .21f, .29f, .26f, .41f };
        static readonly float[] Recovery = { .16f, .23f, .24f, .34f, .39f, .48f };
        int queued, striking, chain;
        float expires, impact, ready, enemyReady, enemyImpact, lastHit, dodgeUntil, dodgeReady;
        bool guarding, defending;
        float rivalPoseEnd;
        float counterAt;
        string enemyMove;
        int enemyPower;
        public readonly PowerMeter PlayerPower = new PowerMeter(), RivalPower = new PowerMeter();
        public string Finish { get; private set; }
        public string Threat => enemyPower == 5 ? "RAGE HOOK" : enemyPower == 4 ? "HEAT RUSH" : "INCOMING";
        public float LastImpact { get; private set; } = -10;
        public float LastSpecial { get; private set; } = -10;
        public Color ImpactColor { get; private set; }
        void Burst(BoxerController target, int power)
        {
            LastSpecial = Time.time;
            ImpactColor = power == 5 ? new Color(1,.12f,.03f) : new Color(.05f,.8f,1);
            if (target.State.IsDown) Finish = power == 5 ? "RAGE K.O.!" : "HEAT K.O.!";
            if (cameraController) cameraController.FightKick();
            if (vfx) vfx.SpawnHitSparks(target.transform.position + Vector3.up, target == red, true);
        }

        void ResetArcade()
        {
            PlayerPower.Clear();
            RivalPower.Clear();
            Finish = "";
            enemyPower = 0;
            LastImpact = LastSpecial = -10;
            if (!GetComponent<StadiumBowl>()) gameObject.AddComponent<StadiumBowl>();
            queued = striking = -1;
            rivalPoseEnd = counterAt = 0;
            chain = 0;
            enemyMove = null;
            ready = dodgeReady = dodgeUntil = 0;
            guarding = defending = false;
            Readout = "D to advance   /   A to retreat";
        }

        void ArcadeUpdate()
        {
            float now = Time.time;
            if (InIntro)
            {
                if (intro.Advance(Time.unscaledDeltaTime))
                {
                    _phase = MatchState.Idle;
                    enemyReady = now + 1.15f;
                }
                return;
            }
            if (IsMatchOver)
            {
                if (Input.GetKeyDown(KeyCode.R)) BeginMatch();
                else if (Input.GetKeyDown(KeyCode.M)) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                return;
            }
            if (_phase == MatchState.RoundBreak)
            {
                if (intro.Showing) { intro.Advance(Time.unscaledDeltaTime); return; }
                if (_round == 3)
                {
                    WinnerText = BlueRoundsWon == RedRoundsWon ? "DRAW" :
                        BlueRoundsWon > RedRoundsWon ? "YOU WIN" : "NEMESIS WINS";
                    _phase = MatchState.MatchOver;
                }
                else if ((_phaseTimer -= Time.deltaTime) <= 0 || Input.GetKeyDown(KeyCode.Return))
                {
                    _round++;
                    ResetRound();
                }
                return;
            }
            SecondsLeft = Mathf.Max(0, SecondsLeft - Time.deltaTime);
            if (SecondsLeft > 0) FightFrame(now);
            if (SecondsLeft <= 0 || blue.State.IsDown || red.State.IsDown)
            {
                Memory.Seal(RingStateSerializer.RoundSeconds - SecondsLeft,
                    BlueHp > RedHp ? "WIN" : BlueHp < RedHp ? "LOSS" : "DRAW");
                FinishRound(blue.State.IsDown || red.State.IsDown);
                _phaseTimer = 6f;
            }
        }

        void FightFrame(float now)
        {
            var b = blue.State;
            var r = red.State;
            float dt = Time.deltaTime;
            for (int i = 0; i < Buttons.Length; i++)
                if (Input.GetKeyDown(Buttons[i])) { queued = i; expires = now + .32f; }
            bool free = now >= ready;
            if (free && ready > 0 && striking < 0)
            {
                ready = 0;
                blue.PlayResolved("N_IDL", false);
            }
            if (rivalPoseEnd > 0 && now >= rivalPoseEnd && !defending && enemyMove == null && counterAt == 0)
            {
                rivalPoseEnd = 0;
                red.PlayResolved("N_IDL", false);
            }
            if (free && Input.GetKeyDown(KeyCode.Space) && now >= dodgeReady && b.stamina >= 12)
            {
                dodgeUntil = now + .24f;
                dodgeReady = now + .83f;
                ready = now + .34f;
                b.stamina -= 12;
                blue.PlayResolved("D_SLIP_L", false);
                free = false;
            }
            bool block = free && Input.GetKey(KeyCode.L) && b.guard >= 10;
            if (free && block != guarding) blue.PlayResolved(block ? "D_BLK_HI" : "N_IDL", false);
            guarding = block;
            b.stamina = Mathf.Min(100, b.stamina + dt * (free ? 23 : 10));
            if (!block) b.guard = Mathf.Min(100, b.guard + dt * 15);
            r.guard = Mathf.Min(100, r.guard + dt * 18);

            float walk = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            blue.Advance(Vector2.up * walk * (free && !block ? 1 : .26f), Vector2.right, dt);
            float gap = r.pos.x - b.pos.x;
            float approach = gap > 1.08f ? .68f : 0;
            red.Advance(Vector2.up * (enemyMove == null ? approach : 0), Vector2.left, dt);
            float center = Mathf.Clamp((b.pos.x + r.pos.x) * .5f, -RingGeometry.Clamp + .39f, RingGeometry.Clamp - .39f);
            if (r.pos.x - b.pos.x < .78f)
            {
                b.pos = new Vector2(center - .39f, 0);
                r.pos = new Vector2(center + .39f, 0);
            }
            gap = r.pos.x - b.pos.x;
            if (free && !block && queued >= 0 && now <= expires && striking < 0)
            {
                int move = queued;
                float cost = move >= 4 ? 0 : 5 + move * 2;
                if (!PlayerPower.Can(move, b.hp))
                {
                    Readout = move == 4 ? "HEAT   /   LAND FIVE CLEAN HITS" : PlayerPower.Spent ? "RAGE USED" : "RAGE   /   AVAILABLE AT 30 HP";
                    queued = -1;
                    cost = float.PositiveInfinity;
                }
                if (b.stamina >= cost)
                {
                    PlayerPower.Spend(move);
                    b.stamina -= cost;
                    striking = move;
                    queued = -1;
                    impact = now + Startup[move];
                    ready = impact + Recovery[move];
                    if (move == 4)
                    {
                        blue.PlayResolved("A_CRS", false);
                        Readout = "HEAT RUSH";
                    }
                    else if (move == 5)
                    {
                        blue.PlayResolved("A_HKR", false);
                        Readout = "RAGE HOOK";
                    }
                    else if (move < 2) blue.PlayResolved(move == 0 ? "A_JAB" : "A_CRS", false);
                    else if (blue.visualsBehaviour is AnimatedBoxerVisuals rig)
                        rig.StartKick(move == 3, Startup[move], Recovery[move]);
                    if (move != 2 && move != 3 && blue.visualsBehaviour is AnimatedBoxerVisuals attacker)
                        attacker.ScheduleStrike(move == 0 ? "A_JAB" : move == 5 ? "A_HKR" : "A_CRS",
                            impact, Startup[move], Recovery[move]);
                    if (audioController) audioController.PlayWhoosh();
                    // Only react to a committed visible strike. No access to queued keys.
                    defending = enemyPower == 0 && (enemyMove == null || enemyImpact - now > .17f) && gap <= Reach[move] && r.guard >= 8 && Random.value < Memory.Chance(move);
                    if (defending)
                    {
                        enemyMove = null;
                        _redTelegraph = false;
                        enemyReady = impact + (_round == 3 ? .02f : .10f);
                        _lastRed = _round == 3 && move != 2 && Random.value < .55f ?
                            "D_DUCK" : move == 2 ? "D_BLK_LO" : "D_BLK_HI";
                        red.PlayResolved(_lastRed, false);
                        rivalPoseEnd = enemyReady;
                    }
                }
            }
            if (striking >= 0 && now >= impact)
            {
                int m = striking;
                striking = -1;
                int outcome = gap > Reach[m] ? 3 : !defending ? 0 : _lastRed == "D_DUCK" ? 2 : 1;
                Memory.Current.Record(m, outcome);
                string name = ArcadeMemory.Names[m];
                if (outcome == 0)
                {
                    chain = now - lastHit < .76f ? chain + 1 : 1;
                    lastHit = now;
                    Deal(red, Damage[m], m == 2 ? .56f : 1.5f);
                    if (m >= 4) Burst(red, m);
                    else PlayerPower.Hit();
                    Readout = name + "   +" + Damage[m] + " DMG" + (chain > 1 ? "    /    " + chain + " HIT COMBO" : "");
                }
                else
                {
                    chain = 0;
                    if (_round == 3 && outcome != 3 && counterAt == 0)
                    {
                        counterAt = now + .24f;
                        ScheduleRivalStrike("A_JAB", counterAt, 0);
                        _redTelegraph = true;
                    }
                    if (outcome == 1) { r.guard = Mathf.Max(0,r.guard - (m >= 4 ? 40 : 8)); GuardFx(red); }
                    Readout = name + (outcome == 3 ? "   /   OUT OF RANGE" :
                        outcome == 2 ? "   /   DUCKED" : m == 2 ? "   /   LOW BLOCK" : "   /   HIGH BLOCK");
                }
                defending = false;
            }
            if (r.IsDown) return;
            if (counterAt > 0)
            {
                _redTelegraph = true;
                if (now < counterAt) return;
                counterAt = 0;
                _redTelegraph = false;
                red.PlayResolved("A_JAB", false);
                if (gap < 1.46f && now >= dodgeUntil)
                {
                    if (block) { b.guard = Mathf.Max(0, b.guard - 14); GuardFx(blue); }
                    else { Deal(blue, 7, 1.45f); RivalPower.Hit(); chain = 0; }
                }
                enemyReady = now + .48f;
            }
            else if (enemyMove != null && now >= enemyImpact)
            {
                bool heavy = enemyMove == "A_CRS";
                red.PlayResolved(enemyMove, false);
                enemyMove = null;
                _redTelegraph = false;
                if (gap <= (enemyPower == 4 ? 1.86f : enemyPower == 5 ? 1.54f : 1.45f) && now >= dodgeUntil)
                {
                    if (block) { b.guard = Mathf.Max(0, b.guard - (enemyPower >= 4 ? 40 : 22)); GuardFx(blue); }
                    else
                    {
                        Deal(blue, enemyPower >= 4 ? Damage[enemyPower] : heavy ? 14 : 8, 1.45f);
                        if (enemyPower >= 4) Burst(blue, enemyPower);
                        else RivalPower.Hit();
                        chain = 0;
                    }
                }
                enemyPower = 0;
                enemyReady = now + (1.32f - .29f * _round);
            }
            else if (!defending && enemyMove == null && now >= enemyReady && gap < 1.31f)
            {
                enemyPower = RivalPower.Rage(r.hp) ? 5 : RivalPower.Heat == 100 ? 4 : 0;
                RivalPower.Spend(enemyPower);
                enemyMove = enemyPower == 5 ? "A_HKR" : enemyPower == 4 ? "A_CRS" : Random.value < .2f * _round ? "A_CRS" : "A_JAB";
                enemyImpact = now + (enemyPower >= 4 ? .68f : .68f - .12f * _round);
                _redTelegraph = true;
                red.PlayResolved("A_HKR", true);
                ScheduleRivalStrike(enemyMove, enemyImpact, enemyPower >= 4 ? enemyPower : enemyMove == "A_CRS" ? 1 : 0);
                if (vfx) vfx.ShowTelegraph(red.transform.position + Vector3.up * 1.45f, enemyImpact - now);
            }
        }

        void ScheduleRivalStrike(string action, float at, int move)
        {
            rivalPoseEnd = at + Recovery[move];
            if (red.visualsBehaviour is AnimatedBoxerVisuals rig)
                rig.ScheduleStrike(action, at, Startup[move], Recovery[move]);
        }

        void GuardFx(BoxerController target)
        {
            if (vfx) vfx.SpawnGuardFlash(target.transform.position + Vector3.up * 1.25f);
            if (audioController) audioController.PlayBlock();
        }

        void Deal(BoxerController target, float amount, float height)
        {
            LastImpact = Time.time;
            target.State.hp = Mathf.Max(0, target.State.hp - amount);
            target.RegisterHit(amount, "hit");
            if (vfx) vfx.SpawnHitSparks(target.transform.position + Vector3.up * height, target == red, amount > 10);
            if (audioController) audioController.PlayHit(amount > 10);
            if (cameraController) cameraController.AddShake(amount * .0016f);
        }
    }
}
