using System.Text.Json;
using System.Text.RegularExpressions;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Sistema;

namespace PersonalizaWindows.Core.Equipo;

public sealed record TarjetaGrafica(string Nombre, double? MemoriaGb)
{
    /// <summary>Gráficos integrados en el procesador (comparten la RAM): Intel UHD/Iris/HD, AMD "Radeon Graphics" de APU, Qualcomm Adreno.</summary>
    public bool Integrada
    {
        get
        {
            var n = Nombre.ToLowerInvariant();
            if (n.Contains("nvidia") || n.Contains("geforce") || n.Contains("quadro")) return false;
            if (n.Contains("intel")) return !Regex.IsMatch(n, @"arc(\(tm\))? [ab]\d"); // Intel Arc A/B son dedicadas
            if (n.Contains("radeon") || n.Contains("amd"))
                return !Regex.IsMatch(n, @"\brx\b|\bpro w|firepro|instinct"); // RX y Pro son dedicadas; 780M, Vega o "Radeon Graphics" no
            return true; // Adreno, adaptadores básicos o virtuales, o desconocidos: se asume lo más modesto
        }
    }

    /// <summary>Adaptador sin controlador real (máquina virtual o sin drivers).</summary>
    public bool Basica => Nombre.Contains("Basic", StringComparison.OrdinalIgnoreCase) || Nombre.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Características del equipo, leídas de Windows (WMI/CIM) en una sola consulta.</summary>
public sealed record InfoEquipo
{
    public string Sistema { get; init; } = "";
    public int Build { get; init; }
    public string Arquitectura { get; init; } = "";
    public string Procesador { get; init; } = "";
    public int Nucleos { get; init; }
    public int Hilos { get; init; }
    public double RamGb { get; init; }
    public IReadOnlyList<TarjetaGrafica> Graficas { get; init; } = [];
    public int AnchoPantalla { get; init; }
    public int AltoPantalla { get; init; }
    public double DiscoLibreGb { get; init; }
    public double DiscoTotalGb { get; init; }
    public bool Portatil { get; init; }
    /// <summary>Virtualización activada en la BIOS/UEFI (null si Windows no lo informa).</summary>
    public bool? VirtualizacionFirmware { get; init; }
    /// <summary>Ya hay un hipervisor funcionando (WSL 2, Hyper-V o Sandbox ya activos).</summary>
    public bool HipervisorActivo { get; init; }
    public string Fabricante { get; init; } = "";
    public string Modelo { get; init; } = "";

