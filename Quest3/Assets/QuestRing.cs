using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Management;

namespace Nemesis.Boxing
{
    // Installed only by the Quest edition, before any fighter starts.
    [DefaultExecutionOrder(-200)]
    public sealed class QuestRing : MonoBehaviour
    {
        public static Vector2 Move { get; private set; }
        public static bool UseServer { get; private set; }
        MatchManager match;
        Transform origin, space, eyes;
        InputActionMap controls;
        InputAction center, start, pause, option, move, aim, head, orientation, tracking, headState;
        Hand left, right;
        bool playing, stopped, calibrated, focused = true, suspended;
        Vector3 neutral;
        Quaternion facing;

        Text title, detail, status;
        GameObject panel;
        float refresh;
        Material leather, cuff;

        public static string SparringAction(MatchManager m, int tick)
        {
            float gap = Vector2.Distance(m.blue.State.pos, m.red.State.pos);
            if (gap > 1.25f) return "M_IN";
            if (m.RedStamina < 20) return "D_BLK_HI";
            switch (tick % 9)
            {
                case 0: case 5: return "A_JAB";
                case 2: return "A_CRS";
                case 3: case 7: return "D_BLK_HI";
                case 6: return "A_BDY";
                default: return "N_IDL";
            }
        }

        InputAction Bind(string name, string path, bool button = false) =>
            controls.AddAction(name, button ? InputActionType.Button : InputActionType.Value, path);

        void Awake()
        {
            match = GetComponent<MatchManager>();
            Move = Vector2.zero;
            UseServer = false;
            if (match.aiClient) match.aiClient.autoConnect = false;
            var cam = Camera.main;
            var desktop = cam.GetComponent<BoxerCameraController>();
            desktop.enabled = false;
            desktop.SetMode(true, false);
            cam.nearClipPlane = .04f;
            cam.farClipPlane = 60;
            cam.stereoTargetEye = StereoTargetEyeMask.Both;
            cam.allowHDR = false;
            // Keep tracking independent of the desktop camera's shake, lock-on and FOV.
            var rig = new GameObject("Quest XR Origin");
            rig.SetActive(false);
            origin = rig.transform;
            space = new GameObject("Tracking space").transform;
            space.SetParent(origin, false);
            eyes = cam.transform;
            eyes.SetParent(space, false);
            eyes.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            controls = new InputActionMap("Boxing");
            head = Bind("Eyes", "<XRHMD>/centerEyePosition");
            orientation = Bind("Look", "<XRHMD>/centerEyeRotation");
            tracking = Bind("Head tracked", "<XRHMD>/isTracked", true);
            var driver = cam.gameObject.AddComponent<TrackedPoseDriver>();
            driver.positionInput = new InputActionProperty(head);
            driver.rotationInput = new InputActionProperty(orientation);
            headState = Bind("Head state","<XRHMD>/trackingState");
            driver.trackingStateInput = new InputActionProperty(headState);
            driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            var xr = rig.AddComponent<XROrigin>();
            xr.Origin = rig;
            xr.Camera = cam;
            xr.CameraFloorOffsetObject = space.gameObject;
            xr.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            xr.CameraYOffset = 0;
            const string l = "<XRController>{LeftHand}/", r = "<XRController>{RightHand}/";
            start = Bind("Start", r+"primaryButton", true);
            pause = Bind("Pause", r+"secondaryButton", true);
            center = Bind("Center", l+"primaryButton", true);
            option = Bind("Option", l+"secondaryButton", true);
            move = Bind("Step", l+"thumbstick");
            aim = Bind("Strike type", r+"thumbstick");
            var shader = Shader.Find("Standard");
            leather = new Material(shader) {color = new Color(.86f,.042f,.025f)};
            cuff = new Material(shader) {color = new Color(.085f,.105f,.14f)};
            left = new Hand(this, l, -1);
            right = new Hand(this, r, 1);
            CreateDisplay();
            controls.Enable();
            rig.SetActive(true);
            Application.onBeforeRender += RefreshHands;
        }

        void Start()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            // Only the player's tracked gloves should appear in their field of view.
            foreach (var renderer in match.blue.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            if (match.hud) match.hud.gameObject.SetActive(false);
            Debug.Log("QUEST FPP loader " + XRGeneralSettings.Instance?.Manager?.activeLoader);
        }

        void Calibrate(bool newMatch = false)
        {
            var look = Vector3.ProjectOnPlane(orientation.ReadValue<Quaternion>() * Vector3.forward, Vector3.up);
            if (look.sqrMagnitude < .05f) return;
            neutral = head.ReadValue<Vector3>();
            var direction = playing && !newMatch ? match.red.State.pos - match.blue.State.pos : Vector2.right;
            facing = Quaternion.LookRotation(new Vector3(direction.x,0,direction.y)) * Quaternion.Inverse(Quaternion.LookRotation(look));
            calibrated = true;
            left.Reset(); right.Reset();
        }

