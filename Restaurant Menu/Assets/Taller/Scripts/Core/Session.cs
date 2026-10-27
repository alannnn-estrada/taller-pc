using System;
using System.Collections.Generic;
using System.Linq;

namespace Taller
{
    public enum Tone { Info, Good, Warn, Bad }

    public class Outcome
    {
        public PartId part;
        public ActionId action;
        public Tone tone = Tone.Info;
        public string message;
        public string warning;
        public int delta;
        public string sfx;
        public bool booted;
        public BootInfo boot;
        public bool won;
        public bool needsTool;
    }

    public class ActionOption
    {
        public ActionId id;
        public string label;
        public bool enabled = true;
        public string note;
        public bool primary;
    }

    public class LogEntry
    {
        public string text;
        public int delta;
    }

    /// <summary>One play of one level: the PC, the score and every rule about what the player may do.</summary>
    public class Session
    {
        public static readonly int[] HintCost = { 5, 10, 15 };

        public readonly LevelDef level;
        public readonly PcSim sim = new PcSim();
        public readonly List<LogEntry> log = new List<LogEntry>();
        public readonly HashSet<PartId> inspected = new HashSet<PartId>();
        readonly HashSet<(ActionId, PartId)> history = new HashSet<(ActionId, PartId)>();

        public int score = 100;
        public int hintsUsed;
        public int attempts;
        public bool won;
        public int stars;

        readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        bool simpleChecked;

        public Session(LevelDef level)
        {
            this.level = level;
            level.setup?.Invoke(sim);
        }

        public bool Safe => !sim.wallPlugged;

        public const int HelpCost = 10;

        public int helpUsed;
        public bool solutionViewed;

        /// <summary>Opening the full step-by-step solution counts as the complete answer and costs points once.</summary>
        public void ChargeSolution()
        {
            if (solutionViewed) return;
            solutionViewed = true;
            ChargeHelp();
            log[log.Count - 1].text = "Viste la solución paso a paso";
        }

        /// <summary>Times the player touched things while plugged in or without discharging static.</summary>
        public int SafetyFaults
        {
            get
            {
                counts.TryGetValue("hazard", out int h);
                counts.TryGetValue("static", out int s);
                return h + s;
            }
        }

        public bool Did(ActionId a, PartId p) => history.Contains((a, p));

        public TaskDef[] Tasks => level.tasks;

        /// <summary>The step to show now: the checklist's next one, unless the player undid something that blocks powering on.</summary>
        public TaskDef ActiveTask
        {
            get
            {
                int i = CurrentTask;
                if (i < 0) return null;
                var task = level.tasks[i];
                if (task.auto.Any(a => a.action == ActionId.PowerOn)) return TaskLists.Blocker(this) ?? task;
                return task;
            }
        }

        public int CurrentTask
        {
            get
            {
                for (int i = 0; i < level.tasks.Length; i++) if (!level.tasks[i].done(this)) return i;
                return -1;
            }
        }

        public int TasksDone => level.tasks.Count(t => t.done(this));

        /// <summary>Charges the price of asking the game to do the current step.</summary>
        public void ChargeHelp()
        {
            helpUsed++;
            score = Math.Max(0, score - HelpCost);
            log.Add(new LogEntry { text = "Pediste que la app hiciera un paso", delta = -HelpCost });
        }

        public string NextHint(out int cost)
        {
            cost = 0;
            if (hintsUsed >= level.hints.Length) return null;
            cost = HintCost[hintsUsed];
            score = Math.Max(0, score - cost);
            log.Add(new LogEntry { text = "Pista " + (hintsUsed + 1), delta = -cost });
            return level.hints[hintsUsed++];
        }

        int Penalize(string key, int amount, string why, int max = 1)
        {
            counts.TryGetValue(key, out int n);
            counts[key] = n + 1;
            if (n >= max) return 0;
            score = Math.Max(0, score - amount);
            log.Add(new LogEntry { text = why, delta = -amount });
            return -amount;
        }

