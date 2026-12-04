default:
  @just --list

watch-backend:
  dotnet watch run --project backend/src/HotelPms.Api

migrate-add name:
  dotnet ef migrations add {{name}} --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

migrate-list:
  dotnet ef migrations list --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

migrate-update:
  dotnet ef database update --project backend/src/HotelPms.Persistence --startup-project backend/src/HotelPms.Api

rainfrog:
  rainfrog --url "postgres://hotelpms:1234@localhost:5433/hotelpmsdb"

rainfrog-test:
  rainfrog --url "postgres://hotelpms:1234@localhost:5433/hotel_pms_test"

test:
  dotnet test backend/HotelPms.Backend.slnx