        void StopFight()
        {
            if (!playing || stopped || match.IsMatchOver) return;
            stopped = true;
            Time.timeScale = 0;
            Move = Vector2.zero;
            match.blueInput.Clear();
            left.Reset(); right.Reset();
            refresh = 0;
        }

        void OnApplicationPause(bool value) { suspended = value; if (value) StopFight(); }
        void OnApplicationFocus(bool value) { focused = value; if (!value) StopFight(); }

        void Update()
        {
            Move = Vector2.zero;
            // OpenXR may announce tracking before the first complete set of poses.
            bool headReady = tracking.IsPressed() && (headState.ReadValue<int>() & 3) == 3 && focused && !suspended;
            bool ready = headReady && left.Tracked && right.Tracked;
            if (!ready) StopFight();
            if (ready && (!calibrated || center.WasPressedThisFrame())) Calibrate();
            if (ready && calibrated)
            {
                if (!playing || match.IsMatchOver)
                {
                    if (option.WasPressedThisFrame())
                    {
                        UseServer = !UseServer;
                        if (!UseServer && match.aiClient) match.aiClient.Disconnect();
                        refresh = 0;
                    }
                    if (start.WasPressedThisFrame())
                    {
                        Calibrate(true);
                        playing = true;
                        stopped = false;
                        match.BeginMatch();
                        refresh = 0;
                    }
                }
                else if (stopped)
                {
                    if (start.WasPressedThisFrame()) { stopped = false; Time.timeScale = 1; }
                    else if (option.WasPressedThisFrame()) { Calibrate(true); stopped = false; match.BeginMatch(); }
                }
                else if (pause.WasPressedThisFrame()) StopFight();
                else if (match.CombatActive && match.blueInput.inputEnabled)
                {
                    Vector2 stick = move.ReadValue<Vector2>();
                    Move = stick.sqrMagnitude > .04f ? Vector2.ClampMagnitude(stick,1) * .55f : Vector2.zero;
                    var axis = aim.ReadValue<Vector2>();
                    bool guard = left.Guard || right.Guard;
                    string defense = guard ? (axis.y < -.45f ? "D_BLK_LO" : "D_BLK_HI") : null;
                    var forward = Vector3.ProjectOnPlane(orientation.ReadValue<Quaternion>() * Vector3.forward, Vector3.up).normalized;
                    var reference = head.ReadValue<Vector3>();
                    var a = left.Strike(reference, forward, axis);
                    var b = right.Strike(reference, forward, axis);
                    string action = option.WasPressedThisFrame()
                        ? (axis.x < -.4f ? "D_SLIP_L" : axis.x > .4f ? "D_SLIP_R" : "D_DUCK")
                        : a ?? b;
                    match.blueInput.ReadQuest(action, defense);
                }
            }
            Display(ready);
        }

        void LateUpdate()
        {
            if (!calibrated) return;
            var position = playing ? match.blue.State.pos : new Vector2(-1.2f, 0);
            // Never rotate the user's view with an AI movement or impact.
            origin.SetPositionAndRotation(new Vector3(position.x,1.64f,position.y) - facing * neutral, facing);
            RefreshHands();
        }

        void RefreshHands() { left.UpdatePose(); right.UpdatePose(); }

        void OnDestroy()
        {
            Application.onBeforeRender -= RefreshHands;
            controls?.Dispose();
            if (leather) Destroy(leather);
            if (cuff) Destroy(cuff);
            if (stopped) Time.timeScale = 1;
        }

        sealed class Hand
        {
            readonly Transform glove;
            readonly InputAction position, rotation, tracked, trigger, grip;
            readonly int side;
            readonly Extension motion = new Extension();
            public bool Tracked => tracked.IsPressed();
            public bool Guard => grip.ReadValue<float>() > .55f;
            public Hand(QuestRing ring, string path, int sign)
            {
                side = sign;
                string name = sign < 0 ? "Left" : "Right";
                position = ring.Bind(name+" position",path+"devicePosition");
                rotation = ring.Bind(name+" rotation",path+"deviceRotation");
                tracked = ring.Bind(name+" tracked",path+"isTracked",true);
                trigger = ring.Bind(name+" punch",path+"triggerPressed",true);
                grip = ring.Bind(name+" block",path+"grip");
                glove = new GameObject(name+" glove").transform;
                glove.SetParent(ring.space,false);
                Pad("Knuckles", new Vector3(0,.018f,.042f),new Vector3(.165f,.18f,.185f),ring.leather);
                Pad("Thumb", new Vector3(-sign*.064f,-.019f,.02f),new Vector3(.075f,.10f,.122f),ring.leather);
                Pad("Wrist",new Vector3(0,-.026f,-.057f),new Vector3(.143f,.135f,.118f),ring.cuff);
            }
            void Pad(string name, Vector3 offset, Vector3 scale, Material mat)
            {
                var pad = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pad.name = name;
                Destroy(pad.GetComponent<Collider>());
                pad.transform.SetParent(glove,false);
                pad.transform.localPosition = offset;
                pad.transform.localScale = scale;
                pad.GetComponent<Renderer>().sharedMaterial = mat;
            }
            public void UpdatePose()
            {
                glove.gameObject.SetActive(Tracked);
                if (Tracked) glove.SetLocalPositionAndRotation(position.ReadValue<Vector3>(),rotation.ReadValue<Quaternion>());
            }
            public void Reset() => motion.Reset();
            public string Strike(Vector3 reference, Vector3 forward, Vector2 axis)
            {
                float reach = Vector3.Dot(forward, position.ReadValue<Vector3>() - reference);
                bool swing = motion.Sample(reach, Time.unscaledDeltaTime);
                if (!swing && !trigger.WasPressedThisFrame()) return null;
                return StrikeName(side, axis);
            }
        }

