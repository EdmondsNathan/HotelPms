# Hotel Property Management System

A hotel property management system in development built with ASP.NET Core, EF Core, and PostgreSQL.
The API supports creating and retrieving reservations.

## Getting Started

### Requirements

- Docker
- Docker Compose

### Optional Tools

- [Just Command Runner](http://github.com/casey/just) for the command shortcuts used in the guide
- [Rainfrog](https://github.com/achristmascarl/rainfrog) for easily browsing the PostgreSQL database from your terminal

### Running the Application

From the repository root, build and start the application services with either:

```sh
docker compose up --build -d
```

```sh
just up
```

Running either command will:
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

### View the Database

View the database using any of the following commands:

```sh
docker compose exec db psql -U hotelpms -d hotelpmsdb
```

```sh
just psql
```

```sh
just rainfrog
```

### View OpenApi Document

You can view the OpenAPI document in any of the following ways:

<http://localhost:5203/openapi/v1.json>

```sh
curl --fail http://localhost:5203/openapi/v1.json
```

```sh
just curl-openapi
```

### Running the Test Suite

Run the test suite using either:

```sh
docker compose run --build --rm test
```

```sh
just test
```

Running the test suite will start PostgreSQL if needed and run the tests in a temporary container.
The test database stays open after running the tests and can be inspected with any of the following:

```sh
docker compose exec db psql -U hotelpms -d hotel_pms_test
```

```sh
just psql-test
```

```sh
just rainfrog-test
```

### Stopping the Application

To stop the API and database, you can close the app with either:

```sh
docker compose down
```

```sh
just down
```

#### Deleting the Local Database

To stop the application and permanently delete its local PostgreSQL data, run:

```sh
docker compose down -v
```
