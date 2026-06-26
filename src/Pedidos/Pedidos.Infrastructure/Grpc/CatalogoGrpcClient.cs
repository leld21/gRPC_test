using Grpc.Core;
using MicroservicoPedidos.Contracts.Catalogo.V1;
using MicroservicoPedidos.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Pedidos.Infrastructure.Grpc;

public class CatalogoGrpcClient(
    ProdutoService.ProdutoServiceClient client,
    ILogger<CatalogoGrpcClient> logger) : ICatalogoGrpcClient
{
    public async Task<(string Nome, decimal Preco, bool Ativo)> ObterProdutoAsync(
        string produtoId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await client.ObterProdutoAsync(
                new ObterProdutoRequest { Id = produtoId },
                deadline: DateTime.UtcNow.AddSeconds(5),
                cancellationToken: cancellationToken);

            return (response.Nome, (decimal)response.Preco, response.Ativo);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            logger.LogWarning("Produto {ProdutoId} não encontrado no catálogo", produtoId);
            throw new KeyNotFoundException($"Produto {produtoId} não encontrado.", ex);
        }
    }
}
