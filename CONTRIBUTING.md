# Contributing to GameTemplate.Unity

## Coding style

Follow [`.editorconfig`](.editorconfig). Where it leaves a choice, match the surrounding code.

## Testing in the sandbox

Install the .NET 10 SDK and run the following command from the repository root:

```sh
dotnet msbuild tools/Sandbox.proj
```

Regenerating the sandbox discards local changes in `sandbox/`. Back up any changes you want to keep and close Unity before running the command again.
