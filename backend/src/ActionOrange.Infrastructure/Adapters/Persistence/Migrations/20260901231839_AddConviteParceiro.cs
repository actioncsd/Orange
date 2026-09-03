using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActionOrange.Infrastructure.Adapters.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConviteParceiro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "convites_parceiro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    token = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DataEnvio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataExpiracao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ParceiroId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convites_parceiro", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_convites_parceiro_OrganizacaoId",
                table: "convites_parceiro",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_convites_parceiro_ProjetoId_email",
                table: "convites_parceiro",
                columns: new[] { "ProjetoId", "email" });

            migrationBuilder.CreateIndex(
                name: "IX_convites_parceiro_token",
                table: "convites_parceiro",
                column: "token",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "convites_parceiro");
        }
    }
}
