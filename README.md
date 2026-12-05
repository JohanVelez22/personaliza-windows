<img src="src/PersonalizaWindows/Assets/logo.png" width="96" alt="Logo de WolfCore Engine" align="right">

# WolfCore Engine

App de Windows para dejar tu escritorio a tu gusto en pocos clics, con un asistente paso a paso y sin salir de la ventana: fondos animados con **Lively Wallpaper**, widgets con **Rainmeter** y mods de la barra de tareas con **Windhawk**.

> **Estado: prototipo avanzado (v0.4).** El asistente de 9 pasos analiza tu equipo, recomienda, instala, previsualiza y configura todo desde la app. Faltan las fuentes del sistema y los mods de Windhawk con interruptores.

**Descargar:** [WolfCoreEngine-win-x64.zip](https://github.com/JohanVelez22/personaliza-windows/releases/latest/download/WolfCoreEngine-win-x64.zip) (descomprimir y abrir `WolfCoreEngine.exe`; no necesita instalarse).

## Qué hace

| Paso | Pantalla | Qué hace |
|---|---|---|
| 1 | Bienvenida | **Analiza tu equipo** (Windows, procesador, RAM, gráfica, pantalla, disco y virtualización), da consejos y sugiere la plantilla y el fondo que mejor le van, con un botón **Usar lo recomendado**. También muestra qué programas ya tienes. |
| 2 | Plantilla | **9 plantillas** por tipo de usuario (Minimalista, Gamer/Neón, Programador, Estilo macOS, Productivo, Estudiante, Creativo/Lo-fi, Anime, Hacker/Cyberpunk). Muestra qué incluye cada una con vistas previas, marca la recomendada para tu equipo y rellena los demás pasos. **Mis plantillas**: guarda tu combinación, edítala (nombre, descripción, colores, tema), actualízala, duplícala, elimínala, y **expórtala o impórtala** como `.wolfcore.json`. |
| 3 | Fondo animado | Galería con **vista previa en vivo**: 6 animaciones propias (Vidrio líquido, Aurora, Synthwave, Galaxia, Ondas, Lluvia digital; se adaptan a 4K) y videos **4K de la NASA**. Se aplican con **Lively Wallpaper** sin abrir su ventana. Pausar, reanudar o quitar el fondo. DesktopHut, MoeWalls y otros se abren en un navegador dentro de la app. |
| 4 | Widgets | Instala **Rainmeter** y una galería de 11 skins famosas con su captura: las de GitHub se descargan, instalan y activan sin salir de la app. |
| 5 | Barra y ventanas | Instala **Windhawk**. Enlace al catálogo de mods. |
| 6 | Terminal | Windows Terminal con **acrílico** y opacidad, **PowerShell 7**, **Oh My Posh** (7 temas, **con imagen de cada tema**) con Meslo Nerd Font, **Terminal-Icons**, **autocompletado con el historial** en lista, **fastfetch** y comandos al estilo Linux. Vista previa en vivo. |
| 7 | Sandbox y Linux | Activa **Windows Sandbox**, un entorno de pruebas aislado para programas y juegos (por PowerShell o abriendo Características de Windows, con instrucciones). Si tienes Windows Home, **pasa a Pro** sin reinstalar (con tu clave de Pro o con la genérica de Microsoft), con todas las advertencias de licencia, y luego te dice si falta activar. Instala **WSL con la distribución que elijas** de la lista oficial (Ubuntu, Debian, Kali, Fedora, Arch, openSUSE…). Luego instala dentro de ella (con apt, dnf, pacman o zypper) 17 herramientas de terminal: fastfetch, neofetch, cmatrix, btop, htop, tty-clock, cbonsai, lavat, pipes.sh, asciiquarium, cowsay, figlet, toilet, lolcat, fortune, sl y hollywood, con atajos (`matrix`, `reloj`, `lava`, `bonsai`, `acuario`, `tuberias`). |
| 8 | Windows y detalles | Modo oscuro, transparencias, acento tomado del fondo, acento en la barra, barra transparente (TranslucentTB) y **Volver a como estaba**. |
| 9 | Resumen | **Aplicar todo** con un botón, con progreso de cada tarea. |

Además:

- **Mis programas** (botón arriba): versión instalada de cada programa, **Abrir**, **Actualizar** y **Desinstalar** con winget; encender o apagar cada skin de Rainmeter; pausar o quitar el fondo animado; abrir Ubuntu, la terminal o Windows Sandbox; deshacer los cambios de Windows.
- **Apariencia** (botón arriba): **19 temas** para la app, 10 populares (WolfCore, Catppuccin, Tokyo Night, Dracula, Nord, Gruvbox, Rosé Pine, One Dark, Solarized, GitHub) y 9 degradados por tipo de usuario (Neón gamer, Código nocturno, Terminal verde, Enfoque, Oficina clara, Grafito, Aqua, Atardecer lo-fi, Sakura). El tema puede cambiar solo al elegir una plantilla. Todos cumplen el contraste AA. También modo claro/oscuro/sistema, **Mica, Mica intensa o acrílico** e intensidad del degradado.
- **Importar y exportar** en cada paso (botones arriba a la derecha) y **configuración completa** (Apariencia → *Llevar tu configuración a otro equipo*): un archivo `.wolfcore-config.json` con plantilla, fondo, barra, widgets, cursores, terminal, Linux, Windows, apariencia y tus plantillas. En el otro equipo se importa y se aplica con **Aplicar todo**.
- **Idiomas:** español, inglés, portugués, francés y alemán (Apariencia → Idioma de la app). Sugiere el de Windows; lo que aún no está traducido se ve en español.
- **Detección de descargas:** si bajas un `.rmskin` o un video desde cualquier sitio, la app lo ve en tu carpeta Descargas y te ofrece instalar la skin o ponerlo de fondo con Lively.
- Antes de tocar tu perfil de PowerShell o los ajustes de Windows Terminal se guarda una copia (`*.respaldo-personaliza-FECHA`). El bloque que añade la app va entre `# >>> PersonalizaWindows >>>` y `# <<< PersonalizaWindows <<<`.

## Seguridad

- Las plantillas importadas se validan (tamaño, formato, que cada skin, fondo, tema y distribución exista); un archivo malo no se guarda.
- El paso a Pro solo se ofrece en Windows Home, valida la clave y no hace nada sin tu confirmación y el permiso de administrador.

- winget con IDs validados; límites de tiempo para que nada se quede colgado.
- Instaladores de respaldo solo desde el repositorio oficial en GitHub, con tamaño y huella **SHA-256** comprobados.
- Los `.rmskin` se instalan con un lector propio que impide escribir fuera de la carpeta de Rainmeter. Los plugins (DLL) de archivos sueltos solo se instalan si lo confirmas.
- Los ajustes de Windows solo tocan `HKEY_CURRENT_USER` y se pueden deshacer.
- Los videos de fondo solo se descargan por https desde la NASA, con límite de tamaño, y se comprueba que no haya redirecciones a otro sitio.
- Sandbox y WSL se activan con un único permiso de administrador y un script codificado que no se puede cambiar antes de ejecutarse.

## Pruebas

- **Pruebas de la lógica** (xUnit): instalación, seguridad, terminal, `.rmskin`, registro con deshacer.
- **Enlaces del catálogo**: comprueban en internet que cada skin e instalador sigue disponible.
- **Prueba real en Windows** (GitHub Actions): instala de verdad Rainmeter, Lively, Windhawk, una skin y la terminal en una máquina limpia, pone un fondo animado propio con Lively y lee las versiones como "Mis programas".
- **Prueba en 7 distribuciones** (Ubuntu 24.04 y 26.04, Debian 13, Kali, Fedora, Arch y openSUSE): instala de verdad las herramientas de terminal de Linux.
- **Equipo, temas, plantillas y Home→Pro**: lectura del hardware (también en un Windows real), recomendaciones, contraste de los 19 temas, importación de archivos malos o peligrosos y el cambio de edición sin ejecutar nada si no se puede.
- **Capturas**: la app se abre en Windows y fotografía cada paso en tema claro y oscuro, con varios temas y en ventanas de 1024×700 y 1600×1000 (rama `capturas`).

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

Cada vez que se sube código, GitHub Actions compila la app en Windows. Entra en la pestaña **Actions**, abre la última ejecución verde de **Compilar** y descarga el artefacto `WolfCoreEngine-win-x64`. Descomprímelo y abre `WolfCoreEngine.exe` (no necesita instalar nada más).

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
  Asistente/                   Los 9 pasos: Atrás, Saltar, Siguiente
  Equipo/                      Lectura del hardware y recomendaciones
  Apariencia/                  Temas de la app y contraste de colores
  Plantillas/                  Plantillas del catálogo y propias
src/PersonalizaWindows/        App WinUI 3 (.NET 10, Windows App SDK, sin MSIX)
  Vistas/                      Una pantalla por paso
tests/PersonalizaWindows.Core.Tests/   Pruebas xUnit
```

## Próximos pasos

- Mods de Windhawk con interruptores.
- Fuentes por usuario con vista previa.
- Más fondos (Wikimedia Commons, Openverse, películas abiertas de Blender) y botón "Sorpréndeme".

## Contenido de terceros

La app no guarda copias de skins, fondos ni fuentes: los descarga desde su fuente oficial o abre el sitio para que tú descargues según sus reglas. Cada programa conserva su propia licencia.

- Los 6 fondos animados de `Assets/Fondos` son obra de este proyecto (MIT).
- Las imágenes de los temas de Oh My Posh salen de las vistas previas oficiales de ohmyposh.dev (MIT).
- Los videos de la NASA son obras del gobierno de EE. UU. (dominio público); se cita a la NASA como fuente.
- Las capturas de las skins se muestran desde la página de cada autor; la app no las copia.

## Licencia

[MIT](LICENSE)
