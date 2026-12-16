using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftTech.Web.Dados.Migrations
{
    /// <inheritdoc />
    public partial class ConflitoERemocaoNaOrdem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Descricao",
                table: "OrdemServicoHistorico",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Valor",
                table: "OrdemServicoHistorico",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Versao",
                table: "OrdemServico",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Descricao",
                table: "OrdemServicoHistorico");

            migrationBuilder.DropColumn(
                name: "Valor",
                table: "OrdemServicoHistorico");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "OrdemServico");
        }
    }
}