        /// <summary>Checks the rules for touching the inside of the PC and returns the points lost plus a warning.</summary>
        int Safety(out string warning)
        {
            warning = null;
            if (sim.wallPlugged)
            {
                warning = "¡Peligro! La PC seguía conectada a la corriente. Desconecta el cable de la pared antes de tocar el interior.";
                return Penalize("hazard", 15, "Tocaste el interior con la PC conectada a la corriente.", 3);
            }
            if (!sim.grounded)
            {
                warning = "Descarga la estática tocando el metal del gabinete antes de manipular piezas.";
                return Penalize("static", 5, "Manipulaste piezas sin descargar la estática.");
            }
            return 0;
        }

        int Unneeded(PartId p)
        {
            if (level.needed.Contains(p)) return 0;
            return Penalize("unneeded" + (int)p, 5, "Tocaste una pieza que estaba bien: " + PartInfo.Name(p) + ".");
        }

        static Outcome Say(Outcome o, Tone tone, string message, string sfx = null)
        {
            o.tone = tone;
            o.message = message;
            o.sfx = sfx;
            return o;
        }

        public Outcome Do(ActionId a, PartId p, int arg = 0)
        {
            var o = new Outcome { part = p, action = a };
            if (a != ActionId.Inspect && PartInfo.NeedsOpenPanel(p) && !sim.panelOpen && a != ActionId.PowerOn)
                return Say(o, Tone.Info, "Abre el panel lateral para llegar a esta pieza.");

            string warn;
            switch (a)
            {
                case ActionId.Inspect:
                    Inspect(o, p);
                    break;

                case ActionId.Plug:
                    sim.wallPlugged = true;
                    Say(o, Tone.Good, "Conectaste el cable de corriente.", "plug");
                    break;
                case ActionId.Unplug:
                    sim.wallPlugged = false;
                    sim.running = false;
                    Say(o, Tone.Good, "Desconectaste el cable de la pared. Ahora sí es seguro abrir.", "plug");
                    break;
                case ActionId.SwitchOn:
                    sim.psuSwitchOn = true;
                    Say(o, Tone.Info, "Interruptor de la fuente en I (encendido).", "click");
                    break;
                case ActionId.SwitchOff:
                    sim.psuSwitchOn = false;
                    sim.running = false;
                    Say(o, Tone.Info, "Interruptor de la fuente en O (apagado). Aún conviene desconectar el cable.", "click");
                    break;

                case ActionId.OpenPanel:
                    if (sim.panelOpen) { Say(o, Tone.Info, "El panel ya está abierto."); break; }
                    if (!simpleChecked && level.simpleFirst.Length > 0 && !level.simpleFirst.All(inspected.Contains))
                    {
                        simpleChecked = true;
                        o.delta += Penalize("simple", 5, "Abriste la PC sin revisar primero lo más simple.");
                        o.warning = "Un técnico revisa primero lo simple: cable, interruptor, conexiones externas.";
                    }
                    if (sim.wallPlugged)
                    {
                        o.delta += Penalize("hazard", 15, "Abriste la PC con la corriente conectada.", 3);
                        o.warning = "¡Peligro! Abriste la PC conectada. Desconecta el cable de la pared primero.";
                    }
                    sim.panelOpen = true;
                    sim.running = false;
                    Say(o, Tone.Good, "Quitaste el panel lateral. Ya puedes ver el interior.", "panel");
                    break;
                case ActionId.ClosePanel:
                    sim.panelOpen = false;
                    Say(o, Tone.Info, "Cerraste el panel lateral.", "panel");
                    break;
                case ActionId.Ground:
                    sim.grounded = true;
                    Say(o, Tone.Good, "Tocaste el metal del gabinete: tu cuerpo ya no tiene estática.", "click");
                    break;

                case ActionId.Clean:
                    Clean(o, p, arg);
                    break;

                case ActionId.Connect:
                    o.delta += Safety(out warn);
                    o.warning = warn;
                    o.delta += Unneeded(p);
                    if (p == PartId.CpuFanHeader)
                    {
                        sim.cpuFanConnected = true;
                        Say(o, Tone.Good, "Conectaste el ventilador al conector CPU_FAN.", "plug");
                    }
                    else
                    {
                        sim.frontHeaderOn = true;
                        Say(o, Tone.Good, "Conectaste el cable del panel frontal a la placa.", "plug");
                    }
                    break;

                case ActionId.Reseat:
                    Reseat(o, p);
                    break;
                case ActionId.RamOpenClips:
                case ActionId.RamAlign:
                case ActionId.RamPress:
                case ActionId.RamRemove:
                    Ram(o, a, p);
                    break;

                case ActionId.DiskInsert:
                case ActionId.DiskScrew:
                case ActionId.DiskConnect:
                    Disk(o, a);
                    break;

                case ActionId.VideoToGpu:
                    o.delta += Unneeded(p);
                    sim.video = VideoPort.Gpu;
                    Say(o, Tone.Good, "Pasaste el cable del monitor al puerto de la tarjeta de video.", "plug");
                    break;
                case ActionId.VideoToBoard:
                    o.delta += Unneeded(p);
                    sim.video = VideoPort.Board;
                    Say(o, Tone.Info, "Pasaste el cable del monitor al puerto de la placa base.", "plug");
                    break;

                case ActionId.CoolerRemove:
                case ActionId.PasteClean:
                case ActionId.PasteSmall:
                case ActionId.PasteLarge:
                case ActionId.CoolerMount:
                    Cooler(o, a, p);
                    break;

                case ActionId.PowerOn:
                    PowerOn(o);
                    break;
                case ActionId.PowerOff:
                    sim.running = false;
                    Say(o, Tone.Info, "Apagaste la PC.", "click");
                    break;
            }
            if (o.tone != Tone.Bad && !o.needsTool) history.Add((a, p));
            return o;
        }

