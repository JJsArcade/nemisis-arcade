using UnityEngine;
using UnityEngine.UI;
using static Nemesis.Boxing.ArenaUI;

namespace Nemesis.Boxing
{
    public class ArenaHud : MonoBehaviour
    {
        private static readonly Color Blue = new Color32(59, 130, 246, 255);
        private static readonly Color Red = new Color32(239, 68, 68, 255);
        private static readonly Color Panel = new Color32(11, 15, 25, 238);
        private static readonly Vector2 Center = Vector2.one * .5f;

        private MatchManager _match;
        private FighterPanel _blue, _red;
        private Text _round, _clock, _camera, _network, _tokens, _rope;
        private GameObject _help, _leftFlank, _rightFlank;
        private Image _flash;
        private CombatRosette _rosette;
        private Transform report;
        private Text strip;
        private int shown = -1;
        private int _resetSerial = -1;

        private sealed class FighterPanel
        {
            private readonly FighterMeters _meters;
            private readonly Text _number, _stamina, _guard;
            private readonly Image[] _pips = new Image[3];
            private readonly Image[] _halos = new Image[3];
            public readonly Text Style;

            public FighterPanel(Transform parent, bool red)
            {
                Color tint = red ? Red : Blue;
                var align = red ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                var anchor = red ? Vector2.one : Vector2.up;
                var panel = Block(parent, red ? "RedPanel" : "BluePanel", Panel,
                    red ? -32 : 32, -24, 802, 146, anchor).transform;
                Block(panel, "Corner", tint, 0, 0, 802, 4);
                Label(panel, "Name", red ? "RED // NEMESIS" : "BLUE // YOU", 25, Color.white,
                    20, -8, 762, 36, align);
                if (red)
                {
                    var badge = Block(panel, "AI", Slate, 380, -13, 152, 28);
                    Style = Label(badge.transform, "Style", "ADAPTIVE", 17, Amber, 0, 0, 152, 28);
                }

                for (int i = 0; i < _pips.Length; i++)
                {
                    float x = (red ? -1 : 1) * (316 + i * 31);
                    _halos[i] = Block(panel, "Win " + (i + 1), Muted, x, 47, 17, 17, Center);
                    _halos[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                    _pips[i] = Block(_halos[i].transform, "Diamond", Navy, 0, 0, 13, 13, Center);
                }

                float xLabel = red ? 690 : 20;
                Label(panel, "HP", "HP", 21, Color.white, xLabel, -48, 92, 30, align);
                _number = Label(panel, "Health", "100", 23, Color.white, red ? 682 : 54, -48, 66, 30, align);
                _stamina = Label(panel, "Stamina", "STAMINA", 17, Muted, xLabel, -83, 92, 26, align);
                _guard = Label(panel, "Guard", "GUARD", 17, Muted, xLabel, -109, 92, 26, align);
                _meters = Rect(panel, "Meters", red ? 20 : 122, -48, 660, 80).gameObject.AddComponent<FighterMeters>();
                _meters.raycastTarget = false;
                _meters.mirrored = red;
                _meters.color = tint;
            }

            public void Present(float hp, float stamina, float guard, int wins, bool snap, bool gated = false)
            {
                gated |= stamina < BoxingActions.LowStaminaGate;
                _meters.Present(hp, stamina, guard, gated, snap);
                _number.text = Mathf.CeilToInt(hp).ToString();
                _stamina.color = gated ? _meters.Warning : Muted;
                _guard.color = guard < 30 ? _meters.Warning : Muted;
                _guard.text = guard < 30 ? "GUARD //" : "GUARD";
                for (int i = 0; i < _pips.Length; i++)
                {
                    _pips[i].color = i < wins ? Amber : Navy;
                    _halos[i].color = i < wins ? new Color(1f, .66f, .14f, .5f + .25f * Mathf.Sin(Time.time * 5)) : Muted;
                }
            }
        }

