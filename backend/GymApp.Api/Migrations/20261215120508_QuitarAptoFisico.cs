using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GymApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class QuitarAptoFisico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Los avisos del apto llevan a pantallas que ya no existen, y su tipo ya no está en el enum.
            migrationBuilder.Sql("""
                DELETE FROM "Notificaciones"
                WHERE "Tipo" IN ('AptoPorVencer', 'AptoParaRevisar', 'AptoAprobado', 'AptoRechazado')
                   OR "Clave" LIKE 'Resumen:Aptos:%';
                """);

            migrationBuilder.DropTable(
                name: "CertificadosAptitud");

            migrationBuilder.DropColumn(
                name: "AptoFisicoVencimiento",
                table: "Socios");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "AptoFisicoVencimiento",
                table: "Socios",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CertificadosAptitud",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RevisadoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    SubidoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Archivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    FechaRevision = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FechaSubida = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MotivoRechazo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Vencimiento = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificadosAptitud", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CertificadosAptitud_AspNetUsers_RevisadoPorId",
                        column: x => x.RevisadoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CertificadosAptitud_AspNetUsers_SubidoPorId",
                        column: x => x.SubidoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CertificadosAptitud_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CertificadosAptitud_Estado",
                table: "CertificadosAptitud",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_CertificadosAptitud_RevisadoPorId",
                table: "CertificadosAptitud",
                column: "RevisadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_CertificadosAptitud_SocioId_FechaSubida",
                table: "CertificadosAptitud",
                columns: new[] { "SocioId", "FechaSubida" });

            migrationBuilder.CreateIndex(
                name: "IX_CertificadosAptitud_SubidoPorId",
                table: "CertificadosAptitud",
                column: "SubidoPorId");
        }
    }
}
