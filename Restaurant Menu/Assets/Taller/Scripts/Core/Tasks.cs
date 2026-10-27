using System;

namespace Taller
{
    /// <summary>One line of a level's checklist: what to do, how to do it, and how to tell it is done.</summary>
    public class TaskDef
    {
        public string text;
        public string how;
        public PartId part;
        public Func<Session, bool> done;
        /// <summary>The taps that complete this task when the player asks for help.</summary>
        public (ActionId action, PartId part, int arg)[] auto;
    }

    /// <summary>The step-by-step solution of each level, shared pieces first.</summary>
    public static class TaskLists
    {
        const int Air = (int)CleanTool.CompressedAir;

        static TaskDef T(string text, string how, PartId part, Func<Session, bool> done, params (ActionId, PartId, int)[] auto) =>
            new TaskDef { text = text, how = how, part = part, done = done, auto = auto };

        static TaskDef Clean(string text, PartId part, Func<PcSim, float> dust) =>
            T(text, "Toca la pieza, elige «Limpiar el polvo» y usa aire comprimido o la brocha antiestática.", part,
                s => dust(s.sim) < 0.02f, (ActionId.Clean, part, Air));

        static readonly TaskDef Unplug = T("Desconecta el cable de la pared",
            "Toca el cable de corriente (o la etiqueta «Con corriente» de arriba) y elige «Desconectar».",
            PartId.PowerCable, s => s.Did(ActionId.Unplug, PartId.PowerCable), (ActionId.Unplug, PartId.PowerCable, 0));

        static readonly TaskDef Ground = T("Descarga la estática",
            "Toca el metal del gabinete (o la etiqueta «Con estática» de arriba) y elige «Descargar estática».",
            PartId.Chassis, s => s.Did(ActionId.Ground, PartId.Chassis), (ActionId.Ground, PartId.Chassis, 0));

        static readonly TaskDef OpenPanel = T("Quita el panel lateral",
            "Toca el cristal (o la etiqueta «Panel cerrado» de arriba) y elige «Quitar el panel».",
            PartId.SidePanel, s => s.Did(ActionId.OpenPanel, PartId.SidePanel), (ActionId.OpenPanel, PartId.SidePanel, 0));

        static readonly TaskDef ClosePanel = T("Coloca el panel otra vez",
            "Toca el panel que quedó sobre la mesa (o la etiqueta «Panel abierto») y elige «Colocar el panel».",
            PartId.SidePanel, s => !s.sim.panelOpen && s.Did(ActionId.ClosePanel, PartId.SidePanel), (ActionId.ClosePanel, PartId.SidePanel, 0));

        static readonly TaskDef PlugBack = T("Conecta el cable a la corriente",
            "Toca el cable de corriente (o la etiqueta «Sin corriente») y elige «Conectar a la pared».",
            PartId.PowerCable, s => s.sim.wallPlugged && s.Did(ActionId.Unplug, PartId.PowerCable), (ActionId.Plug, PartId.PowerCable, 0));

        static readonly TaskDef[] Prep = { Unplug, Ground, OpenPanel };

        static TaskDef Finish() => T("Enciende la PC para probar",
            "Pulsa «Encender» abajo y lee el resultado.", PartId.PowerButton, s => s.won, (ActionId.PowerOn, PartId.PowerButton, 0));

        static TaskDef FirstBoot(string text) => T(text, "Pulsa «Encender» abajo y observa con atención.", PartId.PowerButton,
            s => s.attempts > 0, (ActionId.PowerOn, PartId.PowerButton, 0));

        static TaskDef[] Join(params object[] parts)
        {
            var list = new System.Collections.Generic.List<TaskDef>();
            foreach (var p in parts)
            {
                if (p is TaskDef one) list.Add(one);
                else if (p is TaskDef[] many) list.AddRange(many);
            }
            return list.ToArray();
        }

