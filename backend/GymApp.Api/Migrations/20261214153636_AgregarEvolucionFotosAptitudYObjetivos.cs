using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GymApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEvolucionFotosAptitudYObjetivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CompartirFotosConProfesores",
                table: "Socios",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CertificadosAptitud",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    Vencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    Estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    Archivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FechaSubida = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SubidoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    FechaRevision = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevisadoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    MotivoRechazo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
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

            migrationBuilder.CreateTable(
                name: "FotosProgreso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Pose = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    Archivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Miniatura = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Ancho = table.Column<int>(type: "integer", nullable: false),
                    Alto = table.Column<int>(type: "integer", nullable: false),
                    FechaSubida = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FotosProgreso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FotosProgreso_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MedicionesCorporales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Peso = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    Cintura = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    Cadera = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    Pecho = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    Brazo = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    Pierna = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    Nota = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicionesCorporales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicionesCorporales_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ObjetivosSocios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: false),
                    ValorInicial = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaAlcanzado = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObjetivosSocios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ObjetivosSocios_Socios_SocioId",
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

            migrationBuilder.CreateIndex(
                name: "IX_FotosProgreso_SocioId_Fecha",
                table: "FotosProgreso",
                columns: new[] { "SocioId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicionesCorporales_SocioId_Fecha",
                table: "MedicionesCorporales",
                columns: new[] { "SocioId", "Fecha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ObjetivosSocios_SocioId_Tipo",
                table: "ObjetivosSocios",
                columns: new[] { "SocioId", "Tipo" },
                unique: true,
                filter: "\"Activo\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CertificadosAptitud");

            migrationBuilder.DropTable(
                name: "FotosProgreso");

            migrationBuilder.DropTable(
                name: "MedicionesCorporales");

            migrationBuilder.DropTable(
                name: "ObjetivosSocios");

            migrationBuilder.DropColumn(
                name: "CompartirFotosConProfesores",
                table: "Socios");
        }
    }
}
