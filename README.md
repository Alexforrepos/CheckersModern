# Checkers Modern

Modern cross-platform rewrite of the legacy Russian draughts teaching project.

## Technology

- C# 14 / .NET 10
- Avalonia UI 11 — Windows, Linux and macOS
- xUnit regression tests
- Original Russian draughts rules engine
- Agent Smith AI (minimax with alpha-beta pruning)

## Solution layout

- `src/Checkers.Core` — board, pieces, move model, rule validation and game rules.
- `src/Checkers.AI` — Agent Smith search/evaluation engine and AI metadata contracts.
- `src/Checkers.App` — Avalonia desktop application.
- `tests/Checkers.Core.Tests` — regression tests for initial setup, legal moves and captures.

## Requirements

Install the .NET 10 SDK.

## Build and test

```bash
dotnet restore Checkers.slnx
dotnet build Checkers.slnx -c Release
dotnet test Checkers.slnx -c Release
```

## Run

```bash
dotnet run --project src/Checkers.App
```

## Publish

Examples for self-contained builds:

```bash
dotnet publish src/Checkers.App -c Release -r win-x64 --self-contained true
dotnet publish src/Checkers.App -c Release -r linux-x64 --self-contained true
dotnet publish src/Checkers.App -c Release -r osx-arm64 --self-contained true
```

Choose the runtime identifier matching the target architecture (for example `osx-x64` for Intel macOS).

## Current scope

The first migration stage preserves the rules engine and Agent Smith AI, replaces the WPF-only desktop shell with Avalonia, and adds cross-platform CI plus core regression tests.

The current UI supports local two-player games and play against Agent Smith. The legacy project's tournament management, rating/history screens, external AI assembly discovery and configurable match controls are not yet migrated.

## Continuous integration

GitHub Actions builds and tests the solution on Ubuntu, Windows and macOS for pushes and pull requests.
