using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActionOrange.Infrastructure.Adapters.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TiposDeProjetoGerentesEVinculos : Migration
    {
        private const string ConverterTiposDosProjetosExistentes = """
            INSERT INTO tipos_gerente ("Id", "OrganizacaoId", "Nome", "Ativo")
            SELECT gen_random_uuid(), o."OrganizacaoId", 'Gerente de Projeto', true
            FROM (SELECT DISTINCT "OrganizacaoId" FROM projetos) o;

            INSERT INTO tipos_projeto ("Id", "OrganizacaoId", "Nome", "Sigla", "ControlaCustoEVenda", "UltimoNumero", "Ativo")
            SELECT gen_random_uuid(), x."OrganizacaoId",
                CASE x."TipoProjeto" WHEN 'Ams' THEN 'AMS' WHEN 'ProjetoFechado' THEN 'Projeto Fechado' WHEN 'TeM' THEN 'Time e Material' ELSE x."TipoProjeto" END,
                CASE x."TipoProjeto" WHEN 'Ams' THEN 'AMS' WHEN 'ProjetoFechado' THEN 'PF' WHEN 'TeM' THEN 'TM' ELSE upper(left(x."TipoProjeto", 4)) END,
                (x."TipoProjeto" = 'ProjetoFechado'), 0, true
            FROM (SELECT DISTINCT "OrganizacaoId", "TipoProjeto" FROM projetos) x;

            UPDATE projetos p SET "TipoDeProjetoId" = t."Id"
            FROM tipos_projeto t
            WHERE t."OrganizacaoId" = p."OrganizacaoId"
              AND t."Sigla" = CASE p."TipoProjeto" WHEN 'Ams' THEN 'AMS' WHEN 'ProjetoFechado' THEN 'PF' WHEN 'TeM' THEN 'TM' ELSE upper(left(p."TipoProjeto", 4)) END;

            UPDATE tipos_projeto t SET "UltimoNumero" = COALESCE((
                SELECT MAX(CAST(substr(p."CodigoProjeto", length(t."Sigla") + 1) AS integer))
                FROM projetos p
                WHERE p."TipoDeProjetoId" = t."Id" AND p."CodigoProjeto" ~ ('^' || t."Sigla" || '[0-9]{5}$')), 0);

            INSERT INTO tipos_projeto_gerentes ("TipoDeProjetoId", "TipoGerenteId", "Obrigatorio")
            SELECT t."Id", g."Id", true
            FROM tipos_projeto t
            JOIN tipos_gerente g ON g."OrganizacaoId" = t."OrganizacaoId";

            INSERT INTO projetos_gerentes ("Id", "OrganizacaoId", "ProjetoId", "TipoGerenteId", "ParceiroId")
            SELECT gen_random_uuid(), p."OrganizacaoId", p."Id", g."Id", p."GerenteResponsavelId"
            FROM projetos p
            JOIN tipos_gerente g ON g."OrganizacaoId" = p."OrganizacaoId";
            """;

        private const string RestaurarTipoDosProjetos = """
            UPDATE projetos p SET "TipoProjeto" = CASE t."Sigla" WHEN 'PF' THEN 'ProjetoFechado' WHEN 'TM' THEN 'TeM' ELSE 'Ams' END
            FROM tipos_projeto t
            WHERE t."Id" = p."TipoDeProjetoId";
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "ValorVenda",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "MargemPlanejada",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Impostos",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "CustoComercialPlanejado",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)");

            migrationBuilder.AddColumn<string>(
                name: "CodigoProposta",
                table: "projetos",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TipoDeProjetoId",
                table: "projetos",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<string>(
                name: "telefone",
                table: "organizacoes",
                type: "character varying(15)",
                maxLength: 15,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(15)",
                oldMaxLength: 15);

            migrationBuilder.AlterColumn<string>(
                name: "cep",
                table: "organizacoes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.CreateTable(
                name: "arquivos_proposta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Tamanho = table.Column<long>(type: "bigint", nullable: false),
                    Conteudo = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_arquivos_proposta", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "projetos_gerentes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TipoGerenteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParceiroId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_projetos_gerentes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_gerente",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipos_gerente", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_projeto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Sigla = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    ControlaCustoEVenda = table.Column<bool>(type: "boolean", nullable: false),
                    UltimoNumero = table.Column<int>(type: "integer", nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipos_projeto", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_projeto_gerentes",
                columns: table => new
                {
                    TipoDeProjetoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TipoGerenteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Obrigatorio = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipos_projeto_gerentes", x => new { x.TipoDeProjetoId, x.TipoGerenteId });
                    table.ForeignKey(
                        name: "FK_tipos_projeto_gerentes_tipos_projeto_TipoDeProjetoId",
                        column: x => x.TipoDeProjetoId,
                        principalTable: "tipos_projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_projetos_TipoDeProjetoId",
                table: "projetos",
                column: "TipoDeProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_arquivos_proposta_OrganizacaoId",
                table: "arquivos_proposta",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_arquivos_proposta_ProjetoId",
                table: "arquivos_proposta",
                column: "ProjetoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_projetos_gerentes_OrganizacaoId",
                table: "projetos_gerentes",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_projetos_gerentes_ParceiroId",
                table: "projetos_gerentes",
                column: "ParceiroId");

            migrationBuilder.CreateIndex(
                name: "IX_projetos_gerentes_ProjetoId_TipoGerenteId",
                table: "projetos_gerentes",
                columns: new[] { "ProjetoId", "TipoGerenteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tipos_gerente_OrganizacaoId_Nome",
                table: "tipos_gerente",
                columns: new[] { "OrganizacaoId", "Nome" });

            migrationBuilder.CreateIndex(
                name: "IX_tipos_projeto_OrganizacaoId_Nome",
                table: "tipos_projeto",
                columns: new[] { "OrganizacaoId", "Nome" });

            migrationBuilder.CreateIndex(
                name: "IX_tipos_projeto_OrganizacaoId_Sigla",
                table: "tipos_projeto",
                columns: new[] { "OrganizacaoId", "Sigla" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tipos_projeto_gerentes_TipoGerenteId",
                table: "tipos_projeto_gerentes",
                column: "TipoGerenteId");

            migrationBuilder.Sql(ConverterTiposDosProjetosExistentes);

            migrationBuilder.DropColumn(
                name: "TipoProjeto",
                table: "projetos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TipoProjeto",
                table: "projetos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Ams");

            migrationBuilder.Sql(RestaurarTipoDosProjetos);

            migrationBuilder.DropTable(
                name: "arquivos_proposta");

            migrationBuilder.DropTable(
                name: "projetos_gerentes");

            migrationBuilder.DropTable(
                name: "tipos_gerente");

            migrationBuilder.DropTable(
                name: "tipos_projeto_gerentes");

            migrationBuilder.DropTable(
                name: "tipos_projeto");

            migrationBuilder.DropIndex(
                name: "IX_projetos_TipoDeProjetoId",
                table: "projetos");

            migrationBuilder.DropColumn(
                name: "CodigoProposta",
                table: "projetos");

            migrationBuilder.DropColumn(
                name: "TipoDeProjetoId",
                table: "projetos");

            migrationBuilder.AlterColumn<decimal>(
                name: "ValorVenda",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "MargemPlanejada",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Impostos",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CustoComercialPlanejado",
                table: "projetos",
                type: "numeric(16,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(16,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "telefone",
                table: "organizacoes",
                type: "character varying(15)",
                maxLength: 15,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(15)",
                oldMaxLength: 15,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "cep",
                table: "organizacoes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);
        }
    }
}
