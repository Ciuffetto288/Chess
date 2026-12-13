using ChessEngine;

namespace ChessEngine.Tests;

internal static class TestHelpers
{
    public static Move FindMove(
        ChessGame game,
        string from,
        string to,
        PieceType promotion = PieceType.None)
    {
        Assert.True(Squares.TryParse(from, out var fromSquare));
        Assert.True(Squares.TryParse(to, out var toSquare));
        var moves = game.GetLegalMoves();
        var match = moves.FirstOrDefault(move =>
            move.From == fromSquare
            && move.To == toSquare
            && (promotion == PieceType.None || move.Promotion == promotion));
        Assert.NotEqual(default, match);
        return match;
    }

    public static MoveResult Play(
        ChessGame game,
        string from,
        string to,
        PieceType promotion = PieceType.None) =>
        game.TryMakeMove(FindMove(game, from, to, promotion));

    public static bool HasMove(ChessGame game, string from, string to)
    {
        Assert.True(Squares.TryParse(from, out var fromSquare));
        Assert.True(Squares.TryParse(to, out var toSquare));
        return game.GetLegalMoves().Any(move => move.From == fromSquare && move.To == toSquare);
    }

    public static string SanFor(ChessGame game, string from, string to, PieceType promotion = PieceType.None)
    {
        var result = Play(game, from, to, promotion);
        Assert.True(result.Success, result.Error);
        return result.San!;
    }
}
