FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MicroservicoPedidos.slnx ./
COPY src/Shared/MicroservicoPedidos.Domain/ src/Shared/MicroservicoPedidos.Domain/
COPY src/Shared/MicroservicoPedidos.Contracts/ src/Shared/MicroservicoPedidos.Contracts/
COPY src/Pedidos/Pedidos.Application/ src/Pedidos/Pedidos.Application/
COPY src/Pedidos/Pedidos.Infrastructure/ src/Pedidos/Pedidos.Infrastructure/
COPY src/Pedidos/Pedidos.Api/ src/Pedidos/Pedidos.Api/

RUN dotnet restore src/Pedidos/Pedidos.Api/Pedidos.Api.csproj
RUN dotnet publish src/Pedidos/Pedidos.Api/Pedidos.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Pedidos.Api.dll"]
