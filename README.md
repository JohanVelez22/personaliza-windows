# Personaliza Windows

App de Windows para dejar tu escritorio a tu gusto en pocos clics, con un asistente paso a paso y sin salir de la ventana: fondos animados con **Lively Wallpaper**, widgets con **Rainmeter** y mods de la barra de tareas con **Windhawk**.

> **Estado: prototipo avanzado.** El asistente de 8 pasos instala y configura todo desde la app. Faltan la galería de fondos animados y las fuentes.

## Qué hace

| Paso | Pantalla | Qué hace |
|---|---|---|
| 1 | Bienvenida | Revisa tu Windows y qué programas ya tienes. |
| 2 | Estilo | 5 estilos (Minimalista, Gamer/Neón, Anime, macOS, Productivo). Por ahora solo recuerda la elección. |
| 3 | Fondo animado | Instala **Lively Wallpaper**. Enlaces a DesktopHut, MotionBGs, Moewalls y Wallhaven. |
| 4 | Widgets | Instala **Rainmeter** y una galería de 11 skins famosas: las de GitHub se descargan, instalan y activan sin salir de la app. |
| 5 | Barra y ventanas | Instala **Windhawk**. Enlace al catálogo de mods. |
| 6 | Terminal | Windows Terminal con **acrílico** y opacidad, **PowerShell 7**, **Oh My Posh** (7 temas) con Meslo Nerd Font, **Terminal-Icons**, **autocompletado con el historial** en lista, **fastfetch** (logo ASCII), comandos al estilo Linux y **WSL** opcional. Vista previa en vivo. |
| 7 | Windows y detalles | Modo oscuro, transparencias, acento tomado del fondo, acento en la barra, barra transparente (TranslucentTB) y **Volver a como estaba**. |
| 8 | Resumen | **Aplicar todo** con un botón, con progreso de cada tarea. |

Además:

- **Tema claro, oscuro o del sistema** y fondo **Mica, Mica intensa o acrílico** (botón arriba a la derecha).
- **Detección de descargas:** si bajas un `.rmskin` o un video desde cualquier sitio, la app lo ve en tu carpeta Descargas y te ofrece instalar la skin o ponerlo de fondo con Lively.
- Antes de tocar tu perfil de PowerShell o los ajustes de Windows Terminal se guarda una copia (`*.respaldo-personaliza-FECHA`). El bloque que añade la app va entre `# >>> PersonalizaWindows >>>` y `# <<< PersonalizaWindows <<<`.

## Seguridad

- winget con IDs validados; límites de tiempo para que nada se quede colgado.
- Instaladores de respaldo solo desde el repositorio oficial en GitHub, con tamaño y huella **SHA-256** comprobados.
- Los `.rmskin` se instalan con un lector propio que impide escribir fuera de la carpeta de Rainmeter. Los plugins (DLL) de archivos sueltos solo se instalan si lo confirmas.
- Los ajustes de Windows solo tocan `HKEY_CURRENT_USER` y se pueden deshacer.

## Pruebas

- **Pruebas de la lógica** (xUnit): instalación, seguridad, terminal, `.rmskin`, registro con deshacer.
- **Enlaces del catálogo**: comprueban en internet que cada skin e instalador sigue disponible.
- **Prueba real en Windows** (GitHub Actions): instala de verdad Rainmeter, Lively, Windhawk, una skin y la terminal en una máquina limpia.
- **Capturas**: la app se abre en Windows y fotografía cada paso en tema claro y oscuro (rama `capturas`).

### Cómo instala

1. Si el programa ya está (por su ruta o por `winget list`), no hace nada.
2. Si no, usa **winget** en silencio:
   `winget install -e --id <ID> --silent --accept-package-agreements --accept-source-agreements`
3. Si winget no está o falla, descarga el **instalador oficial** desde GitHub Releases y lo ejecuta en modo silencioso.

| Programa | ID de winget | Respaldo (GitHub) | Argumentos silenciosos |
|---|---|---|---|
| Lively Wallpaper | `rocksdanister.LivelyWallpaper` | `lively-community/lively` | `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` |
| Rainmeter | `Rainmeter.Rainmeter` | `rainmeter/rainmeter` | `/S /AUTOSTARTUP=1` |
| Windhawk | `RamenSoftware.Windhawk` | `ramensoftware/windhawk` | `/S /STANDARD` |

Windows puede pedir permiso de administrador (UAC) una vez por programa.

## Descargar y probar sin compilar

Cada vez que se sube código, GitHub Actions compila la app en Windows. Entra en la pestaña **Actions**, abre la última ejecución verde de **Compilar** y descarga el artefacto `PersonalizaWindows-win-x64`. Descomprímelo y abre `PersonalizaWindows.exe` (no necesita instalar nada más).

## Compilar en tu PC

Requisitos:

- Windows 10 (19041 o superior) u 11, 64 bits.
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- Opcional: Visual Studio 2026 con la carga de trabajo **Desarrollo de aplicaciones WinUI** (o "Desarrollo de escritorio de .NET" + "Windows App SDK").

Con la terminal:

```powershell
git clone https://github.com/JohanVelez22/personaliza-windows
cd personaliza-windows
dotnet test tests/PersonalizaWindows.Core.Tests --filter "Category!=Red&Category!=Integracion&Category!=Linux"
dotnet run --project src/PersonalizaWindows -p:Platform=x64
```

Con Visual Studio: abre `PersonalizaWindows.slnx`, elige la plataforma **x64**, marca `PersonalizaWindows` como proyecto de inicio y pulsa F5.

## Estructura

```
src/PersonalizaWindows.Core/   Lógica sin interfaz (se prueba en cualquier sistema)
  Modelos/                     Catálogo de herramientas y sitios recomendados
  Instalacion/                 winget, instalador oficial y orquestador
  Asistente/                   Los 7 pasos: Atrás, Saltar, Siguiente
src/PersonalizaWindows/        App WinUI 3 (.NET 10, Windows App SDK, sin MSIX)
  Vistas/                      Una pantalla por paso
tests/PersonalizaWindows.Core.Tests/   Pruebas xUnit
```

## Próximos pasos

- Galería de fondos (biblioteca de Lively, NASA, Wikimedia Commons, Openverse) con vista previa.
- Navegador integrado (WebView2) para DesktopHut y compañía.
- Mods de Windhawk con interruptores.
- Fuentes por usuario con vista previa.
- Que el estilo del paso 2 preseleccione todo; perfiles de un clic y botón "Sorpréndeme".

## Contenido de terceros

La app no guarda copias de skins, fondos ni fuentes: los descarga desde su fuente oficial o abre el sitio para que tú descargues según sus reglas. Cada programa conserva su propia licencia.

## Licencia

[MIT](LICENSE)
