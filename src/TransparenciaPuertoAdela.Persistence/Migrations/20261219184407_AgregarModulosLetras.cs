using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TransparenciaPuertoAdela.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AgregarModulosLetras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "modulos_letras",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    modulo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    letra = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    titulo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_modulos_letras", x => x.id);
                    table.ForeignKey(
                        name: "fk_modulos_letras_modulos_modulo_id",
                        column: x => x.modulo_id,
                        principalTable: "modulos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "publicaciones_letras",
                columns: table => new
                {
                    publicacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modulo_letra_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_publicaciones_letras", x => new { x.publicacion_id, x.modulo_letra_id });
                    table.ForeignKey(
                        name: "fk_publicaciones_letras_modulos_letras_modulo_letra_id",
                        column: x => x.modulo_letra_id,
                        principalTable: "modulos_letras",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_publicaciones_letras_publicaciones_publicacion_id",
                        column: x => x.publicacion_id,
                        principalTable: "publicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_modulos_letras_modulo_id_letra",
                table: "modulos_letras",
                columns: new[] { "modulo_id", "letra" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_publicaciones_letras_modulo_letra_id",
                table: "publicaciones_letras",
                column: "modulo_letra_id");

            migrationBuilder.Sql("""
                INSERT INTO modulos_letras (id, modulo_id, letra, titulo, orden)
                SELECT gen_random_uuid(), m.id, v.letra, v.titulo, v.orden
                FROM modulos m
                CROSS JOIN (VALUES
                    ('A', 'Estructura orgánica.', 1),
                    ('B', 'Facultades, deberes, funciones y atribuciones de cada dependencia.', 2),
                    ('C', 'Nómina completa de funcionarios: permanentes, contratados y de elección popular.', 3),
                    ('D', 'Presupuesto: ingresos, gastos asignados y anexo de personal para cada ejercicio fiscal, con ejecución mensual.', 4),
                    ('E', 'Informes de viajes oficiales.', 5),
                    ('F', 'Inventario de bienes muebles, inmuebles y vehículos.', 6),
                    ('G', 'Listado de funcionarios comisionados a otras instituciones.', 7),
                    ('H', 'Listado de funcionarios comisionados desde otras instituciones.', 8),
                    ('I', 'Otra información relevante para dar a conocer el cumplimiento de la misión institucional.', 9)
                ) AS v(letra, titulo, orden)
                WHERE m.slug = 'ley-5189-2014'
                ON CONFLICT (modulo_id, letra) DO NOTHING;
            """);

            migrationBuilder.Sql("""
                INSERT INTO modulos_letras (id, modulo_id, letra, titulo, orden)
                SELECT gen_random_uuid(), m.id, v.letra, v.titulo, v.orden
                FROM modulos m
                CROSS JOIN (VALUES
                    ('A', 'Estructura orgánica.', 1),
                    ('B', 'Facultades, deberes y funciones.', 2),
                    ('C', 'Marco normativo.', 3),
                    ('D', 'Descripción de servicios y procedimientos.', 4),
                    ('E', 'Nómina de funcionarios y remuneraciones.', 5),
                    ('F', 'Presupuesto y ejecución presupuestaria.', 6),
                    ('G', 'Programas y proyectos en ejecución.', 7),
                    ('H', 'Informes de auditoría.', 8),
                    ('I', 'Informes de viajes oficiales.', 9),
                    ('J', 'Convenios y contratos celebrados.', 10),
                    ('K', 'Cartas oficiales y respuestas a solicitudes de información pública.', 11),
                    ('L', 'Registro de audiencias públicas.', 12),
                    ('M', 'Actas de sesiones.', 13),
                    ('N', 'Informe anual de gestión.', 14),
                    ('O', 'Declaraciones juradas de bienes y rentas (enlace/remisión).', 15),
                    ('P', 'Dirección, teléfonos y horarios de atención.', 16),
                    ('Q', 'Mecanismos de participación ciudadana.', 17)
                ) AS v(letra, titulo, orden)
                WHERE m.slug = 'ley-5282-2014'
                ON CONFLICT (modulo_id, letra) DO NOTHING;
            """);

            migrationBuilder.Sql("""
                INSERT INTO publicaciones_letras (publicacion_id, modulo_letra_id)
                SELECT v.publicacion_id, ml.id
                FROM (VALUES
                    ('0e74441d-97df-46f6-b18a-c9073b61eec0'::uuid, 'ley-5189-2014', 'C'),
                    ('130a148c-dfa4-4385-a1bb-39413f43926b'::uuid, 'ley-5189-2014', 'C'),
                    ('23eac389-9412-45f5-8ac5-fe16aa395446'::uuid, 'ley-5189-2014', 'C'),
                    ('27ce6ec3-e72b-4fcd-8642-a4b6246ab5ae'::uuid, 'ley-5189-2014', 'C'),
                    ('3eb335c2-e216-4cd7-9719-064451ad4aa8'::uuid, 'ley-5189-2014', 'C'),
                    ('46aa0b9c-fc0f-4338-a09a-f580cc9a2844'::uuid, 'ley-5189-2014', 'C'),
                    ('59713a99-014c-46a2-8f41-571563bad350'::uuid, 'ley-5189-2014', 'C'),
                    ('5d579a31-2c27-411a-ad38-e7cff2b98b73'::uuid, 'ley-5189-2014', 'C'),
                    ('668cd961-c45d-4325-b112-3a55a492d2b0'::uuid, 'ley-5189-2014', 'C'),
                    ('680b608a-c77b-4a50-9ea0-973f8819f62c'::uuid, 'ley-5189-2014', 'C'),
                    ('72699cfb-0ce7-4dea-bcca-26d11124b851'::uuid, 'ley-5189-2014', 'C'),
                    ('889249f3-7bdb-408c-8cab-d1296a2da664'::uuid, 'ley-5189-2014', 'C'),
                    ('8baf858a-1128-4cfb-abbe-20fd1bd3c5dd'::uuid, 'ley-5189-2014', 'C'),
                    ('97a17742-6264-4aff-ad7e-a0b53e230858'::uuid, 'ley-5189-2014', 'C'),
                    ('c3e99019-f9af-4a52-b405-2a13f78dd54b'::uuid, 'ley-5189-2014', 'C'),
                    ('d0fb72a0-2b5e-4640-9381-6cbf89720b61'::uuid, 'ley-5189-2014', 'C'),
                    ('d485fbcf-620d-4d73-bf80-ffb159640215'::uuid, 'ley-5189-2014', 'C'),
                    ('e66c03c0-b8c0-476e-928d-e33dd9398168'::uuid, 'ley-5189-2014', 'C'),
                    ('f45d7221-87ea-46c5-8bdd-28ff31331d3f'::uuid, 'ley-5189-2014', 'C'),
                    ('14bca296-d279-485c-828e-838d56ccb22f'::uuid, 'ley-5189-2014', 'D'),
                    ('18c542ab-cef3-43b6-bcc1-835554df50c8'::uuid, 'ley-5189-2014', 'D'),
                    ('2eb85628-cb3a-4c57-a2da-b786bec094d2'::uuid, 'ley-5189-2014', 'D'),
                    ('3b516e89-d0f5-40bf-992e-ab083d4a25dd'::uuid, 'ley-5189-2014', 'D'),
                    ('8ba8166e-dfec-4ebf-b26c-bba7c21f7e8c'::uuid, 'ley-5189-2014', 'D'),
                    ('98e2835f-269c-40eb-a0a8-f78558711f09'::uuid, 'ley-5189-2014', 'D'),
                    ('9ba3edfe-152e-4618-b31a-bba61f6576e0'::uuid, 'ley-5189-2014', 'D'),
                    ('b9c59857-c6a7-4df9-b280-14e38bfb4e9e'::uuid, 'ley-5189-2014', 'D'),
                    ('860ce107-2efa-4b57-ad6c-da2aa422744b'::uuid, 'ley-5189-2014', 'E'),
                    ('c9325214-a697-400c-8cde-fc1593002166'::uuid, 'ley-5189-2014', 'E'),
                    ('dfe8affc-6c74-49b2-97e2-c5f268729c5a'::uuid, 'ley-5189-2014', 'E'),
                    ('094658ba-dfec-49e0-964d-c10aa8a633a6'::uuid, 'ley-5189-2014', 'G'),
                    ('28badee6-804a-4891-81e6-847665d6484c'::uuid, 'ley-5189-2014', 'G'),
                    ('5f44b160-7126-49eb-a5cc-cde8d851db77'::uuid, 'ley-5189-2014', 'G'),
                    ('094658ba-dfec-49e0-964d-c10aa8a633a6'::uuid, 'ley-5189-2014', 'H'),
                    ('5f44b160-7126-49eb-a5cc-cde8d851db77'::uuid, 'ley-5189-2014', 'H'),
                    ('0130cac6-86c2-4c73-ab57-a6e07b621039'::uuid, 'ley-5189-2014', 'I'),
                    ('059c4f56-9905-490e-817b-99862ebaca3f'::uuid, 'ley-5189-2014', 'I'),
                    ('918cf859-463b-4b5d-a0d0-b3ca84762caf'::uuid, 'ley-5189-2014', 'I'),
                    ('0391aaea-bc37-4d25-9dce-3ef5a1b3c477'::uuid, 'ley-5282-2014', 'C'),
                    ('07f9fb5c-86fb-4b8c-b4e5-7010a146346b'::uuid, 'ley-5282-2014', 'C'),
                    ('21689057-c6c9-4aff-a8c3-6ddc5c463a99'::uuid, 'ley-5282-2014', 'C'),
                    ('23807b56-9179-4478-b234-7505f6ff81a3'::uuid, 'ley-5282-2014', 'C'),
                    ('2a5df168-c067-4ca3-9167-0d07f2d2e278'::uuid, 'ley-5282-2014', 'C'),
                    ('34a8efd0-eccc-4c56-a4f5-efac2477bb77'::uuid, 'ley-5282-2014', 'C'),
                    ('471aef21-df12-489e-8ddf-66c59e1af76f'::uuid, 'ley-5282-2014', 'C'),
                    ('4df1fa5c-f335-4ecf-8300-a03dbc516796'::uuid, 'ley-5282-2014', 'C'),
                    ('51f2e7a9-a9b3-4abe-a258-9c53f3283180'::uuid, 'ley-5282-2014', 'C'),
                    ('64599a40-f826-40fc-b4ac-45b969a5f6ed'::uuid, 'ley-5282-2014', 'C'),
                    ('69c772d0-2bec-498e-9ffe-1d0d3fa65a78'::uuid, 'ley-5282-2014', 'C'),
                    ('71b51f46-08d6-400a-a932-9c4e97e121bd'::uuid, 'ley-5282-2014', 'C'),
                    ('7c8d3564-2b68-4af4-82b0-0fb8066e3803'::uuid, 'ley-5282-2014', 'C'),
                    ('88dcc903-dd04-457b-b69c-b36ecd93a823'::uuid, 'ley-5282-2014', 'C'),
                    ('8c8a94b7-55c6-4734-beba-9886479bac67'::uuid, 'ley-5282-2014', 'C'),
                    ('9ff3a74a-9ffc-4224-a0ef-65c16c6383f8'::uuid, 'ley-5282-2014', 'C'),
                    ('a6ed78ba-b740-4f0c-8875-5f55b4d4087c'::uuid, 'ley-5282-2014', 'C'),
                    ('af9a998f-d4ed-4743-b3f7-520d327eb853'::uuid, 'ley-5282-2014', 'C'),
                    ('bc6255f9-826d-47d2-9673-d3c49be3bbc7'::uuid, 'ley-5282-2014', 'C'),
                    ('bff2680e-723c-48a7-8928-e8a94fc6e073'::uuid, 'ley-5282-2014', 'C'),
                    ('c2be6592-9371-4f9b-8228-d676d363822e'::uuid, 'ley-5282-2014', 'C'),
                    ('ce4305e3-3d03-48a6-8930-1229e57cfde8'::uuid, 'ley-5282-2014', 'C'),
                    ('d2d15c3c-ac41-4092-b05d-4c8a1bfd4d87'::uuid, 'ley-5282-2014', 'C'),
                    ('e135e22e-2189-4516-af54-c162d3be2c2c'::uuid, 'ley-5282-2014', 'C'),
                    ('e28fb6b2-103c-4ec0-beec-da0a02e87669'::uuid, 'ley-5282-2014', 'C'),
                    ('e5532757-379b-414e-988c-51ff19c8e1cb'::uuid, 'ley-5282-2014', 'C'),
                    ('f2076c34-c436-4fa0-ade3-cfd83141e3b4'::uuid, 'ley-5282-2014', 'C'),
                    ('f2fe6879-72b3-499a-bc8e-70614cd9ff0a'::uuid, 'ley-5282-2014', 'C'),
                    ('f9601157-ce99-469e-9e5c-d9456230807a'::uuid, 'ley-5282-2014', 'C'),
                    ('0e74441d-97df-46f6-b18a-c9073b61eec0'::uuid, 'ley-5282-2014', 'E'),
                    ('130a148c-dfa4-4385-a1bb-39413f43926b'::uuid, 'ley-5282-2014', 'E'),
                    ('23eac389-9412-45f5-8ac5-fe16aa395446'::uuid, 'ley-5282-2014', 'E'),
                    ('27ce6ec3-e72b-4fcd-8642-a4b6246ab5ae'::uuid, 'ley-5282-2014', 'E'),
                    ('3eb335c2-e216-4cd7-9719-064451ad4aa8'::uuid, 'ley-5282-2014', 'E'),
                    ('46aa0b9c-fc0f-4338-a09a-f580cc9a2844'::uuid, 'ley-5282-2014', 'E'),
                    ('59713a99-014c-46a2-8f41-571563bad350'::uuid, 'ley-5282-2014', 'E'),
                    ('5d579a31-2c27-411a-ad38-e7cff2b98b73'::uuid, 'ley-5282-2014', 'E'),
                    ('668cd961-c45d-4325-b112-3a55a492d2b0'::uuid, 'ley-5282-2014', 'E'),
                    ('680b608a-c77b-4a50-9ea0-973f8819f62c'::uuid, 'ley-5282-2014', 'E'),
                    ('72699cfb-0ce7-4dea-bcca-26d11124b851'::uuid, 'ley-5282-2014', 'E'),
                    ('889249f3-7bdb-408c-8cab-d1296a2da664'::uuid, 'ley-5282-2014', 'E'),
                    ('8baf858a-1128-4cfb-abbe-20fd1bd3c5dd'::uuid, 'ley-5282-2014', 'E'),
                    ('97a17742-6264-4aff-ad7e-a0b53e230858'::uuid, 'ley-5282-2014', 'E'),
                    ('c3e99019-f9af-4a52-b405-2a13f78dd54b'::uuid, 'ley-5282-2014', 'E'),
                    ('d0fb72a0-2b5e-4640-9381-6cbf89720b61'::uuid, 'ley-5282-2014', 'E'),
                    ('d485fbcf-620d-4d73-bf80-ffb159640215'::uuid, 'ley-5282-2014', 'E'),
                    ('e66c03c0-b8c0-476e-928d-e33dd9398168'::uuid, 'ley-5282-2014', 'E'),
                    ('f45d7221-87ea-46c5-8bdd-28ff31331d3f'::uuid, 'ley-5282-2014', 'E'),
                    ('860ce107-2efa-4b57-ad6c-da2aa422744b'::uuid, 'ley-5282-2014', 'I'),
                    ('c9325214-a697-400c-8cde-fc1593002166'::uuid, 'ley-5282-2014', 'I'),
                    ('dfe8affc-6c74-49b2-97e2-c5f268729c5a'::uuid, 'ley-5282-2014', 'I'),
                    ('2a5df168-c067-4ca3-9167-0d07f2d2e278'::uuid, 'ley-5282-2014', 'J'),
                    ('3e07d9d5-8078-4028-85a3-8bc652cdf70d'::uuid, 'ley-5282-2014', 'J'),
                    ('471aef21-df12-489e-8ddf-66c59e1af76f'::uuid, 'ley-5282-2014', 'J'),
                    ('4df1fa5c-f335-4ecf-8300-a03dbc516796'::uuid, 'ley-5282-2014', 'J'),
                    ('51f2e7a9-a9b3-4abe-a258-9c53f3283180'::uuid, 'ley-5282-2014', 'J'),
                    ('64599a40-f826-40fc-b4ac-45b969a5f6ed'::uuid, 'ley-5282-2014', 'J'),
                    ('7c8d3564-2b68-4af4-82b0-0fb8066e3803'::uuid, 'ley-5282-2014', 'J'),
                    ('bc0ed64f-548e-47ed-b61f-69eb1ecfe239'::uuid, 'ley-5282-2014', 'J'),
                    ('bc6255f9-826d-47d2-9673-d3c49be3bbc7'::uuid, 'ley-5282-2014', 'J'),
                    ('bff2680e-723c-48a7-8928-e8a94fc6e073'::uuid, 'ley-5282-2014', 'J'),
                    ('df32c1f7-d68e-4814-a885-d0603b897de1'::uuid, 'ley-5282-2014', 'J'),
                    ('e5532757-379b-414e-988c-51ff19c8e1cb'::uuid, 'ley-5282-2014', 'J'),
                    ('f2fe6879-72b3-499a-bc8e-70614cd9ff0a'::uuid, 'ley-5282-2014', 'J'),
                    ('88dcc903-dd04-457b-b69c-b36ecd93a823'::uuid, 'ley-5282-2014', 'Q')
                ) AS v(publicacion_id, modulo_slug, letra)
                JOIN modulos m ON m.slug = v.modulo_slug
                JOIN modulos_letras ml ON ml.modulo_id = m.id AND ml.letra = v.letra
                WHERE EXISTS (SELECT 1 FROM publicaciones p WHERE p.id = v.publicacion_id)
                ON CONFLICT DO NOTHING;
            """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "publicaciones_letras");

            migrationBuilder.DropTable(
                name: "modulos_letras");
        }
    }
}
