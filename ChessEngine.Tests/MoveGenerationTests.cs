using ChessEngine;

namespace ChessEngine.Tests;

public class MoveGenerationTests
{
    [Theory]
    [InlineData(1, 20L)]
    [InlineData(2, 400L)]
    [InlineData(3, 8902L)]
    [InlineData(4, 197281L)]
    public void StartingPosition(int depth, long expected)
    {
        Assert.Equal(expected, new ChessGame().Perft(depth));
    }

    [Theory]
    [InlineData(1, 48L)]
    [InlineData(2, 2039L)]
    [InlineData(3, 97862L)]
    public void Kiwipete(int depth, long expected)
    {
        var game = new ChessGame(
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
        Assert.Equal(expected, game.Perft(depth));
    }

    [Theory]
    [InlineData(1, 14L)]
    [InlineData(2, 191L)]
    [InlineData(3, 2812L)]
    [InlineData(4, 43238L)]
    public void EndgameWithEnPassant(int depth, long expected)
    {
        var game = new ChessGame("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1");
        Assert.Equal(expected, game.Perft(depth));
    }

    [Theory]
    [InlineData(1, 6L)]
    [InlineData(2, 264L)]
    [InlineData(3, 9467L)]
    public void PromotionPosition(int depth, long expected)
    {
        var game = new ChessGame(
            "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1");
        Assert.Equal(expected, game.Perft(depth));
    }

    [Theory]
    [InlineData(1, 44L)]
    [InlineData(2, 1486L)]
    [InlineData(3, 62379L)]
    public void PositionFive(int depth, long expected)
    {
        var game = new ChessGame(
            "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8");
        Assert.Equal(expected, game.Perft(depth));
    }

    [Theory]
    [InlineData(1, 46L)]
    [InlineData(2, 2079L)]
    [InlineData(3, 89890L)]
    public void PositionSix(int depth, long expected)
    {
        var game = new ChessGame(
            "r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - - 0 10");
        Assert.Equal(expected, game.Perft(depth));
    }

    [Fact]
    public void PerftDoesNotAlterPosition()
    {
        var game = new ChessGame();
        var fen = game.ToFen();
        game.Perft(2);
        Assert.Equal(fen, game.ToFen());
        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.Equal(20, game.GetLegalMoves().Count);
    }
}
