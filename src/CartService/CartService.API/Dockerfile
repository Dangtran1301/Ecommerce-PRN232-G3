# Base runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

# Build & publish stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["CartService/CartService.API/CartService.API.csproj", "CartService/CartService.API/"]
RUN dotnet restore "CartService/CartService.API/CartService.API.csproj"
COPY . .
RUN dotnet publish "CartService/CartService.API/CartService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final image
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CartService.API.dll"]
