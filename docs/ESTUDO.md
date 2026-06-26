# Resumo de Estudo — Vaga .NET Microserviços

Guia prático baseado no projeto **MicroservicoPedidos** e nos requisitos da vaga.

---

## Seu perfil vs. a vaga

| Área | Seu nível | O que falar na entrevista |
|------|-----------|---------------------------|
| C#, .NET, Clean Arch, MediatR/CQRS | **Forte** | Handlers testáveis, separação de camadas |
| xUnit, Moq | **Forte** | FluentAssertions e coverlet como extensão natural |
| RabbitMQ | **Forte** | Mapeie para Kafka (tópico, partition, consumer group) |
| Datadog | **Forte** | Mesmo modelo mental do OpenTelemetry (traces, metrics) |
| Azure DevOps | **Forte** | Mesmos conceitos de GitHub Actions + GitOps |
| SQL Server + EF | **Forte** | Migração mental para PostgreSQL/Npgsql |
| MongoDB | **Forte** | Útil para JSON columns no Postgres (EF 10) |
| Hangfire | **Forte** | Background jobs — diferente de mensageria |
| **gRPC / Protobuf** | Gap → **praticado** | Ver seção 1 e código em `Contracts/Protos/` |
| **Redis** | Teórico → **praticado** | Ver seção 2 e `PedidoRedisCache.cs` |

---

## 1. gRPC + Protobuf

### Conceitos essenciais

- **gRPC** = RPC sobre HTTP/2 com contratos **Protocol Buffers (.proto)**
- Serialização binária, tipagem forte, ideal para **service-to-service**
- **REST** = browser-friendly, human-readable | **gRPC** = interno, alta performance

### Onde ver no projeto

| Arquivo | O que demonstra |
|---------|-----------------|
| `src/Shared/MicroservicoPedidos.Contracts/Protos/pedidos/v1/pedidos.proto` | Contrato versionado, `reserved`, server streaming |
| `src/Shared/MicroservicoPedidos.Contracts/Protos/catalogo/v1/catalogo.proto` | Segundo serviço, package v1 |
| `src/Pedidos/Pedidos.Api/Grpc/PedidoGrpcService.cs` | Unary + streaming, RpcException |
| `src/Catalogo/Catalogo.Api/Grpc/ProdutoGrpcService.cs` | gRPC server simples |
| `src/Pedidos/Pedidos.Infrastructure/Grpc/CatalogoGrpcClient.cs` | gRPC client com deadline |
| `src/Pedidos/Pedidos.Api/Grpc/Interceptors.cs` | Logging + JWT via metadata |

### Regra de ouro do Protobuf

O wire format usa **tags numéricas**, não nomes. Mudar tag = breaking change.

```protobuf
message PedidoResponse {
  string id = 1;
  string status = 2;
  reserved 3;              // campo removido — tag reservada
  reserved "campo_antigo";
}
```

### Tipos de chamada

| Tipo | Fluxo | Exemplo no projeto |
|------|-------|-------------------|
| Unary | 1 req → 1 resp | `ObterPedido`, `CriarPedido` |
| Server streaming | 1 req → N resp | `ListarPedidos`, `ListarProdutos` |
| Client streaming | N req → 1 resp | — |
| Bidirectional | N ↔ N | — |

### Versionamento

**Não-breaking:** adicionar campos com novas tags, novos RPCs, `reserved` para removidos.

**Breaking:** renomear/remover campos, mudar tipo, remover RPCs.

**Produção:** `package pedidos.v1` / `pedidos.v2` — hospedar ambas em paralelo.

### Tratamento de erros

```csharp
// Erro simples
throw new RpcException(new Grpc.Core.Status(StatusCode.NotFound, "Pedido não encontrado"));

// Rich error (validação) — Google.Rpc.Status + BadRequest
var status = new Google.Rpc.Status
{
    Code = (int)Code.InvalidArgument,
    Message = "Erro de validação",
    Details = { Any.Pack(new BadRequest { FieldViolations = { ... } }) }
};
throw status.ToRpcException(); // extensão em Grpc.Core (pacote Grpc.StatusProto)
```

**Status codes mais usados:** `InvalidArgument`, `NotFound`, `AlreadyExists`, `PermissionDenied`, `Unauthenticated`, `DeadlineExceeded`, `Unavailable`, `Internal`.

### Boas práticas

1. Contrato `.proto` em lib compartilhada (server + clients)
2. `AddGrpcClient<T>()` com factory — reutilizar channel
3. Sempre propagar **deadlines** (`DateTime.UtcNow.AddSeconds(5)`)
4. Token JWT via **metadata** (`Authorization: Bearer {token}`)
5. TLS obrigatório em produção

