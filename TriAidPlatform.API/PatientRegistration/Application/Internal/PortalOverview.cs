using System;
using System.Collections.Generic;

namespace TriAidPlatform.API.PatientRegistration.Application.Internal;

/// <summary>
/// Everything the patient portal shows for one patient, assembled by
/// <see cref="PortalOverviewService"/> from this context's own data plus the
/// lookups the triage and specialty contexts expose.
/// </summary>
/// <param name="Patient">The patient, as the portal may display it.</param>
/// <param name="Episode">Latest episode, if the patient has one.</param>
/// <param name="Classification">Classification of that episode, if any.</param>
/// <param name="Referral">Referral of that episode, if any.</param>
/// <param name="Queue">Live queue position, once the patient was referred.</param>
/// <param name="Vitals">Vital signs captured on the episode, if any.</param>
public record PortalOverview(
    PortalPatient Patient,
    PortalEpisode? Episode,
    ClassificationSnapshot? Classification,
    ReferralSnapshot? Referral,
    QueuePosition? Queue,
    VitalsSnapshot? Vitals);

/// <summary>Patient data the portal is allowed to show.</summary>
public record PortalPatient(int Id, string? Dni, string FullName, DateOnly BirthDate, string? Email);

/// <summary>Latest episode of the patient.</summary>
public record PortalEpisode(int Id, DateTime ArrivalTime, string State);

/// <summary>Classification in portal terms.</summary>
public record ClassificationSnapshot(string EpisodeId, int Level, string State, DateTime? ConfirmedAt);

/// <summary>Referral in portal terms.</summary>
public record ReferralSnapshot(int Id, int SpecialtyId, string Specialty, string Room, DateTime ReferredAt, string State, string Institution, string? VoucherToken);

/// <summary>How many patients with the same priority are ahead in the same specialty.</summary>
public record QueuePosition(int Ahead, int Total, int EstimatedWaitMinutes);

/// <summary>One vital sign as captured.</summary>
public record VitalReading(string Value, string? Source, string? Time);

/// <summary>Vital signs of the episode.</summary>
public record VitalsSnapshot(VitalReading? BloodPressure, VitalReading? OxygenSaturation, VitalReading? HeartRate, VitalReading? Temperature);
