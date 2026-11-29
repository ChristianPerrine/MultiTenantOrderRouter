# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY MultiTenantOrderRouter.slnx .
COPY src/OrderRouter.Api/*.csproj src/OrderRouter.Api/
COPY tests/OrderRouter.Tests/*.csproj tests/OrderRouter.Tests/
RUN dotnet restore MultiTenantOrderRouter.slnx

COPY . .
RUN dotnet test MultiTenantOrderRouter.slnx --no-restore -c Release
RUN dotnet publish src/OrderRouter.Api/OrderRouter.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
RUN mkdir -p /app/data

ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/orders.db"

COPY --from=build /app/publish .
EXPOSE 8080

ENTRYPOINT ["dotnet", "OrderRouter.Api.dll"]