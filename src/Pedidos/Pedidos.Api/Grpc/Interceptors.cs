using Grpc.Core;
using Grpc.Core.Interceptors;

namespace Pedidos.Api.Grpc;

public class LoggingInterceptor(ILogger<LoggingInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        logger.LogInformation("gRPC {Method} iniciado", context.Method);
        try
        {
            return await continuation(request, context);
        }
        catch (RpcException ex)
        {
            logger.LogWarning("gRPC {Method} falhou com {StatusCode}: {Detail}",
                context.Method, ex.StatusCode, ex.Status.Detail);
            throw;
        }
    }
}

public class JwtAuthInterceptor(IConfiguration configuration, ILogger<JwtAuthInterceptor> logger)
    : Interceptor
{
    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        if (!configuration.GetValue("Auth:RequireJwt", false))
            return continuation(request, context);

        var authHeader = context.RequestHeaders.FirstOrDefault(h =>
            h.Key.Equals("authorization", StringComparison.OrdinalIgnoreCase));

        if (authHeader is null || !authHeader.Value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Chamada gRPC sem token JWT");
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Token JWT ausente."));
        }

        return continuation(request, context);
    }
}
