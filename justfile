default:
  @just --list

up:
  docker compose up --build -d

down:
  docker compose down

logs-api:
  docker compose logs -f api

watch-backend: _compose-db
  ConnectionStrings__DefaultConnection="{{database_connection}}" dotnet watch run --project backend/src/HotelPms.Api

migrate-add name:
  dotnet ef migrations add {{name}} --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

migrate-list: _compose-db
  ConnectionStrings__DefaultConnection="{{database_connection}}" dotnet ef migrations list --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

migrate-update: _compose-db
  ConnectionStrings__DefaultConnection="{{database_connection}}" dotnet ef database update --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

rainfrog: _compose-db
  rainfrog --url "postgres://hotelpms:1234@$(docker compose port db 5432)/hotelpmsdb"

rainfrog-test: _compose-db
  rainfrog --url "postgres://hotelpms:1234@$(docker compose port db 5432)/hotel_pms_test"

test:
  docker compose run --build --rm test

database_connection := 'Host=127.0.0.1;Port=$(docker compose port db 5432 | cut -d: -f2);Database=hotelpmsdb;Username=hotelpms;Password=1234'

_compose-db:
  docker compose up -d --wait db
