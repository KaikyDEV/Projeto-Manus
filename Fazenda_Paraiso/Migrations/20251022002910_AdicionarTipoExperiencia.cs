using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fazenda_Paraiso.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarTipoExperiencia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TipoExperiencia",
                table: "Reservas",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TipoExperiencia",
                table: "Reservas");
        }
    }
}
