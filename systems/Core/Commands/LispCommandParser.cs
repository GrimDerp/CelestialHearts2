using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkeletonGreen.Core.Commands;

/// <summary>
/// Pure C# McCarthy Lisp S-expression -> IGmCommand parser (zero external dependencies).
/// Supports single commands or (progn ...) blocks emitted by offline Tracery or an external
/// heliotrope_enterprise / LLM bridge, bounded by GmCommandAllowlist upon execution.
/// </summary>
public static class LispCommandParser
{
    public static List<IGmCommand> ParseProgram(string sexp, long tick = 0, string rationale = "lisp_bridge")
    {
        var results = new List<IGmCommand>();
        if (string.IsNullOrWhiteSpace(sexp))
            return results;

        var tokens = Tokenize(sexp);
        int pos = 0;
        while (pos < tokens.Count)
        {
            object node = ParseForm(tokens, ref pos);
            CollectCommands(node, results, ref tick, rationale);
        }
        return results;
    }

    private static void CollectCommands(object node, List<IGmCommand> output, ref long tick, string rationale)
    {
        if (node is not List<object> list || list.Count == 0)
            return;

        string head = list[0]?.ToString()?.ToLowerInvariant() ?? string.Empty;
        if (head == "progn")
        {
            for (int i = 1; i < list.Count; i++)
                CollectCommands(list[i], output, ref tick, rationale);
            return;
        }

        tick++;
        string id = $"lisp:{tick.ToString(CultureInfo.InvariantCulture)}";

        switch (head)
        {
            case "announce":
                if (list.Count >= 3)
                    output.Add(new AnnounceBarkCommand(id, id, tick, rationale, AsString(list[1]), AsString(list[2]), 8.0, false));
                else if (list.Count == 2)
                    output.Add(new AnnounceBarkCommand(id, id, tick, rationale, "lisp.bark", AsString(list[1]), 8.0, false));
                break;

            case "shift-mood":
                if (list.Count >= 2)
                    output.Add(new ShiftMoodCommand(id, id, tick, rationale, AsFloat(list[1], 0f)));
                break;

            case "mood-cue":
                if (list.Count >= 2)
                    output.Add(new TriggerMoodCueCommand(id, id, tick, rationale, AsString(list[1]), list.Count >= 3 ? AsFloat(list[2], 0.5f) : 0.5f));
                break;

            case "survey-hook":
                output.Add(new SeedExplorationHookCommand(
                    id, id, tick, rationale,
                    "origin_sector",
                    list.Count >= 2 ? AsString(list[1]) : "relay_station",
                    list.Count >= 3 ? AsString(list[2]) : "faint_harmonic",
                    3));
                break;

            case "spawn-wave":
                output.Add(new SpawnEncounterCommand(
                    id, id, tick, rationale,
                    "origin_sector",
                    list.Count >= 2 ? AsString(list[1]) : "anomaly_surge",
                    list.Count >= 3 ? Math.Clamp((int)AsFloat(list[2], 1f), 1, 5) : 1,
                    new[] { "lisp_wave" },
                    300));
                break;

            case "grant-tag":
                if (list.Count >= 2)
                    output.Add(new GrantTagCommand(id, id, tick, rationale, AsString(list[1]), list.Count >= 3 ? AsString(list[2]) : "ai"));
                break;
        }
    }

    private static List<string> Tokenize(string s)
    {
        var tokens = new List<string>();
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '(' || c == ')') { tokens.Add(c.ToString()); i++; continue; }
            if (c == '"')
            {
                i++;
                int start = i;
                while (i < s.Length && s[i] != '"') i++;
                tokens.Add("\"" + s.Substring(start, i - start));
                if (i < s.Length) i++;
                continue;
            }
            int symStart = i;
            while (i < s.Length && !char.IsWhiteSpace(s[i]) && s[i] != '(' && s[i] != ')') i++;
            tokens.Add(s.Substring(symStart, i - symStart));
        }
        return tokens;
    }

    private static object ParseForm(List<string> tokens, ref int pos)
    {
        if (pos >= tokens.Count) return string.Empty;
        string tok = tokens[pos++];
        if (tok == "(")
        {
            var list = new List<object>();
            while (pos < tokens.Count && tokens[pos] != ")")
                list.Add(ParseForm(tokens, ref pos));
            if (pos < tokens.Count && tokens[pos] == ")")
                pos++;
            return list;
        }
        return tok.StartsWith('"') ? tok.Substring(1) : tok;
    }

    private static string AsString(object o) => o?.ToString() ?? string.Empty;

    private static float AsFloat(object o, float fallback) =>
        float.TryParse(AsString(o), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
}