        public void Bind(MatchManager match)
        {
            _match = match;
            if (_round) return;
            // Replace the scene builder's serialized preview with live elements.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            if (!TryGetComponent(out Canvas canvas)) canvas = gameObject.AddComponent<Canvas>();
            if (Application.isPlaying) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (!TryGetComponent(out CanvasScaler scaler)) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            _flash = Block(transform, "Damage", Color.clear, 0, 0, 0, 0, Center);
            _flash.rectTransform.anchorMin = Vector2.zero;
            _flash.rectTransform.anchorMax = Vector2.one;
            _rosette = Rect(transform, "Combat Rosette", 0, 0, 200, 200, Center).gameObject.AddComponent<CombatRosette>();
            _rosette.raycastTarget = false;

            var top = Rect(transform, "Fight HUD", 0, 0, 1920, 170, new Vector2(.5f, 1));
            _blue = new FighterPanel(top, false);
            _red = new FighterPanel(top, true);
            var clock = Block(top, "ClockPanel", Navy, 846, -24, 228, 146).transform;
            Block(clock, "Accent", Amber, 0, 0, 228, 4);
            _round = Label(clock, "Round", "ROUND 1 / 3", 22, Amber, 0, -10, 228, 29);
            _clock = Label(clock, "Clock", "1:30", 64, Color.white, 0, -35, 228, 71);
            var cam = Block(clock, "Camera", Slate, 30, -108, 168, 28);
            _camera = Label(cam.transform, "Mode", "CAM: FPP   [V]", 17, Muted, 0, 0, 168, 28);

            var info = Block(transform, "Link", Panel, 28, 20, 474, 62, Vector2.zero).transform;
            _network = Label(info, "Network", "", 16, Muted, 14, -5, 446, 25, TextAnchor.MiddleLeft);
            _tokens = Label(info, "Tokens", "", 15, Color.white, 14, -30, 446, 26, TextAnchor.MiddleLeft);
            var hint = Block(transform, "Keys", Panel, -28, 20, 286, 38, Vector2.right);
            Label(hint.transform, "Hint", "[H] CONTROLS     [ESC] PAUSE", 16, Muted, 0, 0, 286, 38);
            _help = Block(transform, "Controls", Navy, -28, 66, 536, 292, Vector2.right).gameObject;
            Label(_help.transform, "Bindings", MenuSettings.Fpp ? PauseMenu.Bindings : PauseMenu.ArcadeKeys, 19, Color.white, 20, -10, 496, 272, TextAnchor.MiddleLeft);
            _help.SetActive(false);

            var banner = Block(transform, "RopeDanger", Red, 0, 22, 564, 42, new Vector2(.5f, 0));
            _rope = Label(banner.transform, "Warning", "", 19, Color.white, 0, 0, 564, 42);
            banner.gameObject.SetActive(false);
            _leftFlank = Flank(false);
            _rightFlank = Flank(true);
        }

