using Grpc.Core;
using UserService.Application.DTOs;
using UserService.Application.Interfaces;
using UserService.Protos;

namespace UserService.API.Services;

public class UserGrpcService : UserService.Protos.UserService.UserServiceBase
{
    private readonly IUserService _userService;

    public UserGrpcService(IUserService userService)
    {
        _userService = userService;
    }

    public override async Task<UserResponse> GetUser(GetUserRequest request, ServerCallContext context)
    {
        var user = await _userService.GetUserByIdAsync(request.Id, context.CancellationToken);
        if (user != null)
        {
            return new UserResponse
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                CreatedAt = user.CreatedAt.ToString("O")
            };
        }

        throw new RpcException(new Status(StatusCode.NotFound, $"User with id {request.Id} not found"));
    }

    public override async Task<GetAllUsersResponse> GetAllUsers(GetAllUsersRequest request, ServerCallContext context)
    {
        var users = await _userService.GetAllUsersAsync(context.CancellationToken);
        var response = new GetAllUsersResponse();
        response.Users.AddRange(users.Select(u => new UserResponse
        {
            Id = u.Id,
            Name = u.Name,
            Email = u.Email,
            CreatedAt = u.CreatedAt.ToString("O")
        }));

        return response;
    }
}

