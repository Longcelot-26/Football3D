using UnityEngine;
using Football3D.Core;

namespace Football3D.Gameplay
{
    public enum PlayerRole { Goalkeeper, Defender, Striker }

    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class FootballPlayer : MonoBehaviour
    {
        public bool IsHomeTeam { get; private set; }
        public PlayerRole Role { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public Vector3 CurrentVelocity { get; private set; }
        public float Stamina { get; private set; } = 1f;
        public bool IsHumanControlled { get; private set; }

        public Vector3 DribblePoint => transform.position + transform.forward * 0.72f;

        [Header("Tuning")]
        public float baseSpeed = 6.8f;
        public float sprintMultiplier = 1.42f;

        private Rigidbody _rb;
        private BallController _ball;
        private Transform _visualRoot;
        private Transform _leftLegPivot;
        private Transform _rightLegPivot;
        private Transform _leftArmPivot;
        private Transform _rightArmPivot;
        private GameObject _activeRing;

        private float _gaitPhase;
        private float _stealCooldown;
        private Vector3 _moveInput;
        private bool _sprintInput;

        public void Initialize(bool isHome, PlayerRole role, Vector3 spawnPos, BallController ball, Material[] sharedMats)
        {
            IsHomeTeam = isHome;
            Role = role;
            HomePosition = spawnPos;
            _ball = ball;

            _rb = GetComponent<Rigidbody>();
            _rb.mass = 70f;
            _rb.linearDamping = 6f;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = GetComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.42f;
            col.height = 1.8f;

            BuildStylizedRig(sharedMats);
            ResetToHome();
        }

        public void SetHumanControlled(bool controlled)
        {
            IsHumanControlled = controlled;
            if (_activeRing != null)
                _activeRing.SetActive(controlled);
        }

        public void SetMoveInput(Vector3 worldDir, bool sprint)
        {
            _moveInput = worldDir.sqrMagnitude > 1f ? worldDir.normalized : worldDir;
            _sprintInput = sprint;
        }

        public void ResetToHome()
        {
            Quaternion homeRot = Quaternion.LookRotation(IsHomeTeam ? Vector3.right : Vector3.left);
            transform.SetPositionAndRotation(HomePosition, homeRot);
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.position = HomePosition;
                _rb.rotation = homeRot;
            }
            Physics.SyncTransforms();
            CurrentVelocity = Vector3.zero;
            Stamina = 1f;
            _moveInput = Vector3.zero;
        }

        private void FixedUpdate()
        {
            if (GameLoop.Instance != null && !GameLoop.Instance.IsPlayActive)
            {
                _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
                CurrentVelocity = Vector3.zero;
                AnimateProcedural(Time.fixedDeltaTime);
                return;
            }

            if (_stealCooldown > 0f) _stealCooldown -= Time.fixedDeltaTime;

            bool canSprint = _sprintInput && Stamina > 0.05f && _moveInput.sqrMagnitude > 0.1f;
            if (canSprint)
                Stamina = Mathf.Max(0f, Stamina - Time.fixedDeltaTime * 0.28f);
            else
                Stamina = Mathf.Min(1f, Stamina + Time.fixedDeltaTime * 0.16f);

            float speed = baseSpeed * (canSprint ? sprintMultiplier : 1f);
            if (_ball != null && _ball.Owner == this) speed *= 0.93f;

            Vector3 targetVel = _moveInput * speed;
            Vector3 vel = Vector3.Lerp(new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z), targetVel, Time.fixedDeltaTime * 14f);
            _rb.linearVelocity = new Vector3(vel.x, _rb.linearVelocity.y, vel.z);
            CurrentVelocity = vel;

            if (vel.sqrMagnitude > 0.15f)
            {
                Quaternion targetRot = Quaternion.LookRotation(vel.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.fixedDeltaTime * 15f);
            }

            if (_ball != null && _stealCooldown <= 0f)
            {
                float dist = Vector3.Distance(transform.position + Vector3.up * 0.3f, _ball.transform.position);
                if (dist < 1.05f && _ball.CanClaim(this))
                {
                    if (_ball.Owner != null)
                        _ball.Owner._stealCooldown = 0.65f;
                    _ball.SetOwner(this);
                }
            }

            AnimateProcedural(Time.fixedDeltaTime);
        }

