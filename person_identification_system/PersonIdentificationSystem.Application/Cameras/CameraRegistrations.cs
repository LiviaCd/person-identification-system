using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Cameras;

public static class CameraRegistrations
{
    /// <summary>What Vision needs to open the camera. It holds the address, so it only goes to Vision.</summary>
    public static CameraRegistration From(Camera camera) => new(camera.Id, camera.Name, camera.Address, camera.Monitored, camera.OrganizationId, camera.ZoneId is not null);
}
