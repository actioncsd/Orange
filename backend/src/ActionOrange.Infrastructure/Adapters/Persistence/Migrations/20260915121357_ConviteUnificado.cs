using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActionOrange.Infrastructure.Adapters.Persistence.Migrations
{
    /// <summary>
    /// Convite unificado: condições definidas por quem convida, projeto opcional e só o hash do token.
    /// Escrita à mão — o EF gerava DropTable/CreateTable e apagava os convites existentes.
    /// </summary>
    public partial class ConviteUnificado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "convites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    Perfil = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Funcao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TipoContrato = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CustoHora = table.Column<decimal>(type: "numeric(16,2)", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uuid", nullable: true),
                    HorasPlanejadas = table.Column<int>(type: "integer", nullable: true),
                    CustoHoraEspecifico = table.Column<decimal>(type: "numeric(16,2)", nullable: true),
                    ParceiroExistenteId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConvidadoPorUsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DataEnvio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataExpiracao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    ParceiroId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convites", x => x.Id);
                });

            // Convites antigos: o convidado escolhia o contrato no aceite e o sistema aplicava Colaborador/Desenvolvedor,
            // custo 0 e 22 dias de 8h. Os aceitos herdam os dados reais do parceiro e da alocação criados.
            // O token em texto vira hash, então links de convites pendentes continuam funcionando.
            migrationBuilder.Sql("""
                INSERT INTO convites (
                    "Id", "OrganizacaoId", email, "Perfil", "Funcao", "TipoContrato", "CustoHora",
                    "ProjetoId", "HorasPlanejadas", "CustoHoraEspecifico", "ParceiroExistenteId", "ConvidadoPorUsuarioId",
                    token_hash, "Status", "DataEnvio", "DataExpiracao", "UsuarioId", "ParceiroId")
                SELECT
                    c."Id", c."OrganizacaoId", c.email,
                    COALESCE(p."Perfil", 'Colaborador'),
                    COALESCE(p."Funcao", 'Desenvolvedor'),
                    COALESCE(p."TipoContrato", 'CltPj8Horas'),
                    COALESCE(p."CustoHora", 0),
                    c."ProjetoId",
                    COALESCE(
                        (SELECT pl."QuantidadeHorasParceiro" FROM planejamentos_projeto pl
                          WHERE pl."ProjetoId" = c."ProjetoId" AND pl."ParceiroId" = c."ParceiroId"
                          ORDER BY pl."Ativo" DESC LIMIT 1),
                        176),
                    NULL, NULL, NULL,
                    encode(sha256(convert_to(c.token, 'UTF8')), 'hex'),
                    CASE c."Status" WHEN 'CadastroConcluido' THEN 'Aceito' ELSE c."Status" END,
                    c."DataEnvio", c."DataExpiracao",
                    p."UsuarioId",
                    c."ParceiroId"
                FROM convites_parceiro c
                LEFT JOIN parceiros p ON p."Id" = c."ParceiroId";
                """);

            migrationBuilder.DropTable(name: "convites_parceiro");

            migrationBuilder.CreateIndex(
                name: "IX_convites_OrganizacaoId",
                table: "convites",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_convites_OrganizacaoId_email",
                table: "convites",
                columns: new[] { "OrganizacaoId", "email" });

            migrationBuilder.CreateIndex(
                name: "IX_convites_token_hash",
                table: "convites",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "convites_parceiro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DataEnvio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataExpiracao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParceiroId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProjetoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    token = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convites_parceiro", x => x.Id);
                });

            // Melhor esforço: o modelo antigo exige projeto e não tem "cancelado", e o token original não é recuperável
            // a partir do hash — convites pendentes voltam inválidos e precisam ser reenviados.
            migrationBuilder.Sql("""
                INSERT INTO convites_parceiro ("Id", "OrganizacaoId", "ProjetoId", email, token, "Status", "DataEnvio", "DataExpiracao", "ParceiroId")
                SELECT "Id", "OrganizacaoId", "ProjetoId", email, token_hash,
                       CASE "Status" WHEN 'Aceito' THEN 'CadastroConcluido' ELSE 'Pendente' END,
                       "DataEnvio", "DataExpiracao", "ParceiroId"
                FROM convites
                WHERE "ProjetoId" IS NOT NULL AND "Status" <> 'Cancelado';
                """);

            migrationBuilder.DropTable(name: "convites");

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
    }
}
