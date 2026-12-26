using System;
using System.Collections.Generic;
using Godot;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.CharacterSheet;

namespace CelestialHearts2.Systems.AetherExtraction
{
    public partial class AetherExtractor : Node3D
    {
        [Export] public AetherCrystalSpawner CrystalSpawner;
        [Export] public Node ExtractionToolReference; // Use a Node for the export to avoid GD0102

        private CharItem _extractionTool;
        private float _currentExtractionProgress = 0f;
        private bool _isExtracting = false;

        public override void _Ready()
        {
            // In a real scenario, we'd look up the CharItem from a registry 
            // using the ID or the node's name.
            _extractionTool = new CharItem("extractor_tool", "Aether Tap", CharItem.ItemKind.Aetheric, "Extracts raw Aether.");
        }

        public void StartExtraction()
        {
            if (_extractionTool != null && CrystalSpawner != null)
            {
                _isExtracting = true;
                _currentExtractionProgress = 0f;
                GD.Print("Starting Aether Extraction...");
            }
        }

        public override void _Process(double delta)
        {
            if (_isExtracting)
            {
                _currentExtractionProgress += (float)delta * 0.5f; // Stub progress
                if (_currentExtractionProgress >= 100f)
                {
                    CompleteExtraction();
                }
            }
        }

        private void CompleteExtraction()
        {
            _isExtracting = false;
            GD.Print("Aether Extraction Complete!");
            // Logic for granting items or modifying the world would go here
        }
    }
}
