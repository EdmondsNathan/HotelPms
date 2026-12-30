# Hotel Property Management System

A hotel property management system in development for front-desk staff and property managers. The React demo provides keyboard-first navigation and a paginated reservation results screen. The ASP.NET Core API supports creating, retrieving, and updating reservations with EF Core and PostgreSQL.

The API uses PostgreSQL row locks to protect nightly room availability. When two requests compete for the last available room on the same dates, an integration test verifies that one succeeds while the other receives `409 Conflict`.

## Getting Started

### Requirements

- Docker
- Docker Compose

### Running the Application

1. From the repository root, build and start the application services:

```sh
docker compose up --build -d
```

2. Open <http://localhost:5173>. The application displays the property's name at the top, a main menu on the left, a workspace for selected screens, and keyboard shortcut hints in the bottom status bar.
3. Navigate the menus with the mouse, numbered shortcuts, or arrow keys and Enter. Press Escape to go back one level or F2 to switch between the workspace and menu.
4. Open **Reservations → Advanced Search** (press `1`, then `4` from the main menu) to view seeded reservations for December 2026. Use **Previous** and **Next** to browse the results. The other menu screens are currently under development.

#### Stopping the Application

Stop the frontend, API, and database with Docker Compose:

```sh
docker compose down
```

To stop the application and permanently delete its local PostgreSQL data, run:

```sh
docker compose down -v
```

## Design Decisions

### Reservation Validation

The API validates required fields on creation and returns field-level errors for invalid input. Checkout must be on or after check-in. For partial updates, the handler validates the resulting stay after applying the supplied fields and checks that any new room type belongs to the reservation's current property. See the [create validator](backend/src/HotelPms.Application/Reservations/CreateReservation/CreateReservationCommandValidator.cs) and [update handler](backend/src/HotelPms.Application/Reservations/UpdateReservation/UpdateReservationHandler.cs).

### Overbooking Protection

Availability is calculated for each occupied date by comparing the number of upcoming and in-house reservations with the number of rooms in the requested room type. Updates exclude the reservation being edited from that count. See the [availability service](backend/src/HotelPms.Application/Reservations/RoomTypeAvailability.cs).

Creation and updates acquire a PostgreSQL `SELECT ... FOR UPDATE` lock on the requested room type before checking availability and hold it through commit. If two requests try to book the last room for the same dates, the second waits for the first transaction and sees the newly committed reservation before deciding whether it can proceed.

### API Enum Values

The API serializes reservation status, housekeeping status, and membership tier using enum names such as `InHouse`, `Clean`, and `Gold`. OpenAPI also advertises names for the reservation date filter and sort order. Requests can still use the corresponding numeric enum values.

### Integration Tests

The reservation endpoint tests send HTTP requests to the API against PostgreSQL. They cover creation, retrieval, partial updates, validation errors, and availability conflicts. A concurrency test sends two requests for the last available room and verifies that one returns `201 Created`, the other returns `409 Conflict`, and exactly one reservation is stored. See the [reservation endpoint tests](backend/tests/HotelPms.Api.Tests/Endpoints/Reservations).

## Local Development

### Refreshing the Demo Database

Reservation confirmation codes and membership numbers require a fresh demo database.
If your local Compose database predates these fields, run `docker compose down -v`
to delete the local demo volume, then `docker compose up --build -d` to migrate
and seed a new database.

### Running the Tests

Run both suites with `just test`. Install the frontend dependencies first with
`npm --prefix frontend ci`.

### Running the Backend Tests

Run `just test-backend`, or invoke Docker Compose directly:

```sh
docker compose run --build --rm test
```

Running the test suite will start PostgreSQL if needed and run the tests in a temporary container.
You can inspect the test database after the tests finish:

```sh
docker compose exec db psql -U hotelpms -d hotel_pms_test
```

### Running the Frontend Tests

Install dependencies with `npm --prefix frontend ci`, then run
`just test-frontend` to type-check and run the suite. Use
`npm --prefix frontend run test:watch` during development.

The frontend suite covers standalone logic and React interactions. Reservation
results tests supply responses at the frontend API function boundary, so they
run without an API server or database. The backend suite covers the HTTP
endpoints and PostgreSQL behavior.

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

### Optional Tools

If you use [Just command runner](https://github.com/casey/just), run `just` to see shortcuts for starting the app, running tests, and inspecting the database. 

You can also browse PostgreSQL from your terminal with [Rainfrog](https://github.com/achristmascarl/rainfrog).

## Roadmap

- **Reservation search.** Let staff filter a property's reservations by date and open the existing edit form from the results.
- **Front-desk workflow.** Add guest lookup and room availability search, connect the existing creation endpoint to React, and support cancellation, room assignment at check-in, and checkout. Test that cancellation releases inventory and invalid status transitions return `409 Conflict`.
- **Staff permissions.** Add sign-in, give clerks access to guest and reservation workflows, and let managers manage properties and employees. Test that staff can only access their assigned properties and perform actions their roles allow.
