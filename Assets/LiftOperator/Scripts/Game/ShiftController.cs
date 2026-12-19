using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiftOperator
{
    public sealed class ShiftController : MonoBehaviour
    {
        public StationManual manual;
        public CabinView cabin;
        public OperatorPanel panel;
        public GameObject pause;
        public RuleBook book;
        public DebugPanel debugPanel;
        public LiftSession Game { get; private set; }
        public bool Paused => pause.activeSelf || book.gameObject.activeSelf;
        float nextMeterUpdate;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SettingsPanel.Apply();
            int day = Mathf.Clamp(ShiftProgress.Day, 1, manual.shifts.Length);
            Game = new LiftSession(manual, day, Environment.TickCount);
            panel.Game = Game;
            panel.Replay = () => ShiftProgress.Load(Game.Day);
            panel.Advance = Advance;
            Game.Changed += _ => cabin.EnterStage(Game);
            Game.Updated += panel.Refresh;
            Game.Penalty.Changed += cabin.OnPenalty;
            Game.Penalty.Changed += _ => panel.Refresh();
            Game.Log.Recorded += _ => cabin.speaker.PlayOneShot(cabin.fault, .45f);
            Game.Start();
            panel.ReadMeters(debugPanel.Now);
            SyncPause();
        }

        public void Begin()
        {
            pause.SetActive(false);
            book.gameObject.SetActive(false);
            SyncPause();
        }

        void Advance()
        {
            if (Game.State == Stage.GameOver) panel.Restart();
            else if (Game.Day == manual.shifts.Length) ShiftProgress.Menu();
            else ShiftProgress.Load(Game.Day + 1);
        }

        public void Pause()
        {
            if (Game.Frozen) return;
            pause.SetActive(true);
            SyncPause();
        }

        public void Book()
        {
            if (book.gameObject.activeSelf) book.gameObject.SetActive(false);
            else
            {
                if (!Game.CanRead || Game.Frozen) return;
                Game.ReadJournal();
                book.Show(Game.Log.Lines);
                panel.Refresh();
            }
            SyncPause();
        }

        public void SyncPause()
        {
            bool paused = Paused || debugPanel.Hold;
            Time.timeScale = paused ? 0 : debugPanel.Speed;
            AudioListener.pause = paused;
        }

        void Update()
        {
            Shortcuts();
            if (Paused) return;
            if (!debugPanel.gameObject.activeSelf) cabin.eyes.Look();
            Step(Time.deltaTime);
        }

        public void Step(float seconds)
        {
            var now = debugPanel.Now;
            Game.Tick(seconds, now, cabin.Looking());
            cabin.Refresh(Game);
            if (Time.unscaledTime >= nextMeterUpdate || debugPanel.Hold)
            {
                panel.ReadMeters(now);
                if (debugPanel.gameObject.activeSelf) debugPanel.Read(Game);
                nextMeterUpdate = Time.unscaledTime + .07f;
            }
        }

        void Shortcuts()
        {
            if (Input.GetKeyDown(KeyCode.F1)) debugPanel.Toggle();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (debugPanel.gameObject.activeSelf) debugPanel.Toggle();
                else if (book.gameObject.activeSelf) Book();
                else if (!Game.Frozen) { pause.SetActive(!pause.activeSelf); SyncPause(); }
            }
            if (Input.GetKeyDown(KeyCode.J) && !pause.activeSelf && !Game.Frozen) Book();
            if (Paused) return;
            if (Input.GetKeyDown(KeyCode.R)) Game.RestartPower();
            if (Input.GetKeyDown(KeyCode.T)) Game.TurnOffTV();
            if (Input.GetKeyDown(KeyCode.M)) Game.ToggleMask();
            if (Input.GetKeyDown(KeyCode.C)) Game.ToggleAC();
            if (Input.GetKeyDown(KeyCode.E)) Game.OpenDoors();
            if (Input.GetKeyDown(KeyCode.Q)) Game.CloseDoors();
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
        }
    }
}
