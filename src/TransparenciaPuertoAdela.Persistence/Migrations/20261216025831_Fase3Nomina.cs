using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TransparenciaPuertoAdela.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Fase3Nomina : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "archivos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sha256 = table.Column<string>(type: "char(64)", nullable: false),
                    storage_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    nombre_original = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    mime_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tipo_validado = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    tamano_bytes = table.Column<long>(type: "bigint", nullable: false),
                    codificacion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    scan_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    creado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_archivos", x => x.id);
                    table.CheckConstraint("ck_archivos_codificacion", "codificacion IS NULL OR codificacion IN ('utf-8','utf-8-bom','windows-1252')");
                    table.CheckConstraint("ck_archivos_scan_status", "scan_status IN ('no_escaneado','limpio','infectado')");
                    table.CheckConstraint("ck_archivos_tamano", "tamano_bytes >= 0");
                    table.CheckConstraint("ck_archivos_tipo_validado", "tipo_validado IN ('pdf','csv','xls','xlsx','png','jpeg')");
                });

            migrationBuilder.CreateTable(
                name: "modulos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    visible = table.Column<bool>(type: "boolean", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    token_concurrencia = table.Column<int>(type: "integer", nullable: false),
                    creado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<Guid>(type: "uuid", nullable: false),
                    baja_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    baja_por = table.Column<Guid>(type: "uuid", nullable: true),
                    baja_motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_modulos", x => x.id);
                    table.CheckConstraint("ck_modulos_no_es_su_propio_padre", "parent_id IS NULL OR parent_id <> id");
                    table.ForeignKey(
                        name: "fk_modulos_modulos_parent_id",
                        column: x => x.parent_id,
                        principalTable: "modulos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "publicaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    titulo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    resumen = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    referencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    procedencia = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    tipo_documento = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    dependencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fecha_documento = table.Column<DateOnly>(type: "date", nullable: true),
                    tipo_periodo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    anio_periodo = table.Column<int>(type: "integer", nullable: true),
                    numero_periodo = table.Column<int>(type: "integer", nullable: true),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    version_actual = table.Column<int>(type: "integer", nullable: false),
                    version_publicada = table.Column<int>(type: "integer", nullable: true),
                    publicado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    publicado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    creado_por = table.Column<Guid>(type: "uuid", nullable: false),
                    editado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    enviado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    aprobado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    creado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actualizado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    token_concurrencia = table.Column<int>(type: "integer", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    archivado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    archivado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    archivado_motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_publicaciones", x => x.id);
                    table.CheckConstraint("ck_publicaciones_estado", "estado IN ('draft','in_review','approved','rejected','published','archived')");
                    table.CheckConstraint("ck_publicaciones_numero_periodo", "numero_periodo IS NULL OR tipo_periodo IS NULL OR tipo_periodo IN ('anual','eventual') OR (tipo_periodo = 'mensual' AND numero_periodo BETWEEN 1 AND 12) OR (tipo_periodo = 'trimestral' AND numero_periodo BETWEEN 1 AND 4) OR (tipo_periodo = 'cuatrimestral' AND numero_periodo BETWEEN 1 AND 3) OR (tipo_periodo = 'semestral' AND numero_periodo BETWEEN 1 AND 2)");
                    table.CheckConstraint("ck_publicaciones_published_tiene_version", "estado <> 'published' OR version_publicada = version_actual");
                    table.CheckConstraint("ck_publicaciones_tipo_periodo", "tipo_periodo IS NULL OR tipo_periodo IN ('mensual','trimestral','cuatrimestral','semestral','anual','eventual')");
                    table.CheckConstraint("ck_publicaciones_versiones", "version_actual >= 1 AND (version_publicada IS NULL OR (version_publicada >= 1 AND version_publicada <= version_actual))");
                });

            migrationBuilder.CreateTable(
                name: "publicaciones_archivos",
                columns: table => new
                {
                    publicacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    archivo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    etiqueta = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    nombre_en_publicacion = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_publicaciones_archivos", x => new { x.publicacion_id, x.archivo_id });
                    table.ForeignKey(
                        name: "fk_publicaciones_archivos_archivos_archivo_id",
                        column: x => x.archivo_id,
                        principalTable: "archivos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_publicaciones_archivos_publicaciones_publicacion_id",
                        column: x => x.publicacion_id,
                        principalTable: "publicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "publicaciones_modulos",
                columns: table => new
                {
                    publicacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modulo_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_publicaciones_modulos", x => new { x.publicacion_id, x.modulo_id });
                    table.ForeignKey(
                        name: "fk_publicaciones_modulos_modulos_modulo_id",
                        column: x => x.modulo_id,
                        principalTable: "modulos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_publicaciones_modulos_publicaciones_publicacion_id",
                        column: x => x.publicacion_id,
                        principalTable: "publicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "publicaciones_revisiones",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    publicacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    evento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    estado_anterior = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    estado_nuevo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    instante_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    snapshot = table.Column<string>(type: "jsonb", nullable: false),
                    tipo_documento = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    dependencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    anio_periodo = table.Column<int>(type: "integer", nullable: true),
                    numero_periodo = table.Column<int>(type: "integer", nullable: true),
                    modulos_slugs = table.Column<string[]>(type: "text[]", nullable: false),
                    texto_busqueda = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_publicaciones_revisiones", x => x.id);
                    table.CheckConstraint("ck_publicaciones_revisiones_estado_nuevo", "estado_nuevo IN ('draft','in_review','approved','rejected','published','archived')");
                    table.CheckConstraint("ck_publicaciones_revisiones_evento", "evento IN ('creada','editada','nueva_version','enviada','aprobada','rechazada','publicada','reemplazada','archivada')");
                    table.ForeignKey(
                        name: "fk_publicaciones_revisiones_publicaciones_publicacion_id",
                        column: x => x.publicacion_id,
                        principalTable: "publicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_archivos_creado_por",
                table: "archivos",
                column: "creado_por");

            migrationBuilder.CreateIndex(
                name: "ix_archivos_sha256",
                table: "archivos",
                column: "sha256");

            migrationBuilder.CreateIndex(
                name: "ix_archivos_storage_key",
                table: "archivos",
                column: "storage_key");

            migrationBuilder.CreateIndex(
                name: "ix_modulos_activo_visible",
                table: "modulos",
                columns: new[] { "activo", "visible" });

            migrationBuilder.CreateIndex(
                name: "ix_modulos_parent_id",
                table: "modulos",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_modulos_slug",
                table: "modulos",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_activo_version_publicada",
                table: "publicaciones",
                columns: new[] { "activo", "version_publicada" });

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_anio_periodo",
                table: "publicaciones",
                column: "anio_periodo");

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_creado_por",
                table: "publicaciones",
                column: "creado_por");

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_estado",
                table: "publicaciones",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_slug_id",
                table: "publicaciones",
                column: "slug_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_archivos_archivo_id",
                table: "publicaciones_archivos",
                column: "archivo_id");

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_modulos_modulo_id",
                table: "publicaciones_modulos",
                column: "modulo_id");

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_revisiones_modulos_slugs",
                table: "publicaciones_revisiones",
                column: "modulos_slugs")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_revisiones_publicacion_id_evento_version",
                table: "publicaciones_revisiones",
                columns: new[] { "publicacion_id", "evento", "version" });

            migrationBuilder.CreateIndex(
                name: "ux_publicaciones_revisiones_publicada",
                table: "publicaciones_revisiones",
                columns: new[] { "publicacion_id", "version" },
                unique: true,
                filter: "evento = 'publicada'");

            // Busqueda sin acentos (L25): unaccent + pg_trgm (ambas extensiones de confianza, licencia PostgreSQL).
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS unaccent;");
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
            migrationBuilder.Sql(@"
CREATE FUNCTION normalizar_busqueda(texto text) RETURNS text AS $$
    SELECT lower(unaccent('unaccent', texto))
$$ LANGUAGE sql IMMUTABLE PARALLEL SAFE STRICT;");

            // texto_busqueda (titulo + resumen del snapshot) lo calcula la BD al insertar; la fila nunca se modifica.
            migrationBuilder.Sql(@"
CREATE FUNCTION publicaciones_revisiones_texto_busqueda() RETURNS trigger AS $$
BEGIN
    NEW.texto_busqueda := normalizar_busqueda(
        coalesce(NEW.snapshot->>'titulo', '') || ' ' || coalesce(NEW.snapshot->>'resumen', ''));
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;");
            migrationBuilder.Sql(@"
CREATE TRIGGER trg_publicaciones_revisiones_texto_busqueda
    BEFORE INSERT ON publicaciones_revisiones
    FOR EACH ROW EXECUTE FUNCTION publicaciones_revisiones_texto_busqueda();");
            migrationBuilder.Sql(@"
CREATE INDEX ix_publicaciones_revisiones_texto_busqueda_trgm
    ON publicaciones_revisiones USING gin (texto_busqueda gin_trgm_ops);");

            // Historial append-only a nivel de BD (L05): ni UPDATE, ni DELETE, ni TRUNCATE.
            migrationBuilder.Sql(@"
CREATE FUNCTION publicaciones_revisiones_solo_insercion() RETURNS trigger AS $$
BEGIN
    RAISE EXCEPTION 'publicaciones_revisiones es de solo insercion (% no permitido)', TG_OP
        USING ERRCODE = 'insufficient_privilege';
END;
$$ LANGUAGE plpgsql;");
            migrationBuilder.Sql(@"
CREATE TRIGGER trg_publicaciones_revisiones_inmutable
    BEFORE UPDATE OR DELETE ON publicaciones_revisiones
    FOR EACH ROW EXECUTE FUNCTION publicaciones_revisiones_solo_insercion();");
            migrationBuilder.Sql(@"
CREATE TRIGGER trg_publicaciones_revisiones_sin_truncate
    BEFORE TRUNCATE ON publicaciones_revisiones
    FOR EACH STATEMENT EXECUTE FUNCTION publicaciones_revisiones_solo_insercion();");
            migrationBuilder.Sql("REVOKE UPDATE, DELETE, TRUNCATE ON publicaciones_revisiones FROM PUBLIC;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_publicaciones_revisiones_sin_truncate ON publicaciones_revisiones;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_publicaciones_revisiones_inmutable ON publicaciones_revisiones;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_publicaciones_revisiones_texto_busqueda ON publicaciones_revisiones;");

            migrationBuilder.DropTable(
                name: "publicaciones_archivos");

            migrationBuilder.DropTable(
                name: "publicaciones_modulos");

            migrationBuilder.DropTable(
                name: "publicaciones_revisiones");

            migrationBuilder.DropTable(
                name: "archivos");

            migrationBuilder.DropTable(
                name: "modulos");

            migrationBuilder.DropTable(
                name: "publicaciones");

            migrationBuilder.Sql("DROP FUNCTION IF EXISTS publicaciones_revisiones_solo_insercion();");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS publicaciones_revisiones_texto_busqueda();");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS normalizar_busqueda(text);");
        }
    }
}
