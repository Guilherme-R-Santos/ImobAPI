using ImobAPI.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using BCrypt.Net;
using static BCrypt.Net.BCrypt;
using ImobAPI.Entities;
using ImobAPI.Integrations.Asaas;
using ImobAPI.Integrations.Email;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

// Add services to the container.
builder.Services.AddDbContext<ImobContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ConexaoPadrao"))
    .UseSeeding((Context, _) =>
     {
         var imobContext = (ImobContext)Context;
         if (!imobContext.TiposUsuario.Any())
         {
             imobContext.TiposUsuario.Add(new ImobAPI.Entities.TipoUsuario
             {
                 Nome = "Administrador",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposUsuario.Add(new ImobAPI.Entities.TipoUsuario
             {
                 Nome = "Corretor",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if (!imobContext.Usuarios.Any())
         {
             var adminTipo = imobContext.TiposUsuario.FirstOrDefault(t => t.Nome == "Administrador");
             imobContext.Usuarios.Add(new ImobAPI.Entities.Usuario
             {
                 Nome = "Admin",
                 Tipo = adminTipo,
                 Login = "admin",
                 Email = "",
                 Senha = HashPassword("admin", 12),
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if (!imobContext.TiposCliente.Any())
         {
             imobContext.TiposCliente.Add(new ImobAPI.Entities.TipoCliente
             {
                 Nome = "Proprietário",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposCliente.Add(new ImobAPI.Entities.TipoCliente
             {
                 Nome = "Fiador",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposCliente.Add(new ImobAPI.Entities.TipoCliente
             {
                 Nome = "Locatário",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if (!imobContext.Finalidades.Any())
         {
             imobContext.Finalidades.Add(new ImobAPI.Entities.Finalidade
             {
                 Nome = "Comercial",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.Finalidades.Add(new ImobAPI.Entities.Finalidade
             {
                 Nome = "Residencial",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if (!imobContext.TiposImovel.Any())
         {
             imobContext.TiposImovel.Add(new ImobAPI.Entities.TipoImovel
             {
                 Nome = "Apartamento",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposImovel.Add(new ImobAPI.Entities.TipoImovel
             {
                 Nome = "Casa",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposImovel.Add(new ImobAPI.Entities.TipoImovel
             {
                 Nome = "Loja",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposImovel.Add(new ImobAPI.Entities.TipoImovel
             {
                 Nome = "Galpão",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if (!imobContext.Intencoes.Any())
         {
             imobContext.Intencoes.Add(new ImobAPI.Entities.Intencao
             {
                 Nome = "Venda",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.Intencoes.Add(new ImobAPI.Entities.Intencao
             {
                 Nome = "Locação",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.Intencoes.Add(new ImobAPI.Entities.Intencao
             {
                 Nome = "Venda/Locação",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if(!imobContext.TiposFoto.Any())
         {
             imobContext.TiposFoto.Add(new ImobAPI.Entities.TipoFoto
             {
                 Nome = "Anúncio",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposFoto.Add(new ImobAPI.Entities.TipoFoto
             {
                 Nome = "Vistoria",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
         }
         if(!imobContext.TiposContrato.Any())
         {
             imobContext.TiposContrato.Add(new ImobAPI.Entities.TipoContrato
             {
                 Nome = "Compra/Venda",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposContrato.Add(new ImobAPI.Entities.TipoContrato
             {
                 Nome = "Locação",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if(!imobContext.ObjetosContrato.Any())
         {
             imobContext.ObjetosContrato.Add(new ImobAPI.Entities.ObjetoContrato
             {
                 Nome = "Comercial",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.ObjetosContrato.Add(new ImobAPI.Entities.ObjetoContrato
             {
                 Nome = "Residencial",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if(!imobContext.ModalidadesContrato.Any())
         {
             imobContext.ModalidadesContrato.Add(new ImobAPI.Entities.ModalidadeContrato
             {
                 Nome = "Caução",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.ModalidadesContrato.Add(new ImobAPI.Entities.ModalidadeContrato
             {
                 Nome = "Depósito",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.ModalidadesContrato.Add(new ImobAPI.Entities.ModalidadeContrato
             {
                 Nome = "Fiador",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.ModalidadesContrato.Add(new ImobAPI.Entities.ModalidadeContrato
             {
                 Nome = "Seguro Fiança",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
         if (!imobContext.TiposCobranca.Any())
         {
             imobContext.TiposCobranca.Add(new ImobAPI.Entities.TipoCobranca
             {
                 Nome = "Boleto",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposCobranca.Add(new ImobAPI.Entities.TipoCobranca
             {
                 Nome = "Pix",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposCobranca.Add(new ImobAPI.Entities.TipoCobranca
             {
                 Nome = "Cartão",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.TiposCobranca.Add(new ImobAPI.Entities.TipoCobranca
             {
                 Nome = "TED",
                 Ativo = true,
                 DataCadastro = DateTime.Now
             });
             imobContext.SaveChanges();
         }
     }));

builder.Services.AddHttpClient<IAsaasService, AsaasService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Asaas:BaseUrl"]!.TrimEnd('/') + "/");
    client.DefaultRequestHeaders.Add("access_token", builder.Configuration["Asaas:ApiKey"]);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.DefaultRequestHeaders.Add("User-Agent", "ImobAPI");
});

builder.Services.AddHttpClient<ImobAPI.Integrations.Autentique.AutentiqueService>();
builder.Services.AddHttpClient("AutentiqueDownload")
    .RemoveAllLoggers()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient("AsaasRepasse", client => RepasseAcesso.ConfigurarCliente(client, builder.Configuration))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<RepasseService>();
builder.Services.AddHostedService<RepasseWorker>();

builder.Services.Configure<ImobAPI.Integrations.Reajuste.ReajusteOptions>(builder.Configuration.GetSection("ReajusteAluguel"));
builder.Services.AddHttpClient<ImobAPI.Integrations.Reajuste.BancoCentralIndicesService>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddScoped<ImobAPI.Integrations.Reajuste.ReajusteAluguelRunner>();
builder.Services.AddHostedService<ImobAPI.Integrations.Reajuste.ReajusteAluguelJob>();

builder.Services.AddHostedService<AsaasWebhookProcessor>();
builder.Services.Configure<EmailCobrancaOptions>(builder.Configuration.GetSection("EmailCobranca"));
builder.Services.AddScoped<IEmailCobrancaSender, GmailCobrancaSender>();
builder.Services.AddScoped<CobrancaEmailJobRunner>();
builder.Services.AddScoped<CobrancaEmailRecuperacao>();
builder.Services.AddHostedService<CobrancaMensalEmailJob>();
builder.Services.AddHostedService<CobrancaVencimentoEmailJob>();

builder.Services.AddHttpContextAccessor();
builder.Services.ConfigureOptions<RepasseJsonOptions>();
builder.Services.AddControllers();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]) || builder.Configuration["Jwt:Key"]!.Length < 32
                        ? throw new InvalidOperationException("Jwt:Key não configurada ou com menos de 32 caracteres.")
                        : builder.Configuration["Jwt:Key"]!
                )
            ),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Insira o token JWT. Exemplo: eyJhbGciOi..."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document, null),
            new List<string>()
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
