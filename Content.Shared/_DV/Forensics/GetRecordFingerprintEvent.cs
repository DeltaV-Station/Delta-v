namespace Content.Shared._DV.Forensics;

/// <summary>
/// Raised on a mob without a fingerprint when its general station record is created,
/// so the server can fill in a substitute (e.g. IPC fibers).
/// </summary>
[ByRefEvent]
public record struct GetRecordFingerprintEvent(string? Fingerprint = null);