        void ArcadePanel()
        {
            _red.Style.text = _match.Round == 1 ? "OBSERVE" : _match.Round == 2 ? "ADAPT" : "COUNTER";
            _network.text = "ROUND MEMORY     /     " + _match.Memory.Completed + " COMPLETED";
            _network.color = Amber;
            _tokens.text = _match.Readout;
            _rosette.enabled = false;
            if (!strip)
            {
                var bg = Block(transform, "Arcade keys", Panel, 0, 34, 855, 54, new Vector2(.5f, 0));
                strip = Label(bg.transform, "Moves", "", 21, Color.white, 0, 0, 855, 54);
            }
            strip.text = _match.RedWindup ? "INCOMING    /    HOLD L TO BLOCK    OR    TAP SPACE TO SLIP" :
                "A D   Move      J   Jab      K   Cross      I   Low kick      O   High kick      L   Guard      SPACE   Slip";
            strip.color = _match.RedWindup ? Amber : Color.white;
            bool final = _match.IsMatchOver;
            bool visible = final || (_match.Reviewing && _match.Round < 3);
            if (!visible)
            {
                if (report) report.gameObject.SetActive(false);
                shown = -1;
                return;
            }
            if (shown == _match.Round) return;
            shown = _match.Round;
            if (report) Destroy(report.gameObject);
            report = Block(transform, "Corner report", Navy, 0, -42, 1490, 674, Center).transform;
            Block(report, "Gold", Amber, 0, 0, 1490, 5);
            string title = final ? _match.WinnerText + "     /     " + _match.BlueRoundsWon + "  -  " + _match.RedRoundsWon :
                "ROUND " + shown + "    /    CORNER REPORT";
            Label(report, "Result", title, 37, Color.white, 36, -18, 1418, 60, TextAnchor.MiddleLeft);
            int first = final ? 0 : shown - 1;
            for (int i = first; i < shown; i++)
            {
                var data = _match.Memory.History[i];
                var card = Block(report, "Round", Slate, 34 + (i-first)*480, -98, 462, 460).transform;
                Label(card, "Clock", $"R{i+1}   {data.Result}    {data.Seconds:F1} s    /    {data.Pace}", 20, Amber, 20, -12, 422, 48, TextAnchor.MiddleLeft);
                Label(card, "Summary", $"{data.Landed} landed   /   {data.Defended} defended   /   {data.Whiffs} missed", 19, Color.white, 20, -66, 422, 36, TextAnchor.MiddleLeft);
                string[] headers = { "Move", "Used", "Hit", "Block", "Duck" };
                for (int c = 0; c < 5; c++)
                {
                    int x = c == 0 ? 20 : 66 + c * 76;
                    int width = c == 0 ? 122 : 72;
                    var align = c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                    Label(card, "Column", headers[c], 18, Muted, x, -119, width, 28, align);
                    for (int j = 0; j < ArcadeMemory.Names.Length; j++)
                    {
                        string value = c == 0 ? ArcadeMemory.Names[j] :
                            (c == 1 ? data.Used[j] : c == 2 ? data.Hits[j] : c == 3 ? data.Blocks[j] : data.Slips[j]).ToString();
                        Label(card, "Value", value, 21, data.Used[j] > 0 && j == data.Top ? Amber : Color.white,
                            x, -148 - j * 29, width, 34, align);
                    }
                }
                Block(card, "Rule", Muted, 20, -330, 422, 1);
                Label(card, "Coach", data.Advice, 22, Color.white, 20, -346, 422, 100, TextAnchor.UpperLeft);
            }
            if (!final)
            {
                Label(report, "Next", "NEXT ROUND     /     DEFENSE CHANCE", 26, Amber, 572, -120, 830, 50, TextAnchor.MiddleLeft);
                for (int j = 0; j < ArcadeMemory.Names.Length; j++)
                {
                    float risk = _match.Memory.Chance(j);
                    int y = -178 - j*49;
                    Label(report, "Attack", ArcadeMemory.Names[j], 22, Color.white, 572, y, 156, 38, TextAnchor.MiddleLeft);
                    Block(report, "Track", Slate, 740, y-11, 510, 16);
                    Block(report, "Learned", Amber, 740, y-11, 510*risk, 16);
                    Label(report, "Rate", $"{risk*100:F0}%", 22, Color.white, 1260, y, 112, 38);
                }
                Label(report, "Note", "Opening odds when in range. Repeated sequences can raise them.", 21, Muted, 572, -483, 870, 60, TextAnchor.MiddleLeft);
            }
            Label(report, "Actions", final ? "[R]   FRESH MATCH          [M]   MAIN MENU" :
                "NEXT ROUND IN A FEW SECONDS          [ENTER]   CONTINUE", 22, Amber, 0, -580, 1490, 68);
        }

        private GameObject Flank(bool right)
        {
            var strip = Block(transform, "Flank", Red, right ? -14 : 14, 0, 44, 180, new Vector2(right ? 1 : 0, .5f));
            Label(strip.transform, "Warning", (right ? ">" : "<") + "\nF\nL\nA\nN\nK", 20, Color.white, 0, 0, 44, 180);
            strip.gameObject.SetActive(false);
            return strip.gameObject;
        }

