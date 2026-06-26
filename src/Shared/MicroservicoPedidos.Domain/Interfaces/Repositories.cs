using MicroservicoPedidos.Domain.Entities;

namespace MicroservicoPedidos.Domain.Interfaces;

public interface IPedidoRepository
{
    Task<Pedido?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Pedido>> ListarPorClienteAsync(string clienteId, int pageSize, CancellationToken cancellationToken = default);
    Task AdicionarAsync(Pedido pedido, CancellationToken cancellationToken = default);
    Task AtualizarAsync(Pedido pedido, CancellationToken cancellationToken = default);
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}

public interface IPedidoCache
{
    Task<Pedido?> ObterAsync(Guid id, CancellationToken cancellationToken = default);
    Task DefinirAsync(Pedido pedido, CancellationToken cancellationToken = default);
    Task RemoverAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ICatalogoGrpcClient
{
    Task<(string Nome, decimal Preco, bool Ativo)> ObterProdutoAsync(string produtoId, CancellationToken cancellationToken = default);
}

public interface IPedidoEventPublisher
{
    Task PublicarPedidoCriadoAsync(Pedido pedido, CancellationToken cancellationToken = default);
}
