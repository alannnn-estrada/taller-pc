using System;

namespace Taller
{
    public class LevelDef
    {
        public int number;
        public string title;
        public string symptom;
        public string goal;
        public string customerName;
        public string customerRole;
        public string customerQuote;
        public string customerColor;
        public Action<PcSim> setup;
        /// <summary>Parts the correct repair touches; touching other parts costs points.</summary>
        public PartId[] needed;
        /// <summary>Parts a technician checks before opening the case.</summary>
        public PartId[] simpleFirst = Array.Empty<PartId>();
        public string[] hints;
        public string[] steps;
        public TaskDef[] tasks;
        public string[] learned;
        public Func<PcSim, BootInfo, bool> won;
    }

    public static class Levels
    {
        static Levels()
        {
            foreach (var level in All) level.tasks = TaskLists.For(level.number);
            Storage.tasks = TaskLists.For(6, 1);
        }

        /// <summary>The level to play: number 6 alternates between adding RAM (variant 0) and installing a disk (variant 1).</summary>
        public static LevelDef For(int number, int variant) => number == 6 && variant == 1 ? Storage : All[number - 1];

        public static readonly LevelDef Storage = new LevelDef
        {
            number = 6, title = "Más almacenamiento",
            symptom = "Disco lleno: quiere agregar un SSD",
            goal = "Instala el disco nuevo en la bahía, fíjalo y conéctalo para que la PC lo reconozca.",
            customerName = "Marcos", customerRole = "Fotógrafo", customerColor = "#C58BDB",
            customerQuote = "Mi disco ya está lleno de fotos. Compré un SSD, ¿me ayudas a instalarlo sin romper nada?",
            setup = s => { s.handDisk = true; },
            needed = new[] { PartId.DiskBay },
            steps = new[] { "Prepara la PC con seguridad", "Monta y atornilla el disco", "Conecta los cables", "Prueba" },
            hints = new[]
            {
                "Un disco nuevo necesita tres cosas: un lugar donde ir, sujetarse bien y recibir datos y energía.",
                "Los discos de 2.5 pulgadas van en una bahía del gabinete y se atornillan para que no vibren.",
                "Con la PC desconectada: desliza el disco en la bahía, atorníllalo y conecta el cable SATA y el de energía.",
            },
            learned = new[]
            {
                "Un disco SATA usa dos cables: uno de datos (a la placa) y uno de energía (de la fuente).",
                "Se fija con tornillos para que no vibre ni se mueva.",
                "Después de instalarlo, el sistema operativo lo reconoce y se formatea desde ahí.",
            },
            won = (s, b) => b.kind == BootKind.Ok && s.DiskInstalled,
        };

