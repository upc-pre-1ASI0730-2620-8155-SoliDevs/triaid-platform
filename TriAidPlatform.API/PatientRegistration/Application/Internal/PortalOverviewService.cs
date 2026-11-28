using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TriAidPlatform.API.PatientRegistration.Application.OutboundServices;
using TriAidPlatform.API.PatientRegistration.Domain.Repositories;

namespace TriAidPlatform.API.PatientRegistration.Application.Internal;

/// <summary>
/// Assembles the read-only view the patient portal shows. It is the only place where
/// this context looks beyond its own model, and it does so through
/// <see cref="IClassificationLookup"/> and <see cref="IReferralLookup"/>, the views the
/// triage and specialty contexts publish for it.
/// </summary>
public interface IPortalOverviewService
{
    /// <summary>Builds the full overview of a patient.</summary>
    /// <param name="patientId">Patient identifier taken from the signed-in session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<PortalOverview?> BuildAsync(int patientId, CancellationToken cancellationToken = default);

    /// <summary>Computes the live queue position of the patient's current referral.</summary>
    /// <param name="patientId">Patient identifier taken from the signed-in session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The queue position, or null when the patient has no episode or no referral.</returns>
    Task<(QueuePosition? Queue, bool HasEpisode, bool HasReferral)> QueueAsync(int patientId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Average minutes per patient used to estimate the wait when there is no history.
/// </summary>
public class PortalOverviewService(
    IPatientRepository patientRepository,
    ITriageEpisodeRepository episodeRepository,
    IClassificationLookup classificationLookup,
    IReferralLookup referralLookup) : IPortalOverviewService
{
    private const int MinutesPerPatient = 8;

    /// <inheritdoc />
    public async Task<PortalOverview?> BuildAsync(int patientId, CancellationToken cancellationToken = default)
    {
        var patient = await patientRepository.FindByIdAsync(patientId, cancellationToken);
        if (patient is null) return null;

        var episode = await LatestEpisodeAsync(patientId, cancellationToken);
        if (episode is null)
            return new PortalOverview(new PortalPatient(patient.Id, patient.Dni, FullName(patient), patient.BirthDate, patient.Email), null, null, null, null, null);

        var episodeId = episode.Id.ToString();
        var classification = await classificationLookup.FindByEpisodeAsync(episodeId, cancellationToken);
        var referral = await referralLookup.FindByEpisodeAsync(episodeId, cancellationToken);
        var queue = referral is null ? null : await ComputeQueueAsync(referral, classification, cancellationToken);

        return new PortalOverview(
            new PortalPatient(patient.Id, patient.Dni, FullName(patient), patient.BirthDate, patient.Email),
            new PortalEpisode(episode.Id, episode.ArrivalTime, episode.State.ToString()),
            classification is null ? null : new ClassificationSnapshot(
                episodeId,
                classification.State == "Confirmed" ? classification.FinalLevel ?? classification.SuggestedLevel : classification.SuggestedLevel,
                classification.State,
                classification.ConfirmedAt),
            referral is null ? null : new ReferralSnapshot(
                referral.Id, referral.SpecialtyId, referral.Specialty, referral.Room, referral.ReferredAt, referral.State, referral.Institution, referral.VoucherToken),
            queue,
            ParseVitals(episode.Vitals));
    }

    /// <inheritdoc />
    public async Task<(QueuePosition? Queue, bool HasEpisode, bool HasReferral)> QueueAsync(int patientId, CancellationToken cancellationToken = default)
    {
        var episode = await LatestEpisodeAsync(patientId, cancellationToken);
        if (episode is null) return (null, false, false);

        var episodeId = episode.Id.ToString();
        var referral = await referralLookup.FindByEpisodeAsync(episodeId, cancellationToken);
        if (referral is null) return (null, true, false);

        var classification = await classificationLookup.FindByEpisodeAsync(episodeId, cancellationToken);
        return (await ComputeQueueAsync(referral, classification, cancellationToken), true, true);
    }

    private async Task<Domain.Model.Aggregates.TriageEpisode?> LatestEpisodeAsync(int patientId, CancellationToken cancellationToken) =>
        (await episodeRepository.FindByPatientIdAsync(patientId, cancellationToken))
            .OrderByDescending(e => e.ArrivalTime)
            .FirstOrDefault();

    private static string FullName(Domain.Model.Aggregates.Patient patient) => $"{patient.FirstName} {patient.LastName}".Trim();

    /// <summary>
    /// How many patients with the same priority are waiting before this one in the same
    /// specialty. Counted on every call from the live referrals, never stored, so the
    /// number always reflects the real queue.
    /// </summary>
    private async Task<QueuePosition> ComputeQueueAsync(ReferralSummary referral, ClassificationSummary? classification, CancellationToken cancellationToken)
    {
        if (referral.State != "waiting") return new QueuePosition(0, 0, 0);

        var level = classification?.FinalLevel;
        var waiting = await referralLookup.ListWaitingAsync(referral.SpecialtyId, referral.Institution, cancellationToken);

        var samePriority = new List<DateTime>();
        foreach (var candidate in waiting)
        {
            var candidateClassification = await classificationLookup.FindByEpisodeAsync(candidate.EpisodeId, cancellationToken);
            if (candidateClassification?.FinalLevel == level) samePriority.Add(candidate.ReferredAt);
        }

        var ahead = samePriority.Count(referredAt => referredAt < referral.ReferredAt);
        return new QueuePosition(ahead, samePriority.Count, ahead * MinutesPerPatient);
    }

    /// <summary>
    /// Parses the vitals JSON the staff client stores on the episode
    /// ({"pa":{"value","source","time"},"spo2":...,"fc":...,"temp":...}).
    /// </summary>
    private static VitalsSnapshot? ParseVitals(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            VitalReading? Get(string key) =>
                root.TryGetProperty(key, out var e) && e.TryGetProperty("value", out var v)
                    ? new VitalReading(v.GetString() ?? string.Empty,
                        e.TryGetProperty("source", out var src) && src.ValueKind == JsonValueKind.String ? src.GetString() : null,
                        e.TryGetProperty("time", out var tm) && tm.ValueKind == JsonValueKind.String ? tm.GetString() : null)
                    : null;
            var result = new VitalsSnapshot(Get("pa"), Get("spo2"), Get("fc"), Get("temp"));
            return result.BloodPressure is null && result.OxygenSaturation is null && result.HeartRate is null && result.Temperature is null
                ? null : result;
        }
        catch (JsonException) { return null; }
    }
}
