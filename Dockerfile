FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/Mata.Shared/Mata.Shared.csproj src/Mata.Shared/
COPY src/Mata.Contracts/Mata.Contracts.csproj src/Mata.Contracts/
COPY src/Mata.Domain/Mata.Domain.csproj src/Mata.Domain/
COPY src/Mata.Application/Mata.Application.csproj src/Mata.Application/
COPY src/Mata.Infrastructure/Mata.Infrastructure.csproj src/Mata.Infrastructure/
COPY src/Mata.Api/Mata.Api.csproj src/Mata.Api/

RUN dotnet restore src/Mata.Api/Mata.Api.csproj

COPY src/ src/
RUN dotnet publish src/Mata.Api/Mata.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Mata.Api.dll"]
