using ApiGateway.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly ProfileAggregationService _profileService;
    private readonly ILogger<ProfileController> _logger;

    public ProfileController(ProfileAggregationService profileService, ILogger<ProfileController> logger)
    {
        _profileService = profileService;
        _logger = logger;
    }

    [HttpGet("{userId}")]
    public async Task<ActionResult> GetProfile(int userId, CancellationToken cancellationToken)
    {
        var profile = await _profileService.GetProfileAsync(userId, cancellationToken);
        if (profile == null)
        {
            return NotFound();
        }
        return Ok(profile);
    }
}

