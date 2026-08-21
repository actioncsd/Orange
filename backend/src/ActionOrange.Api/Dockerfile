FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ActionOrange.slnx ./
COPY src/ActionOrange.Api/ActionOrange.Api.csproj src/ActionOrange.Api/
COPY src/ActionOrange.Application/ActionOrange.Application.csproj src/ActionOrange.Application/
COPY src/ActionOrange.Infrastructure/ActionOrange.Infrastructure.csproj src/ActionOrange.Infrastructure/
COPY src/ActionOrange.Domain/ActionOrange.Domain.csproj src/ActionOrange.Domain/
RUN dotnet restore src/ActionOrange.Api/ActionOrange.Api.csproj

COPY src/ src/
RUN dotnet publish src/ActionOrange.Api/ActionOrange.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "ActionOrange.Api.dll"]
