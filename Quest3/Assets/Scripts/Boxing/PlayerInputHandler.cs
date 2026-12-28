// Buffered player controls and KCD-style four-zone combat rosette.
using UnityEngine;

namespace Nemesis.Boxing
{
    public class PlayerInputHandler : MonoBehaviour
    {
        public bool inputEnabled = true;
        [Min(0.01f)] public float Sensitivity = 1f;
        [Range(0.05f, 0.5f)] public float zoneMouseThreshold = 0.16f;

        private string _buffered;
        private string _zone = "UP";
        private string _chargeZone;
        private float _chargeStarted;
        private float _defenseWindowUntil;
        private float _perfectBlockUntil;
        private float _perfectDodgeUntil;
        private float _masterCounterUntil;
        private string _dodgeAction;
        private string _followUpStrike;
        private bool _perfectBlockLatched;
        private bool _perfectDodgeLatched;

        public string Peek { get { return _buffered ?? "N_IDL"; } }
        public string ActiveZone { get { return _zone; } }
        public bool IsCharging { get { return false; } }
        public bool PerfectWindow { get { return Time.time <= _defenseWindowUntil; } }
        public bool PerfectBlockFlash { get { return _perfectBlockLatched || Time.time <= _perfectBlockUntil; } }
        public bool PerfectDodgeFlash { get { return _perfectDodgeLatched || Time.time <= _perfectDodgeUntil; } }
        public bool PerfectBlockLatched { get { return _perfectBlockLatched; } }
        public bool PerfectDodgeLatched { get { return _perfectDodgeLatched; } }
        public bool MasterCounterFlash { get { return Time.time <= _masterCounterUntil; } }
        public string DefenseAction { get; private set; }
        public string RiposteAction { get; private set; }
        public string DodgeAction { get { return _dodgeAction; } private set { _dodgeAction = value; } }
        public string MasterCounterAction { get; private set; }
        public float Charge01 { get { return _chargeZone == null ? 0f : Mathf.Clamp01((Time.time - _chargeStarted) / 0.18f); } }

        public void Clear()
        {
            ClearCombatFlags();
            _followUpStrike = _chargeZone = null;
            _defenseWindowUntil = _perfectBlockUntil = _perfectDodgeUntil = _masterCounterUntil = -1f;
            _zone = "UP";
            _buffered = null;
            DefenseAction = null;
            RiposteAction = null;
            DodgeAction = null;
            MasterCounterAction = null;
        }

        public void SetEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled) Clear();
        }

        /// <summary>Open the short parry/dodge timing window for an incoming strike.</summary>
        public void OpenDefense(string action, float duration)
        {
            _defenseWindowUntil = Time.time + Mathf.Max(0f, duration);
        }

        public string Consume()
        {
            string action = _buffered ?? "N_IDL";
            _buffered = null;
            if (action == "F_FNT" && !string.IsNullOrEmpty(_followUpStrike))
                _buffered = _followUpStrike;
            else if (!string.IsNullOrEmpty(_followUpStrike))
                _followUpStrike = null;
            // Defence intent is held across each simulation tick, while timed
            // counter flags are consumed by the resolver and cleared there.
            return action;
        }

        public void ClearCombatFlags()
        {
            RiposteAction = null;
            DodgeAction = null;
            MasterCounterAction = null;
            _dodgeAction = null;
            _perfectBlockLatched = false;
            _perfectDodgeLatched = false;
        }

        public void ReadQuest(string action, string guard)
        {
            if (!inputEnabled || Time.timeScale <= 0) return;
            if (guard != null && DefenseAction == null && PerfectWindow)
            {
                RiposteAction = guard;
                _perfectBlockLatched = true;
                _perfectBlockUntil = Time.time + .24f;
            }
            DefenseAction = guard;
            if (guard != null) { _buffered = null; return; }
            if (action == null) return;
            if (PerfectWindow && action.StartsWith("D_"))
            {
                DodgeAction = action;
                _perfectDodgeLatched = true;
                _perfectDodgeUntil = Time.time + .24f;
            }
            _buffered = action;
        }
    }
}
