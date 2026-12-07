using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

sealed class BlueprintPatcher
{
    static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
    };

    public PatchResult Apply(string path, BuildingConfig building)
    {
        var (text, bom) = Read(path);
        var original = text;
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        List<string> changes = [];

        for (var attempt = 0; attempt < 32; attempt++)
        {
            var root = JsonNode.Parse(text)?.AsObject()
                ?? throw new InvalidOperationException($"{path} is not a JSON object.");
            var edit = NextEdit(root, text, building, newline);
            if (edit is null)
            {
                if (!string.Equals(text, original, StringComparison.Ordinal))
                {
                    Write(path, text, bom);
                }

                return new PatchResult(path, changes);
            }

            text = string.Concat(text.AsSpan(0, edit.Value.Start), edit.Value.Text, text.AsSpan(edit.Value.End));
            changes.Add(edit.Value.Description);
        }

        throw new InvalidOperationException($"{path} still differs from the config after 32 edits.");
    }

    static TextEdit? NextEdit(JsonObject root, string text, BuildingConfig building, string newline)
    {
        var finder = new JsonSpanFinder(text);
        var cost = building.BuildingSpec;
        if (TryReplace(root, finder, text, newline, ["BuildingSpec", "ScienceCost"], JsonValue.Create(cost.ScienceCost), "BuildingSpec.ScienceCost") is { } science)
        {
            return science;
        }

        if (TryReplace(root, finder, text, newline, ["BuildingSpec", "BuildingCost"], Goods(cost.BuildingCost), "BuildingSpec.BuildingCost") is { } goods)
        {
            return goods;
        }

        if (TryReplace(root, finder, text, newline, ["MechanicalNodeSpec", "PowerInput"], JsonValue.Create(building.MechanicalNodeSpec.PowerInput), "MechanicalNodeSpec.PowerInput") is { } power)
        {
            return power;
        }

        var tool = building.PlaceableBlockObjectSpec;
        if (TryReplace(root, finder, text, newline, ["PlaceableBlockObjectSpec", "ToolGroupId"], JsonValue.Create(tool.ToolGroupId), "PlaceableBlockObjectSpec.ToolGroupId") is { } group)
        {
            return group;
        }

        if (TryReplace(root, finder, text, newline, ["PlaceableBlockObjectSpec", "ToolOrder"], JsonValue.Create(tool.ToolOrder), "PlaceableBlockObjectSpec.ToolOrder") is { } order)
        {
            return order;
        }

        var slots = building.AutonomousFactorySpec.Ports;
        if (TryReplace(root, finder, text, newline, ["AutonomousFactorySpec", "Ports", "Inputs", "Belt"], JsonValue.Create(slots.Inputs.Belt), "AutonomousFactorySpec.Ports.Inputs.Belt") is { } inBelt)
        {
            return inBelt;
        }

        if (TryReplace(root, finder, text, newline, ["AutonomousFactorySpec", "Ports", "Inputs", "Pipe"], JsonValue.Create(slots.Inputs.Pipe), "AutonomousFactorySpec.Ports.Inputs.Pipe") is { } inPipe)
        {
            return inPipe;
        }

        if (TryReplace(root, finder, text, newline, ["AutonomousFactorySpec", "Ports", "Outputs", "Belt"], JsonValue.Create(slots.Outputs.Belt), "AutonomousFactorySpec.Ports.Outputs.Belt") is { } outBelt)
        {
            return outBelt;
        }

        if (TryReplace(root, finder, text, newline, ["AutonomousFactorySpec", "Ports", "Outputs", "Pipe"], JsonValue.Create(slots.Outputs.Pipe), "AutonomousFactorySpec.Ports.Outputs.Pipe") is { } outPipe)
        {
            return outPipe;
        }

        if (LiquidEdit(root, finder, text, newline, building.AutonomousFactorySpec.RequiresLiquidInRecipe) is { } liquid)
        {
            return liquid;
        }

        if (IntEdit(root, finder, text, newline, "MaxSolidIngredients", building.AutonomousFactorySpec.MaxSolidIngredients) is { } maxSolid)
        {
            return maxSolid;
        }

        if (IntEdit(root, finder, text, newline, "MaxLiquidIngredients", building.AutonomousFactorySpec.MaxLiquidIngredients) is { } maxLiquid)
        {
            return maxLiquid;
        }

        if (BeltEdit(root, finder, text, newline, building.BuildingBeltTargetPortsSpec) is { } belts)
        {
            return belts;
        }

        if (PipeEdit(root, finder, text, newline, building.BuildingPipeTargetPortsSpec.Ports) is { } pipes)
        {
            return pipes;
        }

        if (MarkerEdit(root, finder, text, newline, building) is { } markers)
        {
            return markers;
        }

        if (root["AutonomousFactoryBeltPortsSpec"] is not null)
        {
            return RemoveRootProperty(finder, text, "AutonomousFactoryBeltPortsSpec");
        }

        return null;
    }

    static TextEdit? LiquidEdit(JsonObject root, JsonSpanFinder finder, string text, string newline, bool requiresLiquid)
    {
        var desired = JsonValue.Create(requiresLiquid);
        if (NodeAt(root, "AutonomousFactorySpec", "RequiresLiquidInRecipe") is null)
        {
            var parent = finder.PropertyValue("AutonomousFactorySpec");
            return InsertProperty(text, newline, parent, "RequiresLiquidInRecipe", desired, "AutonomousFactorySpec.RequiresLiquidInRecipe");
        }

        return TryReplace(
            root,
            finder,
            text,
            newline,
            ["AutonomousFactorySpec", "RequiresLiquidInRecipe"],
            desired,
            "AutonomousFactorySpec.RequiresLiquidInRecipe");
    }

    static TextEdit? IntEdit(JsonObject root, JsonSpanFinder finder, string text, string newline, string name, int value)
    {
        var desired = JsonValue.Create(value);
        if (NodeAt(root, "AutonomousFactorySpec", name) is null)
        {
            var parent = finder.PropertyValue("AutonomousFactorySpec");
            return InsertProperty(text, newline, parent, name, desired, "AutonomousFactorySpec." + name);
        }

        return TryReplace(
            root,
            finder,
            text,
            newline,
            ["AutonomousFactorySpec", name],
            desired,
            "AutonomousFactorySpec." + name);
    }

    static TextEdit? BeltEdit(JsonObject root, JsonSpanFinder finder, string text, string newline, BeltPortsConfig belts)
    {
        // Missing spec means any face. Always write the list, even when it is empty.
        if (root["BuildingBeltTargetPortsSpec"] is null)
        {
            var spec = new JsonObject
            {
                ["Inputs"] = BeltPorts(belts.Inputs),
                ["Outputs"] = BeltPorts(belts.Outputs),
            };
            return InsertProperty(text, newline, finder.RootObject(), "BuildingBeltTargetPortsSpec", spec, "BuildingBeltTargetPortsSpec");
        }

        if (NodeAt(root, "BuildingBeltTargetPortsSpec", "Inputs") is null)
        {
            var parent = finder.PropertyValue("BuildingBeltTargetPortsSpec");
            return InsertProperty(text, newline, parent, "Inputs", BeltPorts(belts.Inputs), "BuildingBeltTargetPortsSpec.Inputs");
        }

        if (TryReplace(root, finder, text, newline, ["BuildingBeltTargetPortsSpec", "Inputs"], BeltPorts(belts.Inputs), "BuildingBeltTargetPortsSpec.Inputs") is { } beltIn)
        {
            return beltIn;
        }

        if (NodeAt(root, "BuildingBeltTargetPortsSpec", "Outputs") is null)
        {
            var parent = finder.PropertyValue("BuildingBeltTargetPortsSpec");
            return InsertProperty(text, newline, parent, "Outputs", BeltPorts(belts.Outputs), "BuildingBeltTargetPortsSpec.Outputs");
        }

        return TryReplace(root, finder, text, newline, ["BuildingBeltTargetPortsSpec", "Outputs"], BeltPorts(belts.Outputs), "BuildingBeltTargetPortsSpec.Outputs");
    }

    static TextEdit? MarkerEdit(JsonObject root, JsonSpanFinder finder, string text, string newline, BuildingConfig building)
    {
        var desired = MarkerSpec(building.BuildingBeltTargetPortsSpec, building.BuildingPipeTargetPortsSpec.Ports);
        if (root["AutonomousFactoryMarkerPortsSpec"] is null)
        {
            return InsertProperty(text, newline, finder.RootObject(), "AutonomousFactoryMarkerPortsSpec", desired, "AutonomousFactoryMarkerPortsSpec");
        }

        return TryReplace(root, finder, text, newline, ["AutonomousFactoryMarkerPortsSpec"], desired, "AutonomousFactoryMarkerPortsSpec");
    }

    static TextEdit RemoveRootProperty(JsonSpanFinder finder, string text, string name)
    {
        var value = finder.PropertyValue(name);
        var key = KeyStart(text, value.Start, name);
        var comma = CommaAfter(text, value.End);
        if (comma >= 0)
        {
            var line = text.LastIndexOf('\n', key);
            var start = line < 0 ? key : line;
            return new TextEdit(start, comma + 1, "", "Remove " + name);
        }

        var before = key;
        while (before > 0 && char.IsWhiteSpace(text[before - 1]))
        {
            before--;
        }

        if (before > 0 && text[before - 1] == ',')
        {
            return new TextEdit(before - 1, value.End, "", "Remove " + name);
        }

        var lineStart = text.LastIndexOf('\n', key);
        var from = lineStart < 0 ? key : lineStart;
        return new TextEdit(from, value.End, "", "Remove " + name);
    }

    static int KeyStart(string text, int valueStart, string name)
    {
        var i = valueStart;
        while (i > 0 && char.IsWhiteSpace(text[i - 1]))
        {
            i--;
        }

        if (i == 0 || text[i - 1] != ':')
        {
            throw new InvalidOperationException($"Expected ':' before {name}.");
        }

        i--;
        while (i > 0 && char.IsWhiteSpace(text[i - 1]))
        {
            i--;
        }

        if (i == 0 || text[i - 1] != '"')
        {
            throw new InvalidOperationException($"Expected a key before {name}.");
        }

        var close = i - 1;
        var open = text.LastIndexOf('"', close - 1);
        if (open < 0)
        {
            throw new InvalidOperationException($"Unclosed key {name}.");
        }

        var key = text.Substring(open + 1, close - open - 1);
        if (key != name)
        {
            throw new InvalidOperationException($"Expected key {name} but found {key}.");
        }

        return open;
    }

    static int CommaAfter(string text, int index)
    {
        var i = index;
        while (i < text.Length && (text[i] == ' ' || text[i] == '\t'))
        {
            i++;
        }

        if (i < text.Length && text[i] == ',')
        {
            return i;
        }

        return -1;
    }

    static TextEdit? PipeEdit(JsonObject root, JsonSpanFinder finder, string text, string newline, PipePort[] ports)
    {
        var desired = PipePorts(ports);
        if (root["BuildingPipeTargetPortsSpec"] is null)
        {
            // An empty spec is not the same as a missing spec: missing means any occupied face.
            if (desired.Count == 0)
            {
                return null;
            }

            var spec = new JsonObject
            {
                ["Ports"] = desired,
            };
            return InsertProperty(text, newline, finder.RootObject(), "BuildingPipeTargetPortsSpec", spec, "BuildingPipeTargetPortsSpec");
        }

        if (NodeAt(root, "BuildingPipeTargetPortsSpec", "Ports") is null)
        {
            var parent = finder.PropertyValue("BuildingPipeTargetPortsSpec");
            return InsertProperty(text, newline, parent, "Ports", desired, "BuildingPipeTargetPortsSpec.Ports");
        }

        return TryReplace(
            root,
            finder,
            text,
            newline,
            ["BuildingPipeTargetPortsSpec", "Ports"],
            desired,
            "BuildingPipeTargetPortsSpec.Ports");
    }

    static TextEdit? TryReplace(JsonObject root, JsonSpanFinder finder, string text, string newline, string[] path, JsonNode desired, string description)
    {
        var existing = NodeAt(root, path);
        if (existing is null)
        {
            throw new InvalidOperationException($"{description} is missing.");
        }

        if (JsonNode.DeepEquals(existing, desired))
        {
            return null;
        }

        var span = finder.PropertyValue(path);
        var formatted = FormatValue(desired, text, span.Start, newline);
        if (text.AsSpan(span.Start, span.End - span.Start).SequenceEqual(formatted))
        {
            throw new InvalidOperationException($"{description} text already matches but the parsed value differs.");
        }

        return new TextEdit(span.Start, span.End, formatted, description);
    }

    static TextEdit InsertProperty(string json, string newline, (int Start, int End) objectSpan, string name, JsonNode value, string description)
    {
        var close = objectSpan.End - 1;
        if (close < objectSpan.Start || json[close] != '}')
        {
            throw new InvalidOperationException($"Expected an object when inserting {description}.");
        }

        var gap = close;
        while (gap > objectSpan.Start && char.IsWhiteSpace(json[gap - 1]))
        {
            gap--;
        }

        var empty = json[gap - 1] == '{';
        var closeIndent = LineIndent(json, close);
        var propIndent = closeIndent + 2;
        var formatted = FormatInserted(value, newline, propIndent);
        var comma = empty ? "" : ",";
        var inserted = comma
            + newline
            + new string(' ', propIndent)
            + "\""
            + name
            + "\": "
            + formatted
            + newline
            + new string(' ', closeIndent);
        return new TextEdit(gap, close, inserted, description);
    }

    static string FormatValue(JsonNode desired, string text, int valueStart, string newline)
    {
        if (desired is JsonValue)
        {
            return desired.ToJsonString();
        }

        return FormatNode(desired, newline, LineIndent(text, valueStart));
    }

    static string FormatInserted(JsonNode value, string newline, int propIndent)
    {
        if (value is JsonValue)
        {
            return value.ToJsonString();
        }

        return FormatNode(value, newline, propIndent);
    }

    static string FormatNode(JsonNode node, string newline, int continuationIndent)
    {
        var raw = node.ToJsonString(Indented);
        if (!raw.Contains('\n'))
        {
            return raw;
        }

        var lines = raw.Split('\n');
        var pad = new string(' ', continuationIndent);
        var builder = new StringBuilder(lines[0]);
        for (var i = 1; i < lines.Length; i++)
        {
            builder.Append(newline);
            builder.Append(pad);
            builder.Append(lines[i]);
        }

        return builder.ToString();
    }

    static int LineIndent(string json, int index)
    {
        var start = json.LastIndexOf('\n', index);
        var i = start < 0 ? 0 : start + 1;
        var indent = 0;
        while (i + indent < json.Length && json[i + indent] == ' ')
        {
            indent++;
        }

        return indent;
    }

    static JsonNode? NodeAt(JsonNode root, params string[] path)
    {
        JsonNode? node = root;
        foreach (var name in path)
        {
            if (node is not JsonObject obj)
            {
                return null;
            }

            node = obj[name];
            if (node is null)
            {
                return null;
            }
        }

        return node;
    }

    static JsonArray Goods(GoodAmount[] goods)
    {
        var array = new JsonArray();
        foreach (var good in goods)
        {
            array.Add(new JsonObject
            {
                ["Id"] = good.Id,
                ["Amount"] = good.Amount,
            });
        }

        return array;
    }

    static JsonArray BeltPorts(BeltPort[] ports)
    {
        var array = new JsonArray();
        foreach (var port in ports)
        {
            array.Add(new JsonObject
            {
                ["Coordinates"] = Cell(port.Coordinates),
                ["Directions"] = port.Directions,
            });
        }

        return array;
    }

    static JsonObject MarkerSpec(BeltPortsConfig belts, PipePort[] pipes)
    {
        var beltPorts = new JsonArray();
        AddMarkers(beltPorts, belts.Inputs, input: true);
        AddMarkers(beltPorts, belts.Outputs, input: false);

        var pipePorts = new JsonArray();
        foreach (var port in pipes)
        {
            pipePorts.Add(MarkerPort(port.Coordinates, port.Directions, port.State == "OpenIn"));
        }

        return new JsonObject
        {
            ["Belts"] = beltPorts,
            ["Pipes"] = pipePorts,
        };
    }

    static void AddMarkers(JsonArray array, BeltPort[] ports, bool input)
    {
        foreach (var port in ports)
        {
            array.Add(MarkerPort(port.Coordinates, port.Directions, input));
        }
    }

    static JsonObject MarkerPort(GridCell coordinates, string directions, bool input)
    {
        return new JsonObject
        {
            ["Coordinates"] = Cell(coordinates),
            ["Directions"] = directions,
            ["Input"] = input,
        };
    }

    static JsonArray PipePorts(PipePort[] ports)
    {
        var array = new JsonArray();
        foreach (var port in ports)
        {
            array.Add(new JsonObject
            {
                ["Coordinates"] = Cell(port.Coordinates),
                ["Directions"] = port.Directions,
                ["State"] = port.State,
            });
        }

        return array;
    }

    static JsonObject Cell(GridCell cell)
    {
        return new JsonObject
        {
            ["X"] = cell.X,
            ["Y"] = cell.Y,
            ["Z"] = cell.Z,
        };
    }

    static (string Text, bool Bom) Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var text = Encoding.UTF8.GetString(bom ? bytes.AsSpan(3) : bytes);
        return (text, bom);
    }

    static void Write(string path, string text, bool bom)
    {
        var payload = Encoding.UTF8.GetBytes(text);
        if (!bom)
        {
            File.WriteAllBytes(path, payload);
            return;
        }

        var withBom = new byte[payload.Length + 3];
        withBom[0] = 0xEF;
        withBom[1] = 0xBB;
        withBom[2] = 0xBF;
        payload.CopyTo(withBom, 3);
        File.WriteAllBytes(path, withBom);
    }

    readonly record struct TextEdit(int Start, int End, string Text, string Description);
}

readonly record struct PatchResult(string Path, IReadOnlyList<string> Changes)
{
    public bool Changed => Changes.Count > 0;
}
