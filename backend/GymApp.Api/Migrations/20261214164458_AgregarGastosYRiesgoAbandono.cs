using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GymApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarGastosYRiesgoAbandono : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaBaja",
                table: "Socios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "RiesgoAltoDesde",
                table: "Socios",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CategoriasGasto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriasGasto", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Gastos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    CategoriaId = table.Column<int>(type: "integer", nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Importe = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MedioPago = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Proveedor = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    EsFijo = table.Column<bool>(type: "boolean", nullable: false),
                    Comprobante = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ComprobanteContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MotivoAnulacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    RegistradoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gastos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gastos_AspNetUsers_RegistradoPorId",
                        column: x => x.RegistradoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Gastos_CategoriasGasto_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "CategoriasGasto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CategoriasGasto",
                columns: new[] { "Id", "Activa", "Nombre" },
                values: new object[,]
                {
                    { 1, true, "Alquiler" },
                    { 2, true, "Sueldos" },
                    { 3, true, "Servicios" },
                    { 4, true, "Mantenimiento" },
                    { 5, true, "Equipamiento" },
                    { 6, true, "Limpieza" },
                    { 7, true, "Impuestos" },
                    { 8, true, "Marketing" },
                    { 9, true, "Otros" }
                });

            // Las categorías iniciales tienen ids fijos: la secuencia tiene que seguir desde ahí.
            migrationBuilder.Sql("""SELECT setval(pg_get_serial_sequence('"CategoriasGasto"', 'Id'), (SELECT MAX("Id") FROM "CategoriasGasto"));""");

            // Los socios que ya estaban inactivos: la fecha de baja sale del último cambio de estado del historial.
            migrationBuilder.Sql("""
                UPDATE "Socios" s SET "FechaBaja" = COALESCE(
                    (SELECT MAX(h."Fecha") FROM "Historial" h
                     WHERE h."SocioId" = s."Id" AND h."Accion" = 'CambioEstado' AND h."Detalle" LIKE '%→ Inactivo%'),
                    s."FechaInscripcion")
                WHERE s."Estado" = 'Inactivo';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasGasto_Nombre",
                table: "CategoriasGasto",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Gastos_CategoriaId",
                table: "Gastos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Gastos_Fecha",
                table: "Gastos",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Gastos_RegistradoPorId",
                table: "Gastos",
                column: "RegistradoPorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Gastos");

            migrationBuilder.DropTable(
                name: "CategoriasGasto");

            migrationBuilder.DropColumn(
                name: "FechaBaja",
                table: "Socios");

            migrationBuilder.DropColumn(
                name: "RiesgoAltoDesde",
                table: "Socios");
        }
    }
}
