using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cargas.Api.Dados.Migracoes
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Encomendas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Remetente = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Destinatario = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ValorMercadoria = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    ValorFrete = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    PrazoEntrega = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    CriadaEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Versao = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Destino_Cidade = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Destino_Uf = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    Origem_Cidade = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Origem_Uf = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    Volume_AlturaCm = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: false),
                    Volume_ComprimentoCm = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: false),
                    Volume_LarguraCm = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: false),
                    Volume_PesoKg = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Encomendas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EventosRastreio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Local = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Observacao = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RegistradoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EncomendaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosRastreio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EventosRastreio_Encomendas_EncomendaId",
                        column: x => x.EncomendaId,
                        principalTable: "Encomendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Encomendas_Codigo",
                table: "Encomendas",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Encomendas_Status_PrazoEntrega",
                table: "Encomendas",
                columns: new[] { "Status", "PrazoEntrega" })
                .Annotation("SqlServer:Include", new[] { "ValorFrete" });

            migrationBuilder.CreateIndex(
                name: "IX_EventosRastreio_EncomendaId",
                table: "EventosRastreio",
                column: "EncomendaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventosRastreio");

            migrationBuilder.DropTable(
                name: "Encomendas");
        }
    }
}
