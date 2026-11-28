
using DocumentApproval.Application.DTOs.Auth;
using DocumentApproval.Application.Interfaces;
using DocumentApproval.Domain.Constants;
using DocumentApproval.Infrastructure.Identity;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DocumentApproval.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly ApplicationDbContext _dbContext;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _dbContext = dbContext;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterRequest request)
    {
        var fullName = request.FullName.Trim();
        var email = request.Email.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return BadRequest(new
            {
                message = "Full name is required."
            });
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync();

        var existingUser =
            await _userManager.FindByEmailAsync(email);

        if (existingUser != null)
        {
            return Conflict(new
            {
                message = "Registration could not be completed."
            });
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName
        };

        var result = await _userManager.CreateAsync(
            user, request.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Registration failed.",
                errors = result.Errors.Select(x => x.Code)
            });
        }

        var roleResult =
            await _userManager.AddToRoleAsync(
                user, Roles.Owner);

        if (!roleResult.Succeeded)
        {
            return Problem(
                title: "Registration could not be completed.",
                statusCode: 500);
        }

        await transaction.CommitAsync();

        return StatusCode(201, new
        {
            message = "User registered successfully.",
            userId = user.Id
        });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null ||
            await _userManager.IsLockedOutAsync(user))
        {
            return Unauthorized(new
            {
                message = "Invalid credentials."
            });
        }

        var valid = await _userManager.CheckPasswordAsync(
            user, request.Password);

        if (!valid)
        {
            await _userManager.AccessFailedAsync(user);

            return Unauthorized(new
            {
                message = "Invalid credentials."
            });
        }

        var resetResult =
            await _userManager.ResetAccessFailedCountAsync(user);

        if (!resetResult.Succeeded)
        {
            return Problem(statusCode: 500);
        }

        var roles = await _userManager.GetRolesAsync(user);

        var response = _tokenService.GenerateToken(
            user.Id,
            user.Email!,
            user.FullName,
            roles);

        return Ok(response);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
            return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new
        {
            user.Id,
            user.Email,
            user.FullName,
            Roles = roles
        });
    }
}

