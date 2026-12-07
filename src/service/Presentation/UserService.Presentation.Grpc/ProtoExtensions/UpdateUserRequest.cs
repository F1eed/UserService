using Itmo.HighLoad.Application.Model.Users;
using Itmo.HighLoad.Application.Model.Users.ValueObjects;
using UserService.Presentation.Grpc.Mapping;

namespace UserService.Presentation.Grpc;

public sealed partial class UpdateUserRequest : IUpdateUserRequest
{
    Password? IUpdateUserRequest.Password => HasPassword ? new Password(Password) : null;

    string? IUpdateUserRequest.Name => HasName ? Name : null;

    string? IUpdateUserRequest.Surname => HasSurname ? Surname : null;

    BirthDate? IUpdateUserRequest.DateOfBirth => BirthDate?.MapToDomain();
}
