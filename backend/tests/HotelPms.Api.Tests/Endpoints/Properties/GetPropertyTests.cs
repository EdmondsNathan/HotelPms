namespace HotelPms.Api.Tests.Endpoints.Properties;

[Collection("PostgreSQL integration tests")]
public class GetPropertyTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetProperty_Successful()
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
}
