_default:
  @just --list --unsorted

[script('bash')]
dev: up-db
  set -m

  stop_watchers() {
    local groups=("-$backend_pid" "-$frontend_pid")
    kill -TERM -- "${groups[@]}" 2>/dev/null || true
    for attempt in {1..20}; do
      if ! kill -0 -- "-$backend_pid" 2>/dev/null &&
         ! kill -0 -- "-$frontend_pid" 2>/dev/null; then
        break
      fi
      sleep 0.1
    done
    kill -KILL -- "${groups[@]}" 2>/dev/null || true
    wait "$backend_pid" "$frontend_pid" 2>/dev/null || true
  }

  # Background watchers cannot read from the controlling terminal.
  Database__ApplyMigrations=true Database__SeedDemoData=true just _watch-backend --non-interactive </dev/null &
  backend_pid=$!
  just watch-frontend </dev/null &
  frontend_pid=$!

  trap stop_watchers EXIT
  trap 'exit 130' INT
  trap 'exit 143' TERM
  wait -n "$backend_pid" "$frontend_pid"

up:
  docker compose up --build -d

down:
  docker compose down

watch-backend: up-db _watch-backend

[working-directory: 'frontend']
watch-frontend:
  npm run dev

up-db: _compose-db

ps:
  docker compose ps

logs-api:
  docker compose logs -f api

build-backend:
  dotnet build backend/

test: test-backend test-frontend

test-backend:
  @echo "Backend tests"
  @build_output=$(docker compose --progress quiet build test 2>&1) || { printf '%s\n' "$build_output" >&2; exit 1; }
  @docker compose --progress quiet run --rm test --logger "console;verbosity=quiet"

[working-directory: 'frontend']
test-frontend:
  @echo "Frontend tests"
  @npm --silent run test:typecheck
  @npm --silent test -- --reporter=minimal

test-psql: _compose-db
  docker compose exec db psql -U hotelpms -d hotel_pms_test

test-rainfrog: _compose-db
  rainfrog --url "postgres://hotelpms:1234@$(docker compose port db 5432)/hotel_pms_test"

psql: _compose-db
  docker compose exec db psql -U hotelpms -d hotelpmsdb

rainfrog: _compose-db
  rainfrog --url "postgres://hotelpms:1234@$(docker compose port db 5432)/hotelpmsdb"

migrate-list: _compose-db
  ConnectionStrings__DefaultConnection="{{database_connection}}" dotnet ef migrations list --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

migrate-add name:
  dotnet ef migrations add {{name}} --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

migrate-update: _compose-db
  ConnectionStrings__DefaultConnection="{{database_connection}}" dotnet ef database update --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

curl-openapi:
  curl --fail http://localhost:5203/openapi/v1.json

[working-directory: 'frontend']
generate-api-types:
  npm exec --yes --package=typescript@5.9.3 --package=openapi-typescript@7.13.0 -- openapi-typescript http://localhost:5203/openapi/v1.json --output src/api/schema.generated.d.ts

database_connection := 'Host=127.0.0.1;Port=$(docker compose port db 5432 | cut -d: -f2);Database=hotelpmsdb;Username=hotelpms;Password=1234'

_compose-db:
  docker compose up -d --wait db

_watch-backend *watch_args:
  ConnectionStrings__DefaultConnection="{{database_connection}}" dotnet watch {{watch_args}} run --project backend/src/HotelPms.Api
