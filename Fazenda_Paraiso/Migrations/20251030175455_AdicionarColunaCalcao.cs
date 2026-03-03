using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fazenda_Paraiso.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarColunaCalcao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<float>(
                name: "Calcao",
                table: "Reservas",
                type: "real",
                nullable: false,
                defaultValue: 0f);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Calcao",
                table: "Reservas");
        }
    }
}
