using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActionOrange.Infrastructure.Adapters.Persistence.Migrations
{
    /// <summary>
    /// Fase 2 — identidade global e membros da organização (etapa "expand").
    /// <para>
    /// Usuário passa a ser identidade global (CPF, admin da plataforma, última organização, security stamp) e o perfil
    /// de acesso passa para o parceiro (membro da organização). Os dados existentes são migrados aqui.
    /// </para>
    /// <para>
    /// As colunas legadas <c>usuarios."OrganizacaoId"</c>, <c>usuarios."ParceiroId"</c> e <c>usuarios."Perfil"</c> NÃO são
    /// removidas (apenas deixam de ser obrigatórias) para permitir rollback. A remoção fica para a migration de
    /// "contract", junto de <c>parceiros."Nome"</c>/<c>cpf</c>, depois que o cadastro manual de parceiros deixar de existir.
    /// </para>
    /// </summary>
    public partial class IdentidadeGlobalEMembrosDaOrganizacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- organizacoes ----------
            migrationBuilder.AddColumn<bool>(
                name: "Ativo",
                table: "organizacoes",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            // ---------- usuarios: novas colunas da identidade global ----------
            migrationBuilder.AddColumn<string>(
                name: "cpf",
                table: "usuarios",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EhAdminPlataforma",
                table: "usuarios",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "UltimaOrganizacaoId",
                table: "usuarios",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SecurityStamp",
                table: "usuarios",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            // Colunas legadas: deixam de ser obrigatórias (o novo código não as preenche) e são removidas no "contract".
            migrationBuilder.Sql(@"ALTER TABLE usuarios ALTER COLUMN ""OrganizacaoId"" DROP NOT NULL;");
            migrationBuilder.Sql(@"ALTER TABLE usuarios ALTER COLUMN ""Perfil"" DROP NOT NULL;");
            migrationBuilder.DropIndex(name: "IX_usuarios_OrganizacaoId", table: "usuarios");

            // ---------- parceiros: vínculo com o usuário e perfil de acesso ----------
            migrationBuilder.AddColumn<Guid>(
                name: "UsuarioId",
                table: "parceiros",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Perfil",
                table: "parceiros",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Colaborador");

            migrationBuilder.AddColumn<DateTime>(
                name: "DataEntrada",
                table: "parceiros",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AlterColumn<string>(
                name: "cpf",
                table: "parceiros",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(14)",
                oldMaxLength: 14);

            // CPF deixa de ser único no banco inteiro: a mesma pessoa pode ser membro de várias organizações.
            migrationBuilder.DropIndex(name: "IX_parceiros_cpf", table: "parceiros");

            // ---------- migração de dados ----------

            // 1) Cada parceiro que tinha acesso passa a apontar para o seu usuário e herda o perfil
            //    (se mais de um usuário apontava para o mesmo parceiro, fica o primeiro; os demais caem na regra 3).
            migrationBuilder.Sql(@"
                UPDATE parceiros p
                SET ""UsuarioId"" = u.""Id"", ""Perfil"" = u.""Perfil""
                FROM (
                    SELECT DISTINCT ON (""ParceiroId"") ""Id"", ""ParceiroId"", ""Perfil""
                    FROM usuarios
                    WHERE ""ParceiroId"" IS NOT NULL AND ""Perfil"" <> 'AdminGeral'
                    ORDER BY ""ParceiroId"", ""Id""
                ) u
                WHERE p.""Id"" = u.""ParceiroId"";");

            // 2) O CPF da identidade vem do parceiro vinculado (antes o CPF era único globalmente, então não há colisão).
            migrationBuilder.Sql(@"
                UPDATE usuarios u
                SET cpf = p.cpf
                FROM parceiros p
                WHERE p.""UsuarioId"" = u.""Id"" AND p.cpf IS NOT NULL;");

            // 3) Usuários de organização sem parceiro viram membros com função administrativa na sua organização.
            migrationBuilder.Sql(@"
                INSERT INTO parceiros (""Id"", ""OrganizacaoId"", ""UsuarioId"", ""Nome"", cpf, ""Perfil"", ""TipoContrato"", ""Funcao"", ""CustoHora"", ""Ativo"", ""DataEntrada"")
                SELECT gen_random_uuid(), u.""OrganizacaoId"", u.""Id"", left(u.""Nome"", 40), NULL, u.""Perfil"",
                       'CltPj8Horas', 'Administrativo', 0, u.""Ativo"", now()
                FROM usuarios u
                WHERE u.""Perfil"" <> 'AdminGeral'
                  AND NOT EXISTS (SELECT 1 FROM parceiros p WHERE p.""UsuarioId"" = u.""Id"");");

            // 4) AdminGeral vira administrador da plataforma (sem vínculo com organização).
            migrationBuilder.Sql(@"UPDATE usuarios SET ""EhAdminPlataforma"" = true WHERE ""Perfil"" = 'AdminGeral';");

            // 5) A organização atual de cada usuário vira a última organização acessada.
            migrationBuilder.Sql(@"
                UPDATE usuarios u
                SET ""UltimaOrganizacaoId"" = p.""OrganizacaoId""
                FROM parceiros p
                WHERE p.""UsuarioId"" = u.""Id"";");

            // ---------- índices ----------
            migrationBuilder.CreateIndex(
                name: "IX_usuarios_cpf",
                table: "usuarios",
                column: "cpf",
                unique: true,
                filter: "cpf IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_parceiros_OrganizacaoId_cpf",
                table: "parceiros",
                columns: new[] { "OrganizacaoId", "cpf" },
                unique: true,
                filter: "cpf IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_parceiros_OrganizacaoId_UsuarioId",
                table: "parceiros",
                columns: new[] { "OrganizacaoId", "UsuarioId" },
                unique: true,
                filter: "\"UsuarioId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_parceiros_UsuarioId",
                table: "parceiros",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_usuarios_cpf", table: "usuarios");
            migrationBuilder.DropIndex(name: "IX_parceiros_OrganizacaoId_cpf", table: "parceiros");
            migrationBuilder.DropIndex(name: "IX_parceiros_OrganizacaoId_UsuarioId", table: "parceiros");
            migrationBuilder.DropIndex(name: "IX_parceiros_UsuarioId", table: "parceiros");

            // Usuários criados depois da migração não têm as colunas legadas: recebem os dados do primeiro vínculo.
            migrationBuilder.Sql(@"
                UPDATE usuarios u
                SET ""OrganizacaoId"" = p.""OrganizacaoId"", ""Perfil"" = p.""Perfil"",
                    ""ParceiroId"" = CASE WHEN p.""Funcao"" = 'Administrativo' AND p.cpf IS NULL THEN NULL ELSE p.""Id"" END
                FROM (
                    SELECT DISTINCT ON (""UsuarioId"") * FROM parceiros WHERE ""UsuarioId"" IS NOT NULL ORDER BY ""UsuarioId"", ""DataEntrada""
                ) p
                WHERE p.""UsuarioId"" = u.""Id"" AND u.""OrganizacaoId"" IS NULL;");

            migrationBuilder.Sql(@"UPDATE usuarios SET ""Perfil"" = 'AdminGeral' WHERE ""EhAdminPlataforma"" AND ""Perfil"" IS NULL;");

            // Remove os membros administrativos criados apenas para representar o vínculo de usuários sem parceiro.
            migrationBuilder.Sql(@"
                DELETE FROM parceiros p
                WHERE p.""UsuarioId"" IS NOT NULL AND p.cpf IS NULL AND p.""Funcao"" = 'Administrativo'
                  AND NOT EXISTS (SELECT 1 FROM apontamentos_projeto a WHERE a.""ParceiroId"" = p.""Id"")
                  AND NOT EXISTS (SELECT 1 FROM planejamentos_projeto pl WHERE pl.""ParceiroId"" = p.""Id"");");

            migrationBuilder.DropColumn(name: "cpf", table: "usuarios");
            migrationBuilder.DropColumn(name: "EhAdminPlataforma", table: "usuarios");
            migrationBuilder.DropColumn(name: "UltimaOrganizacaoId", table: "usuarios");
            migrationBuilder.DropColumn(name: "SecurityStamp", table: "usuarios");

            migrationBuilder.DropColumn(name: "UsuarioId", table: "parceiros");
            migrationBuilder.DropColumn(name: "Perfil", table: "parceiros");
            migrationBuilder.DropColumn(name: "DataEntrada", table: "parceiros");

            migrationBuilder.DropColumn(name: "Ativo", table: "organizacoes");

            // Só volta a ser obrigatório se todos os usuários tiverem organização e perfil (admins sem organização impedem).
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM usuarios WHERE ""OrganizacaoId"" IS NULL OR ""Perfil"" IS NULL) THEN
                        ALTER TABLE usuarios ALTER COLUMN ""OrganizacaoId"" SET NOT NULL;
                        ALTER TABLE usuarios ALTER COLUMN ""Perfil"" SET NOT NULL;
                    END IF;
                END $$;");

            migrationBuilder.CreateIndex(name: "IX_usuarios_OrganizacaoId", table: "usuarios", column: "OrganizacaoId");

            migrationBuilder.AlterColumn<string>(
                name: "cpf",
                table: "parceiros",
                type: "character varying(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(14)",
                oldMaxLength: 14,
                oldNullable: true);

            migrationBuilder.CreateIndex(name: "IX_parceiros_cpf", table: "parceiros", column: "cpf", unique: true);
        }
    }
}
