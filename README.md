# Hotel Property Management System

A hotel property management system in development for front-desk staff and property managers. The current implementation is an ASP.NET Core API backed by EF Core and PostgreSQL.

The API currently supports creating and retrieving reservations. Integration tests run against PostgreSQL and verify HTTP responses for missing required fields, checkout before check-in, and room types that belong to another property.

## Getting Started

### Requirements

- Docker
- Docker Compose

### Running the Application

From the repository root, build and start the application services:

```sh
docker compose up --build -d
```

The command does the following:

- Start the PostgreSQL database on port 5433
- Start the ASP.NET Core API on port 5203
- Apply EF Core migrations to set up the database
- Seed the database with demo data

### Try the API

Once the API is running, you can fetch a sample reservation with:

```sh
curl --fail http://localhost:5203/reservations/10000000-0000-4000-8000-000000000004
```

The API returns `200 OK` with a JSON response containing the reservation info.

You can also create a new reservation using the demo guest, property, and room type:

```sh
curl --fail http://localhost:5203/reservations \
  -H 'Content-Type: application/json' \
  -d '{
    "guestId": "10000000-0000-4000-8000-000000000003",
    "propertyId": "10000000-0000-4000-8000-000000000001",
    "roomTypeId": "10000000-0000-4000-8000-000000000002",
    "dateIn": "2026-12-10",
    "dateOut": "2026-12-11"
  }'
```

The API returns `201 CREATED` with a JSON response containing the new reservation's id.

## Design Decisions

### Reservation Validation

The [POST endpoint](backend/src/HotelPms.Api/Endpoints/ReservationEndpoints.cs) delegates reservation creation to a [command handler](backend/src/HotelPms.Application/Reservations/CreateReservation/CreateReservationHandler.cs). The handler uses a [command validator](backend/src/HotelPms.Application/Reservations/CreateReservation/CreateReservationCommandValidator.cs) to check required fields and stay dates before querying the database. The endpoint returns field-level errors when validation fails. The [reservation constructor](backend/src/HotelPms.Domain/Entities/Reservation.cs) requires checkout to be on or after check-in and the room type to belong to the selected property. Both rules apply whenever application code creates a reservation.

### Integration Tests

The [reservation endpoint tests](backend/tests/HotelPms.Api.Tests/Endpoints/Reservations) send HTTP requests to the API with a PostgreSQL test database. They check the responses for successful creation and retrieval, missing fields, checkout before check-in, and room types that belong to another property.

## Local Development

### Running the Test Suite

Run the test suite with Docker Compose:

```sh
docker compose run --build --rm test
```

Running the test suite will start PostgreSQL if needed and run the tests in a temporary container.
You can inspect the test database after the tests finish:

```sh
docker compose exec db psql -U hotelpms -d hotel_pms_test
```

### View the Database

Connect to the database with `psql`:

```sh
docker compose exec db psql -U hotelpms -d hotelpmsdb
```

### View the OpenAPI Document

You can view the OpenAPI document in either of the following ways:

<http://localhost:5203/openapi/v1.json>

```sh
curl --fail http://localhost:5203/openapi/v1.json
```

### Stopping the Application

Stop the API and database with Docker Compose:

```sh
docker compose down
```

#### Deleting the Local Database

To stop the application and permanently delete its local PostgreSQL data, run:

```sh
docker compose down -v
```

### Optional Tools

If you use [Just command runner](https://github.com/casey/just), run `just` to see shortcuts for starting the app, running tests, and inspecting the database. 

You can also browse PostgreSQL from your terminal with [Rainfrog](https://github.com/achristmascarl/rainfrog).

## Roadmap

### Prevent Overbooking

Track nightly availability by property and room type to prevent overbooking. Verify with a PostgreSQL integration test that exactly one of two concurrent requests can book the last available room and the other receives a notification of the room type being unavailable.

### Complete Front-Desk Workflow

Build a React and TypeScript workspace where staff can find a guest, search availability, book a stay, and check the guest in and out. Verify that canceling a reservation releases its inventory.

### Enforce Staff Permissions

Let staff sign in and give front-desk clerks access to guest and reservation workflows. Allow managers to manage properties and employees. Verify through integration tests that staff cannot access other properties or modify data outside of their permissions.
