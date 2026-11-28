using System;
using System.Threading;
using System.Threading.Tasks;

namespace TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices;

/// <summary>
/// What this context needs to know about an admission to resolve a scanned voucher:
/// who the patient is and which episode the voucher belongs to. Patient Registration
/// owns the model and supplies this view through its own adapter.
/// </summary>
public interface IAdmissionLookup
{
    /// <summary>Finds the admission of an episode, if it exists.</summary>
    /// <param name="episodeId">Episode identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<AdmissionSummary?> FindByEpisodeAsync(int episodeId, CancellationToken cancellationToken = default);

    /// <summary>Records an e-mail address on the patient of an admission.</summary>
    /// <param name="patientId">Patient identifier.</param>
    /// <param name="email">Normalized e-mail address.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task AttachEmailAsync(int patientId, string email, CancellationToken cancellationToken = default);
}

/// <summary>Read-only view of an admission for the voucher scanner.</summary>
/// <param name="EpisodeId">Episode identifier.</param>
/// <param name="PatientId">Patient identifier.</param>
/// <param name="PatientName">Patient full name.</param>
/// <param name="Dni">National document, if the patient is regularized.</param>
/// <param name="ArrivalTime">When the patient arrived.</param>
/// <param name="State">Episode state name.</param>
public record AdmissionSummary(int EpisodeId, int PatientId, string PatientName, string? Dni, DateTime ArrivalTime, string State);
