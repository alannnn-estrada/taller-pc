# Plan de pruebas con usuarios

Mide lo que pide la propuesta, con los datos que guarda la app (`taller_metrics.json`, exportable como CSV).

| Métrica | Dónde sale | Cómo se calcula |
|---|---|---|
| Confianza para abrir una PC | Encuesta de inicio y de cierre (1 a 5) | Promedio de después menos antes |
| Acierto en el diagnóstico | CSV, columna `unaided` | Casos resueltos sin usar *Hazlo por mí* y sin gastar las tres pistas, entre casos resueltos |
| Seguridad | CSV, columna `safety_faults` | Fallos por caso; se espera que bajen del caso 1 al 6 |
| Usabilidad | CSV, `seconds` del caso 1 + comentarios | Tiempo del primer caso sin ayuda externa |

## Protocolo (15 a 20 minutos por persona)
1. Participante sin formación técnica. Pulsa *Nuevo participante* en *Mis resultados* antes de empezar.
2. Entrégale el teléfono sin explicar nada. Cronometra solo si hace falta; la app mide el tiempo.
3. Que juegue los casos que pueda en 15 minutos (mínimo los 2 primeros). Anota en qué se atora.
4. Al final: *Mis resultados → Encuesta final*, y 3 preguntas abiertas (qué fue confuso, qué aprendió, si abriría su PC).
5. *Copiar datos* y pega el CSV en la hoja del equipo.

## Pendiente de validar por el equipo
- Cada causa técnica con una fuente confiable (códigos de pitidos según BIOS, orden de ranuras de RAM, cantidad de pasta térmica).
- Metas numéricas, que se fijan tras la primera ronda.
