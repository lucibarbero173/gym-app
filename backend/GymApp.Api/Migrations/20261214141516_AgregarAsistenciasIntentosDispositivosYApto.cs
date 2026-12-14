using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GymApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAsistenciasIntentosDispositivosYApto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "AptoFisicoVencimiento",
                table: "Socios",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Dispositivos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    FechaAlta = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UltimaConexion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dispositivos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Asistencias",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    MembresiaId = table.Column<int>(type: "integer", nullable: true),
                    FechaEntrada = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaSalida = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SalidaAutomatica = table.Column<bool>(type: "boolean", nullable: false),
                    Metodo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DispositivoId = table.Column<int>(type: "integer", nullable: true),
                    RegistradoPorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Asistencias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Asistencias_AspNetUsers_RegistradoPorId",
                        column: x => x.RegistradoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asistencias_Dispositivos_DispositivoId",
                        column: x => x.DispositivoId,
                        principalTable: "Dispositivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asistencias_Membresias_MembresiaId",
                        column: x => x.MembresiaId,
                        principalTable: "Membresias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asistencias_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IntentosAcceso",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Metodo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SocioId = table.Column<int>(type: "integer", nullable: true),
                    DniIngresado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DispositivoId = table.Column<int>(type: "integer", nullable: true),
                    Motivos = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentosAcceso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IntentosAcceso_Dispositivos_DispositivoId",
                        column: x => x.DispositivoId,
                        principalTable: "Dispositivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntentosAcceso_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Asistencias_DispositivoId",
                table: "Asistencias",
                column: "DispositivoId");

            migrationBuilder.CreateIndex(
                name: "IX_Asistencias_FechaEntrada",
                table: "Asistencias",
                column: "FechaEntrada");

            migrationBuilder.CreateIndex(
                name: "IX_Asistencias_FechaSalida",
                table: "Asistencias",
                column: "FechaSalida",
                filter: "\"FechaSalida\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Asistencias_MembresiaId",
                table: "Asistencias",
                column: "MembresiaId");

            migrationBuilder.CreateIndex(
                name: "IX_Asistencias_RegistradoPorId",
                table: "Asistencias",
                column: "RegistradoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Asistencias_SocioId_FechaEntrada",
                table: "Asistencias",
                columns: new[] { "SocioId", "FechaEntrada" });

            migrationBuilder.CreateIndex(
                name: "IX_Dispositivos_TokenHash",
                table: "Dispositivos",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntentosAcceso_DispositivoId",
                table: "IntentosAcceso",
                column: "DispositivoId");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosAcceso_Fecha",
                table: "IntentosAcceso",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosAcceso_SocioId",
                table: "IntentosAcceso",
                column: "SocioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Asistencias");

            migrationBuilder.DropTable(
                name: "IntentosAcceso");

            migrationBuilder.DropTable(
                name: "Dispositivos");

            migrationBuilder.DropColumn(
                name: "AptoFisicoVencimiento",
                table: "Socios");
        }
    }
}
