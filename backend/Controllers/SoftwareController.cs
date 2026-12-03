using bugtracker.Dtos;
using bugtracker.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using bugtracker.Security;

namespace bugtracker.Controllers;

[ApiController]
[Authorize(Roles = RoleNames.ProjectMembers)]
[Route("api/software")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class SoftwareController : ControllerBase
{
    private readonly ISoftwareService _softwareService;

    public SoftwareController(ISoftwareService softwareService)
    {
        _softwareService = softwareService;
    }

    [HttpGet]
    [EndpointSummary("Список программного обеспечения")]
    [ProducesResponseType(typeof(List<SoftwareDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SoftwareDto>>> GetAll(CancellationToken cancellationToken)
    {
        var software = await _softwareService.GetAllAsync(cancellationToken);

        return Ok(software);
    }

    [HttpGet("{id:int}")]
    [EndpointSummary("ПО по идентификатору")]
    [ProducesResponseType(typeof(SoftwareDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SoftwareDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var software = await _softwareService.GetByIdAsync(id, cancellationToken);

        if (software is null)
        {
            return NotFound();
        }

        return Ok(software);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.TeamLead)]
    [EndpointSummary("Добавить программное обеспечение")]
    [ProducesResponseType(typeof(SoftwareDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SoftwareDto>> Create(
        [FromBody] CreateSoftwareRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _softwareService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}