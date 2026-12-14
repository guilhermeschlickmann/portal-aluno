using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PortalAluno.Migrations
{
    /// <inheritdoc />
    public partial class AddProcessos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tipos_processo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    RequerDocumento = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipos_processo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "processos_aluno",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TicketCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    AlunoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TipoProcessoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    UrlDocumento = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DadosFormularioJson = table.Column<string>(type: "jsonb", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DataAbertura = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataResposta = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ParecerAtendente = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AtendenteId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processos_aluno", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processos_aluno_alunos_AlunoId",
                        column: x => x.AlunoId,
                        principalTable: "alunos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_processos_aluno_atendentes_AtendenteId",
                        column: x => x.AtendenteId,
                        principalTable: "atendentes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_processos_aluno_tipos_processo_TipoProcessoId",
                        column: x => x.TipoProcessoId,
                        principalTable: "tipos_processo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "tipos_processo",
                columns: new[] { "Id", "Descricao", "Nome", "RequerDocumento" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111111"), "Registro de horas extracurriculares", "Atividades Complementares", true },
                    { new Guid("22222222-2222-2222-2222-222222222222"), "Solicitação de trancamento", "Trancamento de Matrícula", false }
                });

            migrationBuilder.CreateIndex(
                name: "IX_processos_aluno_AlunoId",
                table: "processos_aluno",
                column: "AlunoId");

            migrationBuilder.CreateIndex(
                name: "IX_processos_aluno_AtendenteId",
                table: "processos_aluno",
                column: "AtendenteId");

            migrationBuilder.CreateIndex(
                name: "IX_processos_aluno_TipoProcessoId",
                table: "processos_aluno",
                column: "TipoProcessoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "processos_aluno");

            migrationBuilder.DropTable(
                name: "tipos_processo");
        }
    }
}
