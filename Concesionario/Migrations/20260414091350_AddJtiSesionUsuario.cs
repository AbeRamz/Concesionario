using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Concesionario.Migrations
{
    /// <inheritdoc />
    public partial class AddJtiSesionUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Jti",
                table: "SesionesUsuarios",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Jti",
                table: "SesionesUsuarios");
        }
    }
}
