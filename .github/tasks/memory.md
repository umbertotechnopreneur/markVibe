# Technical decisions

- C# owns editor state and parsing. See the [architecture](../../docs/architecture.md) for ownership across the application layers.
- Local desktop delivery uses a Release x64 MSIX. The manual GitHub packaging entry point defaults to Debug x64. See [AGENTS.md](../../AGENTS.md) for the delivery boundaries and Store requirements.