---

## 2. Redis

### Padrão cache-aside (implementado)

```
1. Busca Redis → hit? retorna
2. Miss → busca PostgreSQL → grava Redis com TTL → retorna
3. Update/Delete → remove chave do Redis (delete on write)
```

**Código:** `src/Pedidos/Pedidos.Infrastructure/Caching/PedidoRedisCache.cs`

```csharp
// Chave com namespace
private static string CacheKey(Guid id) => $"pedidos:{id}";

// TTL obrigatório — 10 minutos
AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
```

### Estratégias de invalidação

| Estratégia | Quando usar | Implementado? |
|------------|-------------|---------------|
| TTL fixo | Dados toleram stale | Sim (10 min) |
| Delete on write | Após update/delete | Sim (`CancelarPedido`) |
| Pub/Sub | Múltiplas instâncias | Não (avançado) |
| Cache stampede protection | Alta concorrência no miss | Lock distribuído (RedLock) |

### Pergunta clássica: cache stampede

Quando muitas requisições simultâneas dão miss no cache e todas vão ao DB. Solução: lock distribuído (RedLock) ou pre-warm.

---

## 3. Kafka (mapeamento do seu RabbitMQ)

| RabbitMQ (você) | Kafka (vaga) |
|-----------------|--------------|
| Exchange + Queue | Topic + Partition |
| Routing key | Partition key |
| Consumer por queue | Consumer Group |
| ACK manual | Offset commit |
| Mensagem removida após consume | Log imutável (retention) |

**Código:**
- Producer: `KafkaPedidoEventPublisher.cs` — publica `PedidoCriado`
- Consumer: `KafkaPedidoCriadoConsumer.cs` — consumer group `pedidos-notificacao`

**Quando cada um?**
- **Kafka:** replay de eventos, alto throughput, event sourcing
- **RabbitMQ:** routing complexo, filas clássicas, RPC over queues

---

## 4. EF Core 10 + PostgreSQL

| SQL Server | PostgreSQL / Npgsql |
|------------|-------------------|
| `GETDATE()` | `NOW()` |
| `IDENTITY` | `SERIAL` / sequences |
| `NVARCHAR` | `TEXT` / `VARCHAR` |
| JSON limitado | JSONB nativo (EF 10 `ToJson()`) |
| `NEWID()` | `Guid.CreateVersion7()` / `uuidv7()` |

**Código:**
- Fluent API: `PedidoConfiguration.cs` — `ToJson()` para endereço
- UUIDv7: `Guid.CreateVersion7()` na criação do pedido
- Queries: `AsNoTracking()`, `Include()` criterioso
- Migrations: `Persistence/Migrations/`

---

## 5. Clean Architecture + CQRS + MediatR

```
gRPC Service → MediatR (Command/Query) → Handler → Domain → Infrastructure
```

- **Commands** mudam estado (`CriarPedido`, `CancelarPedido`)
- **Queries** só leem (`ObterPedido`, `ListarPedidos`)
- Validação: `FluentValidation` + `CriarPedidoCommandValidator`
- Handlers testáveis com Moq — ver `tests/Pedidos.Tests/`

---

## 6. Polly (resiliência)

```csharp
services.AddGrpcClient<ProdutoService.ProdutoServiceClient>(...)
    .AddStandardResilienceHandler(); // retry + circuit breaker + timeout
```

Ordem típica: **Timeout → Retry → Circuit Breaker** (outer to inner).

---

## 7. JWT + Keycloak

- **JWT:** token assinado com claims (sub, roles, exp)
- **Keycloak:** IdP OAuth2/OIDC — emite tokens, gerencia realms/clients
- **gRPC:** token via metadata `Authorization: Bearer {token}`
- **Interceptor:** `JwtAuthInterceptor.cs` — ativar com `Auth:RequireJwt: true`

---

## 8. OpenTelemetry + Serilog

| Datadog (você) | OpenTelemetry |
|----------------|---------------|
| APM Traces | Traces via OTLP |
| Metrics | Prometheus (`/metrics`) |
| Logs | Serilog estruturado |

**Código:** `Program.cs` — `AddOpenTelemetry()`, `AddPrometheusExporter()`, Serilog com enrichers.

---

## 9. Perguntas de entrevista — respostas modelo

### 1. Quando usar gRPC vs REST?

**gRPC** para comunicação interna entre microserviços (alta performance, contrato tipado, streaming). **REST/JSON** para APIs públicas, browsers e integrações legadas. A vaga menciona JSON Transcoding como ponte.

