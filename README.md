# Telefon - Prepaid Top-up TCP Application

## Components

- `server/`: TCP socket server with SQLite persistence
- `client/`: TCP client for top-up test scenarios and transaction history query
- `docker-compose.yaml`: server + 3 client containers
- `db-data/`: persisted SQLite volume directory when running in Docker

## Protocol

Transport framing: each message ends with `;`.

Top-up flow:

1. `TEST <phone>`
2. Server responds with `OK <transaction_id>` or `ERROR "reason"`
3. Client sends `COMMIT <transaction_id> <phone> <amount>`
4. Server responds with `OK` or `ERROR "reason"`

Allowed amounts: `3000`, `5000`, `10000`, `15000`.

History flow:

1. `HISTORY <phone>`
2. Server responds with zero or more rows:
   - `OK <transaction_id> <amount> <timestamp>`
3. Server ends stream with `END`

## Local Build

Build server:

```bash
cd server
dotnet build
```

Build client:

```bash
cd client
dotnet build
```

## Local Run

Start server:

```bash
cd server
dotnet run server
```

Server database queries:

```bash
cd server
dotnet run users
dotnet run topups
dotnet run topups <user_id>
```

Client commands:

```bash
cd client
dotnet run correct <phone> <amount> [host] [port]
dotnet run incorrect <phone> <amount> [host] [port]
dotnet run timeout <phone> <amount> [host] [port]
dotnet run mishandled <phone> <amount> [host] [port]
dotnet run invalid_amount <phone> <amount> [host] [port]
dotnet run history <phone> [host] [port]
dotnet run stress_test [host] [port]
```

## Docker Run

Build and start all services:

```bash
docker compose up --build
```

Run in background:

```bash
docker compose up -d --build
```

Stop services:

```bash
docker compose down
```

Run server-side DB commands in container:

```bash
docker compose exec server dotnet /app/server.dll users
docker compose exec server dotnet /app/server.dll topups
docker compose exec server dotnet /app/server.dll topups 3
```

## Notes

- Default server port: `1234`
- Docker setup starts one server and three clients (`client1`, `client2`, `client3`)
- SQLite file is created under mounted `/data` in the server container
