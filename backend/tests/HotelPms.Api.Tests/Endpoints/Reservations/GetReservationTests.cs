namespace HotelPms.Api.Tests.Endpoints.Reservations;

[Collection("PostgreSQL integration tests")]
public class GetReservationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetReservation_Successful()
    {
        // Todo
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        // Todo
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        // Todo
    }

    [Fact]
    public async Task NotAGuid_ReturnsBadRequest()
    {
        // Todo
    }
}
