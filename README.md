# Chess

[![Deploy to GitHub Pages](https://github.com/Ciuffetto288/Chess/actions/workflows/pages.yml/badge.svg)](https://github.com/Ciuffetto288/Chess/actions/workflows/pages.yml)
[![License: AGPL v3](https://img.shields.io/badge/License-AGPL%20v3-blue.svg)](LICENSE)

Chess is a complete chess application for the browser, built with Blazor
WebAssembly on .NET 10. The rules engine, move generation, and computer
opponent are implemented in C# in this repository, and the application runs
entirely on the client with no server or account required.

Live demo: https://ciuffetto288.github.io/Chess/

Games can be played locally by two players or against the computer, on either
colour and at three difficulty levels. The engine implements the full laws of
chess, including castling, en passant, promotion, and every standard draw
condition, while the interface provides drag-and-drop and click-to-move,
undo/redo, a full SAN move list with position review, and resignation or draw
offers. A persistent light/dark theme, optional sound effects, and a
responsive layout complete the application.

## Project structure

```
ChessApp/          Blazor WebAssembly client
ChessEngine/       Rules, move generation, and AI search
ChessEngine.Tests/ xUnit test suite
```

## Getting started

Requires the [.NET SDK 10.0](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/Ciuffetto288/Chess.git
cd Chess
dotnet run --project ChessApp
```

The application is then available at http://localhost:5054. The engine test
suite can be run with `dotnet test Chess.slnx`.

## Deployment

Every push to `main` builds the application and publishes it to GitHub Pages
through the workflow in `.github/workflows/pages.yml`.

## License

The code is released under the GNU Affero General Public License v3.0; see
[LICENSE](LICENSE) for the full text. The piece artwork in
`ChessApp/wwwroot/pieces/cburnett/` is by Colin M. L. Burnett and is licensed
under CC BY-SA 3.0, as noted in that directory; it is not covered by the AGPL.
