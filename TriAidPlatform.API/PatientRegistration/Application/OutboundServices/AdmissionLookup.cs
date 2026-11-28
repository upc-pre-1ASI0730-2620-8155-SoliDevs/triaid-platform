using System;
using System.Threading;
using System.Threading.Tasks;
using TriAidPlatform.API.PatientRegistration.Domain.Repositories;
using TriAidPlatform.API.Shared.Domain.Repositories;
using TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices;

namespace TriAidPlatform.API.PatientRegistration.Application.OutboundServices;

/// <summary>
/// Resolves admissions for the voucher scanner and records patient contact details.
/// Implements the port Specialty Assignment declares (<see cref="IAdmissionLookup"/>)
/// from this context's repositories, so the patient aggregate is only ever modified here.
/// </summary>
/// <param name="episodeRepository">Episode lookup.</param>
/// <param name="patientRepository">Patient lookup.</param>
/// <param name="unitOfWork">Unit of work.</param>
public class AdmissionLookup(
    ITriageEpisodeRepository episodeRepository,
    IPatientRepository patientRepository,
    IUnitOfWork unitOfWork) : IAdmissionLookup
{
    /// <inheritdoc />
    public async Task<AdmissionSummary?> FindByEpisodeAsync(int episodeId, CancellationToken cancellationToken = default)
    {
        var episode = await episodeRepository.FindByIdAsync(episodeId, cancellationToken);
        if (episode is null) return null;
        var patient = await patientRepository.FindByIdAsync(episode.PatientId, cancellationToken);
        var name = patient is null ? string.Empty : $"{patient.FirstName} {patient.LastName}".Trim();
        return new AdmissionSummary(episode.Id, episode.PatientId, name, patient?.Dni, episode.ArrivalTime, episode.State.ToString());
    }

    /// <inheritdoc />
    public async Task AttachEmailAsync(int patientId, string email, CancellationToken cancellationToken = default)
    {
        var patient = await patientRepository.FindByIdAsync(patientId, cancellationToken);
        if (patient is null) return;
        patient.UpdateEmail(email);
        patientRepository.Update(patient);
        await unitOfWork.CompleteAsync(cancellationToken);
    }
}
