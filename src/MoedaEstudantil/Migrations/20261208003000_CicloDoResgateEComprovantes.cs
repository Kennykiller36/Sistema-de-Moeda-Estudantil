using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoedaEstudantil.Persistencia;

#nullable disable

namespace MoedaEstudantil.Migrations
{
    [DbContext(typeof(MoedaEstudantilContext))]
    [Migration("20261208003000_CicloDoResgateEComprovantes")]
    public partial class CicloDoResgateEComprovantes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "estado",
                table: "cupom",
                type: "TEXT",
                maxLength: 30,
                nullable: false,
                defaultValue: "AGUARDANDOUTILIZACAO");

            migrationBuilder.AddColumn<DateTime>(
                name: "data_validade",
                table: "cupom",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "categoria",
                table: "vantagem",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "RESTAURANTE");

            migrationBuilder.AddColumn<string>(
                name: "detalhe_beneficio",
                table: "vantagem",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "orientacao",
                table: "vantagem",
                type: "TEXT",
                maxLength: 300,
                nullable: false,
                defaultValue: "Apresente o código no estabelecimento.");

            migrationBuilder.AddColumn<long>(
                name: "origem_id",
                table: "transacao",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE cupom
                SET estado = 'CONFIRMADO'
                WHERE utilizado = 1;
                """);

            migrationBuilder.Sql("""
                UPDATE cupom
                SET data_validade = datetime(data_geracao, '+30 days')
                WHERE data_geracao > '0002-01-01';
                """);

            migrationBuilder.Sql("""
                UPDATE vantagem
                SET detalhe_beneficio = substr(descricao, 1, 200)
                WHERE detalhe_beneficio = '';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_transacao_origem_id",
                table: "transacao",
                column: "origem_id");

            migrationBuilder.CreateTable(
                name: "comprovante",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    cupom_id = table.Column<long>(type: "INTEGER", nullable: false),
                    situacao = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    desconto = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    estabelecimento = table.Column<string>(type: "TEXT", maxLength: 160, nullable: true),
                    orientacao_uso = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    valor_beneficio = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    identificacao_aluno = table.Column<string>(type: "TEXT", maxLength: 240, nullable: true),
                    produto = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    retirada = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_comprovante", x => x.id);
                    table.ForeignKey(
                        name: "FK_comprovante_cupom_cupom_id",
                        column: x => x.cupom_id,
                        principalTable: "cupom",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_comprovante_cupom_id",
                table: "comprovante",
                column: "cupom_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "comprovante");

            migrationBuilder.DropIndex(
                name: "IX_transacao_origem_id",
                table: "transacao");

            migrationBuilder.DropColumn(name: "origem_id", table: "transacao");
            migrationBuilder.DropColumn(name: "categoria", table: "vantagem");
            migrationBuilder.DropColumn(name: "detalhe_beneficio", table: "vantagem");
            migrationBuilder.DropColumn(name: "orientacao", table: "vantagem");
            migrationBuilder.DropColumn(name: "estado", table: "cupom");
            migrationBuilder.DropColumn(name: "data_validade", table: "cupom");
        }
    }
}
