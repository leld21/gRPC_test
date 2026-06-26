using MicroservicoPedidos.Contracts.Catalogo.V1;
using MicroservicoPedidos.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Infrastructure.Caching;
using Pedidos.Infrastructure.Grpc;
using Pedidos.Infrastructure.Messaging;
using Pedidos.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? "Host=localhost;Port=5432;Database=pedidos;Username=postgres;Password=postgres";

        services.AddDbContext<PedidosDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(PedidosDbContext).Assembly.FullName)));

        var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);

        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));

        services.AddScoped<IPedidoRepository, PedidoRepository>();
        services.AddScoped<IPedidoCache, PedidoRedisCache>();
        services.AddSingleton<IPedidoEventPublisher, KafkaPedidoEventPublisher>();

        var catalogoUrl = configuration["Catalogo:GrpcUrl"] ?? "http://localhost:5101";
        services.AddGrpcClient<ProdutoService.ProdutoServiceClient>(options =>
        {
            options.Address = new Uri(catalogoUrl);
        })
        .AddStandardResilienceHandler();

        services.AddScoped<ICatalogoGrpcClient, CatalogoGrpcClient>();

        if (configuration.GetValue("Kafka:EnableConsumer", false))
            services.AddHostedService<KafkaPedidoCriadoConsumer>();

        return services;
    }
}
