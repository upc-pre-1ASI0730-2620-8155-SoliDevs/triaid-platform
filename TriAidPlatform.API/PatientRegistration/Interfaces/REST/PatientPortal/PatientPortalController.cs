using TriAidPlatform.API.Shared.Infrastructure.Localization;
using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using TriAidPlatform.API.Shared.Infrastructure.Interfaces.Asp;
using TriAidPlatform.API.Iam.Infrastructure.Pipeline.Middleware.Attributes;
using TriAidPlatform.API.PatientRegistration.Application.Internal;
using TriAidPlatform.API.PatientRegistration.Application.OutboundServices;
using TriAidPlatform.API.PatientRegistration.Interfaces.REST.PatientPortal;

namespace TriAidPlatform.API.PatientRegistration.Interfaces.REST.PatientPortal;

/// <summary>
/// Read-only endpoints of the patient portal. Every response is scoped to the
/// patient identified by the bearer token: the client never sends a patient id,
/// so one patient can never read another one's record. The data comes from
/// <see cref="IPortalOverviewService"/>, the application service that assembles it.
/// </summary>
/// <param name="portalOverviewService">Portal read model.</param>
/// <param name="messages">Localized error messages.</param>
[ApiController]
[Route("portal")]
[Produces(MediaTypeNames.Application.Json)]
[Tags("Patient Portal")]
[AuthorizePatient]
public class PatientPortalController(IPortalOverviewService portalOverviewService, IApiMessages messages) : ControllerBase
{
    /// <summary>
    /// Everything the portal needs in one call: patient, latest episode, classification,
    /// referral and the live queue position.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    [EndpointSummary("Get patient overview")]
    [EndpointDescription("Returns the patient, latest episode, classification, referral, queue and vitals")]
    [HttpGet("overview")]
    [ProducesResponseType(typeof(PatientOverviewResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PatientOverviewResource>> Overview(CancellationToken cancellationToken)
    {
        var overview = await portalOverviewService.BuildAsync(HttpContext.CurrentPatientId(), cancellationToken);
        if (overview is null) return NotFound(new { message = messages["PortalPatientNotFound"] });
        return Ok(ToResource(overview));
    }

    /// <summary>
    /// Live queue position for the patient's current referral. Polled every 45 seconds
    /// while the "my turn" screen is visible.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    [EndpointSummary("Get queue position")]
    [EndpointDescription("Returns the live queue position of the patient")]
    [HttpGet("queue")]
    [ProducesResponseType(typeof(QueuePositionResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QueuePositionResource>> Queue(CancellationToken cancellationToken)
    {
        var (queue, hasEpisode, hasReferral) = await portalOverviewService.QueueAsync(HttpContext.CurrentPatientId(), cancellationToken);
        if (!hasEpisode) return NotFound(new { message = messages["PortalNoEpisode"] });
        if (!hasReferral) return NotFound(new { message = messages["PortalNotReferred"] });
        return Ok(ToResource(queue!));
    }

    private static PatientOverviewResource ToResource(PortalOverview overview) => new(
        new PatientPortalResource(overview.Patient.Id, overview.Patient.Dni, overview.Patient.FullName, overview.Patient.BirthDate, overview.Patient.Email),
        overview.Episode is null ? null : new TriageEpisodeResource(overview.Episode.Id, overview.Episode.ArrivalTime, overview.Episode.State),
        overview.Classification is null ? null : new ClassificationPortalResource(
            overview.Classification.EpisodeId, overview.Classification.Level, overview.Classification.State, overview.Classification.ConfirmedAt),
        overview.Referral is null ? null : new ReferralPortalResource(
            overview.Referral.Id, overview.Referral.Specialty, overview.Referral.Room, overview.Referral.ReferredAt, overview.Referral.State, overview.Referral.VoucherToken),
        overview.Queue is null ? null : ToResource(overview.Queue),
        overview.Vitals is null ? null : new VitalsPortalResource(
            Reading(overview.Vitals.BloodPressure), Reading(overview.Vitals.OxygenSaturation), Reading(overview.Vitals.HeartRate), Reading(overview.Vitals.Temperature)));

    private static QueuePositionResource ToResource(QueuePosition queue) =>
        new(queue.Ahead, queue.Total, queue.EstimatedWaitMinutes);

    private static VitalEntry? Reading(VitalReading? reading) =>
        reading is null ? null : new VitalEntry(reading.Value, reading.Source, reading.Time);
}
