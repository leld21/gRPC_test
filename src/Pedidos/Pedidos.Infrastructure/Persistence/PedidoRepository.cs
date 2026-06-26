using MicroservicoPedidos.Domain.Entities;
using MicroservicoPedidos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Infrastructure.Persistence;

public class PedidoRepository(PedidosDbContext context) : IPedidoRepository
{
    public async Task<Pedido?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Pedidos
            .AsNoTracking()
            .Include(p => p.Itens)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Pedido>> ListarPorClienteAsync(
        string clienteId, int pageSize, CancellationToken cancellationToken = default) =>
        await context.Pedidos
            .AsNoTracking()
            .Where(p => p.ClienteId == clienteId)
            .OrderByDescending(p => p.CriadoEm)
            .Take(pageSize)
            .Include(p => p.Itens)
            .ToListAsync(cancellationToken);

    public async Task AdicionarAsync(Pedido pedido, CancellationToken cancellationToken = default) =>
        await context.Pedidos.AddAsync(pedido, cancellationToken);

    public Task AtualizarAsync(Pedido pedido, CancellationToken cancellationToken = default)
    {
        context.Pedidos.Update(pedido);
        return Task.CompletedTask;
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
