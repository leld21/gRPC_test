using MediatR;
using MicroservicoPedidos.Domain.Entities;
using MicroservicoPedidos.Domain.Interfaces;

namespace Pedidos.Application.Pedidos.Queries;

public record ObterPedidoQuery(Guid Id) : IRequest<Pedido?>;

public class ObterPedidoQueryHandler(
    IPedidoCache cache,
    IPedidoRepository repository) : IRequestHandler<ObterPedidoQuery, Pedido?>
{
    public async Task<Pedido?> Handle(ObterPedidoQuery request, CancellationToken cancellationToken)
    {
        var cached = await cache.ObterAsync(request.Id, cancellationToken);
        if (cached is not null)
            return cached;

        var pedido = await repository.ObterPorIdAsync(request.Id, cancellationToken);
        if (pedido is not null)
            await cache.DefinirAsync(pedido, cancellationToken);

        return pedido;
    }
}

public record ListarPedidosQuery(string ClienteId, int PageSize = 50) : IRequest<IReadOnlyList<Pedido>>;

public class ListarPedidosQueryHandler(IPedidoRepository repository)
    : IRequestHandler<ListarPedidosQuery, IReadOnlyList<Pedido>>
{
    public Task<IReadOnlyList<Pedido>> Handle(ListarPedidosQuery request, CancellationToken cancellationToken) =>
        repository.ListarPorClienteAsync(request.ClienteId, request.PageSize, cancellationToken);
}
