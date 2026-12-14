using System.Collections.Generic;
using CelestialHearts2.Systems.CharacterSheet;

namespace CelestialHearts2.Systems.Entities;

/// <summary>
/// One recipe: consume the listed item ids, produce a fresh output item.
/// Pure data + delegates so it can be unit-tested and saved without Godot types.
/// </summary>
public sealed class CraftRecipe
{
    public string Id { get; set; } = "";

    /// <summary>Item ids consumed (one copy each, in list order).</summary>
    public List<string> Inputs { get; set; } = new();

    /// <summary>Mints a fresh output item per craft. Factories keep templates immutable.</summary>
    public System.Func<CharItem> OutputFactory { get; set; }
}

/// <summary>
/// Seed-stable crafting: recipes are registered once, checks and crafts go through
/// caller-supplied count/consume delegates so the bench never owns inventory state.
/// The sheet is the source of truth; the bench just asks questions of it.
/// </summary>
public sealed class CraftingBench
{
    private readonly Dictionary<string, CraftRecipe> _recipes = new();

    public void Register(CraftRecipe recipe) => _recipes[recipe.Id] = recipe;

    public bool Knows(string recipeId) => _recipes.ContainsKey(recipeId);

    public bool CanCraft(string recipeId, System.Func<string, int> itemCount)
    {
        if (!_recipes.TryGetValue(recipeId, out var recipe))
            return false;

        foreach (var input in recipe.Inputs)
        {
            if (itemCount(input) <= 0)
                return false;
        }
        return true;
    }

    /// <summary>Consume inputs and mint the output, or null when the bench can't pay.</summary>
    public CharItem Craft(string recipeId, System.Func<string, int> itemCount, System.Action<string> consume)
    {
        if (!CanCraft(recipeId, itemCount))
            return null;

        _recipes.TryGetValue(recipeId, out var recipe);
        foreach (var input in recipe.Inputs)
            consume(input);

        return recipe.OutputFactory();
    }
}
