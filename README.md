# <img src="icono.png" width="48" height="48" alt="ES"> BO3 Mapas ES

**[Descargar BO3MapasES.exe para Windows](https://github.com/magmiliator77/BO3MapasES/releases/latest/download/BO3MapasES.exe)** · [Ver versiones](https://github.com/magmiliator77/BO3MapasES/releases)

Completa los archivos de idioma que faltan en mapas de Zombies de Black Ops III. Descarga el archivo `.exe` y ábrelo en Windows.

![Ventana de BO3 Mapas ES con seis mapas de ejemplo y un archivo pendiente](interfaz.png)

## Primer uso

1. Guarda el ejecutable en una carpeta donde lo vayas a conservar y ábrelo con doble clic.
2. Consulta el estado de cada archivo en la tabla. Los mapas pendientes aparecen primero. Pulsa **Revisar ahora** para comprobarlos al instante.
3. Marca **Iniciar con Windows** si quieres que el programa se active en segundo plano al iniciar sesión.

Al cerrar la ventana, la revisión continúa. Para volver a abrirla, haz doble clic en el icono **ES** junto al reloj o vuelve a ejecutar el programa. **Abrir carpeta** muestra los mapas y **Ver registro** permite consultar las copias y los errores.

Si actualizas desde la versión 1.0, pulsa **Salir** en el menú del icono **ES** antes de sustituir el ejecutable. Desmarca y vuelve a marcar **Iniciar con Windows** para que se inicie con la ventana oculta.

El programa comprueba cada 15 segundos la carpeta de Steam Workshop de Black Ops III en esta ruta fija.

```text
C:\Program Files (x86)\Steam\steamapps\workshop\content\311210
```

Si Steam guarda los mapas en otra biblioteca, esta versión no los detectará.

## Qué hace

Identifica los mapas por el nombre interno de sus archivos. Cuando encuentra un par en inglés estable en dos revisiones consecutivas, crea únicamente las copias que falten.

| Original conservado | Copia para el juego en español |
| --- | --- |
| `en_zm_death_arena.ff` | `es_zm_death_arena.ff` |
| `en_zm_death_arena.xpak` | `es_zm_death_arena.xpak` |

El contenido sigue en el idioma original. La utilidad no traduce textos ni voces y nunca sobrescribe los archivos `es_` existentes.

Para desactivarlo, desmarca **Iniciar con Windows**, haz clic derecho en el icono **ES** junto al reloj y pulsa **Salir**.

## Compilar y probar

Desde PowerShell en la carpeta del repositorio, con el compilador de .NET Framework de Windows de 64 bits disponible, ejecuta los siguientes comandos.

```powershell
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:mapas.ico /out:BO3MapasES.exe BO3MapasES.cs Dashboard.cs
& $csc /nologo /codepage:65001 /main:Test /out:Test.exe BO3MapasES.cs Dashboard.cs Test.cs
.\Test.exe
```

Las pruebas usan archivos simulados en `work/` y muestran `OK` al terminar.
