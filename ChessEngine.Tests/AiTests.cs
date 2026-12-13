using ChessEngine;

namespace ChessEngine.Tests;

public class AiTests
{
    [Fact]
    public void FindsLegalMoveWithoutMutatingPosition()
    {
        var game = new ChessGame();
        var fen = game.ToFen();
        var ai = new ChessAi(1234);

        var move = ai.FindBestMove(game, AiDifficulty.Easy);

        Assert.NotNull(move);
        Assert.Contains(game.GetLegalMoves(), candidate => candidate == move.Value);
        Assert.Equal(fen, game.ToFen());
        Assert.Equal(GameStatus.InProgress, game.Status);
    }

    [Fact]
    public void FindsMateInOne()
    {
        var game = new ChessGame("7k/5Q2/6K1/8/8/8/8/8 w - - 0 1");
        var ai = new ChessAi(7);

        var move = ai.FindBestMove(game, AiDifficulty.Hard);

        Assert.NotNull(move);
        var result = game.TryMakeMove(move.Value);
        Assert.True(result.Success, result.Error);
        Assert.Equal(GameStatus.Checkmate, game.Status);
        Assert.Equal(Color.White, game.Winner);
    }

    [Fact]
    public void ReturnsNullWithoutLegalMoves()
    {
        var game = new ChessGame("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
        Assert.Equal(GameStatus.Stalemate, game.Status);

        var move = new ChessAi().FindBestMove(game, AiDifficulty.Easy);

        Assert.Null(move);
    }

    [Fact]
    public void EvaluationFavorsExtraQueen()
    {
        var game = new ChessGame("7k/8/6K1/8/8/8/8/7Q w - - 0 1");

        Assert.True(ChessAi.EvaluateForWhite(game) > 0);
    }
}
