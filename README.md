# MicroservicoPedidos

Projeto portfolio para estudo da vaga .NET Microserviços — demonstra gRPC/Protobuf, Redis, Kafka, EF Core 10 + PostgreSQL, Clean Architecture, CQRS/MediatR, Polly, OpenTelemetry, Serilog e JWT.

## Arquitetura

```
Cliente gRPC
    │
    ▼
Pedidos.Api (gRPC server)
    ├── MediatR (CQRS)
    ├── PostgreSQL (EF Core 10 + Npgsql)
    ├── Redis (cache-aside)
    ├── Kafka (evento PedidoCriado)
    └── gRPC client → Catalogo.Api (Polly resilience)
```

## Stack

| Camada | Tecnologia |
|--------|------------|
| Runtime | .NET 10 |
| APIs | gRPC + Protobuf |
| Arquitetura | Clean Architecture, CQRS, MediatR |
| Persistência | EF Core 10, PostgreSQL |
| Cache | Redis (StackExchange.Redis) |
| Mensageria | Kafka (Confluent) |
| Resiliência | Polly (StandardResilienceHandler) |
| Observabilidade | OpenTelemetry + Serilog |
| Testes | xUnit, Moq, FluentAssertions, coverlet |

## Executar localmente

### Pré-requisitos

- .NET 10 SDK
- Docker Desktop

### Com Docker Compose (recomendado)

```bash
docker compose up --build
```

Serviços:
- **Pedidos.Api** — `localhost:5100` (gRPC)
- **Catalogo.Api** — `localhost:5101` (gRPC)
- PostgreSQL — `localhost:5432`
- Redis — `localhost:6379`
- Kafka — `localhost:9092`

### Sem Docker

```bash
# Terminal 1 — infra
docker compose up postgres redis zookeeper kafka

# Terminal 2 — catálogo
dotnet run --project src/Catalogo/Catalogo.Api

# Terminal 3 — pedidos
dotnet run --project src/Pedidos/Pedidos.Api
```

## Testar gRPC

Use [grpcurl](https://github.com/fullstorydev/grpcurl):

```bash
# Listar serviços
grpcurl -plaintext localhost:5100 list

# Obter produto (catálogo)
grpcurl -plaintext -d '{"id":"prod-001"}' localhost:5101 catalogo.v1.ProdutoService/ObterProduto

# Criar pedido
grpcurl -plaintext -d '{
  "cliente_id": "cliente-1",
  "itens": [{"produto_id": "prod-001", "quantidade": 2}],
  "endereco": {"rua": "Rua A", "cidade": "São Paulo", "cep": "01310100"}
}' localhost:5100 pedidos.v1.PedidoService/CriarPedido
```

## Testes

```bash
dotnet test --collect:"XPlat Code Coverage"
```

## Documentação de estudo

Consulte [docs/ESTUDO.md](docs/ESTUDO.md) para resumo completo, mapeamento de skills e perguntas de entrevista.

## Estrutura do projeto

```
src/
├── Shared/
│   ├── MicroservicoPedidos.Contracts/   # .proto (gRPC)
│   └── MicroservicoPedidos.Domain/      # Entidades e interfaces
├── Pedidos/
│   ├── Pedidos.Application/             # CQRS (MediatR)
│   ├── Pedidos.Infrastructure/          # EF, Redis, Kafka, gRPC client
│   └── Pedidos.Api/                     # gRPC server
└── Catalogo/
    └── Catalogo.Api/                    # gRPC server (produtos)
tests/
└── Pedidos.Tests/
docs/
└── ESTUDO.md
```
