using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Football3D.Core;

namespace Football3D.Gameplay
{
    public class HumanPlayerInput : MonoBehaviour
    {
        public FootballPlayer ActivePlayer { get; private set; }
        public float ShotCharge { get; private set; }
        public bool IsChargingShot { get; private set; }

        private List<FootballPlayer> _homeTeam;
        private BallController _ball;
        private Vector3 _lastAimDir = Vector3.right;

        public void Initialize(List<FootballPlayer> homeTeam, BallController ball)
        {
            _homeTeam = homeTeam;
            _ball = ball;
            if (_homeTeam != null && _homeTeam.Count > 0)
            {
                int idx = _homeTeam.Count > 2 ? 2 : 0;
                SetActivePlayer(_homeTeam[idx]);
            }
        }

        public void SetActivePlayer(FootballPlayer player)
        {
            if (ActivePlayer == player) return;
            if (ActivePlayer != null) ActivePlayer.SetHumanControlled(false);
            ActivePlayer = player;
            if (ActivePlayer != null) ActivePlayer.SetHumanControlled(true);
            IsChargingShot = false;
            ShotCharge = 0f;
        }

        private void Update()
        {
            if (GameLoop.Instance == null || !GameLoop.Instance.IsPlayActive)
            {
                if (ActivePlayer != null) ActivePlayer.SetMoveInput(Vector3.zero, false);
                IsChargingShot = false;
                ShotCharge = 0f;
                return;
            }

            if (_ball != null && _ball.Owner != null && _ball.Owner.IsHomeTeam && _ball.Owner != ActivePlayer)
            {
                SetActivePlayer(_ball.Owner);
            }

            var kb = Keyboard.current;
            if (kb == null || ActivePlayer == null) return;

            if (kb.tabKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)
            {
                SwitchToClosestToBall();
            }

            float h = 0f;
            float v = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;

            Vector3 moveDir = new Vector3(h, 0f, v);
            if (moveDir.sqrMagnitude > 0.01f)
            {
                moveDir.Normalize();
                _lastAimDir = moveDir;
            }

            bool sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            ActivePlayer.SetMoveInput(moveDir, sprint);

            bool hasBall = _ball != null && _ball.Owner == ActivePlayer;

            bool shootHeld = kb.spaceKey.isPressed || kb.jKey.isPressed;
            bool shootReleased = kb.spaceKey.wasReleasedThisFrame || kb.jKey.wasReleasedThisFrame;

            if (hasBall && shootHeld)
            {
                IsChargingShot = true;
                ShotCharge = Mathf.Clamp01(ShotCharge + Time.deltaTime * 1.45f);
            }
            if (IsChargingShot && shootReleased)
            {
                if (hasBall)
                {
                    Vector3 goalPos = new Vector3(20f, 0f, 0f);
                    Vector3 toGoal = (goalPos - ActivePlayer.transform.position).normalized;
                    Vector3 shootDir = Vector3.Lerp(_lastAimDir, toGoal, 0.45f).normalized;
                    float speed = Mathf.Lerp(15f, 27f, ShotCharge);
                    float loft = Mathf.Lerp(1.5f, 5.2f, ShotCharge);
                    _ball.Kick(ActivePlayer, shootDir, speed, loft);
                }
                IsChargingShot = false;
                ShotCharge = 0f;
            }
            else if (!shootHeld)
            {
                IsChargingShot = false;
                ShotCharge = 0f;
            }

            if (hasBall && (kb.kKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            {
                FootballPlayer target = FindBestPassTarget();
                if (target != null)
                {
                    Vector3 dir = (target.transform.position - ActivePlayer.transform.position).normalized;
                    float dist = Vector3.Distance(target.transform.position, ActivePlayer.transform.position);
                    float passSpeed = Mathf.Clamp(dist * 1.15f + 5f, 11f, 20f);
                    _ball.Kick(ActivePlayer, dir, passSpeed, 0.8f);
                    SetActivePlayer(target);
                }
                else
                {
                    _ball.Kick(ActivePlayer, _lastAimDir, 14f, 0.8f);
                }
            }
        }

        private void SwitchToClosestToBall()
        {
            if (_homeTeam == null || _ball == null) return;
            FootballPlayer best = null;
            float bestDist = float.MaxValue;
            foreach (var p in _homeTeam)
            {
                if (p == ActivePlayer) continue;
                float d = Vector3.Distance(p.transform.position, _ball.transform.position);
                if (p.Role == PlayerRole.Goalkeeper) d += 6f;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            if (best != null) SetActivePlayer(best);
        }

        private FootballPlayer FindBestPassTarget()
        {
            if (_homeTeam == null) return null;
            FootballPlayer best = null;
            float bestScore = float.MinValue;
            foreach (var p in _homeTeam)
            {
                if (p == ActivePlayer) continue;
                Vector3 toMate = (p.transform.position - ActivePlayer.transform.position);
                float dist = toMate.magnitude;
                if (dist < 1.5f) continue;
                float align = Vector3.Dot(_lastAimDir, toMate.normalized);
                float score = align * 2f - dist * 0.04f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            return best;
        }
    }
}
