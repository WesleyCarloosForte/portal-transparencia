using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TransparenciaPuertoAdela.Persistence.Configuraciones;

#nullable disable

namespace TransparenciaPuertoAdela.Persistence.Migrations
{
    /// <summary>
    /// Agrega a publicaciones_revisiones dos columnas generadas (STORED) desde el snapshot: tipo_periodo y fecha_documento_num
    /// (aaaammdd). Permiten ordenar el listado publico por periodo y fecha del documento en SQL, sin tocar filas ni el historial.
    /// </summary>
    [DbContext(typeof(PortalDbContext))]
    [Migration("20261216190000_PublicacionesOrdenPeriodo")]
    public partial class PublicacionesOrdenPeriodo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tipo_periodo",
                table: "publicaciones_revisiones",
                type: "text",
                nullable: true,
                computedColumnSql: PublicacionRevisionConfiguracion.SqlTipoPeriodo,
                stored: true);

            migrationBuilder.AddColumn<int>(
                name: "fecha_documento_num",
                table: "publicaciones_revisiones",
                type: "integer",
                nullable: true,
                computedColumnSql: PublicacionRevisionConfiguracion.SqlFechaDocumentoNum,
                stored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "fecha_documento_num", table: "publicaciones_revisiones");
            migrationBuilder.DropColumn(name: "tipo_periodo", table: "publicaciones_revisiones");
        }
    }
}