        void Clean(Outcome o, PartId p, int arg)
        {
            float dust = p switch
            {
                PartId.FanFront => sim.dustFront,
                PartId.FanRear => sim.dustRear,
                PartId.CpuFan or PartId.CpuCooler => sim.dustCpu,
                PartId.Gpu => sim.dustGpu,
                _ => sim.dustPsu,
            };
            if (dust < 0.02f) { Say(o, Tone.Info, "Ya estaba limpio."); return; }
            if (arg < 0) { o.needsTool = true; Say(o, Tone.Info, "¿Con qué lo limpias?"); return; }

            bool internalPart = p != PartId.PsuFan;
            if (sim.wallPlugged || (internalPart && !sim.grounded))
            {
                o.delta += Safety(out string warn);
                o.warning = warn;
            }

            var verdict = JudgeTool(p, (CleanTool)arg);
            if (!verdict.ok)
            {
                o.delta += Penalize(verdict.key, verdict.penalty, "Limpiaste con la herramienta equivocada: " + PartInfo.Name(p).ToLowerInvariant() + ".");
                Say(o, verdict.penalty >= 10 ? Tone.Bad : Tone.Warn, verdict.reason, "error");
                return;
            }
            switch (p)
            {
                case PartId.FanFront: sim.dustFront = 0f; break;
                case PartId.FanRear: sim.dustRear = 0f; break;
                case PartId.CpuFan: case PartId.CpuCooler: sim.dustCpu = 0f; break;
                case PartId.Gpu: sim.dustGpu = 0f; break;
                default: sim.dustPsu = 0f; break;
            }
            Say(o, Tone.Good, "Quitaste el polvo de " + PartInfo.Name(p).ToLowerInvariant() + ". " + verdict.reason, "clean");
        }

