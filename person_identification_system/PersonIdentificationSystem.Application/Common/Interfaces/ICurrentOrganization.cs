namespace PersonIdentificationSystem.Application.Common.Interfaces;

/// <summary>Whose data is being worked with, for the current request or message.</summary>
public interface ICurrentOrganization
{
    /// <summary>Null when not known: then no organization's data is returned or saved.</summary>
    Guid? Id { get; }

    /// <summary>For work that no signed-in user asked for, such as a message from a camera.</summary>
    void Use(Guid organizationId);
}
