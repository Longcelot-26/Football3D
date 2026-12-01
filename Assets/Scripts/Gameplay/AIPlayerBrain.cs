using System.Collections.Generic;
using UnityEngine;
using Football3D.Core;

namespace Football3D.Gameplay
{
    [RequireComponent(typeof(FootballPlayer))]
    public class AIPlayerBrain : MonoBehaviour
    {
        private FootballPlayer _player;
        private BallController _ball;
        private List<FootballPlayer> _teammates;
        private List<FootballPlayer> _opponents;
        private float _decisionCooldown;

        public void Initialize(BallController ball, List<FootballPlayer> teammates, List<FootballPlayer> opponents)
        {
            _player = GetComponent<FootballPlayer>();
            _ball = ball;
            _teammates = teammates;
            _opponents = opponents;
        }

        private void Update()
        {
            if (_player == null || _player.IsHumanControlled || _ball == null) return;
            if (GameLoop.Instance == null || !GameLoop.Instance.IsPlayActive)
            {
                _player.SetMoveInput(Vector3.zero, false);
                return;
            }

            if (_decisionCooldown > 0f) _decisionCooldown -= Time.deltaTime;

            if (_player.Role == PlayerRole.Goalkeeper)
            {
                UpdateGoalkeeper();
                return;
            }

            if (_ball.Owner == _player)
            {
                UpdateWithBall();
            }
            else if (_ball.Owner != null && _ball.Owner.IsHomeTeam == _player.IsHomeTeam)
            {
                UpdateSupportRun();
            }
            else
            {
                UpdateDefendOrChase();
            }
        }

        private void UpdateGoalkeeper()
        {
            float goalX = _player.IsHomeTeam ? -18.2f : 18.2f;
            float targetZ = Mathf.Clamp(_ball.transform.position.z, -3.2f, 3.2f);
            Vector3 target = new Vector3(goalX, 0f, targetZ);

            if (_ball.Owner == _player)
            {
                if (_decisionCooldown <= 0f)
                {
                    Vector3 clearDir = new Vector3(_player.IsHomeTeam ? 1f : -1f, 0f, Random.Range(-0.4f, 0.4f)).normalized;
                    _ball.Kick(_player, clearDir, 18f, 3.2f);
                    _decisionCooldown = 0.6f;
                }
                return;
            }

            float distToBall = Vector3.Distance(transform.position, _ball.transform.position);
            if (_ball.Owner == null && distToBall < 4.5f && Mathf.Abs(_ball.transform.position.x - goalX) < 5.5f)
            {
                target = _ball.transform.position;
            }

            Vector3 delta = target - transform.position;
            delta.y = 0f;
            _player.SetMoveInput(delta.magnitude > 0.25f ? delta.normalized : Vector3.zero, distToBall < 5f);
        }

        private void UpdateWithBall()
        {
            float targetGoalX = _player.IsHomeTeam ? 20f : -20f;
            Vector3 goalPos = new Vector3(targetGoalX, 0f, Random.Range(-1.8f, 1.8f));
            Vector3 toGoal = goalPos - transform.position;
            toGoal.y = 0f;
            float distToGoal = toGoal.magnitude;

            if (distToGoal < 14.5f && _decisionCooldown <= 0f)
            {
                _ball.Kick(_player, toGoal.normalized, Random.Range(18f, 23f), Random.Range(1.8f, 3.6f));
                _decisionCooldown = 0.8f;
                return;
            }

            FootballPlayer nearestOpp = GetClosestPlayer(_opponents, transform.position);
            if (nearestOpp != null && Vector3.Distance(nearestOpp.transform.position, transform.position) < 2.8f && _decisionCooldown <= 0f)
            {
                FootballPlayer mate = GetForwardTeammate();
                if (mate != null)
                {
                    Vector3 dir = (mate.transform.position - transform.position).normalized;
                    _ball.Kick(_player, dir, 15f, 0.6f);
                    _decisionCooldown = 0.8f;
                    return;
                }
            }

            _player.SetMoveInput(toGoal.normalized, true);
        }

        private void UpdateSupportRun()
        {
            float attackDir = _player.IsHomeTeam ? 1f : -1f;
            Vector3 anchor = _player.HomePosition;
            float ballX = _ball.transform.position.x;
            float targetX = Mathf.Clamp(Mathf.Lerp(anchor.x, ballX + attackDir * 5.5f, 0.55f), -16f, 16f);
            Vector3 target = new Vector3(targetX, 0f, anchor.z);
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            _player.SetMoveInput(delta.magnitude > 0.6f ? delta.normalized : Vector3.zero, false);
        }

        private void UpdateDefendOrChase()
        {
            FootballPlayer closest = null;
            float bestDist = float.MaxValue;
            foreach (var mate in _teammates)
            {
                if (mate.Role == PlayerRole.Goalkeeper) continue;
                float d = Vector3.Distance(mate.transform.position, _ball.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = mate;
                }
            }

            if (closest == _player)
            {
                Vector3 toBall = _ball.transform.position - transform.position;
                toBall.y = 0f;
                _player.SetMoveInput(toBall.normalized, toBall.magnitude > 3f);
            }
            else
            {
                Vector3 target = Vector3.Lerp(_player.HomePosition, _ball.transform.position, 0.35f);
                target.y = 0f;
                Vector3 delta = target - transform.position;
                _player.SetMoveInput(delta.magnitude > 0.8f ? delta.normalized : Vector3.zero, false);
            }
        }

        private FootballPlayer GetClosestPlayer(List<FootballPlayer> list, Vector3 pos)
        {
            FootballPlayer best = null;
            float bestD = float.MaxValue;
            if (list == null) return null;
            foreach (var p in list)
            {
                float d = Vector3.Distance(p.transform.position, pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = p;
                }
            }
            return best;
        }

        private FootballPlayer GetForwardTeammate()
        {
            if (_teammates == null) return null;
            float attackDir = _player.IsHomeTeam ? 1f : -1f;
            FootballPlayer best = null;
            float bestScore = float.MinValue;
            foreach (var m in _teammates)
            {
                if (m == _player || m.Role == PlayerRole.Goalkeeper) continue;
                float forwardness = (m.transform.position.x - transform.position.x) * attackDir;
                if (forwardness > bestScore)
                {
                    bestScore = forwardness;
                    best = m;
                }
            }
            return best;
        }
    }
}
