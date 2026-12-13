# Chess

[![Deploy to GitHub Pages](https://github.com/Ciuffetto288/Chess/actions/workflows/pages.yml/badge.svg)](https://github.com/Ciuffetto288/Chess/actions/workflows/pages.yml)
[![License: AGPL v3](https://img.shields.io/badge/License-AGPL%20v3-blue.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)

A complete chess application built with Blazor WebAssembly and a custom chess
engine written in C#. It runs entirely in the browser: no server, account, or
external service is required.

**Live demo:** https://ciuffetto288.github.io/Chess/

## Features

- **Two game modes:** local two-player, or against the computer with a choice
  of colour (white, black, or random).
- **Three difficulty levels** (Easy, Medium, Hard) powered by a built-in
  minimax engine with alpha-beta pruning.
- **Full rules engine:** castling, en passant, pawn promotion, check,
  checkmate, stalemate, and draws by the fifty-move rule, threefold
  repetition, and insufficient material.
- **Move-by-move interface:** click-to-move and drag-and-drop, legal-move
  hints, last-move and check highlighting.
- **Game controls:** undo/redo, board flip, resignation, and draw offers
  (the computer accepts or declines based on the position evaluation).
- **History and review:** full SAN move list with captured pieces and
  material advantage; navigate any previous position without altering the game.
- **Presentation:** persistent light/dark theme, optional sound effects, and
  a responsive layout that keeps the board fully visible on desktop screens.

## Tech stack

| Component    | Technology                                             |
| ------------ | ------------------------------------------------------ |
| UI           | Blazor WebAssembly (.NET 10), HTML, CSS, JavaScript    |
| Engine       | C# — move generation, rules, evaluation, minimax AI    |
| Tests        | xUnit                                                  |
| Deployment   | GitHub Actions → GitHub Pages                          |

## Project structure

```
Chess.slnx
├── ChessApp/            Blazor WebAssembly client (UI, components, assets)
│   ├── Components/      Chessboard, player bar, move list
│   ├── Pages/           Main game page and view logic
│   └── wwwroot/         Styles, scripts, piece artwork
├── ChessEngine/         Rules, move generation, FEN, AI search
└── ChessEngine.Tests/   xUnit test suite for the engine
```

## Getting started

### Prerequisites

- [.NET SDK 10.0](https://dotnet.microsoft.com/download)

### Run locally

```bash
git clone https://github.com/Ciuffetto288/Chess.git
cd Chess
dotnet run --project ChessApp
```

Then open http://localhost:5054 in your browser.

### Tests

```bash
dotnet test Chess.slnx
```

## Deployment

Pushing to the `main` branch automatically publishes the application to
GitHub Pages via the workflow in `.github/workflows/pages.yml`. The workflow
builds the app in Release configuration, adjusts the base path for the
project site, and deploys the published output.

## License

This project is licensed under the **GNU Affero General Public License v3.0**;
see the [LICENSE](LICENSE) file for the full text.

The chess piece artwork (`ChessApp/wwwroot/pieces/cburnett/`) is by
[Colin M. L. Burnett](https://en.wikipedia.org/wiki/Chess_symbols) and is
licensed under
[CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/); see
`ChessApp/wwwroot/pieces/cburnett/LICENSE.txt`. That artwork is not covered
by the AGPL.
