using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HotelPms.Persistence.Configurations.Converters;

public class PhoneNumberConverter() : ValueConverter<PhoneNumber, string>(
    phone => phone.Value,
    value => new PhoneNumber(value));
