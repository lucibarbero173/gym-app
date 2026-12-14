using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GymApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarGamificacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OcultarEnRanking",
                table: "Socios",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Desafios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Meta = table.Column<int>(type: "integer", nullable: false),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFin = table.Column<DateOnly>(type: "date", nullable: false),
                    PuntosPremio = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Desafios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Medallas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Umbral = table.Column<int>(type: "integer", nullable: false),
                    Puntos = table.Column<int>(type: "integer", nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Medallas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosPuntos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Puntos = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Clave = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosPuntos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosPuntos_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Premios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CostoPuntos = table.Column<int>(type: "integer", nullable: false),
                    Stock = table.Column<int>(type: "integer", nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Premios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DesafiosCumplidos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DesafioId = table.Column<int>(type: "integer", nullable: false),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesafiosCumplidos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesafiosCumplidos_Desafios_DesafioId",
                        column: x => x.DesafioId,
                        principalTable: "Desafios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DesafiosCumplidos_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MedallasSocios",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    MedallaId = table.Column<int>(type: "integer", nullable: false),
                    Periodo = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedallasSocios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedallasSocios_Medallas_MedallaId",
                        column: x => x.MedallaId,
                        principalTable: "Medallas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedallasSocios_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Canjes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SocioId = table.Column<int>(type: "integer", nullable: false),
                    PremioId = table.Column<int>(type: "integer", nullable: false),
                    Puntos = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FechaSolicitud = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaResolucion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResueltoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    MotivoCancelacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Canjes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Canjes_AspNetUsers_ResueltoPorId",
                        column: x => x.ResueltoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Canjes_Premios_PremioId",
                        column: x => x.PremioId,
                        principalTable: "Premios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Canjes_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Medallas",
                columns: new[] { "Id", "Activa", "Descripcion", "Nombre", "Puntos", "Tipo", "Umbral" },
                values: new object[,]
                {
                    { 1, true, "Tu primera visita al gimnasio.", "Primer paso", 20, "VisitasTotales", 1 },
                    { 2, true, "12 días entrenando en un mismo mes.", "Mes a fondo", 50, "AsistenciasMes", 12 },
                    { 3, true, "4 semanas seguidas cumpliendo tu meta de días.", "Constancia", 40, "RachaSemanas", 4 },
                    { 4, true, "8 semanas seguidas cumpliendo tu meta de días.", "Imparable", 80, "RachaSemanas", 8 },
                    { 5, true, "12 semanas seguidas cumpliendo tu meta de días.", "Hábito de hierro", 150, "RachaSemanas", 12 },
                    { 6, true, "50 días entrenando en el gimnasio.", "50 visitas", 60, "VisitasTotales", 50 },
                    { 7, true, "100 días entrenando en el gimnasio.", "100 visitas", 120, "VisitasTotales", 100 },
                    { 8, true, "Llegaste a tu primera meta de peso.", "Meta cumplida", 60, "MetasPeso", 1 },
                    { 9, true, "Un año desde que te inscribiste.", "Un año juntos", 100, "Antiguedad", 12 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Canjes_Estado",
                table: "Canjes",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Canjes_PremioId",
                table: "Canjes",
                column: "PremioId");

            migrationBuilder.CreateIndex(
                name: "IX_Canjes_ResueltoPorId",
                table: "Canjes",
                column: "ResueltoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Canjes_SocioId",
                table: "Canjes",
                column: "SocioId");

            migrationBuilder.CreateIndex(
                name: "IX_DesafiosCumplidos_DesafioId_SocioId",
                table: "DesafiosCumplidos",
                columns: new[] { "DesafioId", "SocioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesafiosCumplidos_SocioId",
                table: "DesafiosCumplidos",
                column: "SocioId");

            migrationBuilder.CreateIndex(
                name: "IX_MedallasSocios_MedallaId",
                table: "MedallasSocios",
                column: "MedallaId");

            migrationBuilder.CreateIndex(
                name: "IX_MedallasSocios_SocioId_MedallaId_Periodo",
                table: "MedallasSocios",
                columns: new[] { "SocioId", "MedallaId", "Periodo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosPuntos_Fecha",
                table: "MovimientosPuntos",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosPuntos_SocioId_Clave",
                table: "MovimientosPuntos",
                columns: new[] { "SocioId", "Clave" },
                unique: true);

            // El catálogo inicial se cargó con ids fijos: la secuencia sigue desde el último.
            migrationBuilder.Sql("""SELECT setval(pg_get_serial_sequence('"Medallas"', 'Id'), (SELECT MAX("Id") FROM "Medallas"));""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Canjes");

            migrationBuilder.DropTable(
                name: "DesafiosCumplidos");

            migrationBuilder.DropTable(
                name: "MedallasSocios");

            migrationBuilder.DropTable(
                name: "MovimientosPuntos");

            migrationBuilder.DropTable(
                name: "Premios");

            migrationBuilder.DropTable(
                name: "Desafios");

            migrationBuilder.DropTable(
                name: "Medallas");

            migrationBuilder.DropColumn(
                name: "OcultarEnRanking",
                table: "Socios");
        }
    }
}
