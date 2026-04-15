using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Google.GenAI;
using Google.GenAI.Types;
using System.Text.Json;

string API_KEY = System.Environment.GetEnvironmentVariable("gemini_key");

// Configure HTTP Communication to the MCP server
var transport = new HttpClientTransport(
    new HttpClientTransportOptions
    {
        Endpoint = new Uri("http://localhost:5000/mcp")
    }
);

var mcpClient = await McpClient.CreateAsync(transport);
var model = new Client(apiKey: API_KEY);

// Get MCP tools and convert to Gemini FunctionDeclarations
var mcpTools = await mcpClient.ListToolsAsync();
var wrappedTools = new List<FunctionDeclaration>();

foreach (var mcpTool in mcpTools)
{
    Schema parametersSchema;
    
    if (mcpTool.JsonSchema.ValueKind != JsonValueKind.Null && 
        mcpTool.JsonSchema.ValueKind != JsonValueKind.Undefined)
    {
        parametersSchema = MapSchema(mcpTool.JsonSchema);
    }
    else
    {
        parametersSchema = new Schema { Type = "object" };
    }

    wrappedTools.Add(new FunctionDeclaration
    {
        Name = mcpTool.Name,
        Description = mcpTool.Description,
        Parameters = parametersSchema
    });
}

var tools = new Google.GenAI.Types.Tool
{
    FunctionDeclarations = wrappedTools
};

var config = new GenerateContentConfig
{
    Tools = new List<Google.GenAI.Types.Tool> { tools }
};

Console.Write("Enter Prompt: ");
string prompt = Console.ReadLine();

var contents = new List<Content>
{
    new Content
    {
        Role = "user",
        Parts = new List<Part> { new Part { Text = prompt } }
    }
};

// Initial call to Gemini
var response = await model.Models.GenerateContentAsync(
    "gemini-2.5-flash-lite",
    contents,
    config
);

// Process response and handle tool calls
while (true)
{
    var candidate = response.Candidates[0];
    var responseContent = candidate.Content;
    
    contents.Add(responseContent);

    var functionCalls = responseContent.Parts
        .Where(p => p.FunctionCall != null)
        .Select(p => p.FunctionCall)
        .ToList();

    if (functionCalls.Any())
    {
        Console.WriteLine($"\n[Executing {functionCalls.Count} tool(s)...]");
        var functionResponseParts = new List<Part>();

        foreach (var functionCall in functionCalls)
        {
            Console.WriteLine($"  → {functionCall.Name}()");

            // Call tool with empty arguments (no args needed)
            var mcpResult = await mcpClient.CallToolAsync(
                functionCall.Name, 
                new Dictionary<string, object>()
            );

            var resultText = mcpResult.Content
                .OfType<ModelContextProtocol.Protocol.TextContentBlock>()
                .FirstOrDefault()
                ?.Text ?? "[No text output]";

            Console.WriteLine($"  ← Result: {resultText}");

            functionResponseParts.Add(new Part
            {
                FunctionResponse = new FunctionResponse
                {
                    Name = functionCall.Name,
                    Response = new Dictionary<string, object> { ["result"] = resultText }
                }
            });
        }

        contents.Add(new Content
        {
            Role = "tool",
            Parts = functionResponseParts
        });

        response = await model.Models.GenerateContentAsync(
            "gemini-2.5-flash-lite",
            contents,
            config
        );
    }
    else
    {
        var finalText = responseContent.Parts
            .FirstOrDefault(p => p.Text != null)
            ?.Text ?? "No response text";

        Console.WriteLine($"\nFinal Response:\n{finalText}");
        break;
    }
}

// Recursive JSON Schema mapper
Schema MapSchema(JsonElement schemaElement)
{
    var schema = new Schema();

    if (schemaElement.TryGetProperty("type", out var type))
        schema.Type = type.GetString();

    if (schemaElement.TryGetProperty("description", out var desc))
        schema.Description = desc.GetString();

    if (schemaElement.TryGetProperty("properties", out var props))
    {
        schema.Properties = new Dictionary<string, Schema>();
        foreach (var prop in props.EnumerateObject())
        {
            schema.Properties[prop.Name] = MapSchema(prop.Value);
        }
    }

    if (schemaElement.TryGetProperty("required", out var required))
        schema.Required = required.EnumerateArray().Select(r => r.GetString()).ToList();

    if (schemaElement.TryGetProperty("enum", out var enumVals))
        schema.Enum = enumVals.EnumerateArray().Select(e => e.GetString()).ToList();

    if (schemaElement.TryGetProperty("items", out var items))
        schema.Items = MapSchema(items);

    return schema;
}
