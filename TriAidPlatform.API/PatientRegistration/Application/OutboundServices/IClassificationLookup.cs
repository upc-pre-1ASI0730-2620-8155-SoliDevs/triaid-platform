using System;
using System.Threading;
using System.Threading.Tasks;

namespace TriAidPlatform.API.PatientRegistration.Application.OutboundServices;

/// <summary>
/// What the patient portal needs to know about a triage classification, expressed in
/// Patient Registration's terms. The triage context owns the model and supplies this view
/// through its own adapter, so no triage entity ever crosses into this context.
/// </summary>
public interface IClassificationLookup
{
    /// <summary>Finds the classification of an episode, if it has one.</summary>
    /// <param name="episodeId">Episode identifier as stored by the triage context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<ClassificationSummary?> FindByEpisodeAsync(string episodeId, CancellationToken cancellationToken = default);
}

/// <summary>Read-only view of a classification for the portal.</summary>
/// <param name="FinalLevel">NT-158 level once the staff confirmed, otherwise null.</param>
/// <param name="SuggestedLevel">NT-158 level suggested by the system.</param>
/// <param name="State">Lifecycle state name (Suggested, Confirmed, Modified, Assigned...).</param>
/// <param name="ConfirmedAt">Moment the staff confirmed the level, if they did.</param>
public record ClassificationSummary(int? FinalLevel, int SuggestedLevel, string State, DateTime? ConfirmedAt);
