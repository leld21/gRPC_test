using Catalogo.Api.Grpc;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();
builder.Services.AddGrpc();

var app = builder.Build();

app.UseSerilogRequestLogging();
app.MapGrpcService<ProdutoGrpcService>();
app.MapGet("/", () => "Catalogo.Api — comunicação via gRPC.");

app.Run();

public partial class Program;
