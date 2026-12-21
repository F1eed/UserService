using Itmo.HighLoad.Application.Model.Users.ValueObjects;

namespace Itmo.HighLoad.Application.Model.Users;

public interface IUser
{
    Login Login { get; }

    Password Password { get; }

    string Name { get; }

    string Surname { get; }

    BirthDate? DateOfBirth { get; }

    UserId UserId { get; }
}