using Itmo.HighLoad.Application.Abstractions.Persistence.Repositories;
using Itmo.HighLoad.Application.Model.Users;
using Itmo.HighLoad.Application.Model.Users.ValueObjects;
using Itmo.HighLoad.Infrastructure.Persistence.Models;
using Npgsql;
using NpgsqlTypes;
using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using UserQueryByNameAndSurname = Itmo.HighLoad.Application.Abstractions.Persistence.Queries.UserQueryByNameAndSurname;
using UserUpdateQuery = Itmo.HighLoad.Application.Abstractions.Persistence.Queries.UserUpdateQuery;

namespace Itmo.HighLoad.Infrastructure.Persistence;

internal class UserRepository : IUserRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public UserRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IUserData> AddUserAsync(
        IUser user,
        CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = await _dataSource
            .OpenConnectionAsync(cancellationToken);

        const string sql = """
        INSERT INTO users (user_login, user_password, user_name, user_surname, user_date_of_birth)
        VALUES (@user_login, @user_password, @user_name, @user_surname, @user_date_of_birth)
        RETURNING user_id, user_login, user_password, user_name, user_surname, user_date_of_birth
        """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("user_login", user.Login.Value));
        command.Parameters.Add(new NpgsqlParameter("user_password", user.Password.Value));
        command.Parameters.Add(new NpgsqlParameter("user_name", user.Name));
        command.Parameters.Add(new NpgsqlParameter("user_surname", user.Surname));
        command.Parameters.Add(new NpgsqlParameter<DateOnly?>("user_date_of_birth", NpgsqlDbType.Date)
        {
            TypedValue = user.DateOfBirth?.Value,
        });

        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        if (await reader.ReadAsync(cancellationToken) is false)
        {
            throw new InvalidOperationException("INSERT did not return the created user.");
        }

        return ReadUserData(reader);
    }

    public async Task<IUserData?> QueryByIdAsync(
        long userId,
        CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        const string sql = """
        SELECT user_id,
            user_login,
            user_password,
            user_name,
            user_surname,
            user_date_of_birth
        FROM users
        WHERE (user_id = :id)
        """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("id", userId));
        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        if (await reader.ReadAsync(cancellationToken) is false)
        {
            return null;
        }

        return ReadUserData(reader);
    }

    public async IAsyncEnumerable<IUserData> QueryByNameAndSurnameAsync(
        UserQueryByNameAndSurname query,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        const string sql = """
        SELECT user_id,
            user_login,
            user_password,
            user_name,
            user_surname,
            user_date_of_birth
        FROM users
        WHERE (:user_name = user_name) AND (:user_surname = user_surname)
        """;

        string name = query.Name;
        string surname = query.Surname;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("user_name", name));
        command.Parameters.Add(new NpgsqlParameter("user_surname", surname));
        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            yield return ReadUserData(reader);
        }
    }

    public async Task<IUserData?> UpdateUserAsync(
        UserUpdateQuery query,
        CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        const string sql = """
        UPDATE users 
        SET user_password = COALESCE(:password, user_password),
            user_name = COALESCE(:name, user_name),
            user_surname = COALESCE(:surname, user_surname),
            user_date_of_birth = COALESCE (:date_of_birth, user_date_of_birth),
            updated_at = now()
        WHERE (user_id = :id)
        RETURNING user_id, user_login, user_password, user_name, user_surname, user_date_of_birth
        """;

        long userId = query.Id;
        string? name = query.Name;
        string? surname = query.Surname;
        string? password = query.Password;
        DateOnly? dateOfBirth = query.DateOfBirth;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("id", userId));
        command.Parameters.Add(new NpgsqlParameter<string?>("name", name));
        command.Parameters.Add(new NpgsqlParameter<string?>("surname", surname));
        command.Parameters.Add(new NpgsqlParameter<string?>("password", password));
        command.Parameters.Add(new NpgsqlParameter<DateOnly?>("date_of_birth", dateOfBirth));

        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUserData(reader) : null;
    }

    public async Task DeleteUserAsync(
        long userId,
        CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        const string sql = """
        DELETE FROM users
        WHERE (user_id = :id)
        """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.Add(new NpgsqlParameter("id", userId));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static UserDbModel ReadUserData(DbDataReader reader)
    {
        int birthDateOrdinal = reader.GetOrdinal("user_date_of_birth");

        BirthDate? birthDate = reader.IsDBNull(birthDateOrdinal)
            ? null
            : new BirthDate(reader.GetFieldValue<DateOnly>(birthDateOrdinal));

        return new UserDbModel(
            new Login(reader.GetString("user_login")),
            new Password(reader.GetString("user_password")),
            reader.GetString("user_name"),
            reader.GetString("user_surname"),
            birthDate,
            new UserId(reader.GetInt64("user_id")));
    }
}