        public static readonly LevelDef[] All =
        {
            new LevelDef
            {
                number = 1, title = "Ruido y polvo",
                symptom = "Mucho ruido y se calienta",
                goal = "Deja la PC limpia, silenciosa y fresca, siguiendo las reglas de seguridad.",
                customerName = "Don Mateo", customerRole = "Jubilado", customerColor = "#E9A23B",
                customerQuote = "Mi computadora suena como avión y a veces se pone muy caliente. Tengo miedo de abrirla.",
                setup = s => { s.dustFront = s.dustRear = s.dustCpu = s.dustGpu = s.dustPsu = 0.85f; },
                needed = new[] { PartId.FanFront, PartId.FanRear, PartId.CpuFan, PartId.Gpu, PartId.PsuFan },
                steps = new[]
                {
                    "Apaga la fuente y desconecta el cable de la pared",
                    "Toca el metal del gabinete para descargar la estática",
                    "Abre el panel lateral",
                    "Limpia el polvo de cada ventilador con la herramienta correcta",
                    "Cierra el panel, conecta y enciende para probar",
                },
                hints = new[]
                {
                    "Antes de tocar algo por dentro, piensa qué debe pasar con la corriente.",
                    "El ruido viene de ventiladores que giran con dificultad. ¿Qué se acumula en ellos con los años?",
                    "Desconecta el cable, descarga la estática, abre el panel y limpia cada ventilador con aire comprimido o brocha antiestática.",
                },
                learned = new[]
                {
                    "Apaga y desconecta SIEMPRE antes de abrir la PC.",
                    "Toca el metal del gabinete para descargar la estática antes de tocar piezas.",
                    "Usa aire comprimido en ráfagas cortas o una brocha antiestática. Nunca aspiradora ni líquidos.",
                    "El polvo frena los ventiladores y sube la temperatura.",
                },
                won = (s, b) => b.kind == BootKind.Ok,
            },
            new LevelDef
            {
                number = 2, title = "No enciende",
                symptom = "No enciende, ni una luz",
                goal = "Encuentra por qué no arranca. Revisa de lo más simple a lo más complejo.",
                customerName = "Sra. Rosa", customerRole = "Contadora", customerColor = "#4FB3A9",
                customerQuote = "Le pico al botón y no pasa nada. Ni una lucecita. Ayer funcionaba perfecto.",
                setup = s => { s.frontHeaderOn = false; },
                needed = new[] { PartId.FrontHeader },
                simpleFirst = new[] { PartId.PowerCable, PartId.PsuSwitch },
                steps = new[] { "Revisa lo simple primero", "Si hay que abrir, hazlo con seguridad", "Prueba cuando creas haber encontrado la causa" },
                hints = new[]
                {
                    "Empieza por lo más simple: ¿llega corriente a la PC?",
                    "El cable y el interruptor de la fuente están bien. Queda el botón: ¿cómo se entera la placa de que lo presionaste?",
                    "Abre el panel (desconectada y sin estática) y conecta el cable del panel frontal, abajo a la derecha de la placa.",
                },
                learned = new[]
                {
                    "Revisa de lo simple a lo complejo: cable, interruptor de la fuente, botón.",
                    "El botón frontal manda su señal por un conector pequeño a la placa base.",
                    "Con el cable desconectado de la pared se puede revisar sin riesgo.",
                },
                won = (s, b) => b.kind == BootKind.Ok,
            },
            new LevelDef
            {
                number = 3, title = "Sin video",
                symptom = "Enciende, pero el monitor dice «Sin señal»",
                goal = "La PC enciende, pero no hay imagen. Averigua dónde está conectado el video.",
                customerName = "Ana", customerRole = "Estudiante", customerColor = "#7B8CDE",
                customerQuote = "Enciende y los ventiladores giran, pero la pantalla dice Sin señal. ¿Se echó a perder?",
                setup = s => { s.video = VideoPort.Board; },
                needed = new[] { PartId.VideoCable },
                simpleFirst = new[] { PartId.Monitor, PartId.VideoCable },
                steps = new[] { "Enciende y observa el monitor", "Revisa el cable de video", "Prueba otra vez" },
                hints = new[]
                {
                    "Si los ventiladores giran, la PC sí enciende. ¿Qué cable lleva la imagen al monitor?",
                    "Esta PC tiene tarjeta de video dedicada: es la que debe dar la imagen.",
                    "Mueve el cable del monitor al puerto de la tarjeta de video (abajo, en la parte trasera).",
                },
                learned = new[]
                {
                    "«Sin señal» no siempre es una falla: suele ser un cable en el puerto equivocado.",
                    "Si hay tarjeta de video dedicada, el monitor va conectado a ella, no a la placa base.",
                },
                won = (s, b) => b.kind == BootKind.Ok,
            },
            new LevelDef
            {
                number = 4, title = "Pitidos al arrancar",
                symptom = "Pita al encender y no da imagen",
                goal = "Interpreta los pitidos como pista y repara cada pieza mal asentada.",
                customerName = "Luis", customerRole = "Diseñador", customerColor = "#E5646A",
                customerQuote = "Cuando la prendo pita como alarma y no sale nada. Hace poco moví la PC de lugar.",
                setup = s => { s.ram[1].state = RamState.Loose; s.gpuSeated = false; },
                needed = new[] { PartId.Ram2, PartId.Gpu },
                steps = new[] { "Enciende y cuenta los pitidos", "Interpreta el patrón", "Repara con seguridad y vuelve a probar" },
                hints = new[]
                {
                    "Los pitidos son un código de la placa: cuenta cuántos son y de qué tipo (cortos o largos).",
                    "En muchas placas AMI, 3 pitidos cortos indican memoria y 1 largo con 8 cortos indican video (en Award, 1 largo con 2 cortos es video). Confirma con el manual de tu placa.",
                    "Con la PC desconectada, reasienta la RAM hasta oír el clic y después la tarjeta de video.",
                },
                learned = new[]
                {
                    "Los pitidos son un diagnóstico de arranque (POST).",
                    "Los códigos cambian según el fabricante de la BIOS: consulta el manual.",
                    "Una pieza que se movió en el traslado se arregla reasentándola, no reemplazándola.",
                },
                won = (s, b) => b.kind == BootKind.Ok,
            },
            new LevelDef
            {
                number = 5, title = "Se apaga y se calienta",
                symptom = "Se apaga sola a los pocos minutos",
                goal = "Encuentra por qué el procesador no se enfría y corrígelo.",
                customerName = "Pedro", customerRole = "Gamer", customerColor = "#F28C4B",
                customerQuote = "Se apaga sola a los minutos de jugar y el gabinete está caliente.",
                setup = s =>
                {
                    s.cpuFanConnected = false;
                    s.paste = PasteState.Dry;
                    s.dustFront = s.dustRear = s.dustCpu = s.dustGpu = s.dustPsu = 0.25f;
                },
                needed = new[] { PartId.CpuFanHeader, PartId.CpuCooler },
                steps = new[] { "Enciende y observa la temperatura", "Revisa la refrigeración del procesador", "Repara con seguridad" },
                hints = new[]
                {
                    "Fíjate en la temperatura al encender: sube demasiado rápido.",
                    "El procesador depende de su ventilador y de la pasta térmica entre el chip y el disipador.",
                    "Conecta el cable del ventilador al conector CPU_FAN. Si sigue caliente, cambia la pasta: retira el disipador, limpia, aplica una gota pequeña y vuelve a montarlo.",
                },
                learned = new[]
                {
                    "El ventilador del procesador debe estar conectado al conector CPU_FAN.",
                    "La pasta térmica se reseca con los años. Una gota del tamaño de un chícharo es suficiente.",
                    "Más pasta no enfría más: demasiada estorba.",
                },
                won = (s, b) => b.kind == BootKind.Ok,
            },
            new LevelDef
            {
                number = 6, title = "Más memoria",
                symptom = "Quiere pasar de 8 a 16 GB",
                goal = "Instala el módulo nuevo en la ranura correcta para que la memoria trabaje en doble canal.",
                customerName = "Dany", customerRole = "Editora de video", customerColor = "#58B368",
                customerQuote = "Compré otro módulo de 8 GB. ¿Me ayudas a instalarlo sin romper nada?",
                setup = s => { s.handRamGb = 8; s.handNotchAligned = false; },
                needed = new[] { PartId.Ram4 },
                steps = new[] { "Prepara la PC con seguridad", "Abre las pestañas de la ranura", "Alinea la muesca y presiona hasta el clic", "Prueba" },
                hints = new[]
                {
                    "Las ranuras se llenan en un orden: dos módulos juntos no siempre trabajan en doble canal.",
                    "En muchas placas de 4 ranuras, dos módulos van en la 2 y la 4 contando desde el procesador (A2 y B2), no juntos.",
                    "Abre las pestañas de la ranura 4, alinea la muesca con la guía y presiona parejo hasta el clic.",
                },
                learned = new[]
                {
                    "Dos módulos van en ranuras alternadas (A2 y B2: la 2 y la 4 desde el procesador) para doble canal; el manual de la placa manda.",
                    "La muesca solo entra en un sentido: si no entra, no se fuerza.",
                    "Presiona parejo hasta oír el clic de las dos pestañas.",
                },
                won = (s, b) => b.kind == BootKind.Ok && s.InstalledRamGb == 16 && s.DualChannel,
            },
        };
    }
}