        public static string StrikeName(int side, Vector2 aim)
        {
            if (aim.y > .5f) return "A_UPP";
            if (aim.y < -.5f) return "A_BDY";
            if (Mathf.Abs(aim.x) > .5f) return side < 0 ? "A_HKL" : "A_HKR";
            return side < 0 ? "A_JAB" : "A_CRS";
        }

        public sealed class Extension
        {
            bool armed;
            float previous;
            public void Reset() { armed = false; }
            public bool Sample(float depth, float dt)
            {
                float speed = (depth - previous) / Mathf.Max(.001f,dt);
                previous = depth;
                if (dt > .1f) { Reset(); return false; }
                if (depth < .29f) armed = true;
                if (!armed || depth < .38f || speed < .48f) return false;
                armed = false;
                return true;
            }
        }

        void CreateDisplay()
        {
            var canvas = new GameObject("Quest display", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eyes.GetComponent<Camera>();
            canvas.transform.SetParent(eyes,false);
            canvas.transform.localPosition = Vector3.forward * 1.25f;
            canvas.transform.localScale = Vector3.one * .001f;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1300,920);
            panel = new GameObject("Instructions",typeof(Image));
            panel.transform.SetParent(canvas.transform,false);
            panel.GetComponent<Image>().color = new Color(.018f,.03f,.065f,.96f);
            ((RectTransform)panel.transform).sizeDelta = new Vector2(1200,545);
            title = Label(panel.transform,166,62,100);
            title.color = new Color(1,.72f,.24f);
            detail = Label(panel.transform,-52,34,336);
            status = Label(canvas.transform,400,32,102);
        }

        static Text Label(Transform parent,float y,int size,int height)
        {
            var label = new GameObject("Text",typeof(Text),typeof(Outline)).GetComponent<Text>();
            label.transform.SetParent(parent,false);
            label.rectTransform.sizeDelta = new Vector2(1170,height);
            label.rectTransform.anchoredPosition = new Vector2(0,y);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.GetComponent<Outline>().effectColor = Color.black;
            return label;
        }

        void Display(bool ready)
        {
            if (Time.unscaledTime < refresh) return;
            refresh = Time.unscaledTime + .1f;
            bool menu = !playing || stopped || match.IsMatchOver || !ready;
            panel.SetActive(menu);
            // Keep instructions in front of a close opponent while paused.
            bool close = menu && playing && Vector2.Distance(match.blue.State.pos, match.red.State.pos) < 1.65f;
            panel.transform.localPosition = new Vector3(0,0,close ? -710 : 0);
            panel.transform.localScale = Vector3.one * (close ? .432f : 1f);
            status.enabled = !menu;
            if (!menu)
            {
                status.text = $"YOU  {match.BlueHp:0}      ROUND {match.Round}     {Mathf.CeilToInt(match.SecondsLeft)}s      RIVAL  {match.RedHp:0}\n" +
                    (match.InIntro ? "GET READY" : !match.CombatActive ? "END OF ROUND" :
                     match.RedWindup ? "GUARD" : $"Stamina {match.BlueStamina:0}     Guard {match.BlueGuard:0}     B  Pause") +
                    (UseServer ? (match.ServerUp ? "     USB AI" : "     LOCAL FALLBACK") : "");
                return;
            }
            title.text = !ready ? "TRACKING" : stopped ? "PAUSED" : match.IsMatchOver ?
                (match.BlueRoundsWon == match.RedRoundsWon ? "DRAW" : match.BlueRoundsWon > match.RedRoundsWon ? "YOU WIN" : "RIVAL WINS") :
                "NEMESIS   /   BOXING";
            string mode = UseServer ? "USB AI with local fallback" : "Local sparring";
            detail.text = !ready ? "Wear the headset and wake both Touch controllers.\nPress X to center once tracking returns." :
                (stopped ? "A   Resume      Y   Restart      X   Center" :
                $"A   {(playing ? "Rematch" : "Start")}      X   Center      Y   {mode}") +
                "\n\nLeft stick   Step      Grips   Guard      B   Pause\nLeft / right trigger   Jab / cross, or extend a glove" +
                "\nRight stick   Up for uppercut, down for body, side for hook\nY   Duck or slip with stick      X   Recenter";
        }
    }
}
