namespace PersonIdentificationDashboard.Infrastructure.Messaging;

/// <summary>Configuration section "RabbitMq". Without a host, nothing is sent.</summary>
public sealed class RabbitMqOptions
{
    public string? Host { get; set; }

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "guest";

    public string Password { get; set; } = "guest";
}
