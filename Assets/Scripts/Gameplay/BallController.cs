using UnityEngine;
using Football3D.Audio;
using Football3D.Core;

namespace Football3D.Gameplay
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class BallController : MonoBehaviour
    {
        public FootballPlayer Owner { get; private set; }
        public Rigidbody Rb { get; private set; }

        private TrailRenderer _trail;
        private float _lastKickTime;
        private FootballPlayer _lastKicker;
        private const float BallRadius = 0.26f;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Rb.mass = 0.45f;
            Rb.linearDamping = 0.35f;
            Rb.angularDamping = 0.6f;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var col = GetComponent<SphereCollider>();
            col.radius = 0.5f;

            var physMat = new PhysicsMaterial("BallPhysics")
            {
                bounciness = 0.72f,
                dynamicFriction = 0.35f,
                staticFriction = 0.35f,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
            col.material = physMat;

            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.28f;
            _trail.startWidth = 0.32f;
            _trail.endWidth = 0.02f;
            _trail.emitting = false;
            var trailMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            trailMat.color = new Color(Palette.AccentGold.r, Palette.AccentGold.g, Palette.AccentGold.b, 0.75f);
            _trail.material = trailMat;
        }

        private void FixedUpdate()
        {
            if (Owner != null)
            {
                Vector3 targetPos = Owner.DribblePoint;
                targetPos.y = BallRadius;
                Vector3 nextPos = Vector3.Lerp(transform.position, targetPos, Time.fixedDeltaTime * 22f);
                Rb.MovePosition(nextPos);
                Rb.linearVelocity = Owner.CurrentVelocity;
                Rb.angularVelocity = Vector3.Cross(Vector3.up, Owner.CurrentVelocity) / BallRadius;
                _trail.emitting = false;
            }
            else
            {
                _trail.emitting = Rb.linearVelocity.sqrMagnitude > 144f;
                Vector3 p = transform.position;
                if (p.y < BallRadius && Rb.linearVelocity.y < 0f)
                {
                    p.y = BallRadius;
                    transform.position = p;
                }
                if (p.y < -1f || Mathf.Abs(p.x) > 23.0f || Mathf.Abs(p.z) > 13.5f)
                {
                    ResetToCenter();
                }
            }
        }

        public bool CanClaim(FootballPlayer player)
        {
            if (player == null) return false;
            if (player == _lastKicker && Time.time - _lastKickTime < 0.32f) return false;
            if (Owner == player) return false;
            if (Owner != null && Owner.IsHomeTeam == player.IsHomeTeam) return false;
            return true;
        }

        public void SetOwner(FootballPlayer player)
        {
            Owner = player;
        }

        public void Kick(FootballPlayer kicker, Vector3 direction, float speed, float loft)
        {
            Owner = null;
            _lastKicker = kicker;
            _lastKickTime = Time.time;

            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z).normalized;
            if (flatDir.sqrMagnitude < 0.01f) flatDir = kicker.transform.forward;

            Vector3 vel = flatDir * speed + Vector3.up * loft;
            Rb.linearVelocity = vel;
            FootballAudio.Instance?.PlayKick(Mathf.Clamp01(speed / 24f) * 0.8f + 0.2f);
        }

        public void ResetToCenter()
        {
            Owner = null;
            _lastKicker = null;
            _trail.Clear();
            _trail.emitting = false;
            Vector3 center = new Vector3(0f, BallRadius, 0f);
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.position = center;
            transform.position = center;
            Physics.SyncTransforms();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.name.Contains("Post") || collision.gameObject.name.Contains("Crossbar"))
            {
                if (collision.relativeVelocity.magnitude > 4f)
                    FootballAudio.Instance?.PlayPost();
            }
        }
    }
}
