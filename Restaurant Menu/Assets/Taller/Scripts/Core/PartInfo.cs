namespace Taller
{
    /// <summary>Names and plain-language explanations of each part, in Spanish.</summary>
    public static class PartInfo
    {
        public static string Name(PartId p) => p switch
        {
            PartId.SidePanel => "Panel lateral",
            PartId.Chassis => "Gabinete",
            PartId.PowerCable => "Cable de corriente",
            PartId.PsuSwitch => "Interruptor de la fuente",
            PartId.Psu => "Fuente de poder",
            PartId.PsuFan => "Ventilador de la fuente",
            PartId.PowerButton => "Botón de encendido",
            PartId.FrontHeader => "Conector del panel frontal",
            PartId.FanFront => "Ventiladores frontales",
            PartId.FanRear => "Ventilador trasero",
            PartId.CpuCooler => "Disipador del procesador",
            PartId.CpuFan => "Ventilador del procesador",
            PartId.CpuFanHeader => "Conector CPU_FAN",
            PartId.Ram1 => "RAM · ranura 1",
            PartId.Ram2 => "RAM · ranura 2",
            PartId.Ram3 => "RAM · ranura 3",
            PartId.Ram4 => "RAM · ranura 4",
            PartId.Gpu => "Tarjeta de video",
            PartId.VideoCable => "Cable de video",
            PartId.DiskBay => "Bahía de disco",
            PartId.Monitor => "Monitor",
            _ => "Placa base",
        };

        public static string About(PartId p) => p switch
        {
            PartId.SidePanel => "Tapa de cristal del gabinete. Protege del polvo y se retira solo con la PC desconectada.",
            PartId.Chassis => "Estructura metálica que sostiene todo. Tocarla descarga la electricidad estática de tu cuerpo.",
            PartId.PowerCable => "Lleva la electricidad de la pared a la fuente de poder.",
            PartId.PsuSwitch => "I = encendido, O = apagado. Corta la corriente que entra a la PC.",
            PartId.Psu => "Convierte la corriente de la pared en los voltajes que usan las piezas.",
            PartId.PsuFan => "Enfría la fuente de poder.",
            PartId.PowerButton => "Manda la señal de arranque a la placa base.",
            PartId.FrontHeader => "Pequeño conector (FRONT PANEL) que lleva la señal del botón y de los LED hasta la placa base.",
            PartId.FanFront => "Meten aire fresco al gabinete.",
            PartId.FanRear => "Saca el aire caliente del gabinete.",
            PartId.CpuCooler => "Bloque de metal que absorbe el calor del procesador. Entre los dos va pasta térmica.",
            PartId.CpuFan => "Empuja aire a través del disipador.",
            PartId.CpuFanHeader => "Da energía y control al ventilador del procesador. Si está suelto, el ventilador no gira.",
            PartId.Ram1 or PartId.Ram2 or PartId.Ram3 or PartId.Ram4 => "La memoria RAM guarda lo que la PC está usando en este momento.",
            PartId.Gpu => "Genera la imagen que ves en el monitor.",
            PartId.VideoCable => "Lleva la imagen al monitor. Con tarjeta de video dedicada, va en su puerto.",
            PartId.Monitor => "Muestra la imagen de la PC.",
            PartId.DiskBay => "Aquí se monta un disco de 2.5 pulgadas. Necesita tornillos, un cable de datos (SATA) y uno de energía.",
            _ => "Conecta todas las piezas entre sí.",
        };

        public static bool NeedsOpenPanel(PartId p) => p switch
        {
            PartId.FrontHeader or PartId.FanFront or PartId.FanRear or PartId.CpuCooler or PartId.CpuFan or PartId.CpuFanHeader
                or PartId.Ram1 or PartId.Ram2 or PartId.Ram3 or PartId.Ram4 or PartId.Gpu or PartId.Motherboard or PartId.DiskBay => true,
            _ => false,
        };

        /// <summary>Short name for floating labels.</summary>
        public static string Short(PartId p) => p switch
        {
            PartId.SidePanel => "Panel",
            PartId.PowerCable => "Cable de corriente",
            PartId.PsuSwitch => "Interruptor",
            PartId.Psu => "Fuente",
            PartId.PsuFan => "Vent. fuente",
            PartId.PowerButton => "Botón",
            PartId.FrontHeader => "Panel frontal",
            PartId.FanFront => "Vent. frontales",
            PartId.FanRear => "Vent. trasero",
            PartId.CpuCooler => "Disipador",
            PartId.CpuFan => "Vent. CPU",
            PartId.CpuFanHeader => "CPU_FAN",
            PartId.Ram1 => "RAM 1",
            PartId.Ram2 => "RAM 2",
            PartId.Ram3 => "RAM 3",
            PartId.Ram4 => "RAM 4",
            PartId.Gpu => "Video",
            PartId.VideoCable => "Cable de video",
            PartId.DiskBay => "Disco",
            PartId.Monitor => "Monitor",
            PartId.Chassis => "Gabinete",
            _ => "Placa base",
        };

        /// <summary>The four RAM slots share one notebook page.</summary>
        public static PartId Canon(PartId p) => RamIndex(p) >= 0 ? PartId.Ram1 : p;

        public static string NotebookName(PartId p) => Canon(p) == PartId.Ram1 ? "Memoria RAM" : Name(p);

        /// <summary>Notebook pages: every part once (the RAM slots count as one).</summary>
        public static readonly PartId[] Pages =
        {
            PartId.Chassis, PartId.SidePanel, PartId.PowerCable, PartId.PsuSwitch, PartId.Psu, PartId.PsuFan, PartId.PowerButton,
            PartId.FrontHeader, PartId.FanFront, PartId.FanRear, PartId.Motherboard, PartId.CpuCooler, PartId.CpuFan, PartId.CpuFanHeader,
            PartId.Ram1, PartId.Gpu, PartId.VideoCable, PartId.DiskBay, PartId.Monitor,
        };

        /// <summary>A practical tip for the notebook, in plain language.</summary>
        public static string Tip(PartId p) => Canon(p) switch
        {
            PartId.SidePanel => "Antes de quitarla, apaga la PC y desconecta el cable de la pared. Sostén el cristal con las dos manos.",
            PartId.Chassis => "Toca una parte metálica sin pintar antes de meter las manos: así descargas la electricidad estática.",
            PartId.PowerCable => "Desconéctalo siempre antes de abrir. Un enchufe múltiple con interruptor también cuenta como «apagar».",
            PartId.PsuSwitch => "Si la PC no da señales de vida, revisa primero que este interruptor esté en I y que el cable esté firme.",
            PartId.Psu => "No la abras jamás: guarda carga aunque esté desconectada. Si falla, se cambia completa.",
            PartId.PsuFan => "Se limpia con aire comprimido por fuera. Si hace ruido raro, suele ser polvo.",
            PartId.PowerButton => "Si pulsas y no pasa nada, el problema puede ser el conector del panel frontal, no el botón.",
            PartId.FrontHeader => "Los cables pequeños tienen polaridad y etiqueta (POWER SW, RESET). El manual de la placa base muestra el orden.",
            PartId.FanFront => "Meten aire fresco. Con el filtro lleno de polvo, la PC se calienta más.",
            PartId.FanRear => "Saca el aire caliente. Si no gira, la temperatura sube poco a poco y la PC se vuelve lenta.",
            PartId.Motherboard => "Es delicada: toca solo los bordes y nunca uses fuerza al conectar cosas.",
            PartId.CpuCooler => "Si lo quitas, hay que limpiar la pasta vieja y poner una gota pequeña, del tamaño de un chícharo.",
            PartId.CpuFan => "Gira solo con su cable en el conector CPU_FAN. Si no gira, la PC se apaga por temperatura.",
            PartId.CpuFanHeader => "Si no está conectado, algunas placas ni siquiera arrancan y avisan con pitidos.",
            PartId.Ram1 => "Se asienta con un clic en ambos lados. Si pita al encender, suele ser que quedó a medias.",
            PartId.Gpu => "Si el monitor no da imagen, revisa que el cable de video esté en la tarjeta de video y no en la placa base.",
            PartId.VideoCable => "Va en el puerto de la tarjeta de video. Un conector flojo da pantalla negra o imagen partida.",
            PartId.DiskBay => "Un disco SSD de 2.5\" necesita dos cables: datos (SATA) y energía. Sin los dos, no aparece.",
            PartId.Monitor => "Tiene su propio cable de corriente. Un monitor dormido no significa que la PC esté apagada.",
            _ => "",
        };

        public static int RamIndex(PartId p) => p switch
        {
            PartId.Ram1 => 0,
            PartId.Ram2 => 1,
            PartId.Ram3 => 2,
            PartId.Ram4 => 3,
            _ => -1,
        };
    }
}