        private void AnimateProcedural(float dt)
        {
            if (_visualRoot == null) return;
            float speed = new Vector3(CurrentVelocity.x, 0f, CurrentVelocity.z).magnitude;
            float speedN = Mathf.Clamp01(speed / (baseSpeed * sprintMultiplier));

            if (speedN > 0.05f)
            {
                _gaitPhase += dt * 2.6f * Mathf.PI * 2f * (0.55f + 0.45f * speedN);
                float bob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * 0.06f * speedN;
                _visualRoot.localPosition = new Vector3(0f, bob, 0f);
                _visualRoot.localRotation = Quaternion.Euler(8f * speedN, 0f, Mathf.Sin(_gaitPhase) * 2.5f * speedN);

                float swing = Mathf.Sin(_gaitPhase) * 38f * speedN;
                _leftLegPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
                _rightLegPivot.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                _leftArmPivot.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 8f);
                _rightArmPivot.localRotation = Quaternion.Euler(swing * 0.7f, 0f, -8f);
            }
            else
            {
                float breathe = Mathf.Sin(Time.time * 0.6f * 2f * Mathf.PI) * 0.015f;
                _visualRoot.localPosition = Vector3.Lerp(_visualRoot.localPosition, new Vector3(0f, breathe, 0f), dt * 10f);
                _visualRoot.localRotation = Quaternion.Slerp(_visualRoot.localRotation, Quaternion.identity, dt * 10f);
                _leftLegPivot.localRotation = Quaternion.Slerp(_leftLegPivot.localRotation, Quaternion.identity, dt * 10f);
                _rightLegPivot.localRotation = Quaternion.Slerp(_rightLegPivot.localRotation, Quaternion.identity, dt * 10f);
                _leftArmPivot.localRotation = Quaternion.Slerp(_leftArmPivot.localRotation, Quaternion.Euler(0f, 0f, 8f), dt * 10f);
                _rightArmPivot.localRotation = Quaternion.Slerp(_rightArmPivot.localRotation, Quaternion.Euler(0f, 0f, -8f), dt * 10f);
            }
        }

        private void BuildStylizedRig(Material[] mats)
        {
            _visualRoot = new GameObject("Rig").transform;
            _visualRoot.SetParent(transform, false);

            var torso = CreatePart(PrimitiveType.Cube, "Torso", _visualRoot, new Vector3(0f, 1.05f, 0f), new Vector3(0.56f, 0.62f, 0.32f), mats[0]);
            torso.localRotation = Quaternion.Euler(3f, 0f, 0f);

            CreatePart(PrimitiveType.Cube, "Shorts", _visualRoot, new Vector3(0f, 0.68f, 0f), new Vector3(0.52f, 0.24f, 0.30f), mats[1]);

            CreatePart(PrimitiveType.Sphere, "Head", _visualRoot, new Vector3(0f, 1.56f, 0.02f), new Vector3(0.42f, 0.44f, 0.42f), mats[2]);
            CreatePart(PrimitiveType.Sphere, "Hair", _visualRoot, new Vector3(0f, 1.66f, -0.02f), new Vector3(0.43f, 0.28f, 0.43f), mats[3]);

            _leftLegPivot = new GameObject("LeftLegPivot").transform;
            _leftLegPivot.SetParent(_visualRoot, false);
            _leftLegPivot.localPosition = new Vector3(-0.14f, 0.58f, 0f);
            CreatePart(PrimitiveType.Cube, "LeftLeg", _leftLegPivot, new Vector3(0f, -0.26f, 0f), new Vector3(0.18f, 0.46f, 0.18f), mats[2]);
            CreatePart(PrimitiveType.Cube, "LeftBoot", _leftLegPivot, new Vector3(0f, -0.50f, 0.05f), new Vector3(0.19f, 0.14f, 0.28f), mats[4]);

            _rightLegPivot = new GameObject("RightLegPivot").transform;
            _rightLegPivot.SetParent(_visualRoot, false);
            _rightLegPivot.localPosition = new Vector3(0.14f, 0.58f, 0f);
            CreatePart(PrimitiveType.Cube, "RightLeg", _rightLegPivot, new Vector3(0f, -0.26f, 0f), new Vector3(0.18f, 0.46f, 0.18f), mats[2]);
            CreatePart(PrimitiveType.Cube, "RightBoot", _rightLegPivot, new Vector3(0f, -0.50f, 0.05f), new Vector3(0.19f, 0.14f, 0.28f), mats[4]);

            _leftArmPivot = new GameObject("LeftArmPivot").transform;
            _leftArmPivot.SetParent(_visualRoot, false);
            _leftArmPivot.localPosition = new Vector3(-0.35f, 1.28f, 0f);
            CreatePart(PrimitiveType.Cube, "LeftArm", _leftArmPivot, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.44f, 0.14f), mats[0]);

            _rightArmPivot = new GameObject("RightArmPivot").transform;
            _rightArmPivot.SetParent(_visualRoot, false);
            _rightArmPivot.localPosition = new Vector3(0.35f, 1.28f, 0f);
            CreatePart(PrimitiveType.Cube, "RightArm", _rightArmPivot, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.44f, 0.14f), mats[0]);

            _activeRing = CreatePart(PrimitiveType.Cylinder, "ActiveRing", transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.25f, 0.02f, 1.25f), mats[5]).gameObject;
            _activeRing.SetActive(false);
        }

        private static Transform CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
