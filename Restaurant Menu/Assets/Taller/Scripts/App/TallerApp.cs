using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Taller
{
    public enum AppScreen { Home, Levels, Intro, Play, Result }

    /// <summary>Game flow: menus, the current level, the selected part, and the glue between rules, 3D view, sound and UI.</summary>
    public class TallerApp : MonoBehaviour
    {
        public TallerRig rig;
        public PcView pc;
        public AudioKit audio;

        public AppScreen screen = AppScreen.Home;
        public LevelDef level;
        public Session session;
        public PartId? selected;
        public Outcome lastOutcome;
        public bool tutorialSeen;

        public event Action Changed;
        public event Action<Outcome> Acted;
        public event Action<string, Tone> Toast;

        const string PrefStars = "taller.stars.";
        const string PrefTutorial = "taller.tutorial";
        const string PrefSound = "taller.sound";

        bool bootedOnce;
        float levelStart;

        void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            tutorialSeen = PlayerPrefs.GetInt(PrefTutorial, 0) == 1;
            audio.enabledSounds = PlayerPrefs.GetInt(PrefSound, 1) == 1;
            rig.StateChanged += () => Changed?.Invoke();
            rig.Tapped += OnTapped;
            ShowHome();
        }

        // ---- progress ----

        public int Stars(int number) => PlayerPrefs.GetInt(PrefStars + number, 0);

        public bool Unlocked(int number) => number == 1 || Stars(number - 1) > 0;

        public int TotalStars => Enumerable.Range(1, Levels.All.Length).Sum(Stars);

        public void MarkTutorialSeen()
        {
            tutorialSeen = true;
            PlayerPrefs.SetInt(PrefTutorial, 1);
            Changed?.Invoke();
        }

        public void ToggleSound()
        {
            audio.enabledSounds = !audio.enabledSounds;
            PlayerPrefs.SetInt(PrefSound, audio.enabledSounds ? 1 : 0);
            Changed?.Invoke();
        }

        // ---- navigation ----

        void Go(AppScreen s)
        {
            screen = s;
            if (s != AppScreen.Play && rig.Mode == ViewMode.Ar) rig.SetMode(ViewMode.Table);
            Changed?.Invoke();
        }

        public void ShowHome()
        {
            session = null;
            selected = null;
            if (rig.Mode == ViewMode.Ar) rig.SetMode(ViewMode.Table);
            pc.gameObject.SetActive(true);
            pc.Build(new PcSim());
            pc.hotspotsOn = false;
            rig.Showcase();
            rig.SheetFraction = 0.1f;
            Go(AppScreen.Home);
        }

        public void ShowLevels() => Go(AppScreen.Levels);

        public void OpenIntro(int number)
        {
            level = Levels.All[number - 1];
            Go(AppScreen.Intro);
        }

        public void StartPlay()
        {
            session = new Session(level);
            levelStart = Time.realtimeSinceStartup;
            selected = null;
            bootedOnce = false;
            rig.autoOrbit = false;
            guided = false;
            pc.gameObject.SetActive(rig.Mode == ViewMode.Table || rig.EverTracked);
            pc.hotspotsOn = true;
            pc.Build(session.sim);
            rig.Focus(null);
            audio.Play("click");
            Go(AppScreen.Play);
        }

        public void Retry() => StartPlay();

        public void NextLevel()
        {
            int next = level.number + 1;
            if (next > Levels.All.Length) ShowLevels();
            else OpenIntro(next);
        }

        // ---- play ----

        void OnTapped(PartId? part)
        {
            if (screen != AppScreen.Play) return;
            Select(part);
        }

        public void Select(PartId? part)
        {
            if (selected.HasValue && pc.parts.TryGetValue(selected.Value, out var old)) old.SetSelected(false);
            selected = part;
            if (part.HasValue && pc.parts.TryGetValue(part.Value, out var p)) p.SetSelected(true);
            rig.Focus(part);
            audio.Play("tap");
            Changed?.Invoke();
        }

        public void Do(ActionId action, int arg = 0)
        {
            if (session == null || !selected.HasValue) return;
            Perform(action, selected.Value, arg);
        }

        public void Perform(ActionId action, PartId part, int arg = 0)
        {
            var o = session.Do(action, part, arg);
            lastOutcome = o;
            audio.Play(o.sfx);
            if (o.booted)
            {
                bootedOnce = true;
                pc.ShowBoot(o.boot);
                if (o.boot.kind == BootKind.Beeps) audio.Beeps(o.boot.beeps);
            }
            if (o.message != null && !o.needsTool) Toast?.Invoke(o.message, o.tone);
            if (o.warning != null) StartCoroutine(DelayedToast(o.warning, Tone.Warn, 1.4f));
            Acted?.Invoke(o);
            if (o.won) StartCoroutine(FinishAfter(2.6f));
            Changed?.Invoke();
        }

        IEnumerator DelayedToast(string text, Tone tone, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Toast?.Invoke(text, tone);
        }

        IEnumerator FinishAfter(float seconds)
        {
            audio.Play("win");
            yield return new WaitForSecondsRealtime(seconds);
            var s = session;
            if (s != null && s.won)
            {
                PlayerPrefs.SetInt(PrefStars + level.number, Mathf.Max(Stars(level.number), s.stars));
                PlayerPrefs.Save();
                Metrics.Add(new LevelRecord
                {
                    level = level.number, seconds = Time.realtimeSinceStartup - levelStart, hints = s.hintsUsed, helps = s.helpUsed,
                    faults = s.SafetyFaults, attempts = s.attempts, score = s.score, stars = s.stars,
                });
                Go(AppScreen.Result);
            }
        }

        public void ResetProgress()
        {
            for (int i = 1; i <= Levels.All.Length; i++) PlayerPrefs.DeleteKey(PrefStars + i);
            PlayerPrefs.DeleteKey(PrefTutorial);
            tutorialSeen = false;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public bool Hint(out string text, out int cost)
        {
            text = session.NextHint(out cost);
            if (text == null) return false;
            audio.Play("tap");
            Changed?.Invoke();
            return true;
        }

        // ---- checklist and help ----

        public bool guided;

        public TaskDef CurrentTaskDef
        {
            get
            {
                if (session == null) return null;
                int i = session.CurrentTask;
                return i < 0 ? null : session.Tasks[i];
            }
        }

        /// <summary>Takes the player to the part the current task is about.</summary>
        public void ShowCurrentTask()
        {
            var task = CurrentTaskDef;
            if (task == null) return;
            guided = true;
            Select(task.part);
        }

        /// <summary>Does the current task for the player, for a price.</summary>
        public void AutoStep()
        {
            var task = CurrentTaskDef;
            if (task == null) return;
            session.ChargeHelp();
            Select(task.part);
            foreach (var step in task.auto)
            {
                if (screen != AppScreen.Play) break;
                Perform(step.action, step.part, step.arg);
            }
        }

        public void ToggleMode() => rig.SetMode(rig.Mode == ViewMode.Table ? ViewMode.Ar : ViewMode.Table);

        // ---- simulation tick ----

        void Update()
        {
            pc.guide = guided && screen == AppScreen.Play ? CurrentTaskDef?.part : null;
            if (session == null || screen != AppScreen.Play) { audio.SetFans(false, 0f); return; }
            var sim = session.sim;
            audio.SetFans(sim.running, sim.Noise);
            if (!sim.running) { sim.temp = Mathf.MoveTowards(sim.temp, PcSim.Ambient, 25f * Time.deltaTime); return; }
            float steady = sim.SteadyTemp;
            sim.temp = Mathf.MoveTowards(sim.temp, steady, 14f * Time.deltaTime);
            if (sim.temp >= PcSim.ShutdownTemp)
            {
                sim.running = false;
                audio.Play("error");
                Toast?.Invoke("¡La PC se apagó sola por sobrecalentamiento!", Tone.Bad);
                Changed?.Invoke();
            }
        }
    }
}
