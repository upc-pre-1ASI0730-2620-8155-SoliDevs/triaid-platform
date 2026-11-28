using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using TriAidPlatform.API.Shared.Infrastructure.Interfaces.Asp;
using TriAidPlatform.API.Incidents.Application.CommandServices;
using TriAidPlatform.API.Incidents.Application.QueryServices;
using TriAidPlatform.API.Incidents.Domain.Model.Commands;
using TriAidPlatform.API.Incidents.Domain.Model.Queries;
using TriAidPlatform.API.Incidents.Interfaces.Rest.Resources;
using TriAidPlatform.API.Incidents.Interfaces.Rest.Transform;

namespace TriAidPlatform.API.Incidents.Interfaces.Rest;

/// <summary>
/// API Controller for managing the clinical lifecycle of patient incidents.
/// </summary>
[ApiController]
[Route("[controller]")]
[Produces(MediaTypeNames.Application.Json)]
[Tags("Incidents")]
public class IncidentsController(
    IIncidentCommandService incidentCommandService,
    IIncidentQueryService incidentQueryService,
    Shared.Infrastructure.Localization.IApiMessages messages) : ControllerBase
{
    [EndpointSummary("Get all incidents")]
    [EndpointDescription("Lists the incidents of the institution, optionally filtered by state")]
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<IncidentResource>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAllIncidents(CancellationToken cancellationToken)
    {
        var tenant = HttpContext.StaffInstitution();
        var incidents = await incidentQueryService.Handle(new ListAllIncidentsQuery(), cancellationToken);
        var resources = incidents.Where(i => tenant is null || i.Institution == tenant).Select(IncidentResourceFromEntityAssembler.ToResourceFromEntity);
        return Ok(resources);
    }

    [EndpointSummary("Get an incident by its id")]
    [EndpointDescription("Returns one clinical incident")]
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(IncidentResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIncidentById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var incident = await incidentQueryService.Handle(new GetIncidentByIdQuery(id), cancellationToken);

        return IncidentsActionResultAssembler.ToActionResultFromGetIncidentByIdResult(
            this,
            incident,
            found => Ok(IncidentResourceFromEntityAssembler.ToResourceFromEntity(found))
        );
    }

    /// <param name="resource">Incident to record: episode, metric, measured value and safe range.</param>
    [EndpointSummary("Create incident")]
    [EndpointDescription("Records an out-of-range vital sign or triage condition")]
    [HttpPost]
    [ProducesResponseType(typeof(IncidentResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateIncident([FromBody] CreateIncidentResource resource, CancellationToken cancellationToken)
    {
        var command = IncidentCommandFromResourceAssemblers.ToCommandFromResource(resource);
        var result = await incidentCommandService.Handle(command, cancellationToken);

        return IncidentsActionResultAssembler.ToActionResultFromCommandResult(
            this,
            result,
            created => CreatedAtAction(
                nameof(GetIncidentById),
                new { id = created.Id.Value },
                IncidentResourceFromEntityAssembler.ToResourceFromEntity(created)),
            messages);
    }

    /// <param name="resource">Incident update: state and notes.</param>
    [EndpointSummary("Update incident")]
    [EndpointDescription("Acknowledges, escalates or closes an incident")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(IncidentResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateIncident(
        [FromRoute] int id,
        [FromBody] UpdateIncidentResource resource,
        CancellationToken cancellationToken)
    {
        var command = new UpdateIncidentCommand(id, resource.Severity, resource.EscalatedTo);
        var result = await incidentCommandService.Handle(command, cancellationToken);

        return IncidentsActionResultAssembler.ToActionResultFromCommandResult(
            this,
            result,
            updated => Ok(IncidentResourceFromEntityAssembler.ToResourceFromEntity(updated)),
            messages);
    }
}