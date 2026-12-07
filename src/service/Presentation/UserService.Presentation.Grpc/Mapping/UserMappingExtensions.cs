using Itmo.HighLoad.Application.Model.Users;

namespace UserService.Presentation.Grpc.Mapping;

public static class UserMappingExtensions
{
    public static UserData MapToProto(this IUserData user)
        => new UserData
        {
            Id = user.UserId.Value,
            Login = user.Login.Value,
            Name = user.Name,
            Surname = user.Surname,
            BirthDate = user.DateOfBirth?.Value?.MapToProto(),
        };
}
