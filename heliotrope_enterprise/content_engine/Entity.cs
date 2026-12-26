using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeliotropeEnterprise.ContentEngine
{
    /// <summary>
    /// Represents a unique entity within the Heliotrope universe.
    /// </summary>
    public class Entity
    {
        public Guid Id { get; init; }
        public string Name { get; init; }
        public Dictionary<string, object> Attributes { get; set; } = new();

        public Entity(string name)
        {
            Id = Guid.NewGuid();
            Name = name;
        }

        /// <summary>
        /// The 'Pulse' - checks the ContentEngine for active desires or requirements.
        /// </summary>
        public async Task<string> PulseAsync(ContentEngine engine)
        {
            var desires = await engine.GetActiveDesiresAsync(this.Id);
            return desires.Count > 0 
                ? $"Entity {Name} is currently seeking: {string.Join(", ", desires)}" 
                : $"Entity {Name} is currently idle.";
        }

        public override string ToString() => $"Entity[{Id}] - {Name}";
    }
}