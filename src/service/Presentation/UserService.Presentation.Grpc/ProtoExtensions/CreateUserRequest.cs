using Itmo.HighLoad.Application.Model.Users;
using Itmo.HighLoad.Application.Model.Users.ValueObjects;
using UserService.Presentation.Grpc.Mapping;

namespace UserService.Presentation.Grpc;

public sealed partial class CreateUserRequest : ICreateUserRequest
{
    Login ICreateUserRequest.Login => new(Login);

    Password ICreateUserRequest.Password => new(Password);

    BirthDate? ICreateUserRequest.DateOfBirth => BirthDate?.MapToDomain();
}