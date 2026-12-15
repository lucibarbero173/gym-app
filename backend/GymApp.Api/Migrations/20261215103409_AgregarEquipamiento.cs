using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GymApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEquipamiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Equipos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Categoria = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Marca = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Modelo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    NumeroSerie = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Cantidad = table.Column<int>(type: "integer", nullable: false),
                    FechaCompra = table.Column<DateOnly>(type: "date", nullable: true),
                    PrecioCompra = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    GarantiaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Notas = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Foto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    GastoCompraId = table.Column<int>(type: "integer", nullable: true),
                    FechaBaja = table.Column<DateOnly>(type: "date", nullable: true),
                    MotivoBaja = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    FechaAlta = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Equipos_Gastos_GastoCompraId",
                        column: x => x.GastoCompraId,
                        principalTable: "Gastos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FallasEquipo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EquipoId = table.Column<int>(type: "integer", nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Gravedad = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Foto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FechaReporte = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReportadoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    FechaReparacion = table.Column<DateOnly>(type: "date", nullable: true),
                    Tecnico = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    FechaResolucion = table.Column<DateOnly>(type: "date", nullable: true),
                    Trabajo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Costo = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    GastoId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FallasEquipo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FallasEquipo_AspNetUsers_ReportadoPorId",
                        column: x => x.ReportadoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FallasEquipo_Equipos_EquipoId",
                        column: x => x.EquipoId,
                        principalTable: "Equipos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FallasEquipo_Gastos_GastoId",
                        column: x => x.GastoId,
                        principalTable: "Gastos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TareasMantenimiento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EquipoId = table.Column<int>(type: "integer", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CadaDias = table.Column<int>(type: "integer", nullable: false),
                    ProximaFecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TareasMantenimiento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TareasMantenimiento_Equipos_EquipoId",
                        column: x => x.EquipoId,
                        principalTable: "Equipos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MantenimientosRealizados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EquipoId = table.Column<int>(type: "integer", nullable: false),
                    TareaId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Tecnico = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Notas = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Costo = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    GastoId = table.Column<int>(type: "integer", nullable: true),
                    RegistradoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MantenimientosRealizados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MantenimientosRealizados_AspNetUsers_RegistradoPorId",
                        column: x => x.RegistradoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MantenimientosRealizados_Equipos_EquipoId",
                        column: x => x.EquipoId,
                        principalTable: "Equipos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MantenimientosRealizados_Gastos_GastoId",
                        column: x => x.GastoId,
                        principalTable: "Gastos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MantenimientosRealizados_TareasMantenimiento_TareaId",
                        column: x => x.TareaId,
                        principalTable: "TareasMantenimiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Equipos_GastoCompraId",
                table: "Equipos",
                column: "GastoCompraId");

            migrationBuilder.CreateIndex(
                name: "IX_Equipos_NumeroSerie",
                table: "Equipos",
                column: "NumeroSerie",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FallasEquipo_EquipoId",
                table: "FallasEquipo",
                column: "EquipoId");

            migrationBuilder.CreateIndex(
                name: "IX_FallasEquipo_Estado",
                table: "FallasEquipo",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_FallasEquipo_GastoId",
                table: "FallasEquipo",
                column: "GastoId");

            migrationBuilder.CreateIndex(
                name: "IX_FallasEquipo_ReportadoPorId",
                table: "FallasEquipo",
                column: "ReportadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_MantenimientosRealizados_EquipoId",
                table: "MantenimientosRealizados",
                column: "EquipoId");

            migrationBuilder.CreateIndex(
                name: "IX_MantenimientosRealizados_GastoId",
                table: "MantenimientosRealizados",
                column: "GastoId");

            migrationBuilder.CreateIndex(
                name: "IX_MantenimientosRealizados_RegistradoPorId",
                table: "MantenimientosRealizados",
                column: "RegistradoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_MantenimientosRealizados_TareaId_Fecha",
                table: "MantenimientosRealizados",
                columns: new[] { "TareaId", "Fecha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TareasMantenimiento_EquipoId",
                table: "TareasMantenimiento",
                column: "EquipoId");

            migrationBuilder.CreateIndex(
                name: "IX_TareasMantenimiento_ProximaFecha",
                table: "TareasMantenimiento",
                column: "ProximaFecha");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FallasEquipo");

            migrationBuilder.DropTable(
                name: "MantenimientosRealizados");

            migrationBuilder.DropTable(
                name: "TareasMantenimiento");

            migrationBuilder.DropTable(
                name: "Equipos");
        }
    }
}
