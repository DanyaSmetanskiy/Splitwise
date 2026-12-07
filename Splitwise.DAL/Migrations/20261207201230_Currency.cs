using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Splitwise.DAL.Migrations
{
    /// <inheritdoc />
    public partial class Currency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Groups",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "UAH");

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRate",
                table: "Expenses",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "OriginalAmount",
                table: "Expenses",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "OriginalCurrency",
                table: "Expenses",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "UAH");
                migrationBuilder.Sql("UPDATE \"Expenses\" SET \"OriginalAmount\" = \"Amount\";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Groups");

            migrationBuilder.DropColumn(
                name: "ExchangeRate",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "OriginalAmount",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "OriginalCurrency",
                table: "Expenses");
        }
    }
}
