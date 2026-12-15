using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftTech.Web.Dados.Migrations
{
    /// <inheritdoc />
    public partial class PermissoesEFinanceiro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Permissoes",
                table: "Usuario",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "Custo",
                table: "Peca",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CustoUnitario",
                table: "OrdemServicoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ValorPendente",
                table: "OrdemServicoItem",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Despesa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Descricao = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Categoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Despesa", x => x.Id);
                    table.CheckConstraint("CK_Despesa_Valor", "[Valor] > 0");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Peca_Custo",
                table: "Peca",
                sql: "[Custo] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_OrdemServico_EntregueEm",
                table: "OrdemServico",
                column: "EntregueEm");

            migrationBuilder.CreateIndex(
                name: "IX_Despesa_Data",
                table: "Despesa",
                column: "Data");

            // Contas que já existem: atendente continua vendo valores (1 = VerValores), mecânico deixa de ver.
            // O selo novo encerra as sessões abertas, para que todos entrem já com as permissões certas.
            migrationBuilder.Sql("UPDATE [Usuario] SET [Permissoes] = CASE WHEN [Perfil] = 'Atendente' THEN 1 ELSE 0 END, [SeloSeguranca] = LOWER(REPLACE(CONVERT(nvarchar(36), NEWID()), '-', ''));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Despesa");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Peca_Custo",
                table: "Peca");

            migrationBuilder.DropIndex(
                name: "IX_OrdemServico_EntregueEm",
                table: "OrdemServico");

            migrationBuilder.DropColumn(
                name: "Permissoes",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "Custo",
                table: "Peca");

            migrationBuilder.DropColumn(
                name: "CustoUnitario",
                table: "OrdemServicoItem");

            migrationBuilder.DropColumn(
                name: "ValorPendente",
                table: "OrdemServicoItem");
        }
    }
}
