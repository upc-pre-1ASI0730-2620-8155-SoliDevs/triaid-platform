using TriAidPlatform.API.Shared.Infrastructure.Localization;
using Microsoft.AspNetCore.Mvc;
using TriAidPlatform.API.Shared.Domain.Repositories;
using TriAidPlatform.API.PatientRegistration.Domain.Model.Aggregates;
using TriAidPlatform.API.PatientRegistration.Domain.Model.ValueObjects;
using TriAidPlatform.API.PatientRegistration.Domain.Repositories;
using TriAidPlatform.API.PatientRegistration.Domain.Services;
using TriAidPlatform.API.PatientRegistration.Interfaces.REST.Resources;
using TriAidPlatform.API.PatientRegistration.Interfaces.REST.Transform;
using TriAidPlatform.API.Shared.Application.Patterns;
using TriAidPlatform.API.Shared.Infrastructure.Interfaces.Asp;

namespace TriAidPlatform.API.PatientRegistration.Interfaces.REST;

/// <summary>
/// REST facade of the triage episode that starts the emergency attention of a patient.
/// Exposes the episode lifecycle under /triage-episodes.
/// </summary>
/// <param name="triageEpisodeService">Use cases of the triage episode.</param>
/// <param name="episodeRepository">Repository used for read-only queries.</param>
[ApiController]
[Route("episodes")]
[Produces("application/json")]
public class TriageEpisodesController(
    ITriageEpisodeService triageEpisodeService,
    ITriageEpisodeRepository episodeRepository,
    IUnitOfWork unitOfWork,
    IApiMessages messages) : ControllerBase
{
    /// <summary>Lists every triage episode.</summary>
    [ProducesResponseType(typeof(IEnumerable<TriageEpisodeResource>), StatusCodes.Status200OK)]
    [EndpointSummary("Get all episodes")]
    [EndpointDescription("Lists the triage episodes of the institution")]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TriageEpisodeResource>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var tenant = HttpContext.StaffInstitution();
        var episodes = await episodeRepository.ListAsync(cancellationToken);
        // Staff only see the episodes of their own institution.
        return Ok(episodes.Where(e => tenant is null || e.Institution == tenant).Select(TriageEpisodeResourceFromEntityAssembler.ToResourceFromEntity));
    }

    /// <summary>Gets a single triage episode by its identifier.</summary>
    [ProducesResponseType(typeof(TriageEpisodeResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Get an episode by its id")]
    [EndpointDescription("Returns one triage episode")]
    [HttpGet("{episodeId:int}")]
    public async Task<ActionResult<TriageEpisodeResource>> GetById(int episodeId, CancellationToken cancellationToken)
    {
        var episode = await episodeRepository.FindByIdAsync(episodeId, cancellationToken);
        return episode is null
            ? NotFound(new { message = messages["EpisodeNotFound", episodeId] })
            : Ok(TriageEpisodeResourceFromEntityAssembler.ToResourceFromEntity(episode));
    }

    /// <summary>Lists the episodes of a patient, most recent first.</summary>
    [ProducesResponseType(typeof(IEnumerable<TriageEpisodeResource>), StatusCodes.Status200OK)]
    [EndpointSummary("Get episodes by patient id")]
    [EndpointDescription("Lists the episodes of one patient")]
    [HttpGet("patient/{patientId:int}")]
    public async Task<ActionResult<IEnumerable<TriageEpisodeResource>>> GetByPatientIdAsync(
        int patientId, CancellationToken cancellationToken)
    {
        var episodes = await episodeRepository.FindByPatientIdAsync(patientId, cancellationToken);
        return Ok(episodes.Select(TriageEpisodeResourceFromEntityAssembler.ToResourceFromEntity));
    }

    /// <summary>Opens a new triage episode for a registered patient.</summary>
    /// <param name="resource">Episode to open: patient identifier, institution and arrival channel.</param>
    [ProducesResponseType(typeof(TriageEpisodeResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EndpointSummary("Open episode")]
    [EndpointDescription("Opens a triage episode for a patient (admission)")]
    [HttpPost]
    public async Task<ActionResult<TriageEpisodeResource>> OpenAsync(
        [FromBody] OpenTriageEpisodeResource resource, CancellationToken cancellationToken)
    {
        try
        {
            var command = TriageEpisodeResourceFromEntityAssembler.ToCommandFromResource(resource);
            var result = await triageEpisodeService.OpenAsync(command, cancellationToken);
            return result.Fold<ActionResult<TriageEpisodeResource>>(
                episode =>
                {
                    var created = TriageEpisodeResourceFromEntityAssembler.ToResourceFromEntity(episode);
                    return CreatedAtAction(nameof(GetById), new { episodeId = created.Id }, created);
                },
                ToErrorResponse);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
    }

    /// <summary>Stores the confirmed vital readings of an episode.</summary>
    /**
     * <summary>
     *     Replaces the vital signs of an episode with the confirmed readings.
     *     The state changes through the dedicated endpoints (start-triage, attended, referred).
     * </summary>
     * <param name="episodeId">Identifier of the episode.</param>
     * <param name="resource">Vital readings as a JSON object.</param>
     * <param name="cancellationToken">Token to observe for cancellation.</param>
     * <returns>The updated episode.</returns>
     * <response code="200">Episode updated.</response>
     * <response code="400">The vitals are missing or are not an object.</response>
     * <response code="404">Episode not found.</response>
     */
    [ProducesResponseType(typeof(TriageEpisodeResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Update episode vitals")]
    [EndpointDescription("Replaces the vital signs of an episode with the confirmed readings")]
    [HttpPut("{episodeId:int}")]
    public async Task<IActionResult> UpdateVitals(int episodeId,
        [FromBody] UpdateEpisodeVitalsResource? resource, CancellationToken cancellationToken)
    {
        if (resource?.Vitals is not { ValueKind: System.Text.Json.JsonValueKind.Object } vitals)
            return BadRequest(new { message = "vitals must be a JSON object with the confirmed readings" });

        var tenant = HttpContext.StaffInstitution();
        var episode = await episodeRepository.FindByIdAsync(episodeId, cancellationToken);
        if (episode is null || (tenant is not null && episode.Institution != tenant))
            return NotFound(new { message = "episode-not-found" });

        episode.UpdateVitals(vitals.GetRawText());
        episodeRepository.Update(episode);
        await unitOfWork.CompleteAsync(cancellationToken);
        return Ok(TriageEpisodeResourceFromEntityAssembler.ToResourceFromEntity(episode));
    }

    /// <summary>Moves a waiting episode to triage.</summary>
    [EndpointSummary("Start triage")]
    [EndpointDescription("Marks that triage started for the episode")]
    [HttpPut("{episodeId:int}/start-triage")]
    public async Task<ActionResult<TriageEpisodeResource>> StartTriageAsync(
        int episodeId, CancellationToken cancellationToken) =>
        ToOkResponse(await triageEpisodeService.StartTriageAsync(episodeId, cancellationToken));

    /// <summary>Closes an episode in triage as attended.</summary>
    [ProducesResponseType(typeof(TriageEpisodeResource), StatusCodes.Status200OK)]
    [EndpointSummary("Mark episode attended")]
    [EndpointDescription("Marks the patient as attended and closes the open referral")]
    [HttpPut("{episodeId:int}/attended")]
    public async Task<ActionResult<TriageEpisodeResource>> MarkAttendedAsync(
        int episodeId, CancellationToken cancellationToken) =>
        ToOkResponse(await triageEpisodeService.MarkAttendedAsync(episodeId, cancellationToken));

    /// <summary>Closes an episode in triage as referred to a specialty.</summary>
    [ProducesResponseType(typeof(TriageEpisodeResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [EndpointSummary("Mark episode referred")]
    [EndpointDescription("Marks the episode as referred to a specialty")]
    [HttpPut("{episodeId:int}/referred")]
    public async Task<ActionResult<TriageEpisodeResource>> MarkReferredAsync(
        int episodeId, CancellationToken cancellationToken) =>
        ToOkResponse(await triageEpisodeService.MarkReferredAsync(episodeId, cancellationToken));

    private ActionResult<TriageEpisodeResource> ToOkResponse(Result<TriageEpisode, PatientRegistrationError> result) =>
        result.Fold<ActionResult<TriageEpisodeResource>>(
            episode => Ok(TriageEpisodeResourceFromEntityAssembler.ToResourceFromEntity(episode)),
            ToErrorResponse);

    private ActionResult<TriageEpisodeResource> ToErrorResponse(PatientRegistrationError error) => error.Type switch
    {
        EPatientRegistrationErrorType.NotFound => NotFound(new { message = (messages.Find("Registration", error.Type) ?? error.Message) }),
        EPatientRegistrationErrorType.Conflict => Conflict(new { message = (messages.Find("Registration", error.Type) ?? error.Message) }),
        _ => BadRequest(new { message = (messages.Find("Registration", error.Type) ?? error.Message) })
    };
}
