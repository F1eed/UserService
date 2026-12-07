using Itmo.HighLoad.Application.Model.Users;
using Itmo.HighLoad.Application.Model.Users.ValueObjects;

namespace Itmo.HighLoad.Infrastructure.Persistence.Models;

internal sealed record UserDbModel(
    Login Login,
    Password Password,
    string Name,
    string Surname,
    BirthDate? DateOfBirth,
    UserId UserId) : IUserData;