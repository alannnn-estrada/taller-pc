namespace Taller
{
    public enum Mood { Start, Good, Wrong, BootBad, Win3, Win2, Win1 }

    /// <summary>What each customer says while the case goes on and when it ends. A few lines nod to geek culture without saying so.</summary>
    public static class Customers
    {
        static readonly string[][][] Lines =
        {
            // 1 Don Mateo
            new[]
            {
                new[] { "Con calma, joven. No tengo prisa… bueno, un poquito." },
                new[] { "¡Eso sí que sonó a oficio!", "Mi nieto dice que es magia; yo digo que es limpieza.", "Así, paso a paso, joven." },
                new[] { "¿Seguro que eso va ahí, joven?", "En mis tiempos eso no se hacía…", "Ay, ay, ay." },
                new[] { "Sigue sonando como avión." },
                new[] { "¡Silencio! Ahora hasta escucho mi radio." },
                new[] { "Quedó bien, gracias." },
                new[] { "Funciona. Eso es lo importante." },
            },
            // 2 Sra. Rosa
            new[]
            {
                new[] { "Cierro mes mañana. Sin presión." },
                new[] { "Perfecto, anotado.", "Eso cuadra.", "Un paso menos en la lista." },
                new[] { "Esto no me cuadra.", "¿Eso estaba en el procedimiento?", "Hmm…" },
                new[] { "Sigue sin encender. No cuadra." },
                new[] { "Todo cuadra al centavo. Gracias." },
                new[] { "Resuelto. Pasaré la factura… digo, la propina." },
                new[] { "Enciende. Con eso me basta." },
            },
            // 3 Ana
            new[]
            {
                new[] { "Entrego un trabajo mañana. ¡Ayuda!" },
                new[] { "¡Vamos bien!", "Eso, eso. ¡Sigue!", "Que la fuerza de los ventiladores te acompañe." },
                new[] { "¿Seguro? Mi profe dice que primero se revisa lo simple.", "Ups…" },
                new[] { "Sigue diciendo «Sin señal». ¿Es el fin del mundo?" },
                new[] { "¡Ya veo mi pantalla! Eres mi heroína." },
                new[] { "Funciona, ¡gracias!" },
                new[] { "Ya sirve. Eso es suficiente." },
            },
            // 4 Luis
            new[]
            {
                new[] { "Pita como alarma desde que la moví." },
                new[] { "Eso sonó mejor.", "Limpio y preciso, como me gusta.", "Voy viendo la luz." },
                new[] { "Eso no es un bug, es una feature… ¿o sí?", "Mmm, yo no haría eso.", "Cuidado con las piezas, por favor." },
                new[] { "Sigue pitando. Respira hondo." },
                new[] { "Más suave que exportar a 4K. ¡Gracias!" },
                new[] { "Listo. Ya puedo trabajar." },
                new[] { "Ya no pita. Con eso sobrevivo." },
            },
            // 5 Pedro
            new[]
            {
                new[] { "Se apaga justo antes del jefe final." },
                new[] { "¡Eso es un buff de temperatura!", "Combo perfecto.", "+10 de enfriamiento." },
                new[] { "Eso me quitó vida.", "¿Seguro? Eso no está en la guía.", "Daño crítico… a mi paciencia." },
                new[] { "Se volvió a apagar. Game over." },
                new[] { "¡Fue súper efectivo! Nivel completado." },
                new[] { "Aguanta. Gracias, crack." },
                new[] { "Prende y no se apaga. Suficiente." },
            },
            // 6 Dany
            new[]
            {
                new[] { "Mi render tarda una eternidad." },
                new[] { "Eso me gusta.", "Buen corte.", "Seguimos." },
                new[] { "Cuidado, es mi herramienta de trabajo.", "No me convence eso.", "Hmm… no fuerces nada." },
                new[] { "Sigue sin ir como debe. Paciencia." },
                new[] { "Ahora el render vuela. ¡Corte final!" },
                new[] { "Quedó bien, gracias." },
                new[] { "Funciona. Lo demás lo arreglo en edición." },
            },
            // 7 Marcos
            new[]
            {
                new[] { "Mi disco está lleno: quiero guardarlas todas." },
                new[] { "Eso se ve bien.", "Despacio, que son mis fotos.", "Un paso más cerca." },
                new[] { "¿Estás seguro de eso?", "Ojo con los cables.", "Mmm…" },
                new[] { "Aún no aparece el disco nuevo." },
                new[] { "¡Cabrá todo! Gracias, entrenador." },
                new[] { "Ya tengo espacio. Gracias." },
                new[] { "Se ve el disco. Con eso empiezo." },
            },
        };

        /// <summary>A line for the mood; <paramref name="salt"/> varies it from one call to the next.</summary>
        public static string Say(int level, Mood mood, int salt)
        {
            var options = Lines[System.Math.Clamp(level, 1, Lines.Length) - 1][(int)mood];
            return options[System.Math.Abs(salt) % options.Length];
        }

        public static string ForStars(int level, int stars) => Say(level, stars >= 3 ? Mood.Win3 : stars == 2 ? Mood.Win2 : Mood.Win1, 0);
    }
}
