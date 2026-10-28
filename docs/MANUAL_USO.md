# Manual breve de uso — Taller PC

## Instalar
1. Activa la depuración USB en el teléfono Android (Android 10 o superior, con cámara).
2. Conecta el teléfono y ejecuta: `adb install -r "Restaurant Menu/Builds/TallerPC.apk"`.
3. Abre **Taller PC**.

## Uso
1. **Inicio:** pulsa *Comenzar*. La primera vez aparece una pregunta de confianza (1 a 5); es parte de la evaluación.
2. **Casos:** elige un caso. Cada cliente trae un síntoma. Los casos se desbloquean en orden.
3. **Orden de trabajo:** lee lo que cuenta el cliente y pulsa *Empezar caso*.
4. **Reparar:** toca una pieza de la PC para ver qué es y qué puedes hacer con ella.
   - Las etiquetas de arriba (corriente, estática, panel, encendido) son botones.
   - La franja amarilla muestra la tarea actual; *Tareas* abre la lista completa con casillas tachadas al terminar.
   - Puedes **arrastrar**: el cable de corriente (para desconectarlo), la tapa lateral, la memoria RAM y el disco hacia su lugar. Para limpiar, frota con el dedo sobre el polvo.
   - **Nombres sobre las piezas:** etiquetas flotantes (también en AR). El botón *Nombres* las quita o las pone; tocar una etiqueta selecciona la pieza.
   - Cada pieza que tocas por primera vez se anota en **Mi libreta** (en el inicio y en la pausa), con su explicación y un consejo.
   - En el primer caso una mano te guía; se apaga en Ajustes (*Mano que te guía*).
   - El cliente comenta lo que pasa con globos de texto y reacciona al final.
   - Si te atoras: *Pista* (cuesta 5, 10 o 15 puntos), *Mostrar* (te lleva a la pieza) o *Hazlo por mí* (cuesta 10 puntos).
5. **Probar:** pulsa *Encender* y lee el resultado. Con la PC funcionando termina el caso.
6. **Resultado:** estrellas según el puntaje (3 con 85 o más, 2 con 60 o más), y un resumen de lo aprendido.

## Reglas de seguridad (también puntúan)
- Desconecta la PC de la pared antes de tocar el interior.
- Toca el metal del gabinete para descargar la estática.
- Limpia con aire comprimido o brocha antiestática: nunca aspiradora ni líquidos.
- No fuerces las piezas.

## Realidad aumentada
1. Imprime `docs/Marcador_Taller_PC.pdf` al 100 % (el cuadro mide 15 cm) y colócalo plano con buena luz.
2. En un caso, pulsa el botón del cubo (arriba a la derecha) y concede el permiso de cámara.
3. Apunta al marcador completo. La PC aparece encima; los anillos naranjas marcan las piezas tocables.
4. Gira con un dedo, acerca con dos. Vuelve al modo mesa con el mismo botón.

## Ajustes
El botón del engrane (inicio o pausa) activa o apaga los efectos de sonido, la música y la vibración, la ayuda «Cómo hacerlo» y la mano guía. También cambia el **tamaño del texto** (normal, grande, muy grande), el **modo daltónico** (rojo y verde se cambian por rosa y azul) y los **colores del taller**.

## Tu taller
Cada estrella ganada llena el taller: planta (3), taza (6), lámpara (9), herramientas (12), cubo (15) y trofeo (21). Con 6, 12 y 18 estrellas se abren nuevos colores de pared. En *Mis resultados* aparece la lista. Si la PC ya funciona, el monitor muestra el fondo de pantalla de cada cliente. Hay objetos escondidos en el taller: no es obligatorio encontrarlos.

Otras recompensas: patito (2), robot (5), disquete (8) y pingüino (11) llegan al escritorio, y cada cliente deja una figura a juego con su fondo. En Ajustes, *Fondo del monitor* permite elegir cuatro imágenes extra (4, 7, 10 y 13 estrellas).

## Resultados
El botón de estrellas del inicio abre la pantalla de resultados: progreso, confianza antes y después, cómo juegas (casos sin ayuda, fallos de seguridad, tiempo), cada caso e insignias. Para evaluadores, al final están *Exportar datos* (CSV al portapapeles) y *Nuevo participante* (borra todo).

## Casos 6 y 7
El 6 amplía la memoria RAM (doble canal) y el 7 instala un disco SSD en la bahía.
