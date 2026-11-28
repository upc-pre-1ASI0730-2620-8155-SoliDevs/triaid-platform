using TriAidPlatform.API.Shared.Infrastructure.Localization;
using Microsoft.AspNetCore.Mvc;
using TriAidPlatform.API.Subscription.Domain.Model;
using TriAidPlatform.API.Subscription.Domain.Repositories;
using TriAidPlatform.API.Subscription.Interfaces.REST.Resources;
using TriAidPlatform.API.Subscription.Interfaces.REST.Transform;

namespace TriAidPlatform.API.Subscription.Interfaces.REST;

/**
 * REST facade for the Institution aggregate (US54). Exposes the
 * contracting party of every subscription under /institutions.
 */
[ApiController]
[Route("institutions")]
public class InstitutionsController(IInstitutionRepository repository,
    IApiMessages messages) : ControllerBase
{
    /// <summary>Lists every registered institution.</summary>
    [ProducesResponseType(typeof(IEnumerable<InstitutionResource>), StatusCodes.Status200OK)]
    [EndpointSummary("Get all institutions")]
    [EndpointDescription("Lists the registered institutions")]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InstitutionResource>>> GetAll(CancellationToken cancellationToken)
    {
        var institutions = await repository.ListAsync(cancellationToken);
        return Ok(institutions.Select(InstitutionResourceFromEntityAssembler.ToResource));
    }

    /// <summary>Gets a single institution by its identifier.</summary>
    [ProducesResponseType(typeof(InstitutionResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Get an institution by its id")]
    [EndpointDescription("Returns one institution")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<InstitutionResource>> GetById(int id, CancellationToken cancellationToken)
    {
        var institution = await repository.FindByIdAsync(id, cancellationToken);
        return institution is null
            ? NotFound(new { message = messages["InstitutionNotFound", id] })
            : Ok(InstitutionResourceFromEntityAssembler.ToResource(institution));
    }

    /// <summary>Registers a new contracting institution (US54).</summary>
    /// <param name="resource">Institution to register: name, admin user and contact e-mail.</param>
    [ProducesResponseType(typeof(InstitutionResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [EndpointSummary("Create institution")]
    [EndpointDescription("Registers an institution")]
    [HttpPost]
    public async Task<ActionResult<InstitutionResource>> Create(
        [FromBody] CreateInstitutionResource resource, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(resource.Name))
            return BadRequest(new { message = messages["InstitutionNameRequired"] });

        if (await repository.ExistsByRucAsync(resource.Ruc, cancellationToken))
            return Conflict(new { message = messages["InstitutionRucExists", resource.Ruc] });

        if (await repository.FindByNameAsync(resource.Name.Trim(), cancellationToken) is not null)
            return Conflict(new { message = messages["InstitutionNameExists", resource.Name] });

        var institution = new Institution
        {
            Name = resource.Name.Trim(),
            Ruc = resource.Ruc,
            Address = resource.Address,
            Phone = resource.Phone,
            Email = resource.Email,
            Active = true
        };

        await repository.AddAsync(institution, cancellationToken);
        await repository.CompleteAsync(cancellationToken);

        var created = InstitutionResourceFromEntityAssembler.ToResource(institution);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