    public bool EsWindows11 => Build >= 22000;
    public bool EsArm => Arquitectura.Contains("ARM", StringComparison.OrdinalIgnoreCase);
    public bool TieneGraficaDedicada => Graficas.Any(g => !g.Integrada && !g.Basica);
    public bool VirtualizacionLista => HipervisorActivo || VirtualizacionFirmware == true;
    public bool Pantalla4K => AnchoPantalla >= 3840;
    public bool EsMaquinaVirtual => Graficas.Count > 0 && Graficas.All(g => g.Basica)
                                    || Modelo.Contains("Virtual", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Lee el equipo con PowerShell (Get-CimInstance) y convierte la respuesta JSON.</summary>
public sealed class AnalizadorEquipo(IEjecutorProcesos procesos)
{
    /// <summary>Script de solo lectura: no cambia nada del equipo.</summary>
    internal const string Script =
        "$ErrorActionPreference='SilentlyContinue';" +
        "$os=Get-CimInstance Win32_OperatingSystem;$cs=Get-CimInstance Win32_ComputerSystem;" +
        "$cpu=Get-CimInstance Win32_Processor|Select-Object -First 1;" +
        "$gpu=@(Get-CimInstance Win32_VideoController);$bat=@(Get-CimInstance Win32_Battery);" +
        "$disco=Get-CimInstance Win32_LogicalDisk -Filter \"DeviceID='$($env:SystemDrive)'\";" +
        "$vram=@(Get-ItemProperty 'HKLM:\\SYSTEM\\ControlSet001\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}\\0*' -Name HardwareInformation.qwMemorySize);" +
        "[pscustomobject]@{Sistema=$os.Caption;Build=[int]$os.BuildNumber;Arquitectura=$env:PROCESSOR_ARCHITECTURE;" +
        "Procesador=$cpu.Name;Nucleos=$cpu.NumberOfCores;Hilos=$cpu.NumberOfLogicalProcessors;" +
        "RamBytes=[double]$cs.TotalPhysicalMemory;Fabricante=$cs.Manufacturer;Modelo=$cs.Model;" +
        "Virtualizacion=$cpu.VirtualizationFirmwareEnabled;Hipervisor=[bool]$cs.HypervisorPresent;" +
        "Portatil=($bat.Count -gt 0);DiscoLibre=[double]$disco.FreeSpace;DiscoTotal=[double]$disco.Size;" +
        "Graficas=@($gpu|ForEach-Object{[pscustomobject]@{Nombre=$_.Name;Memoria=[double]$_.AdapterRAM;Ancho=$_.CurrentHorizontalResolution;Alto=$_.CurrentVerticalResolution}});" +
        "Vram=@($vram|ForEach-Object{[double]$_.'HardwareInformation.qwMemorySize'})" +
        "}|ConvertTo-Json -Depth 4 -Compress";

    public async Task<InfoEquipo?> LeerAsync(CancellationToken cancelacion = default)
    {
        var r = await procesos.EjecutarAsync("powershell.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {ConfiguradorAvanzado.Codificar(Script)}",
            TimeSpan.FromSeconds(60), cancelacion).ConfigureAwait(false);
        return r.Exito ? Leer(r.Salida) : null;
    }

    private const double Gb = 1024d * 1024 * 1024;

    /// <summary>Convierte el JSON del script. Tolera campos que falten (null) en equipos raros o virtuales.</summary>
    public static InfoEquipo? Leer(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json.Trim());
            var e = doc.RootElement;
            // AdapterRAM se queda en 4 GB como máximo: se usa la memoria real del registro cuando existe.
            var vram = Lista(e, "Vram").Select(v => v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0).ToList();
            var graficas = new List<TarjetaGrafica>();
            int ancho = 0, alto = 0, i = 0;
            foreach (var g in Lista(e, "Graficas"))
            {
                var memoria = Num(g, "Memoria");
                if (i < vram.Count && vram[i] > memoria) memoria = vram[i];
                graficas.Add(new TarjetaGrafica(Texto(g, "Nombre"), memoria > 0 ? Math.Round(memoria / Gb, 1) : null));
                var w = (int)Num(g, "Ancho");
                if (w > ancho) { ancho = w; alto = (int)Num(g, "Alto"); }
                i++;
            }
            return new InfoEquipo
            {
                Sistema = Texto(e, "Sistema"),
                Build = (int)Num(e, "Build"),
                Arquitectura = Texto(e, "Arquitectura"),
                Procesador = Texto(e, "Procesador").Trim(),
                Nucleos = (int)Num(e, "Nucleos"),
                Hilos = (int)Num(e, "Hilos"),
                RamGb = Math.Round(Num(e, "RamBytes") / Gb, 1),
                Graficas = graficas,
                AnchoPantalla = ancho,
                AltoPantalla = alto,
                DiscoLibreGb = Math.Round(Num(e, "DiscoLibre") / Gb, 1),
                DiscoTotalGb = Math.Round(Num(e, "DiscoTotal") / Gb, 1),
                Portatil = e.TryGetProperty("Portatil", out var p) && p.ValueKind == JsonValueKind.True,
                VirtualizacionFirmware = e.TryGetProperty("Virtualizacion", out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? v.GetBoolean() : null,
                HipervisorActivo = e.TryGetProperty("Hipervisor", out var h) && h.ValueKind == JsonValueKind.True,
                Fabricante = Texto(e, "Fabricante"),
                Modelo = Texto(e, "Modelo"),
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // PowerShell convierte una lista de un solo elemento en un objeto suelto: se aceptan los dos.
    private static IEnumerable<JsonElement> Lista(JsonElement e, string nombre) =>
        !e.TryGetProperty(nombre, out var v) ? [] :
        v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToList() :
        v.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? [] : [v];

    private static string Texto(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static double Num(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
}
