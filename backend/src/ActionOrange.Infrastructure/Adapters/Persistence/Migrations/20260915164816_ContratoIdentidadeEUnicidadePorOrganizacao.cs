using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActionOrange.Infrastructure.Adapters.Persistence.Migrations
{
    /// <summary>
    /// Fase 5 — etapa "contract" da identidade global e unicidade por organização.
    /// <para>
    /// Remove as colunas legadas <c>usuarios."OrganizacaoId"</c>, <c>"ParceiroId"</c> e <c>"Perfil"</c>, que deixaram de ser
    /// lidas e gravadas na Fase 2 (o vínculo e o perfil ficam em <c>parceiros</c>).
    /// </para>
    /// <para>
    /// <c>parceiros."Nome"</c> e <c>parceiros.cpf</c> continuam: são a única identificação dos parceiros legados sem acesso
    /// (histórico de apontamentos e vínculo automático por CPF no aceite do convite). Para quem tem acesso, nome e e-mail
    /// exibidos vêm do usuário.
    /// </para>
    /// <para>
    /// CNPJ de conta e código de projeto passam a ser únicos por organização: duas organizações podem atender o mesmo
    /// cliente e usar o mesmo código de projeto.
    /// </para>
    /// </summary>
    public partial class ContratoIdentidadeEUnicidadePorOrganizacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- unicidade por organização ----------
            migrationBuilder.DropIndex(
                name: "IX_projetos_CodigoProjeto",
                table: "projetos");

            migrationBuilder.DropIndex(
                name: "IX_contas_cnpj",
                table: "contas");

            migrationBuilder.CreateIndex(
                name: "IX_projetos_OrganizacaoId_CodigoProjeto",
                table: "projetos",
                columns: new[] { "OrganizacaoId", "CodigoProjeto" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contas_OrganizacaoId_cnpj",
                table: "contas",
                columns: new[] { "OrganizacaoId", "cnpj" },
                unique: true);

            // ---------- usuarios: colunas legadas da identidade presa a uma organização ----------
            migrationBuilder.Sql(@"
                ALTER TABLE usuarios DROP COLUMN IF EXISTS ""OrganizacaoId"";
                ALTER TABLE usuarios DROP COLUMN IF EXISTS ""ParceiroId"";
                ALTER TABLE usuarios DROP COLUMN IF EXISTS ""Perfil"";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // As colunas voltam opcionais (como ficaram na Fase 2), preenchidas com o vínculo mais antigo de cada usuário.
            migrationBuilder.AddColumn<Guid>(name: "OrganizacaoId", table: "usuarios", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "ParceiroId", table: "usuarios", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Perfil", table: "usuarios", type: "character varying(20)", maxLength: 20, nullable: true);

            migrationBuilder.Sql(@"
                UPDATE usuarios u
                SET ""OrganizacaoId"" = p.""OrganizacaoId"", ""Perfil"" = p.""Perfil"",
                    ""ParceiroId"" = CASE WHEN p.""Funcao"" = 'Administrativo' AND p.cpf IS NULL THEN NULL ELSE p.""Id"" END
                FROM (
                    SELECT DISTINCT ON (""UsuarioId"") * FROM parceiros WHERE ""UsuarioId"" IS NOT NULL ORDER BY ""UsuarioId"", ""DataEntrada""
                ) p
                WHERE p.""UsuarioId"" = u.""Id"";");

            migrationBuilder.Sql(@"UPDATE usuarios SET ""Perfil"" = 'AdminGeral' WHERE ""EhAdminPlataforma"" AND ""Perfil"" IS NULL;");

            migrationBuilder.DropIndex(
                name: "IX_projetos_OrganizacaoId_CodigoProjeto",
                table: "projetos");

            migrationBuilder.DropIndex(
                name: "IX_contas_OrganizacaoId_cnpj",
                table: "contas");

            // A unicidade global só pode voltar se nenhuma organização repetiu CNPJ de conta ou código de projeto de outra.
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF EXISTS (SELECT cnpj FROM contas GROUP BY cnpj HAVING count(*) > 1) THEN
                        RAISE EXCEPTION 'Há contas com o mesmo CNPJ em organizações diferentes; resolva antes de reverter esta migration.';
                    END IF;
                    IF EXISTS (SELECT ""CodigoProjeto"" FROM projetos GROUP BY ""CodigoProjeto"" HAVING count(*) > 1) THEN
                        RAISE EXCEPTION 'Há projetos com o mesmo código em organizações diferentes; resolva antes de reverter esta migration.';
                    END IF;
                END $$;");

            migrationBuilder.CreateIndex(
                name: "IX_projetos_CodigoProjeto",
                table: "projetos",
                column: "CodigoProjeto",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contas_cnpj",
                table: "contas",
                column: "cnpj",
                unique: true);
        }
    }
}
