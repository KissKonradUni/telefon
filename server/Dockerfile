FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src

COPY server/server.csproj server/
RUN dotnet restore server/server.csproj

COPY server/ server/
RUN dotnet publish server/server.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0-alpine
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "/app/server.dll", "server"]
