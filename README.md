# Personaliza Windows

App de Windows para dejar tu escritorio a tu gusto en pocos clics, con un asistente paso a paso y sin salir de la ventana: fondos animados con **Lively Wallpaper**, widgets con **Rainmeter** y mods de la barra de tareas con **Windhawk**.

> **Estado: prototipo.** El asistente de 7 pasos funciona e instala las tres herramientas. Las galerías de fondos, skins, mods y fuentes llegan en la v1.

## Qué hace el prototipo

| Paso | Pantalla | Qué hace hoy |
|---|---|---|
| 1 | Bienvenida | Muestra tu Windows y revisa si ya tienes Lively, Rainmeter y Windhawk. |
| 2 | Estilo | 5 tarjetas (Minimalista, Gamer/Neón, Anime, macOS, Productivo). Solo recuerda la elección. |
| 3 | Fondo animado | Instala **Lively Wallpaper**. Enlaces a DesktopHut, MotionBGs, Moewalls y Wallhaven. |
| 4 | Widgets | Instala **Rainmeter**. Enlaces a VisualSkins y DeviantArt. |
| 5 | Barra y ventanas | Instala **Windhawk**. Enlace al catálogo de mods. |
| 6 | Fuentes y detalles | Marcador; enlaces a Google Fonts y Nerd Fonts. |
| 7 | Resumen | Botón **Aplicar todo** que instala lo que no saltaste, con progreso. |

Cada paso se puede saltar; lo saltado no se instala en el resumen.

### Cómo instala

1. Si el programa ya está (por su ruta o por `winget list`), no hace nada.
2. Si no, usa **winget** en silencio:
   `winget install -e --id <ID> --silent --accept-package-agreements --accept-source-agreements`
3. Si winget no está o falla, descarga el **instalador oficial** desde GitHub Releases y lo ejecuta en modo silencioso.

| Programa | ID de winget | Respaldo (GitHub) | Argumentos silenciosos |
|---|---|---|---|
| Lively Wallpaper | `rocksdanister.LivelyWallpaper` | `rocksdanister/lively` | `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` |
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
dotnet test tests/PersonalizaWindows.Core.Tests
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

## Próximos pasos (v1)

- Galería de fondos (biblioteca de Lively, NASA, Wikimedia Commons, Openverse) y aplicar con `Livelycu.exe`.
- Skins famosas de Rainmeter (Mond, Elegance 2, Sonder…) instaladas y activadas solas.
- Mods de Windhawk con interruptores.
- Navegador integrado (WebView2) para DesktopHut y compañía, y detección del archivo descargado para aplicarlo.
- Fuentes por usuario, punto de restauración y botón "Volver a como estaba".
- Perfiles de un clic y botón "Sorpréndeme".

## Contenido de terceros

La app no guarda copias de skins, fondos ni fuentes: los descarga desde su fuente oficial o abre el sitio para que tú descargues según sus reglas. Cada programa conserva su propia licencia.

## Licencia

[MIT](LICENSE)
