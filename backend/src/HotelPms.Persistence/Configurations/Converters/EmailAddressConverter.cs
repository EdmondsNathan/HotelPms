using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HotelPms.Persistence.Configurations.Converters;

public class EmailAddressConverter() : ValueConverter<EmailAddress, string>(
    email => email.Value,
    value => new EmailAddress(value));
