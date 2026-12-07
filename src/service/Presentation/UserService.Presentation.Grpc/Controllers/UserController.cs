using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Itmo.HighLoad.Application.Contracts.Users;
using Itmo.HighLoad.Application.Contracts.Users.Operations;
using System.Diagnostics;
using UserService.Presentation.Grpc.Mapping;

namespace UserService.Presentation.Grpc.Controllers;

public class UserController : UserService.UserServiceBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    public override async Task<CreateUserResponse> CreateUsersController(
        CreateUserRequest request,
        ServerCallContext context)
    {
        CreateUser.Result response = await _userService.CreateUserAsync(
            new CreateUser.Request(request.Entry),
            context.CancellationToken);

        if (response is CreateUser.Result.Success success)
        {
            return new CreateUserResponse
            {
                User = success.User.MapToProto(),
            };
        }

        throw new UnreachableException();
    }

    public override async Task<GetUserResponse> GetUserController(
        GetUserRequest request,
        ServerCallContext context)
    {
        GetUser.Result serviceResult = await _userService.GetUserAsync(
            new GetUser.Request(request),
            context.CancellationToken);

        return serviceResult switch
        {
            GetUser.Result.Success success => new GetUserResponse
            {
                User = success.User.MapToProto(),
            },
            GetUser.Result.Failure failure => throw new RpcException(new Status(
                StatusCode.NotFound,
                failure.ErrorMessage)),
            _ => throw new UnreachableException(),
        };
    }

    public override async Task<GetUsersResponse> GetUsersController(
        GetUsersRequest request,
        ServerCallContext context)
    {
        GetUsers.Result serviceResult = await _userService.GetUsersAsync(
            new GetUsers.Request(request),
            context.CancellationToken);

        return serviceResult switch
        {
            GetUsers.Result.Success success => new GetUsersResponse
            {
                Users = { success.Users.Select(x => x.MapToProto()) },
            },
            GetUsers.Result.Failure failure => throw new RpcException(new Status(
                StatusCode.NotFound,
                failure.ErrorMessage)),
            _ => throw new UnreachableException(),
        };
    }

    public override async Task<UpdateUserResponse> UpdateUserController(
        UpdateUserRequest request,
        ServerCallContext context)
    {
        UpdateUser.Result serviceResult = await _userService.UpdateUserAsync(
            new UpdateUser.Request(request),
            context.CancellationToken);

        return serviceResult switch
        {
            UpdateUser.Result.Success success => new UpdateUserResponse
            {
                Reply = success.SuccessMessage,
            },

            UpdateUser.Result.NotFound =>
                throw new RpcException(new Status(StatusCode.NotFound, "User not found")),

            _ => throw new UnreachableException(),
        };
    }

    public override async Task<Empty> DeleteUserController(
        DeleteUserRequest request,
        ServerCallContext context)
    {
        await _userService.DeleteUserAsync(
            new DeleteUser.Request(request),
            context.CancellationToken);

        return new Empty();
    }
}
