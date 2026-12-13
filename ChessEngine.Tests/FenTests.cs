using ChessEngine;

namespace ChessEngine.Tests;

public class FenTests
{
    [Fact]
    public void StartingPositionRoundTrip()
    {
        var game = new ChessGame();
        Assert.Equal(ChessGame.StartingFen, game.ToFen());
        Assert.Equal(ChessGame.StartingFen, game.InitialFen);
        Assert.Equal(Color.White, game.SideToMove);
        Assert.Equal(GameStatus.InProgress, game.Status);
    }

    [Fact]
    public void ParsesCustomPosition()
    {
        var game = new ChessGame("k7/8/8/8/8/8/8/4K2R w K - 12 34");
        Assert.Equal(Color.White, game.SideToMove);
        Assert.Equal(12, game.HalfmoveClock);
        Assert.Equal(34, game.FullmoveNumber);
        Assert.Equal(CastlingRights.WhiteKingSide, game.Castling);
        Assert.True(game.GetLegalMoves().Count > 0);
    }

    [Fact]
    public void RoundTripsComplexFen()
    {
        const string fen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";
        var game = new ChessGame(fen);
        Assert.Equal(fen, game.ToFen());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a fen")]
    [InlineData("8/8/8/8/8/8/4k3/4K3 x - - 0 1")]
    [InlineData("8/8/8/8/8/8/4k3/4K3 w X - 0 1")]
    [InlineData("8/8/8/8/8/8/4k3/4K3 w - z9 0 1")]
    [InlineData("8/8/8/8/8/8/4k3/8 w - - 0 1")]
    [InlineData("8/8/8/8/8/8/4k3/4K3 w - - -1 1")]
    [InlineData("8/8/8/8/8/8/4k3/4K3 w - - 0 0")]
    public void RejectsInvalidFen(string fen)
    {
        Assert.False(ChessGame.TryFromFen(fen, out var game, out var error));
        Assert.Null(game);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void AcceptsFenWithoutClocks()
    {
        var game = new ChessGame("8/8/8/8/8/8/4k3/4K3 w - -");
        Assert.Equal(0, game.HalfmoveClock);
        Assert.Equal(1, game.FullmoveNumber);
    }

    [Fact]
    public void ParsesEnPassantSquare()
    {
        var game = new ChessGame("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3");
        Assert.Equal(Squares.Index(5, 5), game.EnPassantSquare);
    }
}
