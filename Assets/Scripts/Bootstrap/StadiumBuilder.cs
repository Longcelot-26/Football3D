using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using Football3D.Core;
using Football3D.Gameplay;
using Football3D.UI;

namespace Football3D.Bootstrap
{
    public class StadiumBuilder : MonoBehaviour
    {
        private Transform _cameraTarget;
        private BallController _ball;
        private HumanPlayerInput _humanInput;

        public void BuildAll(GameLoop gameLoop)
        {
            SetupQualityAndLighting();
            SetupPitch();
            SetupGoals();
            SetupFloodlights();

            _ball = SpawnBall();
            var allPlayers = SpawnTeams(out var homeTeam);

            _humanInput = gameObject.AddComponent<HumanPlayerInput>();
            _humanInput.Initialize(homeTeam, _ball);

            var impulse = gameObject.AddComponent<CinemachineImpulseSource>();
            SetupCamera();

            var ui = gameObject.AddComponent<FootballUI>();
            ui.Initialize(_humanInput);

            gameLoop.BindWorld(_ball, allPlayers, ui, impulse);
        }

        private void LateUpdate()
        {
            if (_cameraTarget == null || _ball == null) return;
            Vector3 focus = _ball.transform.position;
            if (_humanInput != null && _humanInput.ActivePlayer != null)
                focus = Vector3.Lerp(_ball.transform.position, _humanInput.ActivePlayer.transform.position, 0.3f);

            focus.x = Mathf.Clamp(focus.x, -12f, 12f);
            focus.y = 0f;
            focus.z = Mathf.Clamp(focus.z, -5f, 5f);
            _cameraTarget.position = Vector3.Lerp(_cameraTarget.position, focus, Time.deltaTime * 8f);
        }

        private void SetupQualityAndLighting()
        {
            int maxQuality = QualitySettings.names.Length - 1;
            if (maxQuality >= 0) QualitySettings.SetQualityLevel(maxQuality, true);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.14f, 0.22f, 0.30f, 1f);
            RenderSettings.fogDensity = 0.0045f;

            Light dirLight = FindFirstObjectByType<Light>();
            if (dirLight == null || dirLight.type != LightType.Directional)
            {
                var lgo = new GameObject("StadiumSunLight");
                dirLight = lgo.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }
            dirLight.color = Palette.SunWarm;
            dirLight.intensity = 1.25f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            var vol = FindFirstObjectByType<Volume>();
            if (vol == null)
            {
                var vgo = new GameObject("GlobalVolume");
                vol = vgo.AddComponent<Volume>();
            }
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.0f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.saturation.Override(8f);
            colorAdj.contrast.Override(5f);

            vol.profile = profile;
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }

            var urpCam = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            if (cam.GetComponent<CinemachineBrain>() == null)
                cam.gameObject.AddComponent<CinemachineBrain>();

            _cameraTarget = new GameObject("CameraTarget").transform;
            _cameraTarget.position = Vector3.zero;

