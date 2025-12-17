using ApiGateway.Application.Services;
using HotChocolate;

namespace ApiGateway.API.GraphQL;

public class Query
{
    [GraphQLName("getUser")]
    public async Task<User?> GetUser(
        int id,
        [Service] ProfileAggregationService profileService,
        CancellationToken cancellationToken)
    {
        var profile = await profileService.GetProfileAsync(id, cancellationToken);
        return profile?.User;
    }

    [GraphQLName("getProfile")]
    public async Task<ProfileResponse?> GetProfile(
        int userId,
        [Service] ProfileAggregationService profileService,
        CancellationToken cancellationToken)
    {
        return await profileService.GetProfileAsync(userId, cancellationToken);
    }
}

