using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TriAidPlatform.API.PatientRegistration.Application.OutboundServices;
using TriAidPlatform.API.SpecialtyAssignment.Domain.Repositories;

namespace TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices;

/// <summary>
/// Adapter that lets the patient portal read referrals without touching the specialty
/// assignment model. It resolves the specialty name and the sealed voucher token here,
/// so the portal receives a complete <see cref="ReferralSummary"/> and never a
/// <c>Referral</c>, <c>Specialty</c> or <c>Voucher</c>.
/// </summary>
/// <param name="referralRepository">Referral lookup.</param>
/// <param name="specialtyRepository">Specialty catalog.</param>
/// <param name="voucherRepository">Voucher lookup.</param>
public class ReferralLookup(
    IReferralRepository referralRepository,
    ISpecialtyRepository specialtyRepository,
    IVoucherRepository voucherRepository) : IReferralLookup
{
    /// <inheritdoc />
    public async Task<ReferralSummary?> FindByEpisodeAsync(string episodeId, CancellationToken cancellationToken = default)
    {
        var referral = await referralRepository.FindByEpisodeIdAsync(episodeId, cancellationToken);
        if (referral is null) return null;

        var specialty = await specialtyRepository.FindByIdAsync(referral.SpecialtyId, cancellationToken);
        var voucher = (await voucherRepository.ListAsync(cancellationToken))
            .FirstOrDefault(v => v.ReferralId == referral.Id);

        return new ReferralSummary(
            referral.Id,
            referral.SpecialtyId,
            specialty?.Name ?? $"Specialty {referral.SpecialtyId}",
            referral.Room,
            referral.ReferredAt,
            referral.State,
            referral.Institution,
            voucher?.QrCode);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WaitingReferral>> ListWaitingAsync(int specialtyId, string institution, CancellationToken cancellationToken = default)
    {
        var waiting = (await referralRepository.ListAsync(cancellationToken))
            .Where(r => r.SpecialtyId == specialtyId && r.State == "waiting" && r.Institution == institution)
            .Select(r => new WaitingReferral(r.EpisodeId, r.ReferredAt))
            .ToList();
        return waiting;
    }
}
