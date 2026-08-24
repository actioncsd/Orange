FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ActionOrange.slnx ./
COPY src/ActionOrange.Api/ActionOrange.Api.csproj src/ActionOrange.Api/
COPY src/ActionOrange.Application/ActionOrange.Application.csproj src/ActionOrange.Application/
COPY src/ActionOrange.Infrastructure/ActionOrange.Infrastructure.csproj src/ActionOrange.Infrastructure/
COPY src/ActionOrange.Domain/ActionOrange.Domain.csproj src/ActionOrange.Domain/
RUN dotnet restore src/ActionOrange.Api/ActionOrange.Api.csproj

COPY src/ src/
RUN dotnet build src/ActionOrange.Api/ActionOrange.Api.csproj -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish src/ActionOrange.Api/ActionOrange.Api.csproj -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "ActionOrange.Api.dll"]
