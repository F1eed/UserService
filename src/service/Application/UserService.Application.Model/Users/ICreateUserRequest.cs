using Itmo.HighLoad.Application.Model.Users.ValueObjects;

namespace Itmo.HighLoad.Application.Model.Users;

public interface ICreateUserRequest
{
    Login Login { get; }

    Password Password { get; }

    string Name { get; }

    string Surname { get; }

    BirthDate? DateOfBirth { get; }
}