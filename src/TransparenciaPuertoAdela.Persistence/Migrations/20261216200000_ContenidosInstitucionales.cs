using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TransparenciaPuertoAdela.Persistence.Migrations
{
    /// <summary>Crea la tabla contenidos_institucionales (textos institucionales editables). No altera tablas ni datos existentes.</summary>
    [DbContext(typeof(PortalDbContext))]
    [Migration("20261216200000_ContenidosInstitucionales")]
    public partial class ContenidosInstitucionales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "contenidos_institucionales",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clave = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    grupo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    categoria = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    texto = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    enlace = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    pendiente_confirmacion = table.Column<bool>(type: "boolean", nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    visible = table.Column<bool>(type: "boolean", nullable: false),
                    token_concurrencia = table.Column<int>(type: "integer", nullable: false),
                    creado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<Guid>(type: "uuid", nullable: false),
                    editado_en_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    editado_por = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contenidos_institucionales", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_contenidos_institucionales_clave",
                table: "contenidos_institucionales",
                column: "clave",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contenidos_institucionales_grupo_visible_orden",
                table: "contenidos_institucionales",
                columns: new[] { "grupo", "visible", "orden" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "contenidos_institucionales");
        }
    }
}