        /// <summary>Whether a cleaning tool suits a part, and why: the answer depends on what the part is.</summary>
        public static (bool ok, int penalty, string key, string reason) JudgeTool(PartId part, CleanTool tool)
        {
            bool psu = part == PartId.PsuFan;
            bool heatsink = part == PartId.CpuFan || part == PartId.CpuCooler;
            bool gpu = part == PartId.Gpu;
            bool caseFan = part == PartId.FanFront || part == PartId.FanRear;
            switch (tool)
            {
                case CleanTool.CompressedAir:
                    return (true, 0, null, psu ? "Aire comprimido desde afuera, sin abrir la fuente: es lo correcto."
                        : heatsink || gpu ? "Aire comprimido en ráfagas cortas, sujetando las aspas para que no giren de más."
                        : "Aire comprimido en ráfagas cortas: saca el polvo sin tocar nada.");
                case CleanTool.AntistaticBrush:
                    return (true, 0, null, "La brocha antiestática sacude el polvo sin generar estática.");
                case CleanTool.Vacuum:
                    return (false, 10, "vacuum", psu
                        ? "No uses aspiradora: genera estática y la fuente guarda carga eléctrica peligrosa aunque esté desconectada."
                        : "No uses aspiradora: sus plásticos generan estática que puede dañar chips y puede girar las aspas más rápido de lo normal.");
                case CleanTool.WetCloth:
                    return (false, 15, "wet", psu
                        ? "Nunca mojes la fuente: el agua dentro causa cortos y puede dar descarga."
                        : "Nunca uses líquidos dentro de la PC: la humedad causa cortos y corrosión, aunque esté apagada.");
                default:
                    if (caseFan)
                        return (true, 0, null, "El alcohol isopropílico con un paño sin pelusa sirve para grasa pegada; con la PC apagada y dejándolo secar.");
                    if (heatsink)
                        return (false, 3, "alcohol", "No hace falta: deja residuos entre las aletas. El alcohol se usa para quitar pasta térmica, no el polvo.");
                    if (gpu)
                        return (false, 3, "alcohol", "No lo uses sobre la tarjeta de video: puede dañar etiquetas y componentes. El aire o la brocha limpian mejor.");
                    return (false, 10, "alcohol", "No abras ni mojes la fuente: guarda carga eléctrica peligrosa. Solo límpiala por fuera con aire comprimido.");
            }
        }

        void Reseat(Outcome o, PartId p)
        {
            o.delta += Safety(out string warn);
            o.warning = warn;
            if (p == PartId.Gpu)
            {
                if (sim.gpuSeated) { Say(o, Tone.Info, "La tarjeta de video ya estaba bien asentada."); return; }
                sim.gpuSeated = true;
                Say(o, Tone.Good, "Presionaste la tarjeta de video hasta el clic.", "snap");
                return;
            }
            var slot = sim.ram[PartInfo.RamIndex(p)];
            if (slot.state != RamState.Loose)
            {
                Say(o, Tone.Info, "Este módulo ya estaba bien asentado.");
                return;
            }
            slot.state = RamState.Seated;
            Say(o, Tone.Good, "Presionaste el módulo de RAM hasta oír el clic de las pestañas.", "snap");
        }

