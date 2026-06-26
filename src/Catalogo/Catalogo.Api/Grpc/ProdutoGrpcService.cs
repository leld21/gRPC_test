using Grpc.Core;
using MicroservicoPedidos.Contracts.Catalogo.V1;

namespace Catalogo.Api.Grpc;

public record Produto(string Id, string Nome, decimal Preco, bool Ativo);

public static class ProdutoStore
{
    public static readonly Dictionary<string, Produto> Produtos = new()
    {
        ["prod-001"] = new("prod-001", "Notebook Pro", 4999.90m, true),
        ["prod-002"] = new("prod-002", "Mouse Wireless", 149.90m, true),
        ["prod-003"] = new("prod-003", "Teclado Mecânico", 399.90m, true),
        ["prod-004"] = new("prod-004", "Monitor 27\"", 1899.00m, false)
    };
}

public class ProdutoGrpcService : ProdutoService.ProdutoServiceBase
{
    public override Task<ProdutoResponse> ObterProduto(
        ObterProdutoRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.Id))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Id é obrigatório."));

        if (!ProdutoStore.Produtos.TryGetValue(request.Id, out var produto))
            throw new RpcException(new Status(StatusCode.NotFound, $"Produto {request.Id} não encontrado."));

        return Task.FromResult(new ProdutoResponse
        {
            Id = produto.Id,
            Nome = produto.Nome,
            Preco = (double)produto.Preco,
            Ativo = produto.Ativo
        });
    }

    public override async Task ListarProdutos(
        ListarProdutosRequest request,
        IServerStreamWriter<ProdutoResponse> responseStream,
        ServerCallContext context)
    {
        var pageSize = request.PageSize > 0 ? request.PageSize : 50;
        foreach (var produto in ProdutoStore.Produtos.Values.Take(pageSize))
        {
            await responseStream.WriteAsync(new ProdutoResponse
            {
                Id = produto.Id,
                Nome = produto.Nome,
                Preco = (double)produto.Preco,
                Ativo = produto.Ativo
            });
        }
    }
}
