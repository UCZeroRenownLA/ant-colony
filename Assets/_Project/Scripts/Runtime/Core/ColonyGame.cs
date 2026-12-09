using AntColony.Controls;
using AntColony.Simulation;
using AntColony.UI;
using AntColony.View;
using UnityEngine;

namespace AntColony.Core
{
    /// <summary>
    /// Runs one skirmish: owns the simulation, feeds it the player's input, and drives the view and HUD.
    /// Add it to an empty scene (or let <see cref="GameBootstrap"/> do it) and press Play.
    /// </summary>
    public sealed class ColonyGame : MonoBehaviour
    {
        [Tooltip("Fixed seed for reproducible matches. 0 picks a new seed each game.")]
        [SerializeField] int _seed;

        [Tooltip("Largest simulation step, in seconds. Long frames are split so ants never skip through each other.")]
        [SerializeField] float _maxStep = 0.05f;

        World _world;
        WorldView _view;
        Hud _hud;
        Camera _camera;

        bool _started, _paused, _showScent = true;
        int _speed = 1;
        float _hudTimer;

        void Awake()
        {
            Application.targetFrameRate = 60;

            _world = new World(new SimConfig(), NextSeed());
            _world.Logged += OnLogged;
            _world.Ended += OnEnded;

            _view = new GameObject("World View").AddComponent<WorldView>();
            _view.transform.SetParent(transform, false);
            _view.Bind(_world, NextSeed());

            _hud = new GameObject("HUD").AddComponent<Hud>();
            _hud.transform.SetParent(transform, false);
            _hud.Build();
            _hud.StartPressed += StartMatch;
            _hud.NewGamePressed += NewGame;
            _hud.RallyPressed += () => _world.Rally();
            _hud.MarchPressed += () => _world.March();
            _hud.PausePressed += TogglePause;
            _hud.SpeedPressed += CycleSpeed;
            _hud.ScentPressed += ToggleScent;
            _hud.Log("A new colony stirs. Find food and lay a trail home.");

            SetUpCamera();
        }

        int NextSeed() => _seed != 0 ? _seed : Random.Range(1, int.MaxValue);

        void SetUpCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                _camera = go.AddComponent<Camera>();
            }
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(36, 24, 15, 255);
            _camera.transform.rotation = Quaternion.identity;
            FitCamera();
        }

        /// <summary>Fits the whole yard between the HUD's top and bottom bars.</summary>
        void FitCamera()
        {
            float top = Hud.TopBarHeight * _hud.PixelScale + 8f;
            float bottom = Hud.BottomBarHeight * _hud.PixelScale + 8f;
            float screenH = Mathf.Max(1, Screen.height), screenW = Mathf.Max(1, Screen.width);
            float usable = Mathf.Max(0.2f, (screenH - top - bottom) / screenH);
            Vector2 yard = _view.YardSize;

            float sizeForHeight = yard.y * 0.5f / usable;
            float sizeForWidth = yard.x * 0.5f / (screenW / screenH) * 1.02f;
            float size = Mathf.Max(sizeForHeight, sizeForWidth);
            _camera.orthographicSize = size;

            float worldPerPixel = size * 2f / screenH;
            float shift = (bottom - top) * 0.5f * worldPerPixel;
            _camera.transform.position = new Vector3(yard.x * 0.5f, yard.y * 0.5f - shift, -10f);
        }

        void Update()
        {
            HandleCommands();

            if (_started && !_paused && !_world.Over)
            {
                ReadSteering();
                _world.SoldierShare = _hud.SoldierShare;
                float dt = Mathf.Min(_maxStep, Time.deltaTime);
                for (int i = 0; i < _speed; i++) _world.Step(dt);
            }

            _view.Render(Time.time);

            _hudTimer -= Time.unscaledDeltaTime;
            if (_hudTimer <= 0)
            {
                _hudTimer = 0.2f;
                RefreshHud();
                FitCamera(); // cheap, and keeps up with window resizes
            }
        }

        void HandleCommands()
        {
            if (!_started) return;
            if (ScoutInput.RallyPressed()) _world.Rally();
            if (ScoutInput.MarchPressed()) _world.March();
            if (ScoutInput.PausePressed()) TogglePause();
            if (ScoutInput.ScentPressed()) ToggleScent();
        }

        void ReadSteering()
        {
            Vector2 move = ScoutInput.Move();
            // Screen y is up, yard y is down.
            _world.MoveX = move.x;
            _world.MoveY = -move.y;

            _world.HasPointer = ScoutInput.PointerHeld(out Vector2 screen);
            if (_world.HasPointer)
            {
                Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
                Vector2 yard = _view.ToYard(world);
                _world.PointerX = yard.x;
                _world.PointerY = yard.y;
            }
        }

        void RefreshHud()
        {
            int bw = _world.CountAnts(World.PlayerColony), bs = _world.CountAnts(World.PlayerColony, Caste.Soldier);
            int rw = _world.CountAnts(World.RivalColony), rs = _world.CountAnts(World.RivalColony, Caste.Soldier);
            float hpB = Mathf.Max(0, _world.Nests[0].Hp) / _world.Config.NestMaxHp;
            float hpR = Mathf.Max(0, _world.Nests[1].Hp) / _world.Config.NestMaxHp;
            string you = "lost";
            Ant scout = _world.Scout;
            if (scout != null)
                you = $"{Mathf.RoundToInt(100 * scout.Hp / scout.MaxHp)}% {(scout.Caste == Caste.Soldier ? "soldier" : "worker")}{(scout.Carrying ? ", carrying" : "")}";

            _hud.SetStats(
                $"Food <b>{_world.Nests[0].Food}</b>    " +
                $"Black <b>{bw}</b> ({bw - bs}w/{bs}s) nest {Mathf.RoundToInt(hpB * 100)}%    " +
                $"Red <b>{rw}</b> ({rw - rs}w/{rs}s) nest {Mathf.RoundToInt(hpR * 100)}%    " +
                $"Scout {you}    {FormatTime(_world.Clock)}");
            _hud.SetMarch(_world.MarchCooldown);
        }

        static string FormatTime(float t) => $"{(int)(t / 60)}:{(int)(t % 60):00}";

        void StartMatch()
        {
            _started = true;
            _hud.ShowStart(false);
        }

        void NewGame()
        {
            _hud.ClearLog();
            _world.NewGame(NextSeed());
            _view.Bind(_world, NextSeed());
            _hud.HideEnd();
            _hud.ShowStart(false);
            _paused = false;
            _hud.SetPaused(false);
            _started = true;
        }

        void TogglePause()
        {
            _paused = !_paused;
            _hud.SetPaused(_paused);
        }

        void CycleSpeed()
        {
            _speed = _speed % 3 + 1;
            _hud.SetSpeed(_speed);
        }

        void ToggleScent()
        {
            _showScent = !_showScent;
            _view.ShowScent = _showScent;
            _hud.SetScent(_showScent);
        }

        void OnLogged(string message)
        {
            if (_hud != null) _hud.Log(message);
        }

        void OnEnded(bool won)
        {
            string time = FormatTime(_world.Clock);
            if (won)
                _hud.ShowEnd("The red nest has fallen",
                    $"In {time} the black colony took the yard, {_world.CountAnts(World.PlayerColony)} ants strong.");
            else
                _hud.ShowEnd("Your colony is lost",
                    $"The red colony held the yard after {time}. Try breeding soldiers sooner, and laying trails to big food.");
        }

        void OnDestroy()
        {
            if (_world == null) return;
            _world.Logged -= OnLogged;
            _world.Ended -= OnEnded;
        }
    }
}
