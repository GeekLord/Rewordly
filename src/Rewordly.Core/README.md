# Rewordly.Core

Rewordly.Core includes the prompt templates, settings, and AI provider clients for Rewordly.
The library has no desktop UI dependency.

## Compatibility

Version 3 requires .NET 10. If your app targets .NET 8, upgrade it before installing this major version.
The desktop app and this library use independent version numbers.

## Build a prompt offline

```csharp
using Rewordly.Core;

var settings = new AppSettings();
var action = new ActionSpec(ActionKind.Fix);
var prompt = Prompts.Build(settings, action, "Please check this sentence.");
Console.WriteLine(prompt.User);
```

This example only creates a prompt. A provider request requires a separate client call.
