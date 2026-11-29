
using DocumentApproval.Domain.Constants;
using DocumentApproval.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentApproval.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(
        UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        int page = 1,
        int pageSize = 20)
    {
        if (page < 1 || page > 10000 ||
            pageSize < 1 || pageSize > 100)
        {
            return BadRequest();
        }

        var users = await _userManager.Users
            .OrderBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var response = new List<object>();

        foreach (var user in users)
        {
            response.Add(new
            {
                user.Id,
                user.Email,
                user.FullName,
                Roles = await _userManager
                    .GetRolesAsync(user)
            });
        }

        return Ok(response);
    }

    [HttpPost("users/{userId}/approver")]
    public async Task<IActionResult> AssignApprover(
        string userId)
    {
        var user =
            await _userManager.FindByIdAsync(userId);

        if (user == null)
            return NotFound();

        if (await _userManager.IsInRoleAsync(
                user, Roles.Approver))
        {
            return Ok(new
            {
                message = "User is already an approver."
            });
        }

        var result =
            await _userManager.AddToRoleAsync(
                user, Roles.Approver);

        if (!result.Succeeded)
            return Problem(statusCode: 500);

        return Ok(new
        {
            message = "Approver role assigned."
        });
    }

    [HttpDelete("users/{userId}/approver")]
    public async Task<IActionResult> RemoveApprover(
        string userId)
    {
        var user =
            await _userManager.FindByIdAsync(userId);

        if (user == null)  
            return NotFound();

        if (!await _userManager.IsInRoleAsync(
                user, Roles.Approver))
        {
            return NoContent();
        }

        var result =
            await _userManager.RemoveFromRoleAsync(
                user, Roles.Approver);

        if (!result.Succeeded)
            return Problem(statusCode: 500);

        return NoContent();
    }
}