            var vcamGo = new GameObject("BroadcastVcam");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = _cameraTarget;
            vcam.Lens.FieldOfView = 48f;
            vcamGo.transform.rotation = Quaternion.Euler(42f, 0f, 0f);

            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 17f, -19f);
            follow.TrackerSettings.PositionDamping = new Vector3(0.45f, 0.45f, 0.45f);

            vcamGo.AddComponent<CinemachineImpulseListener>();
        }

        private void SetupPitch()
        {
            var pitchRoot = new GameObject("Pitch").transform;
            Material darkTurf = CreateLitMat("TurfDark", Palette.PitchDark, 0.15f);
            Material lightTurf = CreateLitMat("TurfLight", Palette.PitchLight, 0.15f);
            Material borderMat = CreateLitMat("TurfBorder", Palette.PitchBorder, 0.1f);
            Material lineMat = CreateUnlitMat("PitchLine", Palette.LineWhite);
            Material wallMat = CreateLitMat("StadiumWall", Palette.StadiumWall, 0.3f);

            var apron = CreateBox("Apron", pitchRoot, new Vector3(0f, -0.12f, 0f), new Vector3(54f, 0.2f, 36f), borderMat, true);
            apron.GetComponent<Collider>().material = new PhysicsMaterial("TurfPhys") { dynamicFriction = 0.45f, staticFriction = 0.45f, bounciness = 0.55f };

            for (int i = 0; i < 10; i++)
            {
                float x = -18f + i * 4f;
                CreateBox($"Stripe_{i}", pitchRoot, new Vector3(x, -0.05f, 0f), new Vector3(4f, 0.1f, 24f), i % 2 == 0 ? darkTurf : lightTurf, true);
            }

            CreateBox("LineTop", pitchRoot, new Vector3(0f, 0.01f, 12f), new Vector3(40.2f, 0.02f, 0.22f), lineMat, false);
            CreateBox("LineBottom", pitchRoot, new Vector3(0f, 0.01f, -12f), new Vector3(40.2f, 0.02f, 0.22f), lineMat, false);
            CreateBox("LineLeft", pitchRoot, new Vector3(-20f, 0.01f, 0f), new Vector3(0.22f, 0.02f, 24f), lineMat, false);
            CreateBox("LineRight", pitchRoot, new Vector3(20f, 0.01f, 0f), new Vector3(0.22f, 0.02f, 24f), lineMat, false);
            CreateBox("HalfwayLine", pitchRoot, new Vector3(0f, 0.01f, 0f), new Vector3(0.22f, 0.02f, 24f), lineMat, false);

            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI * 2f / 32f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 4f, 0.01f, Mathf.Sin(a) * 4f);
                var seg = CreateBox($"Circle_{i}", pitchRoot, p, new Vector3(0.2f, 0.02f, 0.85f), lineMat, false);
                seg.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }

            CreateBox("WallNorth", pitchRoot, new Vector3(0f, 0.7f, 12.6f), new Vector3(41.2f, 1.4f, 0.5f), wallMat, true);
            CreateBox("WallSouth", pitchRoot, new Vector3(0f, 0.7f, -12.6f), new Vector3(41.2f, 1.4f, 0.5f), wallMat, true);

            CreateBox("WallWestTop", pitchRoot, new Vector3(-20.4f, 0.7f, 7.8f), new Vector3(0.5f, 1.4f, 9.6f), wallMat, true);
            CreateBox("WallWestBot", pitchRoot, new Vector3(-20.4f, 0.7f, -7.8f), new Vector3(0.5f, 1.4f, 9.6f), wallMat, true);
            CreateBox("WallEastTop", pitchRoot, new Vector3(20.4f, 0.7f, 7.8f), new Vector3(0.5f, 1.4f, 9.6f), wallMat, true);
            CreateBox("WallEastBot", pitchRoot, new Vector3(20.4f, 0.7f, -7.8f), new Vector3(0.5f, 1.4f, 9.6f), wallMat, true);

            CreateInvisibleCollider("BoundNorth", pitchRoot, new Vector3(0f, 7f, 12.6f), new Vector3(42f, 14f, 0.6f));
            CreateInvisibleCollider("BoundSouth", pitchRoot, new Vector3(0f, 7f, -12.6f), new Vector3(42f, 14f, 0.6f));
            CreateInvisibleCollider("BoundWestTop", pitchRoot, new Vector3(-20.4f, 7f, 7.8f), new Vector3(0.6f, 14f, 9.6f));
            CreateInvisibleCollider("BoundWestBot", pitchRoot, new Vector3(-20.4f, 7f, -7.8f), new Vector3(0.6f, 14f, 9.6f));
            CreateInvisibleCollider("BoundWestAboveGoal", pitchRoot, new Vector3(-20.4f, 8.2f, 0f), new Vector3(0.6f, 11.2f, 6.2f));
            CreateInvisibleCollider("BoundEastTop", pitchRoot, new Vector3(20.4f, 7f, 7.8f), new Vector3(0.6f, 14f, 9.6f));
            CreateInvisibleCollider("BoundEastBot", pitchRoot, new Vector3(20.4f, 7f, -7.8f), new Vector3(0.6f, 14f, 9.6f));
            CreateInvisibleCollider("BoundEastAboveGoal", pitchRoot, new Vector3(20.4f, 8.2f, 0f), new Vector3(0.6f, 11.2f, 6.2f));
            CreateInvisibleCollider("BoundCeiling", pitchRoot, new Vector3(0f, 13.5f, 0f), new Vector3(44f, 0.6f, 28f));
        }

        private void SetupGoals()
        {
            Material postMat = CreateLitMat("GoalPost", Palette.GoalPost, 0.6f);
            Material netMat = CreateLitMat("GoalNet", new Color(Palette.GoalNet.r, Palette.GoalNet.g, Palette.GoalNet.b, 0.5f), 0.1f);

            BuildGoal("HomeGoal", -20f, -1f, true, postMat, netMat);
            BuildGoal("AwayGoal", 20f, 1f, false, postMat, netMat);
        }

        private static void BuildGoal(string name, float x, float dirSign, bool isHomeGoal, Material postMat, Material netMat)
        {
            var root = new GameObject(name).transform;
            root.position = new Vector3(x, 0f, 0f);

            CreateBox("PostTop", root, new Vector3(0f, 1.25f, 3.1f), new Vector3(0.18f, 2.5f, 0.18f), postMat, true);
            CreateBox("PostBot", root, new Vector3(0f, 1.25f, -3.1f), new Vector3(0.18f, 2.5f, 0.18f), postMat, true);
            CreateBox("Crossbar", root, new Vector3(0f, 2.5f, 0f), new Vector3(0.18f, 0.18f, 6.38f), postMat, true);

            CreateBox("NetBack", root, new Vector3(dirSign * 1.8f, 1.25f, 0f), new Vector3(0.12f, 2.5f, 6.2f), netMat, true);
            CreateBox("NetSideTop", root, new Vector3(dirSign * 0.9f, 1.25f, 3.1f), new Vector3(1.8f, 2.5f, 0.1f), netMat, true);
            CreateBox("NetSideBot", root, new Vector3(dirSign * 0.9f, 1.25f, -3.1f), new Vector3(1.8f, 2.5f, 0.1f), netMat, true);

            var trigGo = new GameObject("GoalTrigger");
            trigGo.transform.SetParent(root, false);
            trigGo.transform.localPosition = new Vector3(dirSign * 0.95f, 1.2f, 0f);
            var box = trigGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.4f, 2.3f, 5.8f);
            var gt = trigGo.AddComponent<GoalTrigger>();
            gt.isHomeGoal = isHomeGoal;
        }

        private void SetupFloodlights()
        {
            Material poleMat = CreateLitMat("Pole", Palette.StadiumWall, 0.4f);
            Material lampMat = CreateUnlitMat("Lamp", Palette.SunWarm);
            Vector3[] corners = {
                new Vector3(-22f, 0f, 14f), new Vector3(22f, 0f, 14f),
                new Vector3(-22f, 0f, -14f), new Vector3(22f, 0f, -14f)
            };
            foreach (var c in corners)
            {
                var t = new GameObject("Floodlight").transform;
                t.position = c;
                CreateBox("Pole", t, new Vector3(0f, 5f, 0f), new Vector3(0.45f, 10f, 0.45f), poleMat, false);
                CreateBox("LampHead", t, new Vector3(0f, 10f, 0f), new Vector3(1.8f, 0.8f, 1.2f), lampMat, false);
            }
        }

        private BallController SpawnBall()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Football";
            go.transform.position = new Vector3(0f, 0.26f, 0f);
            go.transform.localScale = Vector3.one * 0.52f;
            go.GetComponent<Renderer>().sharedMaterial = CreateLitMat("BallMat", Palette.BallWhite, 0.45f);
            return go.AddComponent<BallController>();
        }

        private List<FootballPlayer> SpawnTeams(out List<FootballPlayer> homeTeam)
        {
            homeTeam = new List<FootballPlayer>();
            var awayTeam = new List<FootballPlayer>();
            var all = new List<FootballPlayer>();

            Material skinMat = CreateLitMat("Skin", Palette.SkinTone, 0.15f);
            Material hairMat = CreateLitMat("Hair", Palette.HairDark, 0.1f);
            Material bootMat = CreateLitMat("Boot", Palette.BootDark, 0.3f);
            Material goldMat = CreateUnlitMat("ActiveRing", Palette.AccentGold);

            Material[] homeMats = {
                CreateLitMat("HomePrimary", Palette.HomePrimary, 0.2f),
                CreateLitMat("HomeSecondary", Palette.HomeSecondary, 0.2f),
                skinMat, hairMat, bootMat, goldMat
            };
            Material[] homeGkMats = {
                CreateLitMat("HomeGK", Palette.KeeperAccent, 0.2f),
                homeMats[1], skinMat, hairMat, bootMat, goldMat
            };
            Material[] awayMats = {
                CreateLitMat("AwayPrimary", Palette.AwayPrimary, 0.2f),
                CreateLitMat("AwaySecondary", Palette.AwaySecondary, 0.2f),
                skinMat, hairMat, bootMat, goldMat
            };
            Material[] awayGkMats = {
                CreateLitMat("AwayGK", Palette.KeeperAccent, 0.2f),
                awayMats[1], skinMat, hairMat, bootMat, goldMat
            };

            homeTeam.Add(CreatePlayer("Home_GK", true, PlayerRole.Goalkeeper, new Vector3(-18.2f, 0f, 0f), homeGkMats));
            homeTeam.Add(CreatePlayer("Home_DEF", true, PlayerRole.Defender, new Vector3(-9f, 0f, -4.2f), homeMats));
            homeTeam.Add(CreatePlayer("Home_ST", true, PlayerRole.Striker, new Vector3(-3.5f, 0f, 2.2f), homeMats));

            awayTeam.Add(CreatePlayer("Away_GK", false, PlayerRole.Goalkeeper, new Vector3(18.2f, 0f, 0f), awayGkMats));
            awayTeam.Add(CreatePlayer("Away_DEF", false, PlayerRole.Defender, new Vector3(9f, 0f, 4.2f), awayMats));
            awayTeam.Add(CreatePlayer("Away_ST", false, PlayerRole.Striker, new Vector3(3.5f, 0f, -2.2f), awayMats));

            foreach (var p in homeTeam)
            {
                p.gameObject.AddComponent<AIPlayerBrain>().Initialize(_ball, homeTeam, awayTeam);
                all.Add(p);
            }
            foreach (var p in awayTeam)
            {
                p.gameObject.AddComponent<AIPlayerBrain>().Initialize(_ball, awayTeam, homeTeam);
                all.Add(p);
            }

            return all;
        }

        private FootballPlayer CreatePlayer(string name, bool isHome, PlayerRole role, Vector3 pos, Material[] mats)
        {
            var go = new GameObject(name);
            var fp = go.AddComponent<FootballPlayer>();
            fp.Initialize(isHome, role, pos, _ball, mats);
            return fp;
        }

        private static void CreateInvisibleCollider(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
        }

        private static Transform CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!withCollider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static Material CreateLitMat(string name, Color color, float smoothness)
        {
            Shader s = GraphicsSettings.currentRenderPipeline != null
                ? GraphicsSettings.currentRenderPipeline.defaultMaterial.shader
                : Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(s) { name = name };
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static Material CreateUnlitMat(string name, Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(s) { name = name };
            m.color = color;
            return m;
        }
    }
}
