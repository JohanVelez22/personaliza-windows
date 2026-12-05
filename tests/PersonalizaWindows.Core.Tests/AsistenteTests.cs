using PersonalizaWindows.Core.Asistente;

namespace PersonalizaWindows.Core.Tests;

public class AsistenteTests
{
    [Fact]
    public void Tiene_diez_pasos_y_empieza_en_bienvenida()
    {
        var a = new AsistenteGuiado();
        Assert.Equal(10, a.Pasos.Count);
        Assert.Equal(TipoPaso.Bienvenida, a.Actual.Tipo);
        Assert.False(a.PuedeRetroceder);
    }

    [Fact]
    public void Siguiente_y_atras_recorren_los_pasos()
    {
        var a = new AsistenteGuiado();
        var cambios = 0;
        a.Cambio += (_, _) => cambios++;

        Assert.True(a.Siguiente());
        Assert.True(a.Siguiente());
        Assert.Equal(TipoPaso.Fondos, a.Actual.Tipo);
        Assert.True(a.Atras());
        Assert.Equal(TipoPaso.Estilo, a.Actual.Tipo);
        Assert.Equal(3, cambios);
    }

    [Fact]
    public void En_el_ultimo_paso_no_se_puede_avanzar()
    {
        var a = new AsistenteGuiado();
        a.Ir(9);
        Assert.True(a.EsUltimo);
        Assert.False(a.Siguiente());
        Assert.False(a.Saltar());
    }

    [Fact]
    public void Saltar_quita_la_herramienta_del_resumen()
    {
        var a = new AsistenteGuiado();
        a.Ir(3); // Widgets (Rainmeter)
        a.Saltar();
        Assert.Equal(new[] { "lively", "windhawk" }, a.HerramientasElegidas());
    }

    [Fact]
    public void Volver_y_pulsar_siguiente_recupera_un_paso_saltado()
    {
        var a = new AsistenteGuiado();
        a.Ir(3);
        a.Saltar();
        a.Atras();
        a.Siguiente();
        Assert.Equal(new[] { "lively", "rainmeter", "windhawk" }, a.HerramientasElegidas());
    }

    [Fact]
    public void Ir_fuera_de_rango_lanza_error() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new AsistenteGuiado().Ir(10));
}
