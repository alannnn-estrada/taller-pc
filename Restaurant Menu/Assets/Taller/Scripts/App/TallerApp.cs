using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Taller
{
    public enum AppScreen { Home, Levels, Intro, Play, Result, Stats }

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
        const string PrefMusic = "taller.music";
        const string PrefHaptics = "taller.haptics";

        bool bootedOnce;
        float levelStart;

        void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            tutorialSeen = PlayerPrefs.GetInt(PrefTutorial, 0) == 1;
            audio.enabledSounds = PlayerPrefs.GetInt(PrefSound, 1) == 1;
            audio.enabledMusic = PlayerPrefs.GetInt(PrefMusic, 1) == 1;
            Haptics.Enabled = PlayerPrefs.GetInt(PrefHaptics, 1) == 1;
            rig.StateChanged += () => Changed?.Invoke();
            rig.Tapped += OnTapped;
            rig.Gesture += (action, part) => { if (screen == AppScreen.Play && session != null) Perform(action, part); };
            rig.ScrubDone += OnScrubDone;
            rig.Egg += OnEgg;
            ApplyTheme();
            rig.Orbited += () => { if (!OrbitedOnce) PlayerPrefs.SetInt(PrefOrbited, 1); };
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

        const string PrefHowTo = "taller.howto";
        const string PrefGuide = "taller.guide";

        // ---- the customer talks while the case goes on ----

        public event Action<string> Said;
        float nextSpeak;
        int speakSalt;
        int lastDone;

        void Speak(Mood mood, bool force = false)
        {
            if (level == null || (!force && Time.unscaledTime < nextSpeak)) return;
            nextSpeak = Time.unscaledTime + 4.5f;
            Said?.Invoke(Customers.Say(level.number, mood, speakSalt++));
        }

        IEnumerator SpeakLater(Mood mood, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (screen == AppScreen.Play) Speak(mood, true);
        }

        // ---- hidden objects ----

        readonly System.Collections.Generic.Dictionary<string, int> eggTaps = new();
        float lastTitleTap;
        int titleTaps;

        void OnEgg(string key)
        {
            eggTaps.TryGetValue(key, out int n);
            n++;
            eggTaps[key] = n;
            audio.Play("toggle");
            if (key == "ball")
            {
                string[] lines = { "Una bolita roja y blanca. No parece parte del caso.", "Se mueve un poco… sacudida.", "Sacudida… sacudida… ¡clic! ¿Atrapaste algo?" };
                Toast?.Invoke(lines[(n - 1) % lines.Length], Tone.Info);
                if (n % lines.Length == 0) { audio.Play("win"); Haptics.Success(); }
            }
            else if (key == "cube")
                Toast?.Invoke(n % 2 == 1 ? "Un cubo con un corazón. Lleva un rato mirándote." : "El pastel es una mentira.", Tone.Info);
            else
            {
                string[] lines = key switch
                {
                    "duck" => new[] { "Cuac. Explicarle el problema al patito ya resolvió la mitad.", "El patito no juzga tus cables." },
                    "robot" => new[] { "Bip, bop. Ninguna de las tres leyes menciona limpiar el polvo.", "Se le acabó la cuerda… o eso dice." },
                    "floppy" => new[] { "Un objeto con la forma del ícono de «guardar». Guardaba 1.44 MB.", "Alguien dijo que esto era «la nube»." },
                    _ => new[] { "El pingüino jura que en su sistema esto ya funciona.", "Prefiere la terminal. No hables de ventanas." },
                };
                Toast?.Invoke(lines[(n - 1) % lines.Length], Tone.Info);
                if (n % 5 == 0) { audio.Play("win"); Haptics.Success(); }
            }
        }

        /// <summary>Seven quick taps on the title.</summary>
        public void TitleTap()
        {
            if (Time.unscaledTime - lastTitleTap > 1.2f) titleTaps = 0;
            lastTitleTap = Time.unscaledTime;
            if (++titleTaps < 7) return;
            titleTaps = 0;
            audio.Play("win");
            Haptics.Success();
            Toast?.Invoke("¡Es peligroso ir solo! Toma esto: un buen par de pinzas.", Tone.Good);
        }

        // ---- looks and accessibility ----

        public void ApplyTheme()
        {
            if (rig != null && rig.tableCamera != null) rig.tableCamera.backgroundColor = Unlocks.Theme.wall;
        }

        /// <summary>Redraws the PC (home screen only) after the wall colour changes.</summary>
        public void RebuildPc()
        {
            if (screen == AppScreen.Home) pc.Build(new PcSim());
        }

        public void CycleTextSize()
        {
            PlayerPrefs.SetInt("taller.text", (PlayerPrefs.GetInt("taller.text", 0) + 1) % 3);
        }

        const string PrefLabels = "taller.labels";

        /// <summary>Floating part names over the PC (also in AR); the player can hide them.</summary>
        public bool LabelsOn => PlayerPrefs.GetInt(PrefLabels, 1) == 1;

        public void SetLabels(bool on)
        {
            PlayerPrefs.SetInt(PrefLabels, on ? 1 : 0);
            Changed?.Invoke();
        }

        public void ToggleColorBlind() => PlayerPrefs.SetInt("taller.cb", PlayerPrefs.GetInt("taller.cb", 0) == 1 ? 0 : 1);
        const string PrefOrbited = "taller.orbited";

        /// <summary>The pointing hand: on for the first game, off once level 1 is solved, and always switchable in the settings.</summary>
        public bool GuideOn => PlayerPrefs.GetInt(PrefGuide, 1) == 1;

        public void SetGuide(bool on)
        {
            PlayerPrefs.SetInt(PrefGuide, on ? 1 : 0);
            Changed?.Invoke();
        }

        public bool OrbitedOnce => PlayerPrefs.GetInt(PrefOrbited, 0) == 1;

        /// <summary>Whether the "how to do it" card shows under the PC when nothing is selected.</summary>
        public bool HowTo => PlayerPrefs.GetInt(PrefHowTo, 1) == 1;

        public void SetHowTo(bool on)
        {
            PlayerPrefs.SetInt(PrefHowTo, on ? 1 : 0);
            Changed?.Invoke();
        }

        public void Refresh() => Changed?.Invoke();

        // ---- cleaning by rubbing the part with a finger ----

        CleanTool scrubTool;

        public bool Scrubbing => rig.scrubPart.HasValue;

        public PartId? ScrubPart => rig.scrubPart;

        public float ScrubProgress => rig.scrubProgress;

        /// <summary>A right tool starts the rubbing; a wrong one is judged at once so the player sees why it fails.</summary>
        public void CleanWith(PartId part, CleanTool tool)
        {
            if (!Session.JudgeTool(part, tool).ok) { Perform(ActionId.Clean, part, (int)tool); return; }
            scrubTool = tool;
            rig.BeginScrub(part);
            audio.Play("whoosh");
            Changed?.Invoke();
        }

        public void CancelScrub()
        {
            rig.EndScrub();
            Changed?.Invoke();
        }

        void OnScrubDone(PartId part)
        {
            rig.EndScrub();
            Perform(ActionId.Clean, part, (int)scrubTool);
        }

        /// <summary>Camera shortcut: 0 glass side, 1 front, 2 back.</summary>
        public void ShowView(int index)
        {
            if (selected.HasValue) Select(null);
            rig.ViewPreset(index);
            audio.Play("tap");
        }

        public void GoToTask(TaskDef task)
        {
            if (task == null) return;
            guided = true;
            Select(task.part);
        }

        public void ToggleMusic()
        {
            audio.enabledMusic = !audio.enabledMusic;
            PlayerPrefs.SetInt(PrefMusic, audio.enabledMusic ? 1 : 0);
            Changed?.Invoke();
        }

        public void ToggleHaptics()
        {
            Haptics.Enabled = !Haptics.Enabled;
            PlayerPrefs.SetInt(PrefHaptics, Haptics.Enabled ? 1 : 0);
            Haptics.Tap(30);
            Changed?.Invoke();
        }

        public void ShowStats() => Go(AppScreen.Stats);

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

        public LevelDef LevelFor(int number) => Levels.All[number - 1];

        public void OpenIntro(int number)
        {
            level = LevelFor(number);
            Go(AppScreen.Intro);
        }

        public void StartPlay()
        {
            session = new Session(level);
            lastDone = 0;
            StartCoroutine(SpeakLater(Mood.Start, 1.4f));
            pc.wallpaper = level.number;
            ApplyTheme();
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
            if (part.HasValue && screen == AppScreen.Play && Notebook.Mark(part.Value))
                Toast?.Invoke("Nueva nota en tu libreta: " + PartInfo.NotebookName(part.Value), Tone.Info);
            Haptics.Tap(10);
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

        static readonly System.Collections.Generic.HashSet<ActionId> Sparky = new()
        {
            ActionId.Plug, ActionId.Connect, ActionId.Reseat, ActionId.RamPress, ActionId.DiskInsert, ActionId.DiskScrew, ActionId.DiskConnect,
            ActionId.VideoToGpu, ActionId.CoolerMount, ActionId.PowerOn,
        };

        static readonly System.Collections.Generic.HashSet<ActionId> Closing = new()
        {
            ActionId.OpenPanel, ActionId.ClosePanel, ActionId.Unplug, ActionId.Plug, ActionId.Ground, ActionId.SwitchOn, ActionId.SwitchOff,
            ActionId.Connect, ActionId.Reseat, ActionId.VideoToGpu, ActionId.VideoToBoard, ActionId.PowerOn, ActionId.PowerOff, ActionId.Clean,
        };

        public void Perform(ActionId action, PartId part, int arg = 0)
        {
            var o = session.Do(action, part, arg);
            lastOutcome = o;
            audio.Play(o.sfx);
            if (o.tone == Tone.Good) { if (action == ActionId.Clean) pc.Dust(part); else if (Sparky.Contains(action)) pc.Spark(part); }
            if (o.tone == Tone.Bad) rig.Shake(0.012f, 0.3f);
            if (o.tone == Tone.Bad) Haptics.Error();
            else if (o.warning != null) Haptics.Pulse(90);
            else if (o.tone != Tone.Info) Haptics.Tap(18);
            if (o.booted)
            {
                bootedOnce = true;
                pc.ShowBoot(o.boot);
                if (o.boot.kind == BootKind.Beeps)
                {
                    audio.Beeps(o.boot.beeps);
                    Haptics.Beeps(o.boot.beeps);
                }
            }
            if (o.won) Haptics.Success();
            if (o.message != null && !o.needsTool) Toast?.Invoke(o.message, o.tone);
            if (o.warning != null) StartCoroutine(DelayedToast(o.warning, Tone.Warn, 1.4f));
            Acted?.Invoke(o);
            if (o.won)
            {
                StartCoroutine(FinishAfter(5f));
                StartCoroutine(ShowMonitorSoon());
            }
            if (o.booted && !o.boot.Good) Speak(Mood.BootBad);
            else if (o.tone == Tone.Bad || (o.tone == Tone.Warn && o.warning == null)) Speak(Mood.Wrong);
            else if (o.tone == Tone.Good && session.TasksDone > lastDone) Speak(Mood.Good);
            lastDone = session.TasksDone;
            // One-shot actions finish with the part: close its sheet and pull the camera back. Multi-step jobs keep it open.
            if (o.tone == Tone.Good && selected.HasValue && Closing.Contains(action)) Select(null);
            Changed?.Invoke();
        }

        IEnumerator DelayedToast(string text, Tone tone, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            audio.Play("warn");
            Toast?.Invoke(text, tone);
        }

        /// <summary>Once the PC works, the camera moves to the monitor so the player sees the desktop picture before the result.</summary>
        IEnumerator ShowMonitorSoon()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if (session != null && session.won && rig.Mode == ViewMode.Table) rig.Focus(PartId.Monitor);
        }

        IEnumerator FinishAfter(float seconds)
        {
            audio.Play("win");
            yield return new WaitForSecondsRealtime(seconds);
            var s = session;
            if (s != null && s.won)
            {
                PlayerPrefs.SetInt(PrefStars + level.number, Mathf.Max(Stars(level.number), s.stars));
                if (level.number == 1) PlayerPrefs.SetInt(PrefGuide, 0);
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
            PlayerPrefs.DeleteKey(PrefHowTo);
            PlayerPrefs.DeleteKey(PrefGuide);
            PlayerPrefs.DeleteKey(PrefOrbited);
            PlayerPrefs.DeleteKey(PrefLabels);
            PlayerPrefs.DeleteKey("taller.wall");
            Notebook.Reset();
            tutorialSeen = false;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public bool Hint(out string text, out int cost)
        {
            text = session.NextHint(out cost);
            if (text == null) return false;
            audio.Play("hint");
            Haptics.Tap(20);
            Changed?.Invoke();
            return true;
        }

        // ---- checklist and help ----

        public bool guided;

        public TaskDef CurrentTaskDef
        {
            get
            {
                return session?.ActiveTask;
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
            audio.musicLevel = screen == AppScreen.Play ? 0.6f : 1f;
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
