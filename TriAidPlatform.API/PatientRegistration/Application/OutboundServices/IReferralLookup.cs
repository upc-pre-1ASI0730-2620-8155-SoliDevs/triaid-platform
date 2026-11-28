using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TriAidPlatform.API.PatientRegistration.Application.OutboundServices;

/// <summary>
/// What the patient portal needs to know about referrals, expressed in Patient
/// Registration's terms. The specialty assignment context owns the model and supplies
/// this view through its own adapter (specialty name and voucher token included).
/// </summary>
public interface IReferralLookup
{
    /// <summary>Finds the referral of an episode, if the patient was referred.</summary>
    /// <param name="episodeId">Episode identifier as stored by the specialty context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<ReferralSummary?> FindByEpisodeAsync(string episodeId, CancellationToken cancellationToken = default);

    /// <summary>Lists the referrals still waiting for a specialty inside an institution.</summary>
    /// <param name="specialtyId">Specialty identifier.</param>
    /// <param name="institution">Institution name the queue belongs to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<WaitingReferral>> ListWaitingAsync(int specialtyId, string institution, CancellationToken cancellationToken = default);
}

/// <summary>Read-only view of a referral for the portal.</summary>
/// <param name="Id">Referral identifier.</param>
/// <param name="SpecialtyId">Specialty identifier.</param>
/// <param name="Specialty">Display name of the specialty.</param>
/// <param name="Room">Room the patient must go to.</param>
/// <param name="ReferredAt">Moment the referral was issued.</param>
/// <param name="State">Referral state name (waiting, attended, completed, cancelled).</param>
/// <param name="Institution">Institution the referral belongs to; queues never cross institutions.</param>
/// <param name="VoucherToken">Sealed QR token of the voucher, if one was issued.</param>
public record ReferralSummary(int Id, int SpecialtyId, string Specialty, string Room, DateTime ReferredAt, string State, string Institution, string? VoucherToken);

/// <summary>A referral ahead in a queue, used to compute the patient's turn.</summary>
/// <param name="EpisodeId">Episode the referral belongs to.</param>
/// <param name="ReferredAt">Moment the referral was issued.</param>
public record WaitingReferral(string EpisodeId, DateTime ReferredAt);
