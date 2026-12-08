# Hotel Property Management System

A hotel property management system in development for front-desk staff and property managers. The current implementation is an ASP.NET Core API backed by EF Core and PostgreSQL.

The API supports creating, retrieving, and updating reservations. It checks nightly room availability when a reservation is created or its stay changes, using PostgreSQL row locks to prevent concurrent requests from overbooking a room type.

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

On a fresh demo database, create a reservation using the seeded guest and room type:

```sh
curl --fail http://localhost:5203/reservations \
  -H 'Content-Type: application/json' \
  -d '{
    "guestId": "10000000-0000-4000-8000-000000000003",
    "roomTypeId": "10000000-0000-4000-8000-000000000002",
    "dateIn": "2026-12-10",
    "dateOut": "2026-12-11"
  }'
```

The API returns `201 Created` with the new reservation ID and a `Location` header pointing to the reservation. The demo database has one room, so repeating the request for the same dates returns `409 Conflict`.

Extend the seeded reservation by one night with `PATCH /reservations/{id}`.

```sh
curl --fail -X PATCH http://localhost:5203/reservations/10000000-0000-4000-8000-000000000004 \
  -H 'Content-Type: application/json' \
  -d '{"dateOut": "2026-12-14"}'
```

The API returns `200 OK` with the updated reservation. For an upcoming reservation, you can change `dateIn`, `dateOut`, or `roomTypeId` within the same property. Omitted fields keep their current values. The API returns `409 Conflict` if the requested stay is unavailable or the reservation is no longer upcoming.

## Design Decisions

### Reservation Validation

The API validates required fields on creation and returns field-level errors for invalid input. Checkout must be on or after check-in. For partial updates, the handler validates the resulting stay after applying the supplied fields and checks that any new room type belongs to the reservation's current property. See the [create validator](backend/src/HotelPms.Application/Reservations/CreateReservation/CreateReservationCommandValidator.cs) and [update handler](backend/src/HotelPms.Application/Reservations/UpdateReservation/UpdateReservationHandler.cs).

### Overbooking Protection

Availability is calculated for each occupied date by comparing the number of upcoming and in-house reservations with the number of rooms in the requested room type. Updates exclude the reservation being edited from that count. See the [availability service](backend/src/HotelPms.Application/Reservations/RoomTypeAvailability.cs).

Creation and updates acquire a PostgreSQL `SELECT ... FOR UPDATE` lock on the requested room type before checking availability and hold it through commit. If two requests try to book the last room for the same dates, the second waits for the first transaction and sees the newly committed reservation before deciding whether it can proceed.

### Integration Tests

The reservation endpoint tests send HTTP requests to the API against PostgreSQL. They cover creation, retrieval, partial updates, validation errors, and availability conflicts. A concurrency test sends two requests for the last available room and verifies that one returns `201 Created`, the other returns `409 Conflict`, and exactly one reservation is stored. See the [reservation endpoint tests](backend/tests/HotelPms.Api.Tests/Endpoints/Reservations).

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

### Complete Reservation Lifecycle

Add room availability search by property and date range. Support canceling upcoming reservations, assigning rooms at check-in, and recording checkout. Add PostgreSQL integration tests to verify that cancellation releases inventory and invalid status transitions return `409 Conflict`.

### Complete Front-Desk Workflow

Build a React and TypeScript workspace where staff can find guests, search availability, create and update reservations, and handle cancellations, check-ins, and checkouts.

### Enforce Staff Permissions

Let staff sign in and give front-desk clerks access to guest and reservation workflows. Allow managers to manage properties and employees. Verify through integration tests that staff cannot access other properties or modify data outside of their permissions.
