# .NET JSON Lab

An executable `System.Text.Json` reference that runs entirely in the browser with .NET 11 Blazor WebAssembly.

**Live:** https://json.swimburger.net

## What it does

- Deserializes, serializes, or round-trips curated typed C# models.
- Compares General, Web, and custom `JsonSerializerOptions` profiles side by side.
- Exercises naming, casing, comments, trailing commas, number handling, unmapped members, null/default output, required members, enums, and indentation.
- Reports `JsonException.Path`, line, and byte details.
- Shows structural before/after differences and generates complete copyable C#.
- Keeps payloads on-device. It does not compile or execute arbitrary C#.

## Develop

Requires the .NET 11 SDK, Node.js 24, and pnpm 12.

```sh
dotnet restore
pnpm install --frozen-lockfile
pnpm run build:cloudflare
pnpm run test:e2e
```

Run unit tests with:

```sh
dotnet test tests/DotNetJsonLab.Tests/DotNetJsonLab.Tests.csproj
```

## Deploy

The project uses Cloudflare Workers Static Assets with a single-page-app fallback, Workers Logs, traces, and `json.swimburger.net` as its custom domain.

```sh
pnpm run deploy
```

## License

MIT
