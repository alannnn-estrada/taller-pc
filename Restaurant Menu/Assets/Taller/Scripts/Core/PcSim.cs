using System;
using System.Linq;

namespace Taller
{
    /// <summary>Every piece the player can touch.</summary>
    public enum PartId
    {
        SidePanel, Chassis, PowerCable, PsuSwitch, Psu, PsuFan, PowerButton, FrontHeader,
        FanFront, FanRear, CpuCooler, CpuFan, CpuFanHeader, Ram1, Ram2, Ram3, Ram4,
        Gpu, VideoCable, Monitor, Motherboard, DiskBay,
    }

    public enum ActionId
    {
        Inspect, Plug, Unplug, SwitchOn, SwitchOff, OpenPanel, ClosePanel, Ground, Clean, Connect,
        Reseat, RamOpenClips, RamAlign, RamPress, RamRemove, VideoToGpu, VideoToBoard,
        CoolerRemove, PasteClean, PasteSmall, PasteLarge, CoolerMount, PowerOn, PowerOff,
        DiskInsert, DiskScrew, DiskConnect,
    }

    public enum CleanTool { CompressedAir, AntistaticBrush, Vacuum, WetCloth, Alcohol }

    public enum RamState { Empty, Loose, Seated }

    public enum VideoPort { Gpu, Board }

    public enum PasteState { Good, Dry, None, Small, Large }

    public enum BootKind { Ok, OkHot, OkSingleChannel, NoPower, ButtonDead, Beeps, NoSignal, Overheat }

    public class RamSlot
    {
        public RamState state;
        public int gb = 8;
        public bool clipsOpen;
    }

    public struct BootInfo
    {
        public BootKind kind;
        /// <summary>Beep pattern: 's' short, 'l' long. Empty when silent.</summary>
        public string beeps;
        public string text;
        public bool Running => kind == BootKind.Ok || kind == BootKind.OkHot || kind == BootKind.OkSingleChannel || kind == BootKind.NoSignal || kind == BootKind.Overheat;
        public bool Good => kind == BootKind.Ok;
    }

    /// <summary>State of the desktop PC and the rules that decide whether it boots. No Unity types, so it can be tested headless.</summary>
    public class PcSim
    {
        public bool wallPlugged = true;
        public bool psuSwitchOn = true;
        public bool frontHeaderOn = true;
        public bool panelOpen;
        public bool grounded;

        public readonly RamSlot[] ram = { new RamSlot(), new RamSlot(), new RamSlot(), new RamSlot() };
        public int handRamGb;
        public bool handNotchAligned;

        public bool handDisk;
        public bool diskInBay, diskScrewed, diskConnected;

        public bool gpuSeated = true;
        public VideoPort video = VideoPort.Gpu;

        public float dustFront, dustRear, dustCpu, dustGpu, dustPsu;
        public bool cpuFanConnected = true;
        public bool coolerMounted = true;
        public PasteState paste = PasteState.Good;

        public bool running;
        public float temp = 24f;
        public const float Ambient = 24f;

        public PcSim()
        {
            ram[1].state = RamState.Seated;
            ram[1].gb = 8;
        }

        public int InstalledRamGb => ram.Where(r => r.state == RamState.Seated).Sum(r => r.gb);

        public int SeatedCount => ram.Count(r => r.state == RamState.Seated);

        public bool AnyRamLoose => ram.Any(r => r.state == RamState.Loose);

        public bool DiskInstalled => diskInBay && diskScrewed && diskConnected;

        string DiskNote => DiskInstalled ? " Disco nuevo detectado: 1 TB."
            : diskInBay ? " El disco nuevo no aparece: revisa que esté atornillado y conectado." : "";

        public bool PowerReachesBoard => wallPlugged && psuSwitchOn;

        /// <summary>True when two seated modules sit in slots that are not neighbours, which is what dual channel needs.</summary>
        public bool DualChannel
        {
            get
            {
                var seated = Enumerable.Range(0, 4).Where(i => ram[i].state == RamState.Seated).ToArray();
                return seated.Length >= 2 && seated.Zip(seated.Skip(1), (a, b) => b - a).Any(d => d >= 2);
            }
        }

        public float AverageDust => (dustFront + dustRear + dustCpu + dustGpu + dustPsu) / 5f;

        /// <summary>Temperature the CPU settles at while running, in degrees Celsius.</summary>
        public float SteadyTemp
        {
            get
            {
                float fan = !cpuFanConnected ? 0.05f : 1f - 0.5f * dustCpu;
                float paste = this.paste switch
                {
                    PasteState.Good => 1f,
                    PasteState.Small => 1f,
                    PasteState.Large => 0.78f,
                    PasteState.Dry => 0.55f,
                    _ => 0.25f,
                };
                float air = 1f - 0.35f * ((dustFront + dustRear + dustGpu + dustPsu) / 4f);
                float factor = Math.Max(0.02f, fan * paste * air);
                return 38f + 18f / factor;
            }
        }

        /// <summary>Fan loudness from 0 (quiet) to 1 (screaming), driven by dust and temperature.</summary>
        public float Noise => Math.Min(1f, 0.15f + 0.6f * AverageDust + Math.Max(0f, SteadyTemp - 65f) / 80f);

        public const float HotLimit = 75f;
        public const float ShutdownTemp = 100f;

        /// <summary>What happens when the player presses the power button.</summary>
        public BootInfo Evaluate()
        {
            if (!PowerReachesBoard)
                return new BootInfo { kind = BootKind.NoPower, text = "No pasa nada: ni luces ni ventiladores." };
            if (!frontHeaderOn)
                return new BootInfo { kind = BootKind.ButtonDead, text = "El botón se oprime, pero la PC no reacciona. Los ventiladores no giran." };
            if (SeatedCount == 0)
                return new BootInfo
                {
                    kind = BootKind.Beeps, beeps = "sss",
                    text = "La PC pita 3 veces cortas y no muestra imagen. En muchas placas (BIOS AMI) ese patrón indica un problema de memoria RAM.",
                };
            if (!gpuSeated)
                return new BootInfo
                {
                    kind = BootKind.Beeps, beeps = "lssssssss",
                    text = "La PC pita 1 vez larga y 8 cortas y no muestra imagen. En muchas placas (BIOS AMI) ese patrón indica un problema con el video.",
                };
            if (video != VideoPort.Gpu)
                return new BootInfo { kind = BootKind.NoSignal, text = "La PC enciende y los ventiladores giran, pero el monitor dice «Sin señal»." };
            if (SteadyTemp >= ShutdownTemp)
                return new BootInfo { kind = BootKind.Overheat, text = "La PC arranca, pero se calienta rápidamente y se apaga sola." };
            if (SteadyTemp > HotLimit)
                return new BootInfo { kind = BootKind.OkHot, text = "La PC arranca, pero hace mucho ruido y funciona muy caliente." };
            if (SeatedCount >= 2 && !DualChannel)
                return new BootInfo { kind = BootKind.OkSingleChannel, text = "La PC arranca con " + InstalledRamGb + " GB, pero la memoria trabaja en canal único: es más lenta." };
            return new BootInfo { kind = BootKind.Ok, text = "La PC arranca normal y sin ruidos raros. Memoria: " + InstalledRamGb + " GB." + DiskNote };
        }
    }
}
