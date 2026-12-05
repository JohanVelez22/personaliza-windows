using System.Runtime.InteropServices;
using Microsoft.Win32;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows;

/// <summary>Registro real de Windows, limitado a HKEY_CURRENT_USER (no necesita administrador).</summary>
internal sealed partial class RegistroWindows : IRegistro
{
    public int? LeerDword(string clave, string nombre)
    {
        using var k = Registry.CurrentUser.OpenSubKey(clave);
        return k?.GetValue(nombre) switch
        {
            int i => i,
            string s when int.TryParse(s, out var i) => i,
            _ => null,
        };
    }

    public void EscribirDword(string clave, string nombre, int valor)
    {
        using var k = Registry.CurrentUser.CreateSubKey(clave, writable: true);
        // Algunos valores de "Control Panel\Desktop" son texto: se respeta el tipo que ya tenían.
        if (k.GetValue(nombre) is string)
            k.SetValue(nombre, valor.ToString(), RegistryValueKind.String);
        else
            k.SetValue(nombre, valor, RegistryValueKind.DWord);
    }

    public void Borrar(string clave, string nombre)
    {
        using var k = Registry.CurrentUser.OpenSubKey(clave, writable: true);
        k?.DeleteValue(nombre, throwOnMissingValue: false);
    }

    /// <summary>
    /// Avisa a todas las ventanas del cambio. Se hace en segundo plano: cada ventana lenta puede tardar
    /// hasta el límite en responder y la interfaz no debe esperar por ello.
    /// </summary>
    public void NotificarCambioDeTema() => _ = Task.Run(() =>
    {
        foreach (var area in new[] { "ImmersiveColorSet", "WindowsThemeElement" })
            SendMessageTimeout(HwndBroadcast, WmSettingChange, 0, area, SmtoAbortIfHung, 1000, out _);
    });

    private static readonly nint HwndBroadcast = 0xFFFF;
    private const uint WmSettingChange = 0x001A;
    private const uint SmtoAbortIfHung = 0x0002;

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint SendMessageTimeout(nint hWnd, uint msg, nuint wParam, string lParam, uint flags, uint timeout, out nuint result);
}