        public static TaskDef[] For(int level, int variant = 0)
        {
            if (level == 6 && variant == 1)
                return Join(Prep,
                    T("Desliza el disco en la bahía", "Toca la bahía de disco (abajo, al frente) y elige «1 · Deslizar el disco».", PartId.DiskBay,
                        s => s.sim.diskInBay, (ActionId.DiskInsert, PartId.DiskBay, 0)),
                    T("Atornilla el disco", "Elige «2 · Atornillar el disco».", PartId.DiskBay,
                        s => s.sim.diskScrewed, (ActionId.DiskScrew, PartId.DiskBay, 0)),
                    T("Conecta los cables SATA y de energía", "Elige «3 · Conectar SATA y energía».", PartId.DiskBay,
                        s => s.sim.diskConnected, (ActionId.DiskConnect, PartId.DiskBay, 0)),
                    ClosePanel, PlugBack, Finish());
            switch (level)
            {
                case 1:
                    return Join(Prep,
                        Clean("Limpia los ventiladores frontales", PartId.FanFront, s => s.dustFront),
                        Clean("Limpia el ventilador trasero", PartId.FanRear, s => s.dustRear),
                        Clean("Limpia el ventilador del procesador", PartId.CpuFan, s => s.dustCpu),
                        Clean("Limpia la tarjeta de video", PartId.Gpu, s => s.dustGpu),
                        Clean("Limpia el ventilador de la fuente", PartId.PsuFan, s => s.dustPsu),
                        ClosePanel, PlugBack, Finish());
                case 2:
                    return Join(
                        T("Revisa el cable de corriente", "Toca el cable y pulsa «Revisar».", PartId.PowerCable,
                            s => s.inspected.Contains(PartId.PowerCable), (ActionId.Inspect, PartId.PowerCable, 0)),
                        T("Revisa el interruptor de la fuente", "Toca el interruptor rojo de la parte trasera y pulsa «Revisar».", PartId.PsuSwitch,
                            s => s.inspected.Contains(PartId.PsuSwitch), (ActionId.Inspect, PartId.PsuSwitch, 0)),
                        Prep,
                        T("Conecta el cable del panel frontal", "Toca el conector de abajo a la derecha de la placa y elige «Conectar el cable».", PartId.FrontHeader,
                            s => s.sim.frontHeaderOn, (ActionId.Connect, PartId.FrontHeader, 0)),
                        ClosePanel, PlugBack, Finish());
                case 3:
                    return Join(
                        FirstBoot("Enciende la PC y mira el monitor"),
                        T("Revisa el cable de video", "Toca el cable que sale hacia el monitor y pulsa «Revisar».", PartId.VideoCable,
                            s => s.inspected.Contains(PartId.VideoCable), (ActionId.Inspect, PartId.VideoCable, 0)),
                        T("Pasa el cable a la tarjeta de video", "Toca el cable de video y elige «Pasar a la tarjeta de video».", PartId.VideoCable,
                            s => s.sim.video == VideoPort.Gpu, (ActionId.VideoToGpu, PartId.VideoCable, 0)),
                        T("Apaga y vuelve a encender", "Usa el botón de abajo: «Apagar» y luego «Encender».", PartId.PowerButton,
                            s => s.won, (ActionId.PowerOff, PartId.PowerButton, 0), (ActionId.PowerOn, PartId.PowerButton, 0)));
                case 4:
                    return Join(
                        FirstBoot("Enciende y cuenta los pitidos"),
                        Prep,
                        T("Reasienta la RAM de la ranura 2", "Toca el módulo flojo (se ve más alto) y elige «Presionar hasta el clic».", PartId.Ram2,
                            s => s.sim.ram[1].state == RamState.Seated, (ActionId.Reseat, PartId.Ram2, 0)),
                        T("Reasienta la tarjeta de video", "Toca la tarjeta y elige «Presionar hasta el clic».", PartId.Gpu,
                            s => s.sim.gpuSeated, (ActionId.Reseat, PartId.Gpu, 0)),
                        ClosePanel, PlugBack, Finish());
                case 5:
                    return Join(
                        FirstBoot("Enciende y observa la temperatura"),
                        Prep,
                        T("Conecta el ventilador del CPU", "Toca el conector CPU_FAN (arriba de la placa) y elige «Conectar el ventilador».", PartId.CpuFanHeader,
                            s => s.sim.cpuFanConnected, (ActionId.Connect, PartId.CpuFanHeader, 0)),
                        T("Retira el disipador", "Toca el disipador y elige «Retirar el disipador».", PartId.CpuCooler,
                            s => s.Did(ActionId.CoolerRemove, PartId.CpuCooler), (ActionId.CoolerRemove, PartId.CpuCooler, 0)),
                        T("Limpia la pasta vieja", "Con el disipador fuera, toca el procesador y elige «Limpiar la pasta vieja».", PartId.CpuCooler,
                            s => s.Did(ActionId.PasteClean, PartId.CpuCooler), (ActionId.PasteClean, PartId.CpuCooler, 0)),
                        T("Pon una gota de pasta nueva", "Elige «Pasta: gota de chícharo». Más pasta no enfría mejor.", PartId.CpuCooler,
                            s => s.Did(ActionId.PasteSmall, PartId.CpuCooler), (ActionId.PasteSmall, PartId.CpuCooler, 0)),
                        T("Monta el disipador", "Elige «Montar el disipador».", PartId.CpuCooler,
                            s => s.sim.coolerMounted && s.Did(ActionId.CoolerRemove, PartId.CpuCooler), (ActionId.CoolerMount, PartId.CpuCooler, 0)),
                        ClosePanel, PlugBack, Finish());
                default:
                    return Join(Prep,
                        T("Abre las pestañas de la ranura 4", "Toca la ranura 4 y elige «1 · Abrir las pestañas».", PartId.Ram4,
                            s => s.Did(ActionId.RamOpenClips, PartId.Ram4), (ActionId.RamOpenClips, PartId.Ram4, 0)),
                        T("Alinea la muesca del módulo", "Elige «2 · Alinear la muesca».", PartId.Ram4,
                            s => s.Did(ActionId.RamAlign, PartId.Ram4), (ActionId.RamAlign, PartId.Ram4, 0)),
                        T("Presiona hasta el clic", "Elige «3 · Presionar el módulo».", PartId.Ram4,
                            s => s.sim.ram[3].state == RamState.Seated, (ActionId.RamPress, PartId.Ram4, 0)),
                        ClosePanel, PlugBack, Finish());
            }
        }
    }
}
