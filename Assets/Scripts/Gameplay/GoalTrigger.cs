using UnityEngine;
using Football3D.Core;

namespace Football3D.Gameplay
{
    public class GoalTrigger : MonoBehaviour
    {
        public bool isHomeGoal;
        private float _lastGoalTime = -10f;

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time - _lastGoalTime < 1.5f) return;
            var ball = other.GetComponent<BallController>();
            if (ball == null) return;

            if (GameLoop.Instance != null && GameLoop.Instance.State == GameLoop.RunState.Running)
            {
                _lastGoalTime = Time.time;
                bool homeScored = !isHomeGoal;
                GameLoop.Instance.OnGoalScored(homeScored, transform.position);
            }
        }
    }
}
