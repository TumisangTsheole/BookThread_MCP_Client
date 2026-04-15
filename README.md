# BookThread MCP Client

A C# console application that connects Google's Gemini AI models to any MCP (Model Context Protocol) server, enabling Gemini to discover and execute tools exposed by the MCP server.

## Overview

This project demonstrates how to bridge the Model Context Protocol (MCP) with Google's Gemini API, specifically the `gemini-2.5-flash-lite` model (or any compatible Gemini model that supports function calling). The application:

- Connects to a local MCP server via HTTP
- Fetches available tools and their JSON schemas
- Converts MCP tools to Gemini `FunctionDeclaration` objects
- Engages in a conversation loop where Gemini can request tool executions
- Executes tools through the MCP client and returns results to Gemini for further processing

## Features

- **Automatic Tool Discovery**: Queries the MCP server for its tool list and transforms them into Gemini-compatible function declarations.
- **JSON Schema Translation**: Recursively converts MCP JSON schemas (provided as `System.Text.Json.JsonElement`) to Gemini's `Schema` type.
- **Conversation Loop**: Handles multiple rounds of interaction, allowing Gemini to call tools, receive results, and generate final responses.
- **Error Handling**: Basic safeguards for missing schemas and empty tool responses.
- **Configurable**: Easily change the Gemini model, API key source, and MCP endpoint.

## Tools

- [.NET SDK 9.0](https://dotnet.microsoft.com/download) or later
- A valid [Google Gemini API key](https://aistudio.google.com/apikey)
- A running MCP server 
- Google GenAI SDK (https://github.com/googleapis/dotnet-genai)
- .NET MCP SDK (https://github.com/stephentoub/mcp)
