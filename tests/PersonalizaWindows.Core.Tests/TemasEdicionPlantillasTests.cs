using PersonalizaWindows.Core.Apariencia;
using PersonalizaWindows.Core.Avanzado;
using PersonalizaWindows.Core.Plantillas;
using PersonalizaWindows.Core.Sistema;
using PersonalizaWindows.Core.Terminal;
using PersonalizaWindows.Core.Windows;

namespace PersonalizaWindows.Core.Tests;

public class TemasAppTests
{
    public static TheoryData<string> Claves() => [.. CatalogoTemas.Todos.Select(t => t.Clave)];

    [Fact]
    public void Las_claves_son_unicas_y_hay_de_los_dos_grupos()
    {
        Assert.Equal(CatalogoTemas.Todos.Count, CatalogoTemas.Todos.Select(t => t.Clave).Distinct().Count());
        Assert.True(CatalogoTemas.Todos.Count(t => t.Grupo == CatalogoTemas.Populares) >= 8);
        Assert.True(CatalogoTemas.Todos.Count(t => t.Grupo == CatalogoTemas.PorUsuario) >= 8);
        Assert.Contains(CatalogoTemas.Todos, t => !t.Oscuro);
        Assert.NotNull(CatalogoTemas.Buscar(CatalogoTemas.ClavePorDefecto));
    }

    [Theory, MemberData(nameof(Claves))]
    public void Cada_tema_es_legible(string clave)
    {
        var t = CatalogoTemas.Buscar(clave)!;
        Assert.InRange(t.Degradado.Count, 2, 3);
        // Texto sobre botón de acento y acento sobre el fondo: WCAG AA (4.5:1).
        Assert.True(ColorRgb.Contraste(t.Relleno, t.Relleno.TextoEncima) >= 4.5, $"{clave}: botón {t.Relleno.Hex}");
        Assert.True(ColorRgb.Contraste(t.TextoAcento, t.FondoBase) >= 4.5, $"{clave}: texto {t.TextoAcento.Hex}");
        // El degradado debe ir con el modo: oscuro en temas oscuros y claro en los claros, para que el texto normal se lea.
        foreach (var c in t.ColoresDegradado)
            Assert.True(t.Oscuro ? c.Luminancia < 0.12 : c.Luminancia > 0.6, $"{clave}: {c.Hex} no va con el modo");
    }

    [Fact]
    public void Cada_plantilla_tiene_su_tema()
    {
        foreach (var p in CatalogoPlantillas.Todas)
            Assert.NotNull(CatalogoTemas.ParaPlantilla(p.Nombre));
    }

    [Theory]
    [InlineData("#FFFFFF", "#000000", 21)]
    [InlineData("#777777", "#FFFFFF", 4.48)]
    public void Calcula_el_contraste_como_WCAG(string a, string b, double esperado) =>
        Assert.Equal(esperado, ColorRgb.Contraste(ColorRgb.Desde(a), ColorRgb.Desde(b)), 2);

    [Theory]
    [InlineData("123")]
    [InlineData("#GGGGGG")]
    public void Rechaza_colores_mal_escritos(string hex) => Assert.Throws<FormatException>(() => ColorRgb.Desde(hex));
}

public class CambioEdicionTests
{
    [Theory]
    [InlineData("Core", FamiliaEdicion.Home, true)]
    [InlineData("CoreN", FamiliaEdicion.Home, true)]
    [InlineData("CoreSingleLanguage", FamiliaEdicion.HomeUnIdioma, false)]
    [InlineData("CoreCountrySpecific", FamiliaEdicion.HomeChina, false)]
    [InlineData("Professional", FamiliaEdicion.Pro, false)]
    [InlineData("ProfessionalWorkstation", FamiliaEdicion.Pro, false)]
    [InlineData("Enterprise", FamiliaEdicion.Empresa, false)]
    [InlineData("Education", FamiliaEdicion.Empresa, false)]
    [InlineData(null, FamiliaEdicion.Desconocida, false)]
    public void Sabe_que_ediciones_pueden_pasar_a_Pro(string? id, FamiliaEdicion familia, bool puede)
    {
        Assert.Equal(familia, CambioEdicion.Familia(id));
        Assert.Equal(puede, CambioEdicion.PuedePasarAPro(id));
        Assert.Equal(puede, CambioEdicion.MotivoNoDisponible(id) is null);
    }

    [Fact]
    public void Home_N_usa_la_clave_de_Pro_N()
    {
        Assert.Equal(CambioEdicion.ClaveGenericaPro, CambioEdicion.ClaveGenerica("Core"));
        Assert.Equal(CambioEdicion.ClaveGenericaProN, CambioEdicion.ClaveGenerica("CoreN"));
    }

