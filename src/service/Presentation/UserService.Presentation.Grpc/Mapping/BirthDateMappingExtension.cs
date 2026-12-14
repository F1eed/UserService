using Itmo.HighLoad.Application.Model.Users.ValueObjects;

namespace UserService.Presentation.Grpc.Mapping;

public static class BirthDateMappingExtension
{
    public static Date MapToProto(this DateOnly date)
        => new Date
        {
            Year = date.Year,
            Day = date.Day,
            Month = date.Month,
        };

    public static BirthDate MapToDomain(this Date date)
        => new BirthDate(new DateOnly(date.Year, date.Month, date.Day));
}