### 2. Como versionar um contrato .proto?

Mudanças aditivas (novos campos com novas tags, `reserved` para removidos). Para breaking changes: novo package (`pedidos.v2`), hospedar v1 e v2 em paralelo até migrar clientes.

### 3. Como tratar erro de validação em gRPC?

`StatusCode.InvalidArgument` + rich error model (`Google.Rpc.BadRequest` com `FieldViolations`). Implementado em `PedidoGrpcService.CriarErroValidacao()`.

### 4. Estratégia de cache com Redis quando o dado muda?

Cache-aside + **delete on write** após update/delete + **TTL** como safety net. Implementado em `ObterPedidoQueryHandler` e `CancelarPedidoCommandHandler`.

### 5. O que é cache stampede?

Múltiplas threads dão miss simultâneo e sobrecarregam o DB. Solução: lock distribuído (RedLock), single-flight pattern ou pre-warm.

### 6. Diferença entre CQRS e CRUD simples?

CQRS separa commands (escrita) e queries (leitura) com handlers especializados. Permite otimizar reads e writes independentemente. MediatR orquestra sem acoplar controllers/gRPC ao domínio.

### 7. Como garantir resiliência entre microserviços?

Polly (retry para falhas transientes, circuit breaker para evitar cascata, timeout) + deadlines gRPC + health checks. Código: `AddStandardResilienceHandler()` no client gRPC.

### 8. Kafka vs RabbitMQ?

**Kafka:** log imutável, replay, alto throughput, event sourcing. **RabbitMQ:** routing flexível (exchanges), filas clássicas, menor latência para filas simples. Tenho experiência com RabbitMQ; os conceitos de Kafka mapeiam diretamente.

### 9. Como propagar autenticação em gRPC?

Token JWT no **metadata** da chamada (`Authorization: Bearer {token}`), validado por interceptor no servidor antes do handler.

### 10. Como observar fluxo entre 3 microserviços?

Distributed tracing OpenTelemetry — cada serviço propaga `trace_id` via headers/metadata. Correlaciona logs (Serilog), traces (OTLP) e metrics (Prometheus).

---

## 10. Frases prontas para a entrevista

- *"Trabalho diariamente com Clean Architecture e MediatR para CQRS — separo commands e queries com handlers testáveis via xUnit e Moq."*
- *"Tenho experiência sólida com mensageria via RabbitMQ; implementei producer/consumer Kafka neste projeto com Confluent."*
- *"Uso Datadog em produção; o modelo mental é o mesmo do OpenTelemetry — traces, metrics e correlação."*
- *"Implementei gRPC com contratos versionados, RpcException com status codes, rich errors e interceptors para observabilidade."*
- *"No Redis, usei cache-aside com invalidação explícita no cancelamento e TTL — o ponto crítico é a estratégia de invalidação."*

---

## 11. Roteiro de estudo (2 semanas)

### Semana 1 — Gaps críticos
- **Dia 1-2:** Protobuf syntax, versionamento, reserved fields → ler `.proto` do projeto
- **Dia 3-4:** Rodar Pedidos.Api + Catalogo.Api, testar com grpcurl
- **Dia 5:** Deadlines, interceptors, rich errors
- **Dia 6:** Redis — testar cache hit/miss/invalidação
- **Dia 7:** Revisar perguntas de entrevista (seção 9)

### Semana 2 — Complementos
- **Dia 1:** Kafka — `docker compose up kafka`, criar pedido, ver logs do consumer
- **Dia 2:** PostgreSQL + migrations, Fluent API, JSON `ToJson()`
- **Dia 3:** Polly — simular falha no Catalogo.Api
- **Dia 4:** OpenTelemetry — acessar `/metrics`, correlacionar logs
- **Dia 5:** `docker compose up --build` completo
- **Dia 6-7:** Simulação de entrevista técnica

---

## 12. Comandos úteis

```bash
# Subir tudo
docker compose up --build

# Testes com cobertura
dotnet test --collect:"XPlat Code Coverage"

# gRPC — criar pedido
grpcurl -plaintext -d '{"cliente_id":"c1","itens":[{"produto_id":"prod-001","quantidade":1}],"endereco":{"rua":"Rua A","cidade":"SP","cep":"01310100"}}' localhost:5100 pedidos.v1.PedidoService/CriarPedido

# Migrations
dotnet ef database update --project src/Pedidos/Pedidos.Infrastructure --startup-project src/Pedidos/Pedidos.Api
```
