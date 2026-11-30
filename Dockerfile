# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["CentralizedDashboard.csproj", "./"]
RUN dotnet restore "CentralizedDashboard.csproj"

COPY . .
RUN dotnet publish "CentralizedDashboard.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true
ENV ASPNETCORE_URLS=http://0.0.0.0:5000

EXPOSE 5000

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CentralizedDashboard.dll"]
