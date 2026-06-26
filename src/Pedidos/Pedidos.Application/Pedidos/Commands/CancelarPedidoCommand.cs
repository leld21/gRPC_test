using MediatR;
using MicroservicoPedidos.Domain.Entities;
using MicroservicoPedidos.Domain.Interfaces;

namespace Pedidos.Application.Pedidos.Commands;

public record CancelarPedidoCommand(Guid Id) : IRequest<Pedido>;

public class CancelarPedidoCommandHandler(
    IPedidoRepository repository,
    IPedidoCache cache) : IRequestHandler<CancelarPedidoCommand, Pedido>
{
    public async Task<Pedido> Handle(CancelarPedidoCommand request, CancellationToken cancellationToken)
    {
        var pedido = await repository.ObterPorIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Pedido {request.Id} não encontrado.");

        if (pedido.Status == PedidoStatus.Cancelado)
            throw new InvalidOperationException("Pedido já está cancelado.");

        pedido.Status = PedidoStatus.Cancelado;
        await repository.AtualizarAsync(pedido, cancellationToken);
        await repository.SalvarAlteracoesAsync(cancellationToken);
        await cache.RemoverAsync(pedido.Id, cancellationToken);

        return pedido;
    }
}