        void Ram(Outcome o, ActionId a, PartId p)
        {
            var slot = sim.ram[PartInfo.RamIndex(p)];
            o.delta += Safety(out string warn);
            o.warning = warn;
            switch (a)
            {
                case ActionId.RamOpenClips:
                    slot.clipsOpen = true;
                    Say(o, Tone.Info, "Abriste las pestañas de la ranura.", "click");
                    break;
                case ActionId.RamAlign:
                    sim.handNotchAligned = true;
                    Say(o, Tone.Good, "Giraste el módulo: la muesca ya coincide con la guía de la ranura.", "click");
                    break;
                case ActionId.RamRemove:
                    o.delta += Unneeded(p);
                    sim.handRamGb += slot.gb;
                    slot.state = RamState.Empty;
                    slot.clipsOpen = true;
                    sim.handNotchAligned = false;
                    Say(o, Tone.Info, "Retiraste el módulo. Lo tienes en la mano.", "click");
                    break;
                default:
                    if (slot.state != RamState.Empty || sim.handRamGb <= 0) { Say(o, Tone.Info, "No hay nada que instalar aquí."); break; }
                    if (!slot.clipsOpen) { Say(o, Tone.Info, "Abre primero las pestañas de la ranura."); break; }
                    if (!sim.handNotchAligned)
                    {
                        o.delta += Penalize("force", 10, "Forzaste un módulo de RAM con la muesca mal alineada.");
                        Say(o, Tone.Bad, "¡No fuerces! La muesca no coincide. Alinéala antes de presionar.", "error");
                        break;
                    }
                    slot.state = RamState.Seated;
                    slot.gb = sim.handRamGb;
                    slot.clipsOpen = false;
                    sim.handRamGb = 0;
                    sim.handNotchAligned = false;
                    Say(o, Tone.Good, "¡Clic! El módulo quedó instalado.", "snap");
                    break;
            }
        }

        void Disk(Outcome o, ActionId a)
        {
            o.delta += Safety(out string warn);
            o.warning = warn;
            o.delta += Unneeded(PartId.DiskBay);
            switch (a)
            {
                case ActionId.DiskInsert:
                    if (!sim.handDisk) { Say(o, Tone.Info, "No hay un disco nuevo para instalar."); break; }
                    sim.handDisk = false;
                    sim.diskInBay = true;
                    Say(o, Tone.Good, "Deslizaste el disco en la bahía. Aún está suelto: falta atornillarlo.", "click");
                    break;
                case ActionId.DiskScrew:
                    if (!sim.diskInBay) { Say(o, Tone.Info, "Primero desliza el disco en la bahía."); break; }
                    sim.diskScrewed = true;
                    Say(o, Tone.Good, "Atornillaste el disco: ya no se mueve ni vibra.", "screw");
                    break;
                default:
                    if (!sim.diskInBay) { Say(o, Tone.Info, "Primero desliza el disco en la bahía."); break; }
                    sim.diskConnected = true;
                    Say(o, Tone.Good, "Conectaste el cable SATA de datos y el cable de energía de la fuente.", "plug");
                    break;
            }
        }

        void Cooler(Outcome o, ActionId a, PartId p)
        {
            o.delta += Safety(out string warn);
            o.warning = warn;
            switch (a)
            {
                case ActionId.CoolerRemove:
                    o.delta += Unneeded(PartId.CpuCooler);
                    sim.coolerMounted = false;
                    sim.running = false;
                    Say(o, Tone.Info, "Retiraste el disipador. Se ve el procesador y la pasta térmica vieja.", "panel");
                    break;
                case ActionId.PasteClean:
                    sim.paste = PasteState.None;
                    Say(o, Tone.Good, "Limpiaste la pasta vieja con alcohol isopropílico y un paño sin pelusa.", "clean");
                    break;
                case ActionId.PasteSmall:
                    if (sim.paste != PasteState.None) { Say(o, Tone.Info, "Primero limpia la pasta vieja."); break; }
                    sim.paste = PasteState.Small;
                    Say(o, Tone.Good, "Pusiste una gota del tamaño de un chícharo en el centro del procesador.", "click");
                    break;
                case ActionId.PasteLarge:
                    if (sim.paste != PasteState.None) { Say(o, Tone.Info, "Primero limpia la pasta vieja."); break; }
                    sim.paste = PasteState.Large;
                    o.delta += Penalize("paste", 5, "Pusiste demasiada pasta térmica.");
                    Say(o, Tone.Warn, "Demasiada pasta se desborda y enfría peor. Con una gota pequeña basta.", "error");
                    break;
                default:
                    if (sim.paste == PasteState.None) { Say(o, Tone.Info, "Aplica pasta térmica antes de montar el disipador."); break; }
                    sim.coolerMounted = true;
                    Say(o, Tone.Good, "Montaste el disipador y lo apretaste en cruz.", "screw");
                    break;
            }
        }

