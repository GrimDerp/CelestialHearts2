using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HeliotropeEnterprise.Shared;
using HeliotropeEnterprise.Ledger;

namespace HeliotropeEnterprise.Resonance
{
    /// <summary>
    /// Represents a single entity within the Heliotrope universe.
    /// </summary>
    public class Entity
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public float Resonance { get; set; }
        public float Energy { get; set; }
        public Dictionary<string, string> Metadata { get; set; }

        public Entity(string id, string name)
        {
            Id = id;
            Name = name;
            Resonance = 1.0f;
            Energy = 100.0f;
            Metadata = new Dictionary<string, string>();
        }
    }

    /// <summary>
    /// Manages the collection of entities and their interactions.
    /// </summary>
    public class WorldState
    {
        private readonly Dictionary<string, Entity> _entities = new Dictionary<string, Entity>();
        private readonly ResonanceKernel _kernel;
        private readonly string _worldId = "WORLD_STATE_01";

        public WorldState(ResonanceKernel kernel)
        {
            _kernel = kernel;
            _kernel.RegisterSystem("WORLD_STATE", SystemStatus.Active);

            // Seed the world with some initial entities
            RegisterEntity(new Entity("ENT_001", "Primary_Node"));
            RegisterEntity(new Entity("ENT_002", "Auxiliary_Core"));
        }

        public void RegisterEntity(Entity entity)
        {
            _entities[entity.Id] = entity;
            _kernel.ExecutePulse(_worldId, "ENTITY_REGISTERED", 
                $"Registered {entity.Name} ({entity.Id})", SystemStatus.Active);
        }

        public Entity GetEntity(string id)
        {
            _entities.TryGetValue(id, out var entity);
            return entity;
        }

        public void UpdateEntity(string id, Action<Entity> updateAction)
        {
            if (_entities.TryGetValue(id, out var entity))
            {
                updateAction(entity);
                _kernel.ExecutePulse(_worldId, "ENTITY_UPDATED", 
                    $"Updated {entity.Name} ({id})", SystemStatus.Active);
            }
        }

        public IEnumerable<Entity> GetAllEntities() => _entities.Values;
    }
}