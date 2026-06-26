using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Pedidos.Infrastructure.Messaging;

/// <summary>
/// Consumer Kafka de exemplo — mapeamento RabbitMQ → Kafka.
/// RabbitMQ: exchange + queue + routing key | Kafka: topic + partition + consumer group + offset
/// </summary>
public class KafkaPedidoCriadoConsumer : BackgroundService
{
    private readonly ILogger<KafkaPedidoCriadoConsumer> _logger;
    private readonly string _bootstrapServers;
    private readonly string _topic;

    public KafkaPedidoCriadoConsumer(
        IConfiguration configuration,
        ILogger<KafkaPedidoCriadoConsumer> logger)
    {
        _logger = logger;
        _bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
        _topic = configuration["Kafka:PedidoCriadoTopic"] ?? "pedido.criado";
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);

    private void ConsumeLoop(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _bootstrapServers,
            GroupId = "pedidos-notificacao",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };

        try
        {
            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(_topic);
            _logger.LogInformation("Kafka consumer inscrito no tópico {Topic}", _topic);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(stoppingToken);
                    _logger.LogInformation(
                        "Evento recebido — Partition: {Partition}, Offset: {Offset}, Key: {Key}",
                        result.Partition, result.Offset, result.Message.Key);
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Erro ao consumir mensagem Kafka");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Kafka consumer não iniciado (broker indisponível)");
        }
    }
}
