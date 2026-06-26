using Confluent.Kafka;
using MicroservicoPedidos.Domain.Entities;
using MicroservicoPedidos.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Pedidos.Infrastructure.Messaging;

public class KafkaOptions
{
    public const string SectionName = "Kafka";
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string PedidoCriadoTopic { get; set; } = "pedido.criado";
}

public class KafkaPedidoEventPublisher(
    IOptions<KafkaOptions> options,
    ILogger<KafkaPedidoEventPublisher> logger) : IPedidoEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer = new ProducerBuilder<string, string>(
        new ProducerConfig { BootstrapServers = options.Value.BootstrapServers })
        .Build();

    public async Task PublicarPedidoCriadoAsync(Pedido pedido, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(new
        {
            pedido.Id,
            pedido.ClienteId,
            pedido.Status,
            pedido.CriadoEm,
            Itens = pedido.Itens.Select(i => new { i.ProdutoId, i.Quantidade, i.PrecoUnitario })
        });

        try
        {
            await _producer.ProduceAsync(options.Value.PedidoCriadoTopic, new Message<string, string>
            {
                Key = pedido.Id.ToString(),
                Value = payload
            }, cancellationToken);

            logger.LogInformation("Evento PedidoCriado publicado no Kafka para {PedidoId}", pedido.Id);
        }
        catch (ProduceException<string, string> ex)
        {
            logger.LogError(ex, "Falha ao publicar evento PedidoCriado para {PedidoId}", pedido.Id);
            throw;
        }
    }

    public void Dispose() => _producer.Dispose();
}
