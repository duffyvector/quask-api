using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace vectorapp.Configuration
{
    public static class FlowJson
    {
        public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
            WriteIndented = false,
        };

        public static FlowDefinition? Deserialize(string json) =>
            JsonSerializer.Deserialize<FlowDefinition>(json, Options);

        public static string Serialize(FlowDefinition definition) =>
            JsonSerializer.Serialize(definition, Options);
    }

    public sealed class FlowDefinition
    {
        public int SchemaVersion { get; set; } = 1;
        public string Entry { get; set; } = string.Empty;
        public List<FlowNode> Nodes { get; set; } = new();
        public List<FlowEdge> Edges { get; set; } = new();

        public FlowNode? FindNode(string id) => Nodes.FirstOrDefault(n => n.Id == id);

        public IEnumerable<FlowEdge> EdgesFrom(string nodeId) => Edges.Where(e => e.From == nodeId);

        public IEnumerable<FlowNode> Questions => Nodes.Where(n => n.Type == FlowNodeType.Question);
    }

    public enum FlowNodeType
    {
        Question,
        Action,
    }

    public enum FlowInputType
    {
        Text,
        Phone,
        Email,
        Address,
        DateTimePreference,
        Choice,
        YesNo,
        Image,
    }

    /// <summary>
    /// Flat node discriminated by <see cref="Type"/>. Question properties are
    /// null/default on action nodes and vice versa (see schema doc).
    /// </summary>
    public sealed class FlowNode
    {
        public string Id { get; set; } = string.Empty;
        public FlowNodeType Type { get; set; }

        // --- question ---
        public string? Slot { get; set; }
        public string? Prompt { get; set; }
        public FlowInputType? InputType { get; set; }
        public bool? Required { get; set; }
        public List<string>? Options { get; set; }

        // Parse-tolerated, ignored by v1 runtime:
        public string? Validation { get; set; }
        public string? Placeholder { get; set; }
        public int? MaxRetries { get; set; }

        // --- action ---
        public string? Action { get; set; }
        public Dictionary<string, string>? Parameters { get; set; }
    }

    public sealed class FlowEdge
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;

        /// <summary>null = unconditional; "else" = fallback; otherwise v1 grammar.</summary>
        public string? When { get; set; }

        [JsonIgnore] public bool IsUnconditional => string.IsNullOrWhiteSpace(When);
        [JsonIgnore] public bool IsElse => string.Equals(When?.Trim(), "else", StringComparison.OrdinalIgnoreCase);
        [JsonIgnore] public bool IsConditional => !IsUnconditional && !IsElse;
    }

    /// <summary>
    /// The one condition shape v1 allows: <c>slotName == "value"</c>.
    /// Case-insensitive value comparison at evaluation time.
    /// </summary>
    public sealed record EdgeCondition(string Slot, string Value)
    {
        private static readonly Regex Grammar = new(
            pattern: "^\\s*(?<slot>[A-Za-z0-9_]+)\\s*==\\s*\"(?<value>[^\"]*)\"\\s*$",
            options: RegexOptions.Compiled);

        public static bool TryParse(string? when, out EdgeCondition? condition)
        {
            condition = null;
            if (string.IsNullOrWhiteSpace(when)) return false;
            var m = Grammar.Match(when);
            if (!m.Success) return false;
            condition = new EdgeCondition(m.Groups["slot"].Value, m.Groups["value"].Value);
            return true;
        }

        public bool Evaluate(IReadOnlyDictionary<string, string> filledSlots) =>
            filledSlots.TryGetValue(Slot, out var actual) &&
            string.Equals(actual?.Trim(), Value.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public sealed record FlowValidationError(string Code, string Message, string? NodeId = null);

    /// <summary>
    /// Enforces the schema doc's validation rules. <c>strict = false</c> for
    /// draft saves (structure only), <c>strict = true</c> for publish (all rules).
    /// </summary>
    public static class FlowDefinitionValidator
    {
        private static readonly Regex SlotShape = new("^[A-Za-z0-9_]+$", RegexOptions.Compiled);

        public static IReadOnlyList<FlowValidationError> Validate(FlowDefinition d, bool strict)
        {
            var errors = new List<FlowValidationError>();
            void Add(string code, string message, string? nodeId = null) =>
                errors.Add(new FlowValidationError(code, message, nodeId));

            // 1. schema version
            if (d.SchemaVersion != 1)
                Add("schemaVersion", $"Unsupported schemaVersion {d.SchemaVersion}; expected 1.");

            // 3. node id uniqueness
            var dupIds = d.Nodes.GroupBy(n => n.Id).Where(g => g.Count() > 1).Select(g => g.Key);
            foreach (var id in dupIds)
                Add("duplicateNodeId", $"Node id '{id}' is not unique.", id);

            var nodeIds = d.Nodes.Select(n => n.Id).ToHashSet();

            // 2. entry
            if (string.IsNullOrWhiteSpace(d.Entry) || !nodeIds.Contains(d.Entry))
                Add("entry", $"Entry '{d.Entry}' does not reference an existing node.");

            // 3. slot names
            var slots = d.Questions.Where(q => !string.IsNullOrWhiteSpace(q.Slot))
                                   .Select(q => q.Slot!).ToList();
            foreach (var s in slots.Where(s => !SlotShape.IsMatch(s)).Distinct())
                Add("slotShape", $"Slot '{s}' is not a valid identifier.");
            foreach (var s in slots.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key))
                Add("duplicateSlot", $"Slot '{s}' is used by more than one question.");
            var slotSet = slots.ToHashSet();

            // question completeness (structural)
            foreach (var q in d.Questions)
            {
                if (string.IsNullOrWhiteSpace(q.Slot)) Add("missingSlot", "Question has no slot name.", q.Id);
                if (q.InputType is null) Add("missingInputType", "Question has no inputType.", q.Id);
            }

            // 4. edge endpoints
            foreach (var e in d.Edges)
            {
                if (!nodeIds.Contains(e.From)) Add("edgeFrom", $"Edge references unknown 'from' node '{e.From}'.");
                if (!nodeIds.Contains(e.To)) Add("edgeTo", $"Edge references unknown 'to' node '{e.To}'.");
            }

            if (!strict) return errors;

            // ---- publish-only rules (5–8) ----

            // 5. choice options
            foreach (var q in d.Questions.Where(q => q.InputType == FlowInputType.Choice))
            {
                if (q.Options is null || q.Options.Count == 0)
                    Add("choiceOptions", $"Choice question '{q.Slot}' has no options.", q.Id);
            }

            // 6. condition grammar + slot references (+ choice-option membership)
            foreach (var e in d.Edges.Where(e => e.IsConditional))
            {
                if (!EdgeCondition.TryParse(e.When, out var cond) || cond is null)
                {
                    Add("conditionGrammar", $"Edge condition '{e.When}' is not valid v1 grammar.");
                    continue;
                }
                if (!slotSet.Contains(cond.Slot))
                {
                    Add("conditionSlot", $"Condition references unknown slot '{cond.Slot}'.");
                    continue;
                }
                var source = d.Questions.FirstOrDefault(q => q.Slot == cond.Slot);
                if (source?.InputType == FlowInputType.Choice &&
                    source.Options is { Count: > 0 } opts &&
                    !opts.Any(o => string.Equals(o, cond.Value, StringComparison.OrdinalIgnoreCase)))
                {
                    Add("conditionValue",
                        $"Condition value '{cond.Value}' is not an option of choice slot '{cond.Slot}'.");
                }
            }

            // 7. conditional nodes need a fallback
            foreach (var group in d.Edges.GroupBy(e => e.From))
            {
                if (group.Any(e => e.IsConditional) && !group.Any(e => e.IsElse || e.IsUnconditional))
                    Add("missingFallback",
                        $"Node '{group.Key}' has conditional edges but no 'else' or unconditional edge.",
                        group.Key);
            }

            // 8. reachability + acyclicity (DFS from entry)
            if (nodeIds.Contains(d.Entry))
            {
                var visited = new HashSet<string>();
                var inStack = new HashSet<string>();
                var cycle = false;

                void Dfs(string id)
                {
                    if (cycle || !inStack.Add(id)) { cycle = cycle || inStack.Contains(id); return; }
                    visited.Add(id);
                    foreach (var e in d.EdgesFrom(id))
                    {
                        if (inStack.Contains(e.To)) { cycle = true; break; }
                        if (!visited.Contains(e.To)) Dfs(e.To);
                    }
                    inStack.Remove(id);
                }

                Dfs(d.Entry);
                if (cycle) Add("cycle", "Definition contains a cycle.");
                foreach (var id in nodeIds.Except(visited))
                    Add("unreachable", $"Node '{id}' is not reachable from entry.", id);
            }

            return errors;
        }
    }


}
