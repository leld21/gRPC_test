using FluentValidation;
using Google.Protobuf.WellKnownTypes;
using Google.Rpc;
using Grpc.Core;
using MediatR;
using GrpcStatus = global::Grpc.Core.Status;
using MicroservicoPedidos.Contracts.Pedidos.V1;
using MicroservicoPedidos.Domain.Entities;
using Pedidos.Application.Pedidos.Commands;
using Pedidos.Application.Pedidos.Queries;

namespace Pedidos.Api.Grpc;

public class PedidoGrpcService(IMediator mediator, ILogger<PedidoGrpcService> logger)
    : PedidoService.PedidoServiceBase
{
    public override async Task<PedidoResponse> ObterPedido(
        ObterPedidoRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.Id, out var id))
            throw CriarErroValidacao("id", "Id inválido.");

        var pedido = await mediator.Send(new ObterPedidoQuery(id), context.CancellationToken);
        if (pedido is null)
            throw new RpcException(new GrpcStatus(StatusCode.NotFound, $"Pedido {request.Id} não encontrado."));

        return Mapear(pedido);
    }

    public override async Task<PedidoResponse> CriarPedido(
        CriarPedidoRequest request, ServerCallContext context)
    {
        try
        {
            var command = new CriarPedidoCommand(
                request.ClienteId,
                request.Itens.Select(i => new ItemPedidoDto(i.ProdutoId, i.Quantidade)).ToList(),
                new EnderecoEntregaDto(request.Endereco.Rua, request.Endereco.Cidade, request.Endereco.Cep));

            var pedido = await mediator.Send(command, context.CancellationToken);
            logger.LogInformation("Pedido {PedidoId} criado para {ClienteId}", pedido.Id, pedido.ClienteId);
            return Mapear(pedido);
        }
        catch (ValidationException ex)
        {
            throw CriarErroValidacao(ex);
        }
        catch (KeyNotFoundException ex)
        {
            throw new RpcException(new GrpcStatus(StatusCode.NotFound, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            throw new RpcException(new GrpcStatus(StatusCode.FailedPrecondition, ex.Message));
        }
    }

    public override async Task ListarPedidos(
        ListarPedidosRequest request, IServerStreamWriter<PedidoResponse> responseStream,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.ClienteId))
            throw CriarErroValidacao("cliente_id", "ClienteId é obrigatório.");

        var pedidos = await mediator.Send(
            new ListarPedidosQuery(request.ClienteId, request.PageSize > 0 ? request.PageSize : 50),
            context.CancellationToken);

        foreach (var pedido in pedidos)
        {
            await responseStream.WriteAsync(Mapear(pedido));
        }
    }

    public override async Task<PedidoResponse> CancelarPedido(
        CancelarPedidoRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.Id, out var id))
            throw CriarErroValidacao("id", "Id inválido.");

        try
        {
            var pedido = await mediator.Send(new CancelarPedidoCommand(id), context.CancellationToken);
            return Mapear(pedido);
        }
        catch (KeyNotFoundException ex)
        {
            throw new RpcException(new GrpcStatus(StatusCode.NotFound, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            throw new RpcException(new GrpcStatus(StatusCode.FailedPrecondition, ex.Message));
        }
    }

    private static PedidoResponse Mapear(Pedido pedido) => new()
    {
        Id = pedido.Id.ToString(),
        ClienteId = pedido.ClienteId,
        Status = pedido.Status.ToString(),
        Endereco = new EnderecoEntregaResponse
        {
            Rua = pedido.Endereco.Rua,
            Cidade = pedido.Endereco.Cidade,
            Cep = pedido.Endereco.Cep
        },
        Itens = { pedido.Itens.Select(i => new ItemPedidoResponse
        {
            ProdutoId = i.ProdutoId,
            Quantidade = i.Quantidade,
            PrecoUnitario = (double)i.PrecoUnitario
        })}
    };

    private static RpcException CriarErroValidacao(string campo, string mensagem)
    {
        var status = new Google.Rpc.Status
        {
            Code = (int)Code.InvalidArgument,
            Message = "Erro de validação",
            Details =
            {
                Any.Pack(new BadRequest
                {
                    FieldViolations =
                    {
                        new BadRequest.Types.FieldViolation { Field = campo, Description = mensagem }
                    }
                })
            }
        };
        return status.ToRpcException();
    }

    private static RpcException CriarErroValidacao(ValidationException ex)
    {
        var badRequest = new BadRequest();
        foreach (var error in ex.Errors)
            badRequest.FieldViolations.Add(new BadRequest.Types.FieldViolation
            {
                Field = error.PropertyName,
                Description = error.ErrorMessage
            });

        var status = new Google.Rpc.Status
        {
            Code = (int)Code.InvalidArgument,
            Message = "Erro de validação",
            Details = { Any.Pack(badRequest) }
        };
        return status.ToRpcException();
    }
}
