FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MicroservicoPedidos.slnx ./
COPY src/Shared/MicroservicoPedidos.Contracts/ src/Shared/MicroservicoPedidos.Contracts/
COPY src/Catalogo/Catalogo.Api/ src/Catalogo/Catalogo.Api/

RUN dotnet restore src/Catalogo/Catalogo.Api/Catalogo.Api.csproj
RUN dotnet publish src/Catalogo/Catalogo.Api/Catalogo.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Catalogo.Api.dll"]
