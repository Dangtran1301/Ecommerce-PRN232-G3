# Base runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

# Build & publish stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["StockService/StockService.API/StockService.API.csproj", "StockService/StockService.API/"]
RUN dotnet restore "StockService/StockService.API/StockService.API.csproj"
COPY . .
RUN dotnet publish "StockService/StockService.API/StockService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final image
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "StockService.API.dll"]
