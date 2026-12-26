using System;
using System.Collections.Generic;
using HeliotropeEnterprise.Shared;

namespace HeliotropeEnterprise.ContentEngine
{
    /// <summary>
    /// Represents a discrete action requested by an AI Agent or an automated system.
    /// This is the fundamental unit of "doing" within the Heliotrope Enterprise.
    /// </summary>
    public record ActionRequest(
        Guid RequestId,
        string RequesterId,
        string ActionType,
        Dictionary<string, string> Parameters,
        Dictionary<string, string> MutationPayload, // New payload for complex mutations
        int Priority = 1,
        string Description = ""
    ) : IActionable
    {
        public DateTime Timestamp { get; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Interface for anything that can be executed by the ContentEngine.
    /// </summary>
    public interface IActionable
    {
        Guid RequestId { get; }
        string ActionType { get; }
    }
}