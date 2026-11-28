# OpenRGB Accent Sync - versión 1.0

## Qué es
Cambia el color de los LED de su equipo (mediante OpenRGB) al color de énfasis de Windows.
Cuando cambia el fondo de pantalla y Windows cambia el color de énfasis, los LED lo siguen.

## Características
- Aplicación nativa (OpenRGB-Accent-Sync.exe), ligera, sin PowerShell por detrás.
- Sigue el idioma de Windows: portugués, inglés o español (otros idiomas usan inglés).
  Para forzar un idioma, edite "Language" en config.json (auto, pt, en o es).
- Interfaz oscura que sigue el color de énfasis, con el color actual en primer plano.
- Icono en la bandeja del sistema (anillo de colores con el color actual en el centro).
  Un clic abre la ventana; clic derecho: Abrir, Sincronizar ahora, Pausar/Reanudar, Efecto y Salir.
- Efectos: Estático, Onda y Respiración, con velocidad ajustable.
- Transición suave al cambiar el color, con duración ajustable (0 a 5 s).
- Iniciar con Windows e iniciar minimizado en la bandeja.

## Instalación
1. Extraiga el ZIP y ejecute Instalar.bat.
2. El instalador encuentra (o descarga) OpenRGB, compila el programa con el compilador de C# incluido en
   Windows (no se instala nada) y crea los accesos directos en el Escritorio y en el menú Inicio.
3. La configuración anterior se conserva al actualizar.

## Solo generar el .exe
Ejecute Gerar-EXE.bat. OpenRGB-Accent-Sync.exe se crea en la misma carpeta.

## Cómo funcionan los efectos
- Estático: --mode static --color en todos los dispositivos.
- Onda y Respiración: usa el modo nativo del hardware (leído con --list-devices) con el color de énfasis.
  Los dispositivos sin ese modo quedan en estático con el mismo color.
- sync.log registra los dispositivos/modos detectados y los comandos usados.

## Bandeja
Cerrar la ventana (X) o "Ir a la bandeja" mantiene el programa activo junto al reloj. Para salir, use Salir en el menú del icono.

## Seguridad
- OpenRGB portátil se descarga solo de codeberg.org (versión oficial enlazada desde openrgb.org).
- No se ejecuta ningún instalador externo. El código fuente (OpenRGB-Accent-Sync.cs) se incluye y se compila localmente.

## Archivos
Carpeta: %LOCALAPPDATA%\OpenRGBAccentSync (OpenRGB-Accent-Sync.exe, config.json, sync.log, install.log)

## Desinstalación
Ejecute Desinstalar.bat. Elimina el programa, los accesos directos y el inicio automático; OpenRGB no se desinstala.

## Requisitos
Windows 10/11 de 64 bits con .NET Framework 4.x (incluido). Internet solo si hay que descargar OpenRGB.

---

English version: [README.md](../README.md)
