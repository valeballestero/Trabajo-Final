using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Trabajo_Final.Migrations
{
    
    public partial class AgregarColumnaAction : Migration
    {
        
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Action",
                table: "Transactions",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Action",
                table: "Transactions");
        }
    }
}
