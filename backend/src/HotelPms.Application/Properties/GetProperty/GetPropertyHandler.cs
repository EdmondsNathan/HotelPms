using FluentValidation;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Properties.GetProperty;

public class GetPropertyHandler(
    HotelPmsDbContext dbContext,
    Ivalidator<GetPropertyQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetPropertyQuery> _validator = validator;

    public async Task<PropertyResult<ProeprtyResponse>> HandleAsync(
        GetPropertyQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new PropertyValidationError(validation);
        }

        var property = await _dbContext.Property.FindAsync(
            [query.Id],
            cancellationToken);
        if (property is null)
        {
            return new PropertyNotFound(
                $"Property {query.Id} was not found.");
        }

        return PropertyResponse.FromProperty(property);
    }
    }
}
