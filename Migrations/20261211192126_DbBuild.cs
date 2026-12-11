using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImobAPI.Migrations
{
    /// <inheritdoc />
    public partial class DbBuild : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnviosCobrancaEmail",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CobrancaId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Referencia = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Situacao = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IniciadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConcluidoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnviosCobrancaEmail", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EventosWebhookAsaas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdEventoAsaas = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Tipo = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IdCobrancaAsaas = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecebidoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProcessadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProximaTentativaEmUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosWebhookAsaas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProgressosEmailCobranca",
                columns: table => new
                {
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    UltimaReferencia = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgressosEmailCobranca", x => x.Tipo);
                });

            migrationBuilder.CreateTable(
                name: "TiposUsuario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposUsuario", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoId = table.Column<int>(type: "int", nullable: true),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Login = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Senha = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usuarios_TiposUsuario_TipoId",
                        column: x => x.TipoId,
                        principalTable: "TiposUsuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Finalidades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Finalidades", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Finalidades_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Intencoes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Intencoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Intencoes_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ModalidadesContrato",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModalidadesContrato", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModalidadesContrato_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ObjetosContrato",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObjetosContrato", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ObjetosContrato_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TiposCliente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposCliente", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TiposCliente_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TiposCobranca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposCobranca", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TiposCobranca_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TiposContrato",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposContrato", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TiposContrato_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TiposFoto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposFoto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TiposFoto_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TiposImovel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposImovel", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TiposImovel_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteAsaas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TipoClienteId = table.Column<int>(type: "int", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CpfCnpj = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Identidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OrgaoExpedidor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Nacionalidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Naturalidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EstadoCivil = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Profissao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Endereco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NumeroEndereco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Complemento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Bairro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Cep = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Agencia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Conta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CodBanco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Banco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Telefone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataNascimento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Clientes_TiposCliente_TipoClienteId",
                        column: x => x.TipoClienteId,
                        principalTable: "TiposCliente",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Clientes_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Imoveis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Descricao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Observacao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProprietarioId = table.Column<int>(type: "int", nullable: true),
                    TipoImovelId = table.Column<int>(type: "int", nullable: true),
                    FinalidadeId = table.Column<int>(type: "int", nullable: true),
                    IntencaoId = table.Column<int>(type: "int", nullable: true),
                    Cep = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Logradouro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Bairro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Cidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Pais = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Quartos = table.Column<int>(type: "int", nullable: false),
                    Banheiros = table.Column<int>(type: "int", nullable: false),
                    Vagas = table.Column<int>(type: "int", nullable: false),
                    Andar = table.Column<int>(type: "int", nullable: false),
                    Andares = table.Column<int>(type: "int", nullable: false),
                    Complemento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InscricaoIptu = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NumeroCbmerj = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Metragem = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorLocacao = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorVenda = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Condominio = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Iptu = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TaxaIncendio = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Foro = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Imoveis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Imoveis_Clientes_ProprietarioId",
                        column: x => x.ProprietarioId,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Imoveis_Finalidades_FinalidadeId",
                        column: x => x.FinalidadeId,
                        principalTable: "Finalidades",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Imoveis_Intencoes_IntencaoId",
                        column: x => x.IntencaoId,
                        principalTable: "Intencoes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Imoveis_TiposImovel_TipoImovelId",
                        column: x => x.TipoImovelId,
                        principalTable: "TiposImovel",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Imoveis_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Cobrancas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdCobrancaAsaas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReferenciaCobrancaAsaas = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true, collation: "Latin1_General_100_BIN2"),
                    EstadoCriacaoAsaas = table.Column<int>(type: "int", nullable: false),
                    DadosCriacaoAsaas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    ContratoId = table.Column<int>(type: "int", nullable: true),
                    TipoCobrancaId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LinkBoleto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NossoNumero = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Pago = table.Column<bool>(type: "bit", nullable: false),
                    DataPagamento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ComprovanteEnviado = table.Column<bool>(type: "bit", nullable: false),
                    Valor = table.Column<double>(type: "float", nullable: false),
                    valorLiquido = table.Column<double>(type: "float", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Vencimento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RepasseAutomatico = table.Column<bool>(type: "bit", nullable: false),
                    ContaRepasse1_Modalidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_TipoValor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_Valor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    ContaRepasse1_ChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_TipoChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_CodigoBanco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_NomeTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_CpfCnpjTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_DataNascimentoTitular = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContaRepasse1_Agencia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_Conta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_DigitoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_TipoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_Modalidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_TipoValor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_Valor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    ContaRepasse2_ChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_TipoChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_CodigoBanco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_NomeTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_CpfCnpjTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_DataNascimentoTitular = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContaRepasse2_Agencia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_Conta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_DigitoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_TipoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    SincronizadoAsaas = table.Column<bool>(type: "bit", nullable: false),
                    ErroSincronizacaoAsaas = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cobrancas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cobrancas_TiposCobranca_TipoCobrancaId",
                        column: x => x.TipoCobrancaId,
                        principalTable: "TiposCobranca",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Cobrancas_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Repasses",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CobrancaId = table.Column<int>(type: "int", nullable: false),
                    Destinatario = table.Column<int>(type: "int", nullable: false),
                    Origem = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DadosDestino = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReferenciaExterna = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IdTransferenciaAsaas = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Erro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ComprovanteUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SolicitanteId = table.Column<int>(type: "int", nullable: true),
                    CriadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Repasses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Repasses_Cobrancas_CobrancaId",
                        column: x => x.CobrancaId,
                        principalTable: "Cobrancas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Contratos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChaveCriacao = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true, collation: "Latin1_General_100_BIN2"),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IdDocumentoAutentique = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true, collation: "Latin1_General_100_BIN2"),
                    EnvioAutentiqueEmAndamento = table.Column<bool>(type: "bit", nullable: false),
                    Testemunha1 = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Testemunha2 = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Testemunha3 = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    ValorContrato = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RepasseAutomatico = table.Column<bool>(type: "bit", nullable: false),
                    ContaRepasse1_Modalidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_TipoValor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_Valor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    ContaRepasse1_ChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_TipoChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_CodigoBanco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_NomeTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_CpfCnpjTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_DataNascimentoTitular = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContaRepasse1_Agencia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_Conta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_DigitoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse1_TipoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_Modalidade = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_TipoValor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_Valor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    ContaRepasse2_ChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_TipoChavePix = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_CodigoBanco = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_NomeTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_CpfCnpjTitular = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_DataNascimentoTitular = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContaRepasse2_Agencia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_Conta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_DigitoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContaRepasse2_TipoConta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    TipoContratoId = table.Column<int>(type: "int", nullable: true),
                    ProprietarioId = table.Column<int>(type: "int", nullable: true),
                    Contratante1Id = table.Column<int>(type: "int", nullable: true),
                    Contratante2Id = table.Column<int>(type: "int", nullable: true),
                    Contratante3Id = table.Column<int>(type: "int", nullable: true),
                    Contratante4Id = table.Column<int>(type: "int", nullable: true),
                    FiadorId = table.Column<int>(type: "int", nullable: true),
                    Fiador2Id = table.Column<int>(type: "int", nullable: true),
                    ImovelId = table.Column<int>(type: "int", nullable: true),
                    ObjetoContratoId = table.Column<int>(type: "int", nullable: true),
                    ModalidadeContratoId = table.Column<int>(type: "int", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInicioVigencia = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PrazoMeses = table.Column<int>(type: "int", nullable: false),
                    Vencimento = table.Column<int>(type: "int", nullable: false),
                    DataFimVigencia = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PropostaSegFianca = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ApoliceSegFianca = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contratos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_Contratante1Id",
                        column: x => x.Contratante1Id,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_Contratante2Id",
                        column: x => x.Contratante2Id,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_Contratante3Id",
                        column: x => x.Contratante3Id,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_Contratante4Id",
                        column: x => x.Contratante4Id,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_Fiador2Id",
                        column: x => x.Fiador2Id,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_FiadorId",
                        column: x => x.FiadorId,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_ProprietarioId",
                        column: x => x.ProprietarioId,
                        principalTable: "Clientes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Imoveis_ImovelId",
                        column: x => x.ImovelId,
                        principalTable: "Imoveis",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_ModalidadesContrato_ModalidadeContratoId",
                        column: x => x.ModalidadeContratoId,
                        principalTable: "ModalidadesContrato",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_ObjetosContrato_ObjetoContratoId",
                        column: x => x.ObjetoContratoId,
                        principalTable: "ObjetosContrato",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_TiposContrato_TipoContratoId",
                        column: x => x.TipoContratoId,
                        principalTable: "TiposContrato",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Contratos_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DocumentosAutentique",
                columns: table => new
                {
                    IdDocumentoAutentique = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ContratoId = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Sandbox = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConcluidoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UltimaSincronizacaoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentosAutentique", x => x.IdDocumentoAutentique);
                    table.UniqueConstraint("AK_DocumentosAutentique_ContratoId_IdDocumentoAutentique", x => new { x.ContratoId, x.IdDocumentoAutentique });
                    table.ForeignKey(
                        name: "FK_DocumentosAutentique_Contratos_ContratoId",
                        column: x => x.ContratoId,
                        principalTable: "Contratos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReajustesAluguel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContratoId = table.Column<int>(type: "int", nullable: false),
                    DataBase = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PercentualIpca = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    PercentualIgpm = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    IndiceAplicado = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PercentualAplicado = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    ValorContratoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorContratoNovo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CobrancasReajustadas = table.Column<int>(type: "int", nullable: false),
                    CobrancasComErroAsaas = table.Column<int>(type: "int", nullable: false),
                    DataExecucao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReajustesAluguel", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReajustesAluguel_Contratos_ContratoId",
                        column: x => x.ContratoId,
                        principalTable: "Contratos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Vistorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    Nome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContratoId = table.Column<int>(type: "int", nullable: true),
                    ImovelId = table.Column<int>(type: "int", nullable: true),
                    DataVistoria = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataEntregaChaves = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vistorias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vistorias_Contratos_ContratoId",
                        column: x => x.ContratoId,
                        principalTable: "Contratos",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Vistorias_Imoveis_ImovelId",
                        column: x => x.ImovelId,
                        principalTable: "Imoveis",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Vistorias_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SignatariosAutentique",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdDocumentoAutentique = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PublicIdAutentique = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ClienteId = table.Column<int>(type: "int", nullable: true),
                    Nome = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Telefone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Acao = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    CriadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VisualizadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AssinadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RecusadoEmUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignatariosAutentique", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SignatariosAutentique_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SignatariosAutentique_DocumentosAutentique_IdDocumentoAutentique",
                        column: x => x.IdDocumentoAutentique,
                        principalTable: "DocumentosAutentique",
                        principalColumn: "IdDocumentoAutentique",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Fotos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImovelId = table.Column<int>(type: "int", nullable: true),
                    NomeArquivo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TipoFotoId = table.Column<int>(type: "int", nullable: true),
                    Bin = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    CadastradorId = table.Column<int>(type: "int", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataInativacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Principal = table.Column<bool>(type: "bit", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    VistoriaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Fotos_Imoveis_ImovelId",
                        column: x => x.ImovelId,
                        principalTable: "Imoveis",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Fotos_TiposFoto_TipoFotoId",
                        column: x => x.TipoFotoId,
                        principalTable: "TiposFoto",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Fotos_Usuarios_CadastradorId",
                        column: x => x.CadastradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Fotos_Vistorias_VistoriaId",
                        column: x => x.VistoriaId,
                        principalTable: "Vistorias",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_CadastradorId",
                table: "Clientes",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_TipoClienteId",
                table: "Clientes",
                column: "TipoClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Cobrancas_CadastradorId",
                table: "Cobrancas",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Cobrancas_ContratoId",
                table: "Cobrancas",
                column: "ContratoId");

            migrationBuilder.CreateIndex(
                name: "IX_Cobrancas_ReferenciaCobrancaAsaas",
                table: "Cobrancas",
                column: "ReferenciaCobrancaAsaas",
                unique: true,
                filter: "[ReferenciaCobrancaAsaas] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Cobrancas_TipoCobrancaId",
                table: "Cobrancas",
                column: "TipoCobrancaId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_CadastradorId",
                table: "Contratos",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_ChaveCriacao",
                table: "Contratos",
                column: "ChaveCriacao",
                unique: true,
                filter: "[ChaveCriacao] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_Contratante1Id",
                table: "Contratos",
                column: "Contratante1Id");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_Contratante2Id",
                table: "Contratos",
                column: "Contratante2Id");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_Contratante3Id",
                table: "Contratos",
                column: "Contratante3Id");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_Contratante4Id",
                table: "Contratos",
                column: "Contratante4Id");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_Fiador2Id",
                table: "Contratos",
                column: "Fiador2Id");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_FiadorId",
                table: "Contratos",
                column: "FiadorId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_Id_IdDocumentoAutentique",
                table: "Contratos",
                columns: new[] { "Id", "IdDocumentoAutentique" });

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_ImovelId",
                table: "Contratos",
                column: "ImovelId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_ModalidadeContratoId",
                table: "Contratos",
                column: "ModalidadeContratoId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_ObjetoContratoId",
                table: "Contratos",
                column: "ObjetoContratoId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_ProprietarioId",
                table: "Contratos",
                column: "ProprietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_TipoContratoId",
                table: "Contratos",
                column: "TipoContratoId");

            migrationBuilder.CreateIndex(
                name: "IX_EnviosCobrancaEmail_CobrancaId_Tipo_Referencia",
                table: "EnviosCobrancaEmail",
                columns: new[] { "CobrancaId", "Tipo", "Referencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventosWebhookAsaas_IdEventoAsaas",
                table: "EventosWebhookAsaas",
                column: "IdEventoAsaas",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Finalidades_CadastradorId",
                table: "Finalidades",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Fotos_CadastradorId",
                table: "Fotos",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Fotos_ImovelId",
                table: "Fotos",
                column: "ImovelId");

            migrationBuilder.CreateIndex(
                name: "IX_Fotos_TipoFotoId",
                table: "Fotos",
                column: "TipoFotoId");

            migrationBuilder.CreateIndex(
                name: "IX_Fotos_VistoriaId",
                table: "Fotos",
                column: "VistoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Imoveis_CadastradorId",
                table: "Imoveis",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Imoveis_FinalidadeId",
                table: "Imoveis",
                column: "FinalidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_Imoveis_IntencaoId",
                table: "Imoveis",
                column: "IntencaoId");

            migrationBuilder.CreateIndex(
                name: "IX_Imoveis_ProprietarioId",
                table: "Imoveis",
                column: "ProprietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Imoveis_TipoImovelId",
                table: "Imoveis",
                column: "TipoImovelId");

            migrationBuilder.CreateIndex(
                name: "IX_Intencoes_CadastradorId",
                table: "Intencoes",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_ModalidadesContrato_CadastradorId",
                table: "ModalidadesContrato",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_ObjetosContrato_CadastradorId",
                table: "ObjetosContrato",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_ReajustesAluguel_ContratoId_DataBase",
                table: "ReajustesAluguel",
                columns: new[] { "ContratoId", "DataBase" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Repasses_CobrancaId_Destinatario",
                table: "Repasses",
                columns: new[] { "CobrancaId", "Destinatario" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Repasses_IdTransferenciaAsaas",
                table: "Repasses",
                column: "IdTransferenciaAsaas",
                unique: true,
                filter: "[IdTransferenciaAsaas] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Repasses_ReferenciaExterna",
                table: "Repasses",
                column: "ReferenciaExterna",
                unique: true,
                filter: "[ReferenciaExterna] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SignatariosAutentique_ClienteId",
                table: "SignatariosAutentique",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_SignatariosAutentique_IdDocumentoAutentique_PublicIdAutentique",
                table: "SignatariosAutentique",
                columns: new[] { "IdDocumentoAutentique", "PublicIdAutentique" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiposCliente_CadastradorId",
                table: "TiposCliente",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposCobranca_CadastradorId",
                table: "TiposCobranca",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposContrato_CadastradorId",
                table: "TiposContrato",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposFoto_CadastradorId",
                table: "TiposFoto",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposImovel_CadastradorId",
                table: "TiposImovel",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_TipoId",
                table: "Usuarios",
                column: "TipoId");

            migrationBuilder.CreateIndex(
                name: "IX_Vistorias_CadastradorId",
                table: "Vistorias",
                column: "CadastradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Vistorias_ContratoId",
                table: "Vistorias",
                column: "ContratoId");

            migrationBuilder.CreateIndex(
                name: "IX_Vistorias_ImovelId",
                table: "Vistorias",
                column: "ImovelId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cobrancas_Contratos_ContratoId",
                table: "Cobrancas",
                column: "ContratoId",
                principalTable: "Contratos",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Contratos_DocumentosAutentique_Id_IdDocumentoAutentique",
                table: "Contratos",
                columns: new[] { "Id", "IdDocumentoAutentique" },
                principalTable: "DocumentosAutentique",
                principalColumns: new[] { "ContratoId", "IdDocumentoAutentique" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clientes_TiposCliente_TipoClienteId",
                table: "Clientes");

            migrationBuilder.DropForeignKey(
                name: "FK_Clientes_Usuarios_CadastradorId",
                table: "Clientes");

            migrationBuilder.DropForeignKey(
                name: "FK_Contratos_Usuarios_CadastradorId",
                table: "Contratos");

            migrationBuilder.DropForeignKey(
                name: "FK_Finalidades_Usuarios_CadastradorId",
                table: "Finalidades");

            migrationBuilder.DropForeignKey(
                name: "FK_Imoveis_Usuarios_CadastradorId",
                table: "Imoveis");

            migrationBuilder.DropForeignKey(
                name: "FK_Intencoes_Usuarios_CadastradorId",
                table: "Intencoes");

            migrationBuilder.DropForeignKey(
                name: "FK_ModalidadesContrato_Usuarios_CadastradorId",
                table: "ModalidadesContrato");

            migrationBuilder.DropForeignKey(
                name: "FK_ObjetosContrato_Usuarios_CadastradorId",
                table: "ObjetosContrato");

            migrationBuilder.DropForeignKey(
                name: "FK_TiposContrato_Usuarios_CadastradorId",
                table: "TiposContrato");

            migrationBuilder.DropForeignKey(
                name: "FK_TiposImovel_Usuarios_CadastradorId",
                table: "TiposImovel");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentosAutentique_Contratos_ContratoId",
                table: "DocumentosAutentique");

            migrationBuilder.DropTable(
                name: "EnviosCobrancaEmail");

            migrationBuilder.DropTable(
                name: "EventosWebhookAsaas");

            migrationBuilder.DropTable(
                name: "Fotos");

            migrationBuilder.DropTable(
                name: "ProgressosEmailCobranca");

            migrationBuilder.DropTable(
                name: "ReajustesAluguel");

            migrationBuilder.DropTable(
                name: "Repasses");

            migrationBuilder.DropTable(
                name: "SignatariosAutentique");

            migrationBuilder.DropTable(
                name: "TiposFoto");

            migrationBuilder.DropTable(
                name: "Vistorias");

            migrationBuilder.DropTable(
                name: "Cobrancas");

            migrationBuilder.DropTable(
                name: "TiposCobranca");

            migrationBuilder.DropTable(
                name: "TiposCliente");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "TiposUsuario");

            migrationBuilder.DropTable(
                name: "Contratos");

            migrationBuilder.DropTable(
                name: "DocumentosAutentique");

            migrationBuilder.DropTable(
                name: "Imoveis");

            migrationBuilder.DropTable(
                name: "ModalidadesContrato");

            migrationBuilder.DropTable(
                name: "ObjetosContrato");

            migrationBuilder.DropTable(
                name: "TiposContrato");

            migrationBuilder.DropTable(
                name: "Clientes");

            migrationBuilder.DropTable(
                name: "Finalidades");

            migrationBuilder.DropTable(
                name: "Intencoes");

            migrationBuilder.DropTable(
                name: "TiposImovel");
        }
    }
}
