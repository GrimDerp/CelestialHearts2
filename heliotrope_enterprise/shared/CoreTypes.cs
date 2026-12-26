using System;

namespace HeliotropeEnterprise.Shared
{
    public enum SystemStatus { Initializing, Active, Warning, Critical, Offline }

    public record SystemPulse(
        Guid PulseId,
        DateTime Timestamp,
        string ComponentId,
        string Action,
        string Data,
        SystemStatus Status,
        string Operator // "FRIDAY" or "SIM_KERNEL"
    );
}