    [Theory]
    [InlineData("vk7jg-nphtm-c97jm-9mpgt-3v66t", "VK7JG-NPHTM-C97JM-9MPGT-3V66T")]
    [InlineData(" VK7JGNPHTMC97JM9MPGT3V66T ", "VK7JG-NPHTM-C97JM-9MPGT-3V66T")]
    [InlineData("VK7JG-NPHTM", null)]
    [InlineData("VK7JG-NPHTM-C97JM-9MPGT-3V66T & calc", null)]
    [InlineData("", null)]
    public void Normaliza_y_valida_la_clave(string entrada, string? esperado) =>
        Assert.Equal(esperado, CambioEdicion.NormalizarClave(entrada));

    [Fact]
    public void Las_advertencias_dicen_que_la_licencia_no_pasa_y_que_hay_que_activar()
    {
        var texto = string.Join(" ", CambioEdicion.Advertencias(conClaveGenerica: true));
        Assert.Contains("licencia de Home no pasa a Pro", texto);
        Assert.Contains("SIN ACTIVAR", texto);
        Assert.Contains("reinicia", texto);
        Assert.Contains("Personalización", texto);
    }

    [Fact]
    public async Task Pasa_a_Pro_con_changepk_como_administrador()
    {
        var procesos = new ProcesosFalsos();
        var r = await new CambioEdicion(procesos).PasarAProAsync("Core", "vk7jg-nphtm-c97jm-9mpgt-3v66t");
        Assert.True(r.Exito);
        var (programa, argumentos) = Assert.Single(procesos.LlamadasAdmin);
        Assert.EndsWith("changepk.exe", programa);
        Assert.Equal("/ProductKey VK7JG-NPHTM-C97JM-9MPGT-3V66T", argumentos);
    }

    [Theory]
    [InlineData("Professional", "VK7JG-NPHTM-C97JM-9MPGT-3V66T")]
    [InlineData("CoreSingleLanguage", "VK7JG-NPHTM-C97JM-9MPGT-3V66T")]
    [InlineData("Core", "no-es-una-clave")]
    public async Task No_ejecuta_nada_si_no_se_puede(string edicion, string clave)
    {
        var procesos = new ProcesosFalsos();
        var r = await new CambioEdicion(procesos).PasarAProAsync(edicion, clave);
        Assert.False(r.Exito);
        Assert.Empty(procesos.LlamadasAdmin);
    }

    [Fact]
    public async Task Sin_permiso_de_administrador_no_cambia_nada()
    {
        var procesos = new ProcesosFalsos { CodigoAdmin = ResultadoProceso.NoEncontrado };
        var r = await new CambioEdicion(procesos).PasarAProAsync("Core", CambioEdicion.ClaveGenericaPro);
        Assert.False(r.Exito);
        Assert.Contains("permiso", r.Mensaje);
    }

    [Theory]
    [InlineData("1\r\n", EstadoLicencia.Activada)]
    [InlineData("5", EstadoLicencia.SinActivar)]
    [InlineData("0", EstadoLicencia.SinActivar)]
    [InlineData("3", EstadoLicencia.PeriodoDeGracia)]
    [InlineData("", EstadoLicencia.Desconocido)]
    public void Lee_el_estado_de_la_licencia(string salida, EstadoLicencia esperado) =>
        Assert.Equal(esperado, CambioEdicion.LeerLicencia(salida));
}

