# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```bash
# Build (any directory)
dotnet build TexasHoldem.csproj

# Open in Godot Editor
D:/Tools/Godot/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64.exe --path . --editor

# Proxy for git/github downloads
export https_proxy="http://127.0.0.1:10808"
export http_proxy="http://127.0.0.1:10809"
```

Godot version: **4.7.1 Mono (C#)**, installed at `D:/Tools/Godot/Godot_v4.7.1-stable_mono_win64/`. .NET SDK: **8.0**.

## Architecture

Three layers:

1. **`scripts/Core/`** — Pure C# game logic, no Godot dependencies except for struct types
   - `Card.cs` — record struct (Suit, Rank), `IsRed` for color
   - `Deck.cs` — 52-card list + Fisher-Yates shuffle
   - `HandEvaluator.cs` — C(7,5) combination evaluation, returns `HandResult` with type + 5 kicker ranks
   - `PlayerData.cs` — player state (chips, hole cards, fold/all-in flags)
   - `GameEngine.cs` — state machine: blinds → preflop → flop → turn → river → showdown, betting rounds

2. **`scripts/UI/`** — Godot `Control`-based rendering
   - `TableController.cs` — main game scene, builds UI programmatically (table, cards, buttons, player spots). Root is `Control` (not CanvasLayer, for viewport scaling).
   - `LobbyScreen.cs` — host/join lobby with seat selection (Empty/AI/Remote per seat)
   - Player spots use `PlayerSpotUI` helper class (horizontal layout: info + cards)

3. **`scripts/Network/`** — Multiplayer (ENet via Godot `ENetMultiplayerPeer`)
   - `NetworkManager.cs` — Host creates server, clients join. RPC methods sync game state. Each peer's hole cards sent privately.
   - `SeatSlot.cs` — SeatType enum (Empty/Human/AI/Remote) + peer assignment

## Key Design Decisions

- **Hand evaluation** uses 5-card combinations from 7 cards (C(7,5)=21), scoring by type then kicker ranks
- **Table layout** is hardcoded for 1920×1080 viewport, scaled via `viewport` stretch mode
- **Card rendering** is `Panel` + `StyleBoxFlat` (white bg, shadow, corner radius) with `Label` children
- **Sound effects** use `AudioStreamGenerator` for programmatic beeps/sweeps/chords — no audio files needed
- **GameEngine** supports variable player count via constructor `GameEngine(params (string name, bool isHuman)[] configs)`
- **Dealer rotation** is clockwise, seats are arranged visually clockwise (0=bottom, 1=right, 2=top-right, ...)
- **Scene files** (`scenes/*.tscn`) define node tree and absolute positions. Styles applied in C# code via `AddThemeStyleboxOverride`

## Git Workflow

- `main` — stable, `develop` — integration, `feature/{name}` — active dev
- Feature branches merge to develop with `--no-ff`
- Current branch: `feature/wyl`

## Known Limitations

- Multiplayer RPC system is scaffolded but not fully tested with remote peers
- `bool[]` arrays must be sent as `int[]` (0/1) in Godot RPC due to Variant type restrictions
- Fullscreen mode disabled — CanvasLayer + viewport stretch have coordinate conflicts
- Table positions are absolute (1920×1080), don't adapt well to non-16:9 windows