        private void Start()
        {
            if (!_match) Bind(FindAnyObjectByType<MatchManager>());
        }

        public void ApplyPreviewValues()
        {
            if (!_round) return;
            _blue.Present(88, 72, 92, 0, true);
            _red.Present(79, 76, 86, 0, true);
            _network.text = "AI ONLINE    RTT 6.4 ms";
            _tokens.text = "BLUE  A_JAB      RED  D_BLK_HI";
            UpdateCamera();
        }

        private bool UpdateCamera()
        {
            bool fpp = _match && _match.cameraController && _match.cameraController.IsFpp;
            _camera.text = fpp ? "CAM: FPP   [V]" : "CAM: 3PP   [V]";
            return fpp;
        }

        private void LateUpdate()
        {
            if (!_match || !_round) return;
            bool reset = _resetSerial != _match.ResetSerial;
            _resetSerial = _match.ResetSerial;
            if (reset) _help.SetActive(false);
            if (Time.timeScale > 0 && Input.GetKeyDown(KeyCode.H)) _help.SetActive(!_help.activeSelf);

            string[] obs = _match.LastObs;
            _blue.Present(_match.BlueHp, _match.BlueStamina, _match.BlueGuard, _match.BlueRoundsWon, reset);
            _red.Present(_match.RedHp, _match.RedStamina, _match.RedGuard, _match.RedRoundsWon, reset,
                obs != null && obs.Length > 3 && obs[3] == "RS_LOW");
            _red.Style.text = _match.RedStyle.Replace("STYLE_", "");
            _round.text = "ROUND " + _match.Round + " / " + _match.Rounds;
            int seconds = Mathf.CeilToInt(Mathf.Max(0, _match.SecondsLeft));
            _clock.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
            _clock.color = _match.SecondsLeft < 15 ? Color.Lerp(Red, Color.white, .3f + .3f * Mathf.Sin(Time.time * 10)) : Color.white;
            bool fpp = UpdateCamera();

            if (_match.Arcade) { ArcadePanel(); return; }
            float rtt = _match.aiClient ? _match.aiClient.LastRttMs : 0;
            _network.text = _match.ServerUp ? $"AI ONLINE    RTT {rtt:F1} ms" : "AI OFFLINE   /   FALLBACK";
            _network.color = _match.ServerUp ? Muted : Amber;
            _tokens.text = $"BLUE  {_match.LastBlueAction}      RED  {_match.LastRedAction}" + (_match.RedWindup ? "   [WINDUP]" : "");

            _flash.color = new Color(.95f, .12f, .08f, _match.vfx ? _match.vfx.DamageFlash * .28f : 0);
            string ring = obs != null && obs.Length > 1 ? obs[1] : null;
            string angle = obs != null && obs.Length > 2 ? obs[2] : null;
            _rope.transform.parent.gameObject.SetActive(fpp && (ring == "R_BLUE_ROPE" || ring == "R_BLUE_CORNER"));
            _rope.text = ring == "R_BLUE_CORNER" ? "TRAPPED IN CORNER   /   PIVOT OR CIRCLE OUT" : "BACK AGAINST ROPES";
            _leftFlank.SetActive(fpp && angle == "ANG_R_FLANK_L");
            _rightFlank.SetActive(fpp && angle == "ANG_R_FLANK_R");

            _rosette.enabled = _match.CombatActive && Time.timeScale > 0 && _match.blueInput && _match.cameraController;
            if (!_rosette.enabled) return;
            _rosette.Present(_match.blueInput, _match.LastBlueAction);
            Camera cam = _match.cameraController.GetComponent<Camera>();
            Vector3 target = cam.WorldToViewportPoint(_match.red.transform.position + Vector3.up * 1.24f);
            Vector2 anchor = new Vector2(Mathf.Clamp(target.x, .08f, .92f), Mathf.Clamp(target.y, .18f, .74f));
            _rosette.rectTransform.anchorMin = _rosette.rectTransform.anchorMax = anchor;
            _rosette.rectTransform.anchoredPosition = Vector2.zero;
        }
    }
}