        void PowerOn(Outcome o)
        {
            if (sim.running) { Say(o, Tone.Info, "La PC ya está encendida."); return; }
            if (!sim.coolerMounted)
            {
                o.delta += Penalize("nocooler", 10, "Intentaste encender sin disipador.");
                Say(o, Tone.Bad, "No enciendas sin disipador: el procesador se quemaría en segundos.", "error");
                return;
            }
            if (sim.panelOpen)
            {
                o.delta += Penalize("poweropen", 3, "Encendiste con el panel abierto.");
                o.warning = "Mejor cierra el panel antes de encender: protege tus manos y mantiene el flujo de aire.";
            }
            attempts++;
            var info = sim.Evaluate();
            sim.running = info.Running;
            sim.temp = PcSim.Ambient;
            sim.grounded = false;
            o.booted = true;
            o.boot = info;
            o.tone = info.Good ? Tone.Good : info.kind == BootKind.NoSignal || info.kind == BootKind.OkSingleChannel ? Tone.Warn : Tone.Bad;
            o.message = info.text;
            o.sfx = info.Good ? "boot" : "error";
            if (level.won(sim, info) && !won)
            {
                won = true;
                stars = score >= 85 ? 3 : score >= 60 ? 2 : 1;
                o.won = true;
            }
        }

        // ---- inspection ----

