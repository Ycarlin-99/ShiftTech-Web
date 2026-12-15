using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftTech.Web.Dados.Migrations
{
    /// <inheritdoc />
    public partial class Compras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Compra",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PecaId = table.Column<int>(type: "int", nullable: false),
                    Quantidade = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observacao = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Fornecedor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CustoUnitario = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    PedidaPor = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PedidaEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompradaPor = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    CompradaEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RecebidaPor = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    RecebidaEm = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Compra", x => x.Id);
                    table.CheckConstraint("CK_Compra_Quantidade", "[Quantidade] > 0");
                    table.ForeignKey(
                        name: "FK_Compra_Peca_PecaId",
                        column: x => x.PecaId,
                        principalTable: "Peca",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Compra_PecaId",
                table: "Compra",
                column: "PecaId",
                unique: true,
                filter: "[Status] = 'ParaComprar'");

            migrationBuilder.CreateIndex(
                name: "IX_Compra_Status",
                table: "Compra",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Compra");
        }
    }
}
