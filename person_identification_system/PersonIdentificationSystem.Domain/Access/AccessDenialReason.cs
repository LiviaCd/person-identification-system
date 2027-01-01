namespace PersonIdentificationSystem.Domain.Access;

public enum AccessDenialReason
{
    UnknownPerson = 1,
    LowConfidence = 2,
    NoAccessToZone = 3,
    OutsideSchedule = 4,
    NotYetValid = 5,
    Expired = 6,
    FaceNotVisible = 7,
}