        void Inspect(Outcome o, PartId p)
        {
            inspected.Add(p);
            if (PartInfo.NeedsOpenPanel(p) && !sim.panelOpen)
            {
                Say(o, Tone.Info, "Para revisar esta pieza abre el panel lateral.");
                inspected.Remove(p);
                return;
            }
            bool ok = true;
            string text;
            switch (p)
            {
                case PartId.PowerCable:
                    ok = sim.wallPlugged;
                    text = ok ? "El cable está bien conectado a la fuente y a la pared." : "El cable está desconectado de la pared.";
                    break;
                case PartId.PsuSwitch:
                    ok = sim.psuSwitchOn;
                    text = ok ? "El interruptor está en I: la fuente está encendida." : "El interruptor está en O: la fuente está apagada.";
                    break;
                case PartId.PowerButton:
                    text = sim.frontHeaderOn ? "El botón se siente firme y regresa solo." : "El botón se oprime bien. Si no pasa nada, quizá su conexión interna no llega a la placa.";
                    ok = sim.frontHeaderOn;
                    break;
                case PartId.FrontHeader:
                    ok = sim.frontHeaderOn;
                    text = ok ? "El conector del panel frontal está bien puesto en la placa." : "Este conector está suelto: sin él, la placa no recibe la señal del botón.";
                    break;
                case PartId.Monitor:
                    if (!sim.running) text = "El monitor está en espera. Enciende la PC para ver qué muestra.";
                    else if (sim.video != VideoPort.Gpu) { ok = false; text = "El monitor muestra «Sin señal»: la imagen no le está llegando."; }
                    else text = "El monitor muestra imagen.";
                    break;
                case PartId.VideoCable:
                    ok = sim.video == VideoPort.Gpu;
                    text = ok ? "El cable de video está en el puerto de la tarjeta de video." : "El cable está en el puerto de la placa base. Con tarjeta de video dedicada, ese puerto no da imagen.";
                    break;
                case PartId.Gpu:
                    ok = sim.gpuSeated && sim.dustGpu < 0.3f;
                    text = !sim.gpuSeated ? "La tarjeta de video no está completamente metida en su ranura."
                        : sim.dustGpu >= 0.3f ? "La tarjeta está bien asentada, pero sus ventiladores tienen mucho polvo."
                        : "La tarjeta de video está bien asentada y limpia.";
                    break;
                case PartId.Ram1:
                case PartId.Ram2:
                case PartId.Ram3:
                case PartId.Ram4:
                    var slot = sim.ram[PartInfo.RamIndex(p)];
                    ok = slot.state != RamState.Loose;
                    text = slot.state == RamState.Loose ? "El módulo no está completamente insertado: una pestaña quedó sin hacer clic."
                        : slot.state == RamState.Seated ? "Módulo de " + slot.gb + " GB bien asentado, con las dos pestañas cerradas."
                        : "Ranura vacía.";
                    break;
                case PartId.FanFront: text = DustText(sim.dustFront, out ok); break;
                case PartId.FanRear: text = DustText(sim.dustRear, out ok); break;
                case PartId.PsuFan: text = DustText(sim.dustPsu, out ok); break;
                case PartId.CpuFan:
                    text = DustText(sim.dustCpu, out ok);
                    if (!sim.cpuFanConnected) { ok = false; text = "El ventilador no gira porque su cable no está conectado."; }
                    break;
                case PartId.CpuFanHeader:
                    ok = sim.cpuFanConnected;
                    text = ok ? "El ventilador está conectado al CPU_FAN." : "El conector CPU_FAN está vacío: el ventilador no recibe energía.";
                    break;
                case PartId.CpuCooler:
                    if (sim.coolerMounted) text = "El disipador está firme. Para ver la pasta térmica hay que retirarlo.";
                    else
                    {
                        text = sim.paste switch
                        {
                            PasteState.Dry => "La pasta está seca y agrietada: ya no transfiere bien el calor.",
                            PasteState.None => "Procesador limpio, sin pasta.",
                            PasteState.Small => "Pasta nueva en cantidad correcta.",
                            PasteState.Large => "Hay demasiada pasta.",
                            _ => "La pasta se ve bien.",
                        };
                        ok = sim.paste == PasteState.Good || sim.paste == PasteState.Small;
                    }
                    break;
                case PartId.DiskBay:
                    ok = !sim.diskInBay || sim.DiskInstalled;
                    text = sim.handDisk ? "La bahía está vacía y tienes el disco nuevo en la mano."
                        : !sim.diskInBay ? "La bahía de disco está vacía."
                        : sim.DiskInstalled ? "El disco está bien montado, atornillado y conectado."
                        : "El disco está en la bahía, pero falta " + (!sim.diskScrewed ? "atornillarlo" : "") + (!sim.diskScrewed && !sim.diskConnected ? " y " : "") + (!sim.diskConnected ? "conectar sus cables" : "") + ".";
                    break;
                case PartId.SidePanel: text = sim.panelOpen ? "El panel está retirado." : "Panel de cristal, bien colocado."; break;
                case PartId.Chassis: text = "Metal sin pintura: sirve para descargar la estática."; break;
                case PartId.Psu: text = "La fuente luce normal por fuera."; break;
                default: text = "La pieza luce normal."; break;
            }
            Say(o, ok ? Tone.Good : Tone.Warn, text);
        }

        static string DustText(float dust, out bool ok)
        {
            ok = dust < 0.3f;
            if (dust >= 0.6f) return "Tiene mucho polvo acumulado: gira con dificultad.";
            if (dust >= 0.3f) return "Tiene una capa visible de polvo.";
            if (dust >= 0.02f) return "Tiene un poco de polvo, nada grave.";
            return "Está limpio.";
        }

        // ---- action menu ----

