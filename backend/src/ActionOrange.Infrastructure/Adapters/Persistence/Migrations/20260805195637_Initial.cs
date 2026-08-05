using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActionOrange.Infrastructure.Adapters.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "apontamentos_projeto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParceiroId = table.Column<Guid>(type: "uuid", nullable: false),
                    DataApontamento = table.Column<DateOnly>(type: "date", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uuid", nullable: false),
                    DescricaoAtividade = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    HorasAlocadas = table.Column<decimal>(type: "numeric(3,1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_apontamentos_projeto", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "contas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    cnpj = table.Column<string>(type: "character varying(18)", maxLength: 18, nullable: false),
                    Nome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    RazaoSocial = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Endereco = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Bairro = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Cidade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cep = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Uf = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    telefone = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "organizacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    cnpj = table.Column<string>(type: "character varying(18)", maxLength: 18, nullable: false),
                    Nome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    RazaoSocial = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Endereco = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Bairro = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Cidade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cep = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Uf = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    telefone = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    PercentualImposto = table.Column<decimal>(type: "numeric(5,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organizacoes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "parceiros",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    cpf = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    TipoContrato = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Funcao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CustoHora = table.Column<decimal>(type: "numeric(16,2)", nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parceiros", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "planejamentos_projeto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParceiroId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustoHoraParceiro = table.Column<decimal>(type: "numeric(16,2)", nullable: true),
                    QuantidadeHorasParceiro = table.Column<int>(type: "integer", nullable: false),
                    CustoParceiroProjeto = table.Column<decimal>(type: "numeric(16,2)", nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_planejamentos_projeto", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "projetos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContaId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodigoProjeto = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Nome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GerenteResponsavelId = table.Column<Guid>(type: "uuid", nullable: false),
                    TipoProjeto = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CustoComercialPlanejado = table.Column<decimal>(type: "numeric(16,2)", nullable: false),
                    ValorVenda = table.Column<decimal>(type: "numeric(16,2)", nullable: false),
                    Impostos = table.Column<decimal>(type: "numeric(16,2)", nullable: false),
                    MargemPlanejada = table.Column<decimal>(type: "numeric(16,2)", nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_projetos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParceiroId = table.Column<Guid>(type: "uuid", nullable: true),
                    Nome = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    senha_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Perfil = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_apontamentos_projeto_OrganizacaoId",
                table: "apontamentos_projeto",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_apontamentos_projeto_ParceiroId_DataApontamento",
                table: "apontamentos_projeto",
                columns: new[] { "ParceiroId", "DataApontamento" });

            migrationBuilder.CreateIndex(
                name: "IX_apontamentos_projeto_ProjetoId",
                table: "apontamentos_projeto",
                column: "ProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_contas_cnpj",
                table: "contas",
                column: "cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contas_OrganizacaoId",
                table: "contas",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_organizacoes_cnpj",
                table: "organizacoes",
                column: "cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parceiros_cpf",
                table: "parceiros",
                column: "cpf",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parceiros_OrganizacaoId",
                table: "parceiros",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_planejamentos_projeto_OrganizacaoId",
                table: "planejamentos_projeto",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_planejamentos_projeto_ProjetoId_ParceiroId",
                table: "planejamentos_projeto",
                columns: new[] { "ProjetoId", "ParceiroId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_projetos_CodigoProjeto",
                table: "projetos",
                column: "CodigoProjeto",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_projetos_ContaId",
                table: "projetos",
                column: "ContaId");

            migrationBuilder.CreateIndex(
                name: "IX_projetos_OrganizacaoId",
                table: "projetos",
                column: "OrganizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_email",
                table: "usuarios",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_OrganizacaoId",
                table: "usuarios",
                column: "OrganizacaoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "apontamentos_projeto");

            migrationBuilder.DropTable(
                name: "contas");

            migrationBuilder.DropTable(
                name: "organizacoes");

            migrationBuilder.DropTable(
                name: "parceiros");

            migrationBuilder.DropTable(
                name: "planejamentos_projeto");

            migrationBuilder.DropTable(
                name: "projetos");

            migrationBuilder.DropTable(
                name: "usuarios");
        }
    }
}
