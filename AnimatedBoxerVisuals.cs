// Drives a rigged boxer's AnimatorController (and optional FPP viewmodel
// Animator) from the 9-token combat loop via IBoxerVisuals.
using System.Collections.Generic;
using UnityEngine;

namespace Nemesis.Boxing
{
    public class AnimatedBoxerVisuals : MonoBehaviour, IBoxerVisuals
    {
        public Animator bodyAnimator;
        public Animator fppAnimator;
        public float floorY = 0f;
        public float moveSharpness = 12f;
        public float turnSharpness = 10f;
        public Color baseTint = Color.white;
        public Color telegraphTint = new Color(1f, 0.45f, 0.2f);
        public Color hitstunTint = new Color(1f, 0.35f, 0.3f);

        private Transform leftToe, rightToe;
        private float baseHeight;
        private BoxerFootwork footwork;
        private Transform chest, head;
        private float recoil;
        private Quaternion chestPose, headPose;
        private bool recoiling;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private float _hitFlash;
        private float _telegraph;
        private float _lungeOffset;
        private Vector2 _locomotion;
        private string _lastState = "Idle";

        private static readonly Dictionary<string, string> ActionToState = new Dictionary<string, string>
        {
            { "N_IDL", "Idle" },
            { "M_IN", "StepIn" },
            { "M_OUT", "StepOut" },
            { "M_CL", "CircleL" },
            { "M_CR", "CircleR" },
            { "M_DASH", "BackDash" },
            { "M_PIVOT_L", "PivotL" },
            { "M_PIVOT_R", "PivotR" },
            { "M_CUT_IN", "CutIn" },
            { "A_JAB", "Jab" },
            { "A_CRS", "Cross" },
            { "A_HKL", "HookL" },
            { "A_HKR", "HookR" },
            { "A_UPP", "Uppercut" },
            { "A_BDY", "BodyShot" },
            { "D_BLK_HI", "GuardHi" },
            { "D_BLK_LO", "GuardLo" },
            { "D_SLIP_L", "SlipL" },
            { "D_SLIP_R", "SlipR" },
            { "D_DUCK", "Duck" },
            { "F_FNT", "Feint" },
        };

        // Arcade damage is resolved on a gameplay clock independent of Animator transitions.
        string arcadeStrike;
        float strikeStart, strikeImpact, strikeEnd;
        public void ScheduleStrike(string action, float impact, float startup, float recovery)
        {
            arcadeStrike = ActionToState[action];
            strikeStart = impact - startup;
            strikeImpact = impact;
            strikeEnd = impact + recovery;
        }

        public void ArcadePose(out string name, out float phase)
        {
            float now = Time.time;
            name = _lastState;

            if (now < kickEnd && name != "Knockdown")
            {
                name = highKick ? "HighKick" : "LowKick";
                phase = StrikePhase(now-kickStart,kickPeak-kickStart,kickEnd-kickPeak);
                return;
            }
            if (arcadeStrike != null && now >= strikeStart && now < strikeEnd && name != "Knockdown")
            {
                name = arcadeStrike;
                phase = StrikePhase(now-strikeStart, strikeImpact-strikeStart, strikeEnd-strikeImpact);
                return;
            }
            var anim = bodyAnimator;
            var state = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
            phase = state.loop ? Mathf.Repeat(state.normalizedTime,1) : Mathf.Clamp01(state.normalizedTime);
            if (name == "Idle" && _locomotion.sqrMagnitude > .01f)
            {
                name = Mathf.Abs(_locomotion.y) >= Mathf.Abs(_locomotion.x)
                    ? (_locomotion.y > 0 ? "StepIn" : "StepOut")
                    : (_locomotion.x > 0 ? "CircleR" : "CircleL");
            }
        }
        static float StrikePhase(float elapsed,float windup,float recovery)
        {
            return elapsed < windup ? (9f/21f)*Mathf.InverseLerp(0,windup,elapsed)
                : (9f+12f*Mathf.InverseLerp(windup,windup+recovery,elapsed))/21f;
        }
        float kickStart, kickPeak, kickEnd;
        bool highKick, posed;
        Transform thigh, shin;
        Quaternion thighRest, shinRest;

        public void StartKick(bool high, float startup, float recovery)
        {
            highKick = high;
            kickStart = Time.time;
            kickPeak = kickStart + startup;
            kickEnd = kickPeak + recovery;
            PlayAction("N_IDL", false);
        }

        void RestoreKick()
        {
            if (!posed) return;
            thigh.localRotation = thighRest;
            shin.localRotation = shinRest;
            posed = false;
        }