        public List<ActionOption> Options(PartId p)
        {
            var list = new List<ActionOption>();
            void Add(ActionId id, string label, bool enabled = true, string note = null, bool primary = false) =>
                list.Add(new ActionOption { id = id, label = label, enabled = enabled, note = note, primary = primary });

            bool open = sim.panelOpen;
            string needOpen = open ? null : "Abre el panel lateral";

            switch (p)
            {
                case PartId.PowerCable:
                    if (sim.wallPlugged) Add(ActionId.Unplug, "Desconectar de la pared", primary: true);
                    else Add(ActionId.Plug, "Conectar a la pared");
                    break;
                case PartId.PsuSwitch:
                    if (sim.psuSwitchOn) Add(ActionId.SwitchOff, "Apagar (O)");
                    else Add(ActionId.SwitchOn, "Encender (I)");
                    break;
                case PartId.SidePanel:
                    if (open) Add(ActionId.ClosePanel, "Colocar el panel");
                    else Add(ActionId.OpenPanel, "Quitar el panel", primary: true);
                    break;
                case PartId.Chassis:
                    Add(ActionId.Ground, "Descargar estática", primary: !sim.grounded);
                    break;
                case PartId.PowerButton:
                    if (sim.running) Add(ActionId.PowerOff, "Apagar la PC");
                    else Add(ActionId.PowerOn, "Encender la PC", primary: true);
                    break;
                case PartId.FanFront:
                case PartId.FanRear:
                case PartId.CpuFan:
                case PartId.Gpu:
                case PartId.PsuFan:
                    if (p == PartId.Gpu && !sim.gpuSeated) Add(ActionId.Reseat, "Presionar hasta el clic", open, needOpen, true);
                    Add(ActionId.Clean, "Limpiar el polvo", p == PartId.PsuFan || open, needOpen);
                    break;
                case PartId.CpuFanHeader:
                    if (!sim.cpuFanConnected) Add(ActionId.Connect, "Conectar el ventilador", open, needOpen, true);
                    break;
                case PartId.FrontHeader:
                    if (!sim.frontHeaderOn) Add(ActionId.Connect, "Conectar el cable", open, needOpen, true);
                    break;
                case PartId.Ram1:
                case PartId.Ram2:
                case PartId.Ram3:
                case PartId.Ram4:
                    var slot = sim.ram[PartInfo.RamIndex(p)];
                    if (slot.state == RamState.Loose) Add(ActionId.Reseat, "Presionar hasta el clic", open, needOpen, true);
                    else if (slot.state == RamState.Seated) Add(ActionId.RamRemove, "Retirar el módulo", open, needOpen);
                    else if (sim.handRamGb > 0)
                    {
                        Add(ActionId.RamOpenClips, "1 · Abrir las pestañas", open && !slot.clipsOpen, open ? null : needOpen);
                        Add(ActionId.RamAlign, "2 · Alinear la muesca", open && !sim.handNotchAligned, open ? null : needOpen);
                        Add(ActionId.RamPress, "3 · Presionar el módulo", open, needOpen, true);
                    }
                    break;
                case PartId.VideoCable:
                    if (sim.video == VideoPort.Board) Add(ActionId.VideoToGpu, "Pasar a la tarjeta de video", primary: true);
                    else Add(ActionId.VideoToBoard, "Pasar a la placa base");
                    break;
                case PartId.DiskBay:
                    if (sim.handDisk) Add(ActionId.DiskInsert, "1 · Deslizar el disco en la bahía", open, needOpen, true);
                    if (sim.diskInBay)
                    {
                        Add(ActionId.DiskScrew, "2 · Atornillar el disco", open && !sim.diskScrewed, open ? null : needOpen);
                        Add(ActionId.DiskConnect, "3 · Conectar SATA y energía", open && !sim.diskConnected, open ? null : needOpen);
                    }
                    break;
                case PartId.CpuCooler:
                    if (sim.coolerMounted) Add(ActionId.CoolerRemove, "Retirar el disipador", open, needOpen);
                    else
                    {
                        Add(ActionId.PasteClean, "Limpiar la pasta vieja", sim.paste != PasteState.None);
                        Add(ActionId.PasteSmall, "Pasta: gota de chícharo", sim.paste == PasteState.None);
                        Add(ActionId.PasteLarge, "Pasta: mucha cantidad", sim.paste == PasteState.None);
                        Add(ActionId.CoolerMount, "Montar el disipador", true, null, true);
                    }
                    break;
            }
            list.Insert(0, new ActionOption { id = ActionId.Inspect, label = "Revisar" });
            return list;
        }
    }
}
