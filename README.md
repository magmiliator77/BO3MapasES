# <img src="icono.png" width="48" height="48" alt="ES"> BO3 Mapas ES

**[Descargar BO3MapasES.exe para Windows](https://github.com/magmiliator77/BO3MapasES/releases/latest/download/BO3MapasES.exe)** · [Ver versiones](https://github.com/magmiliator77/BO3MapasES/releases)

Completa los archivos de idioma que faltan en mapas de Zombies de Black Ops III. Descarga el archivo `.exe` y ábrelo en Windows.

## Primer uso

1. Guarda el ejecutable en una carpeta donde lo vayas a conservar y ábrelo con doble clic.
2. Busca el icono **ES** junto al reloj de Windows. Puede estar en los iconos ocultos.
3. Haz clic derecho en **ES** y marca **Iniciar con Windows** para activar la revisión al iniciar sesión.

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

En el menú **ES**, usa **Ver registro** para consultar las copias y los errores. Para desactivarlo, desmarca **Iniciar con Windows** y pulsa **Salir**.

## Compilar y probar

Desde PowerShell en la carpeta del repositorio, con el compilador de .NET Framework de Windows de 64 bits disponible, ejecuta los siguientes comandos.

```powershell
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:mapas.ico /out:BO3MapasES.exe BO3MapasES.cs
& $csc /nologo /codepage:65001 /main:Test /out:Test.exe BO3MapasES.cs Test.cs
.\Test.exe
```

Las pruebas usan archivos simulados en `work/` y muestran `OK` al terminar.
