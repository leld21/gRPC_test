using FluentValidation;
using MediatR;
using MicroservicoPedidos.Domain.Entities;
using MicroservicoPedidos.Domain.Interfaces;

namespace Pedidos.Application.Pedidos.Commands;

public record CriarPedidoCommand(
    string ClienteId,
    IReadOnlyList<ItemPedidoDto> Itens,
    EnderecoEntregaDto Endereco) : IRequest<Pedido>;

public record ItemPedidoDto(string ProdutoId, int Quantidade);
public record EnderecoEntregaDto(string Rua, string Cidade, string Cep);

public class CriarPedidoCommandValidator : AbstractValidator<CriarPedidoCommand>
{
    public CriarPedidoCommandValidator()
    {
        RuleFor(x => x.ClienteId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Itens).NotEmpty();
        RuleForEach(x => x.Itens).ChildRules(item =>
        {
            item.RuleFor(i => i.ProdutoId).NotEmpty();
            item.RuleFor(i => i.Quantidade).GreaterThan(0);
        });
        RuleFor(x => x.Endereco.Cep).NotEmpty().Matches(@"^\d{8}$").WithMessage("CEP deve ter 8 dígitos");
    }
}

public class CriarPedidoCommandHandler(
    IPedidoRepository repository,
    ICatalogoGrpcClient catalogoClient,
    IPedidoEventPublisher eventPublisher) : IRequestHandler<CriarPedidoCommand, Pedido>
{
    public async Task<Pedido> Handle(CriarPedidoCommand request, CancellationToken cancellationToken)
    {
        var pedido = new Pedido
        {
            Id = Guid.CreateVersion7(),
            ClienteId = request.ClienteId,
            Status = PedidoStatus.Confirmado,
            Endereco = new EnderecoEntrega
            {
                Rua = request.Endereco.Rua,
                Cidade = request.Endereco.Cidade,
                Cep = request.Endereco.Cep
            }
        };

        foreach (var item in request.Itens)
        {
            var (_, preco, ativo) = await catalogoClient.ObterProdutoAsync(item.ProdutoId, cancellationToken);
            if (!ativo)
                throw new InvalidOperationException($"Produto {item.ProdutoId} está inativo.");

            pedido.Itens.Add(new ItemPedido
            {
                Id = Guid.CreateVersion7(),
                PedidoId = pedido.Id,
                ProdutoId = item.ProdutoId,
                Quantidade = item.Quantidade,
                PrecoUnitario = preco
            });
        }

        await repository.AdicionarAsync(pedido, cancellationToken);
        await repository.SalvarAlteracoesAsync(cancellationToken);
        await eventPublisher.PublicarPedidoCriadoAsync(pedido, cancellationToken);

        return pedido;
    }
}
