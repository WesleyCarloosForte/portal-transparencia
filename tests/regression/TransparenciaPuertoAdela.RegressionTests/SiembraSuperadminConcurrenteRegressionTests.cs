using TransparenciaPuertoAdela.IntegrationTests;

namespace TransparenciaPuertoAdela.RegressionTests;

/// <summary>
/// Regresion: la siembra del superadmin quedaba FUERA del pg_advisory_lock de las migraciones. Con varias instancias
/// arrancando a la vez, todas pasaban la comprobacion "no existe" y una chocaba con 23505 en "user_name_index"
/// (a veces, segun la carrera). La siembra ahora corre bajo el mismo lock y la segunda instancia ve el usuario creado.
/// </summary>
public class SiembraSuperadminConcurrenteRegressionTests
{
    private const int Instancias = 6;
    private const int Repeticiones = 10;

    [Fact]
    public async Task Varias_instancias_arrancando_a_la_vez_siembran_un_solo_superadmin_sin_error_23505()
    {
        for (var i = 0; i < Repeticiones; i++)
        {
            BaseDatosPrueba.Crear(out var nombre);
            var fabricas = new List<PortalFactory>();
            try
            {
                for (var n = 0; n < Instancias; n++)
                {
                    fabricas.Add(PortalFactory.Con(nombre, 1000));
                }

                // Sin try/catch: cualquier excepcion (incluida PostgresException 23505) hace fallar la prueba.
                await Task.WhenAll(fabricas.Select(f => Task.Run(() => f.CreateClient())));

                var usuarios = await BaseDatosPrueba.EscalarAsync(fabricas[0].CadenaConexion, "SELECT count(*) FROM usuarios");
                Assert.Equal(1L, usuarios);
                var roles = await BaseDatosPrueba.EscalarAsync(fabricas[0].CadenaConexion, "SELECT count(*) FROM roles");
                Assert.Equal(5L, roles);
                var auditoria = await BaseDatosPrueba.EscalarAsync(fabricas[0].CadenaConexion,
                    "SELECT count(*) FROM auditoria_eventos WHERE accion = 'seed.superadmin_creado'");
                Assert.Equal(1L, auditoria);
            }
            finally
            {
                foreach (var f in fabricas)
                {
                    f.Dispose();
                }

                BaseDatosPrueba.Eliminar(nombre);
            }
        }
    }
}
