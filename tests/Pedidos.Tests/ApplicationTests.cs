using FluentAssertions;
using MediatR;
using MicroservicoPedidos.Domain.Entities;
using MicroservicoPedidos.Domain.Interfaces;
using Moq;
using Pedidos.Application.Pedidos.Commands;
using Pedidos.Application.Pedidos.Queries;

namespace Pedidos.Tests;

public class CriarPedidoCommandHandlerTests
{
    [Fact]
    public async Task Deve_criar_pedido_com_itens_validos()
    {
        var repository = new Mock<IPedidoRepository>();
        var catalogo = new Mock<ICatalogoGrpcClient>();
        var publisher = new Mock<IPedidoEventPublisher>();

        catalogo.Setup(c => c.ObterProdutoAsync("prod-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(("Notebook", 100m, true));

        var handler = new CriarPedidoCommandHandler(repository.Object, catalogo.Object, publisher.Object);
        var command = new CriarPedidoCommand(
            "cliente-1",
            [new ItemPedidoDto("prod-001", 2)],
            new EnderecoEntregaDto("Rua A", "São Paulo", "01310100"));

        var result = await handler.Handle(command, CancellationToken.None);

        result.ClienteId.Should().Be("cliente-1");
        result.Itens.Should().HaveCount(1);
        result.Itens[0].PrecoUnitario.Should().Be(100m);
        repository.Verify(r => r.AdicionarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.PublicarPedidoCriadoAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

public class ObterPedidoQueryHandlerTests
{
    [Fact]
    public async Task Deve_retornar_do_cache_quando_disponivel()
    {
        var pedidoId = Guid.CreateVersion7();
        var pedido = new Pedido { Id = pedidoId, ClienteId = "c1" };

        var cache = new Mock<IPedidoCache>();
        cache.Setup(c => c.ObterAsync(pedidoId, It.IsAny<CancellationToken>())).ReturnsAsync(pedido);

        var repository = new Mock<IPedidoRepository>();
        var handler = new ObterPedidoQueryHandler(cache.Object, repository.Object);

        var result = await handler.Handle(new ObterPedidoQuery(pedidoId), CancellationToken.None);

        result.Should().BeEquivalentTo(pedido);
        repository.Verify(r => r.ObterPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Deve_buscar_no_repositorio_e_popular_cache_em_miss()
    {
        var pedidoId = Guid.CreateVersion7();
        var pedido = new Pedido { Id = pedidoId, ClienteId = "c1" };

        var cache = new Mock<IPedidoCache>();
        cache.Setup(c => c.ObterAsync(pedidoId, It.IsAny<CancellationToken>())).ReturnsAsync((Pedido?)null);

        var repository = new Mock<IPedidoRepository>();
        repository.Setup(r => r.ObterPorIdAsync(pedidoId, It.IsAny<CancellationToken>())).ReturnsAsync(pedido);

        var handler = new ObterPedidoQueryHandler(cache.Object, repository.Object);
        var result = await handler.Handle(new ObterPedidoQuery(pedidoId), CancellationToken.None);

        result.Should().BeEquivalentTo(pedido);
        cache.Verify(c => c.DefinirAsync(pedido, It.IsAny<CancellationToken>()), Times.Once);
    }
}

public class CancelarPedidoCommandHandlerTests
{
    [Fact]
    public async Task Deve_invalidar_cache_ao_cancelar()
    {
        var pedidoId = Guid.CreateVersion7();
        var pedido = new Pedido { Id = pedidoId, Status = PedidoStatus.Confirmado };

        var repository = new Mock<IPedidoRepository>();
        repository.Setup(r => r.ObterPorIdAsync(pedidoId, It.IsAny<CancellationToken>())).ReturnsAsync(pedido);

        var cache = new Mock<IPedidoCache>();
        var handler = new CancelarPedidoCommandHandler(repository.Object, cache.Object);

        var result = await handler.Handle(new CancelarPedidoCommand(pedidoId), CancellationToken.None);

        result.Status.Should().Be(PedidoStatus.Cancelado);
        cache.Verify(c => c.RemoverAsync(pedidoId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
