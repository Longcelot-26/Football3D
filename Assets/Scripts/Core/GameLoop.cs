using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;
using Football3D.Audio;
using Football3D.Bootstrap;
using Football3D.Gameplay;
using Football3D.UI;

namespace Football3D.Core
{
    public class GameLoop : MonoBehaviour
    {
        public enum RunState { Ready, Running, Won, Lost }

        public const int WinScoreTarget = 3;

        public static GameLoop Instance { get; private set; }

        public RunState State { get; private set; } = RunState.Ready;
        public event Action<RunState> StateChanged;

        public int HomeScore { get; private set; }
        public int AwayScore { get; private set; }
        public float TimeRemaining { get; private set; } = 90f;
        public int CountdownSeconds { get; private set; }
        public bool IsKickoffPaused { get; private set; }
        public bool IsPlayActive => State == RunState.Running && !IsKickoffPaused;

        private BallController _ball;
        private List<FootballPlayer> _allPlayers = new List<FootballPlayer>();
        private FootballUI _ui;
        private CinemachineImpulseSource _impulse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var root = new GameObject("Football3D_GameRoot");
            Instance = root.AddComponent<GameLoop>();
            root.AddComponent<FootballAudio>();
            var builder = root.AddComponent<StadiumBuilder>();
            builder.BuildAll(Instance);
        }

        public void BindWorld(BallController ball, List<FootballPlayer> allPlayers, FootballUI ui, CinemachineImpulseSource impulse)
        {
            _ball = ball;
            _allPlayers = allPlayers;
            _ui = ui;
            _impulse = impulse;
            SetState(RunState.Ready);
        }

        public void StartMatch()
        {
            StopAllCoroutines();
            HomeScore = 0;
            AwayScore = 0;
            TimeRemaining = 90f;
            CountdownSeconds = 0;
            IsKickoffPaused = false;
            ResetPositions();
            SetState(RunState.Running);
            FootballAudio.Instance?.PlayWhistle(0.55f);
        }

        public void RestartMatch()
        {
            Instance = null;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void Update()
        {
            if (!IsPlayActive) return;

            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                FootballAudio.Instance?.PlayWhistle(0.65f);
                SetState(HomeScore >= AwayScore ? RunState.Won : RunState.Lost);
            }
        }

        public void OnGoalScored(bool homeScored, Vector3 goalPos)
        {
            if (State != RunState.Running || IsKickoffPaused) return;
            IsKickoffPaused = true;

            if (homeScored) HomeScore++;
            else AwayScore++;

            _ui?.ShowGoalBanner(homeScored);
            _impulse?.GenerateImpulse(0.45f);
            FootballAudio.Instance?.PlayWhistle(0.45f);
            FootballAudio.Instance?.PlayCheer(0.65f);
            SpawnGoalBurst(goalPos, homeScored ? Palette.HomePrimary : Palette.AwayPrimary);

            if (HomeScore >= WinScoreTarget || AwayScore >= WinScoreTarget)
            {
                StartCoroutine(FinishMatchAfterGoalRoutine(homeScored));
            }
            else
            {
                StartCoroutine(ResetAndCountdownRoutine());
            }
        }

        private IEnumerator FinishMatchAfterGoalRoutine(bool homeWon)
        {
            yield return new WaitForSeconds(1.3f);
            IsKickoffPaused = false;
            FootballAudio.Instance?.PlayWhistle(0.65f);
            SetState(homeWon ? RunState.Won : RunState.Lost);
        }

        private IEnumerator ResetAndCountdownRoutine()
        {
            yield return new WaitForSeconds(0.6f);
            ResetPositions();

            for (int sec = 3; sec >= 1; sec--)
            {
                CountdownSeconds = sec;
                _ui?.ShowCountdown(sec.ToString());
                yield return new WaitForSeconds(1.0f);
            }

            CountdownSeconds = 0;
            IsKickoffPaused = false;
            _ui?.ShowCountdown("KICK OFF!", 0.6f);
            FootballAudio.Instance?.PlayWhistle(0.55f);
        }

        private void ResetPositions()
        {
            _ball?.ResetToCenter();
            foreach (var p in _allPlayers)
                p?.ResetToHome();
        }

        private void SetState(RunState next)
        {
            State = next;
            StateChanged?.Invoke(next);
        }

        private static void SpawnGoalBurst(Vector3 pos, Color color)
        {
            var go = new GameObject("GoalBurst");
            go.transform.position = pos + Vector3.up * 1.2f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Palette.AccentGold);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f);
            main.startLifetime = 1.1f;
            main.startSize = 0.28f;
            main.gravityModifier = 0.6f;
            main.loop = false;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;

            Destroy(go, 2f);
        }
    }
}
