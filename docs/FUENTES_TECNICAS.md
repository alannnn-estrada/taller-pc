# Validación del contenido técnico

Lo que enseña la app y de dónde sale. Las fuentes coinciden en lo básico pero **varían por fabricante**, por eso los textos de la app dicen «en muchas placas» y mandan a consultar el manual de la placa.

## Códigos de pitidos (niveles 3 y 4)
- 3 pitidos cortos → problema de memoria RAM (tablas AMI).
- 1 pitido largo + 8 cortos → falla de video / prueba de pantalla (tablas AMI).
- En BIOS Award, 1 largo + 2 cortos también apunta a video.
- Las tablas difieren entre fuentes y marcas; el manual de la placa tiene la última palabra.

Fuentes consultadas:
- Computer Hope, «Computer POST and beep codes» — https://computerhope.com/beep.htm
- TechSpot, «The complete BIOS beep guide» — https://www.techspot.com/vb/topic95391.html
- pantz.org, «BIOS beep codes» — https://pantz.org/hardware/bios/beepcodes
- Microsoft Learn (respuesta de la comunidad sobre códigos AMI/Award) — https://learn.microsoft.com/en-us/answers/a/7918271

## Orden de las ranuras de RAM (nivel 6, variante de memoria)
- En la mayoría de placas de 4 ranuras, dos módulos van en **A2 y B2** (la 2.ª y la 4.ª contando desde el procesador) para activar doble canal; dos módulos juntos (A1 + A2) quedan en el mismo canal.
- Ejemplo de manual de fabricante: ASRock P67 Pro indica instalar el par en las ranuras del mismo color (A1+B1 o A2+B2) y que A1+A2 no activa doble canal — https://www.manualslib.mx/manual/395327/Asrock-P67-Pro.html?page=14
- Resumen general: https://www.laptopoutlet.co.uk/blog/which-ram-slots-to-use.html

## Pendiente de confirmar por el equipo
- Cantidad de pasta térmica («gota del tamaño de un chícharo») contra la guía del fabricante del disipador.
- Instalación de disco SATA de 2.5" (bahía, tornillos, cable de datos y de energía) contra el manual de un gabinete real.
- Que cada causa de falla del documento (polvo, RAM suelta, cable de video, ventilador sin conectar) se pueda reproducir en una PC real.
