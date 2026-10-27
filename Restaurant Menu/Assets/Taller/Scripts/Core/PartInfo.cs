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