public sealed class PlantillasPropiasTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "wolfcore-pruebas-" + Guid.NewGuid().ToString("N"));
    private readonly AlmacenPlantillas _almacen;

    public PlantillasPropiasTests() => _almacen = new(Path.Combine(_carpeta, "plantillas.json"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true);
    }

    private static PlantillaPropia Actual(string nombre = "Mi setup")
    {
        var t = new OpcionesTerminal { TemaOhMyPosh = "atomic", Opacidad = 65 };
        var a = new OpcionesAvanzadas { Distro = "Debian", Sandbox = false };
        return PlantillaPropia.Desde(nombre, t, new OpcionesWindows { ModoOscuro = false }, ["monstercat"], a, "aurora", "gamer", "Gamer / Neón");
    }

    [Fact]
    public void Guarda_lo_elegido_y_lo_vuelve_a_aplicar_igual()
    {
        var p = _almacen.Guardar(Actual());
        var t = new OpcionesTerminal(); var w = new OpcionesWindows(); var skins = new HashSet<string>(); var a = new OpcionesAvanzadas();
        var fondo = _almacen.Buscar(p.Id)!.Aplicar(t, w, skins, a);
        Assert.Equal("aurora", fondo);
        Assert.Equal("atomic", t.TemaOhMyPosh);
        Assert.Equal(65, t.Opacidad);
        Assert.False(w.ModoOscuro);
        Assert.Equal(new[] { "monstercat" }, skins);
        Assert.Equal("Debian", a.Distro);
        Assert.False(a.Sandbox);
        Assert.Equal(new OpcionesAvanzadas().HerramientasLinux.Order(), a.HerramientasLinux.Order());
        Assert.Equal("gamer", p.TemaApp);
        Assert.Equal("Gamer / Neón", p.Base);
    }

    [Fact]
    public void Editar_mantiene_el_id_y_no_duplica()
    {
        var p = _almacen.Guardar(Actual());
        _almacen.Guardar(p with { Nombre = "Renombrada", Descripcion = "Nueva" });
        var unica = Assert.Single(_almacen.Listar());
        Assert.Equal(p.Id, unica.Id);
        Assert.Equal("Renombrada", unica.Nombre);
    }

    [Fact]
    public void No_permite_nombres_repetidos_ni_los_del_catalogo()
    {
        _almacen.Guardar(Actual("Uno"));
        Assert.Throws<ArgumentException>(() => _almacen.Guardar(Actual("uno")));
        Assert.Throws<ArgumentException>(() => _almacen.Guardar(Actual("Minimalista")));
    }

    [Fact]
    public void Duplica_con_nombre_libre_y_elimina()
    {
        var p = _almacen.Guardar(Actual("Base"));
        var c1 = _almacen.Duplicar(p.Id);
        var c2 = _almacen.Duplicar(p.Id);
        Assert.Equal("Base (copia)", c1.Nombre);
        Assert.Equal("Base (copia) (2)", c2.Nombre);
        Assert.NotEqual(p.Id, c1.Id);
        Assert.True(_almacen.Eliminar(c1.Id));
        Assert.False(_almacen.Eliminar(c1.Id));
        Assert.Equal(2, _almacen.Listar().Count);
    }

    [Fact]
    public void Exporta_e_importa_con_id_nuevo()
    {
        var p = _almacen.Guardar(Actual("Compartida"));
        var archivo = Path.Combine(_carpeta, "compartida" + AlmacenPlantillas.Extension);
        _almacen.Exportar(p, archivo);
        var importada = _almacen.Importar(archivo);
        Assert.NotEqual(p.Id, importada.Id);
        Assert.Equal("Compartida (2)", importada.Nombre);
        Assert.Equal(p.Skins, importada.Skins);
    }

    [Theory]
    [InlineData("{\"Formato\":\"otra-cosa\",\"Version\":1,\"Plantillas\":[]}")]
    [InlineData("no es json")]
    [InlineData("{\"Formato\":\"wolfcore-plantilla\",\"Version\":1,\"Plantillas\":[{\"Nombre\":\"X\",\"Skins\":[\"no-existe\"]}]}")]
    [InlineData("{\"Formato\":\"wolfcore-plantilla\",\"Version\":1,\"Plantillas\":[{\"Nombre\":\"X\",\"Distro\":\"Ubuntu; rm -rf /\"}]}")]
    [InlineData("{\"Formato\":\"wolfcore-plantilla\",\"Version\":1,\"Plantillas\":[{\"Nombre\":\"X\",\"Skins\":null}]}")]
    public void Rechaza_archivos_malos_o_peligrosos(string contenido)
    {
        Directory.CreateDirectory(_carpeta);
        var archivo = Path.Combine(_carpeta, "mala.json");
        File.WriteAllText(archivo, contenido);
        Assert.Throws<ArgumentException>(() => _almacen.Importar(archivo));
        Assert.Empty(_almacen.Listar());
    }

    [Fact]
    public void Rechaza_archivos_enormes()
    {
        Directory.CreateDirectory(_carpeta);
        var archivo = Path.Combine(_carpeta, "enorme.json");
        File.WriteAllText(archivo, new string(' ', AlmacenPlantillas.TamanoMaximo + 1));
        Assert.Throws<ArgumentException>(() => _almacen.Importar(archivo));
    }

    [Fact]
    public void Un_archivo_corrupto_no_rompe_la_lista()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Path.Combine(_carpeta, "plantillas.json"), "{roto");
        Assert.Empty(_almacen.Listar());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Un nombre larguísimo que pasa de los cuarenta caracteres")]
    public void Valida_el_nombre(string nombre) => Assert.NotEmpty((Actual() with { Nombre = nombre }).Validar());
}
