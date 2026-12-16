using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TransparenciaPuertoAdela.Persistence.Migrations
{
    /// <summary>Amplia la lista cerrada de tipos validados de archivos con pptx, mp4 y svg (solo la restriccion CHECK).</summary>
    [DbContext(typeof(PortalDbContext))]
    [Migration("20261216180000_ArchivosPptxMp4Svg")]
    public partial class ArchivosPptxMp4Svg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(name: "ck_archivos_tipo_validado", table: "archivos");
            migrationBuilder.AddCheckConstraint(
                name: "ck_archivos_tipo_validado",
                table: "archivos",
                sql: "tipo_validado IN ('pdf','csv','xls','xlsx','png','jpeg','pptx','mp4','svg')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Falla a proposito si ya existen archivos pptx/mp4/svg: no se borra historia para revertir.
            migrationBuilder.DropCheckConstraint(name: "ck_archivos_tipo_validado", table: "archivos");
            migrationBuilder.AddCheckConstraint(
                name: "ck_archivos_tipo_validado",
                table: "archivos",
                sql: "tipo_validado IN ('pdf','csv','xls','xlsx','png','jpeg')");
        }
    }
}
