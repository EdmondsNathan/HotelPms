# Hotel Property Management System

A backend for a Hotel PMS using ASP.NET Core, EF Core, and PostgreSQL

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
- Apply EF Core migrations to setup the database
- Seed the database with demo data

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
The database stays open after running the tests and can be inspected with any of the following:

```sh
docker compose exec db psql -U hotelpms -d hotel_pms_test
```

```sh
just psql-test
```

```sh
just rainfrog-test
```
