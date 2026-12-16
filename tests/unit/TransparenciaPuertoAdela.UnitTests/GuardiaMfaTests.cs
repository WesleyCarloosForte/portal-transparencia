using TransparenciaPuertoAdela.Security.Identidad;

namespace TransparenciaPuertoAdela.UnitTests;

public class GuardiaMfaTests
{
    [Fact]
    public void Sin_configuracion_MFA_es_obligatorio() =>
        Assert.True(new OpcionesSeguridad().MfaObligatorio);

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Testing")]
    [InlineData("")]
    [InlineData(null)]
    public void False_fuera_de_un_entorno_local_no_se_acepta(string? entorno) =>
        Assert.Throws<InvalidOperationException>(() => GuardiaMfa.Validar(false, entorno));

    [Theory]
    [InlineData("Development")]
    [InlineData("Local")]
    public void False_en_entorno_local_se_acepta(string entorno) =>
        GuardiaMfa.Validar(false, entorno);

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public void True_siempre_se_acepta(string entorno) =>
        GuardiaMfa.Validar(true, entorno);
}