        void PoseKick()
        {
            if (Time.time >= kickEnd || rightToe == null) return;
            Transform foot = rightToe.parent;
            shin = foot.parent;
            thigh = shin.parent;
            thighRest = thigh.localRotation;
            shinRest = shin.localRotation;
            posed = true;
            float t = Time.time < kickPeak ? Mathf.InverseLerp(kickStart, kickPeak, Time.time)
                : 1 - Mathf.InverseLerp(kickPeak, kickEnd, Time.time);
            float lift = Mathf.SmoothStep(0, 1, t);
            Vector3 forward = transform.forward;
            Vector3 up = Vector3.up;
            Vector3 upper = forward + up * (highKick ? .68f : -.12f);
            Vector3 lower = forward + up * (highKick ? .45f : -.62f);
            thigh.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(shin.position - thigh.position, upper), lift) * thigh.rotation;
            shin.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(foot.position - shin.position, lower),
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, 1, t))) * shin.rotation;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            RestoreKick();
            footwork?.Restore();
            if (!recoiling) return;
            if (chest != null) chest.localRotation = chestPose;
            if (head != null) head.localRotation = headPose;
            recoiling = false;
        }

        private void Awake()
        {
            CacheReferences();
        }

        private void CacheReferences()
        {
            if (bodyAnimator == null) bodyAnimator = GetComponentInChildren<Animator>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
        }

        public void SetOpponent(Transform opponent)
        {
            if (bodyAnimator == null) return;
            baseHeight = bodyAnimator.transform.localPosition.y;
            foreach (Transform bone in bodyAnimator.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "Spine2") chest = bone;
                if (bone.name == "Head") head = bone;
                if (bone.name == "Toe.L") leftToe = bone;
                if (bone.name == "Toe.R") rightToe = bone;
            }
            if (leftToe != null && rightToe != null) footwork = new BoxerFootwork(leftToe, rightToe);
        }

        public void ApplyState(BoxerState state, float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (_renderers == null || _block == null) CacheReferences();

            Vector3 offset = transform.forward * _lungeOffset;
            Vector2 target = RingGeometry.ClampPoint(state.pos + new Vector2(offset.x, offset.z));
            // The visual root is transform-driven. Sweep a torso-sized sphere from
            // inside the ring so the solid walls also constrain animation lunges.
            Vector3 radial = new Vector3(target.x, 0f, target.y);
            if (Physics.SphereCast(Vector3.up * (floorY + 1f), RingGeometry.BoxerRadius,
                    radial, out RaycastHit wall, radial.magnitude, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                radial = radial.normalized * wall.distance;
            transform.position = Vector3.Lerp(transform.position, radial + Vector3.up * floorY,
                1f - Mathf.Exp(-moveSharpness * deltaTime));

            if (leftToe != null && rightToe != null && !state.IsDown)
            {
                Transform model = bodyAnimator.transform;
                float ground = Mathf.Min(leftToe.position.y, rightToe.position.y);
                float desiredY = model.localPosition.y + floorY + 0.032f - ground;
                if (_lastState == "BackDash") desiredY = baseHeight;
                var local = model.localPosition;
                local.y = Mathf.Lerp(local.y, Mathf.Clamp(desiredY, baseHeight - .42f, baseHeight + .18f),
                    1f - Mathf.Exp(-28f * deltaTime));
                model.localPosition = local;
            }

            // BoxerState owns gameplay facing, including temporary pivot breaks.
            float yaw = state.yaw;
            Vector3 facing = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
            if (facing.sqrMagnitude > 0.0001f)
            {
                Quaternion desired = Quaternion.LookRotation(facing, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    desired,
                    1f - Mathf.Exp(-turnSharpness * deltaTime));
            }

            if (!state.IsDown)
            {
                footwork?.Sample(state.pos, transform.forward, deltaTime);
                PoseKick();
                // Add recoil over the current motion. A simultaneous hit cannot
                // cancel the other arm mid-punch or enqueue an Animator state.
                if (recoil > .002f && deltaTime > 0f)
                {
                    recoiling = true;
                    if (chest != null) chestPose = chest.localRotation;
                    if (head != null) headPose = head.localRotation;
                    if (chest != null) chest.rotation = Quaternion.AngleAxis(-14f * recoil, transform.right) * chest.rotation;
                    if (head != null) head.rotation = Quaternion.AngleAxis(-11f * recoil, transform.right) * head.rotation;
                    recoil *= Mathf.Exp(-17f * deltaTime);
                    if (recoil <= .002f) recoil = 0f;
                }
            }
            SetAnimatorFloat("LocomotionX", _locomotion.x, deltaTime);
            SetAnimatorFloat("LocomotionY", _locomotion.y, deltaTime);

            _lungeOffset = Mathf.MoveTowards(_lungeOffset, 0f, deltaTime * 1.4f);
            _hitFlash = Mathf.MoveTowards(_hitFlash, 0f, deltaTime * 3.5f);
            _telegraph = Mathf.MoveTowards(_telegraph, !string.IsNullOrEmpty(state.windup) ? 1f : 0f, deltaTime * 5f);

            if (state.IsDown && _lastState != "Knockdown")
            {
                CrossFadeAll("Knockdown", 0.08f);
            }

            ApplyTint();
        }

        /// <summary>Sets local locomotion blend input (X=right, Y=forward), each axis in [-1,1].</summary>
        public void SetLocomotion(Vector2 local)
        {
            _locomotion = Vector2.ClampMagnitude(local, 1f);
        }

        public void PlayAction(string action, bool telegraph)
        {
            if (TrySetLocomotionAction(action)) return;

            string stateName;
            if (telegraph && (action == "A_HKR" || action == "A_UPP"))
            {
                stateName = "Windup";
                _telegraph = 1f;
            }
            else if (!ActionToState.TryGetValue(action ?? "N_IDL", out stateName))
            {
                stateName = "Idle";
            }

            switch (action)
            {
                case "A_JAB": _lungeOffset = 0.08f; break;
                case "A_CRS": _lungeOffset = 0.14f; break;
                case "A_HKL":
                case "A_HKR": _lungeOffset = 0.12f; break;
                case "A_UPP": _lungeOffset = 0.11f; break;
                case "A_BDY": _lungeOffset = 0.10f; break;
            }

            if (stateName == "GuardHi" || stateName == "GuardLo")
            {
                if (_lastState != stateName) CrossFadeAll(stateName, 0.22f);
                return;
            }
            if (telegraph) _telegraph = 1f;
            CrossFadeAll(stateName, action == "A_JAB" ? 0.065f : 0.095f);
        }

        private bool TrySetLocomotionAction(string action)
        {
            Vector2 direction;
            switch (action)
            {
                case "M_IN": direction = Vector2.up; break;
                case "M_OUT": direction = Vector2.down; break;
                case "M_CL": direction = Vector2.left; break;
                case "M_CR": direction = Vector2.right; break;
                default: return false;
            }

            _locomotion = direction;
            // Do not restart the Idle blend tree every decision tick. A smooth
            // crossfade is needed only when returning from a discrete action.
            if (_lastState != "Idle") CrossFadeAll("Idle", 0.12f);
            return true;
        }

        public void OnHit(float damage, string outcome)
        {
            if (outcome == "hit" || outcome == "partial")
            {
                _hitFlash = Mathf.Clamp(damage, .35f, 1f);
                recoil = _hitFlash;
            }
        }

        public void ResetVisuals()
        {
            RestoreKick();
            kickEnd = 0;
            arcadeStrike = null;
            footwork?.Reset();
            recoil = 0f;
            _hitFlash = 0f;
            _telegraph = 0f;
            _lungeOffset = 0f;
            _locomotion = Vector2.zero;
            recoiling = false;
            _lastState = "Idle";
            ResetAnimator(bodyAnimator);
            ResetAnimator(fppAnimator);
            ApplyTint();
        }

        private static void ResetAnimator(Animator animator)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            animator.SetFloat("LocomotionX", 0f);
            animator.SetFloat("LocomotionY", 0f);
            animator.Play("Idle", 0, 0f);
        }

        private void CrossFadeAll(string stateName, float fadeSeconds)
        {
            if (stateName == "Idle" && _lastState == "Idle") return;
            _lastState = stateName;
            if (stateName != arcadeStrike) arcadeStrike = null;
            int hash = Animator.StringToHash(stateName);
            if (bodyAnimator != null && bodyAnimator.isActiveAndEnabled && bodyAnimator.HasState(0, hash))
            {
                bodyAnimator.CrossFadeInFixedTime(hash, fadeSeconds, 0, 0f);
            }
            if (fppAnimator != null && fppAnimator.isActiveAndEnabled && fppAnimator.HasState(0, hash))
            {
                fppAnimator.CrossFadeInFixedTime(hash, fadeSeconds, 0, 0f);
            }
        }

        private void SetAnimatorFloat(string parameter, float value, float deltaTime)
        {
            int hash = Animator.StringToHash(parameter);
            if (bodyAnimator != null && bodyAnimator.isActiveAndEnabled)
                bodyAnimator.SetFloat(hash, value, 0.10f, deltaTime);
            if (fppAnimator != null && fppAnimator.isActiveAndEnabled)
                fppAnimator.SetFloat(hash, value, 0.10f, deltaTime);
        }

        private void ApplyTint()
        {
            if (_renderers == null || _block == null) return;
            Color tint = baseTint;
            if (_hitFlash > 0.01f) tint = Color.Lerp(baseTint, hitstunTint, _hitFlash * 0.7f);
            else if (_telegraph > 0.01f) tint = Color.Lerp(baseTint, telegraphTint, _telegraph * 0.45f);
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor("_Color", tint);
                _block.SetColor("_BaseColor", tint);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
