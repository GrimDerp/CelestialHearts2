// ZoneTagResolver.cs
using System.Collections.Generic;
using System.Linq;
namespace CelestialHearts2.Systems.SpitefulCartography;
public static class ZoneTagResolver
{
 // Tags that bleed downward from parent MacroRegion/StandardBiome into inner sub-zones
 private static readonly HashSet<string> InheritableAmbientPrefixes = new()
 {
 "weather:",
 "climate:",
 "time:",
 "corruption:",
 "faction:"
 };
 private static readonly HashSet<string> InheritableAmbientExact = new()
 {
 "blighted",
 "stormy",
 "sunlit",
 "void_touched",
 "ancient"
 };
 /// <summary>
 /// Merges tags across the active overlap stack (sorted highest priority first).
 /// Top zone owns all structural/encounter tags; outer zones contribute only ambient tags.
 /// </summary>
 public static HashSet<string> ResolveEffectiveTags(IReadOnlyList<ZoneDefinition>
activeStackSorted)
 {
 var effective = new HashSet<string>();
 if (activeStackSorted.Count == 0) return effective;
 // 1. Top zone contributes 100% of its tags
 foreach (var tag in activeStackSorted[0].AetherTags)
 {
 effective.Add(tag);
 }
 // 2. Parent/outer zones contribute only whitelisted ambient tags
 for (int i = 1; i < activeStackSorted.Count; i++)
 {
 foreach (var tag in activeStackSorted[i].AetherTags)
 {
 if (IsInheritableAmbientTag(tag))
 {
 effective.Add(tag);
 }
 }
 }
 return effective;
 }
 private static bool IsInheritableAmbientTag(string tag)
 {
 if (InheritableAmbientExact.Contains(tag)) return true;
 return InheritableAmbientPrefixes.Any(prefix => tag.StartsWith(prefix));
 }
}