using Itmo.HighLoad.Application.Model.Users;
using Itmo.HighLoad.Application.Model.Users.ValueObjects;
using UserService.Presentation.Grpc.Mapping;

namespace UserService.Presentation.Grpc;

public sealed partial class UserEntry : IUser
{
    Login IUser.Login => new Login(Login);

    Password IUser.Password => new Password(Password);

    BirthDate? IUser.DateOfBirth => BirthDate?.MapToDomain();
}