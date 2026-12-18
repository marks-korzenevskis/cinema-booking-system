using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CinemaBookingSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderItemTicketCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TicketCode",
                table: "OrderItems",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_TicketCode",
                table: "OrderItems",
                column: "TicketCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrderItems_TicketCode",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "TicketCode",
                table: "OrderItems");
        }
    }
}
