using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TransparenciaPuertoAdela.Persistence.Migrations
{
    /// <summary>
    /// Migracion de datos (no cambia el esquema ni el modelo): crea los grupos de modulos (submenus) si su slug no existe y
    /// les asigna como hijos los modulos publicos actuales que aun no tienen padre. Solo toca modulos existentes con
    /// parent_id nulo (no pisa lo que el administrador ya haya reorganizado) y no falla en una base vacia.
    /// "nominas" lo crea el sembrador al arrancar, despues de las migraciones: alli se ubica bajo "rendicion-y-control".
    /// </summary>
    [DbContext(typeof(PortalDbContext))]
    [Migration("20261218120000_GruposDeModulos")]
    public partial class GruposDeModulos : Migration
    {
        private const string Actor = "00000000-0000-0000-0000-000000000000";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                INSERT INTO modulos (id, parent_id, slug, nombre, descripcion, orden, visible, activo, token_concurrencia, creado_en_utc, creado_por)
                SELECT gen_random_uuid(), NULL, v.slug, v.nombre, NULL, v.orden, true, true, 1, now(), '{Actor}'
                FROM (VALUES
                    ('rendicion-y-control', 'Rendición y control', 1),
                    ('leyes-de-transparencia', 'Leyes de transparencia', 2),
                    ('normativa-y-documentos', 'Normativa y documentos', 5)
                ) AS v(slug, nombre, orden)
                WHERE NOT EXISTS (SELECT 1 FROM modulos m WHERE m.slug = v.slug);
                """);

            migrationBuilder.Sql("""
                UPDATE modulos m
                SET parent_id = g.id, token_concurrencia = m.token_concurrencia + 1
                FROM (VALUES
                    ('ley-5189-2014', 'leyes-de-transparencia'),
                    ('ley-5282-2014', 'leyes-de-transparencia'),
                    ('fonacide', 'rendicion-y-control'),
                    ('rendicion-de-cuentas-cgr', 'rendicion-y-control'),
                    ('control-interno-mecip-uta', 'rendicion-y-control'),
                    ('nominas', 'rendicion-y-control'),
                    ('viajes-oficiales-y-viaticos', 'rendicion-y-control'),
                    ('contrataciones-y-resoluciones', 'normativa-y-documentos'),
                    ('ordenanzas-y-presupuesto', 'normativa-y-documentos'),
                    ('documentos-institucionales', 'normativa-y-documentos')
                ) AS a(hijo, grupo)
                JOIN modulos g ON g.slug = a.grupo
                WHERE m.slug = a.hijo
                  AND m.parent_id IS NULL
                  AND m.id <> g.id
                  AND g.parent_id IS DISTINCT FROM m.id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Desagrupa solo a los hijos de estos tres grupos y borra un grupo unicamente si lo creo esta migracion (actor de
            // sistema), quedo sin hijos y no tiene publicaciones asociadas: no se pierde nada del administrador.
            migrationBuilder.Sql("""
                UPDATE modulos m
                SET parent_id = NULL, token_concurrencia = m.token_concurrencia + 1
                FROM modulos g
                WHERE m.parent_id = g.id
                  AND g.slug IN ('rendicion-y-control', 'leyes-de-transparencia', 'normativa-y-documentos');
                """);

            migrationBuilder.Sql("""
                DELETE FROM modulos g
                WHERE g.slug IN ('rendicion-y-control', 'leyes-de-transparencia', 'normativa-y-documentos')
                  AND g.creado_por = '00000000-0000-0000-0000-000000000000'
                  AND NOT EXISTS (SELECT 1 FROM modulos h WHERE h.parent_id = g.id)
                  AND NOT EXISTS (SELECT 1 FROM publicaciones_modulos pm WHERE pm.modulo_id = g.id);
                """);
        }
    }
}
