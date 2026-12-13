using ChessEngine;

namespace ChessEngine.Tests;

public class RulesTests
{
    [Fact]
    public void FoolMate()
    {
        var game = new ChessGame();
        Assert.True(TestHelpers.Play(game, "f2", "f3").Success);
        Assert.True(TestHelpers.Play(game, "e7", "e5").Success);
        Assert.True(TestHelpers.Play(game, "g2", "g4").Success);
        var result = TestHelpers.Play(game, "d8", "h4");

        Assert.True(result.Success);
        Assert.Equal("Qh4#", result.San);
        Assert.Equal(GameStatus.Checkmate, game.Status);
        Assert.Equal(Color.Black, game.Winner);
        Assert.Equal("0-1", game.ResultToken);
        Assert.True(game.IsGameOver);
        Assert.True(game.IsInCheck(Color.White));
        Assert.Empty(game.GetLegalMoves());
        Assert.True(game.History[3].IsCheckmate);
    }

    [Fact]
    public void ScholarsMate()
    {
        var game = new ChessGame();
        TestHelpers.Play(game, "e2", "e4");
        TestHelpers.Play(game, "e7", "e5");
        TestHelpers.Play(game, "f1", "c4");
        TestHelpers.Play(game, "b8", "c6");
        TestHelpers.Play(game, "d1", "h5");
        TestHelpers.Play(game, "g8", "f6");
        var result = TestHelpers.Play(game, "h5", "f7");

        Assert.Equal("Qxf7#", result.San);
        Assert.Equal(GameStatus.Checkmate, game.Status);
        Assert.Equal(Color.White, game.Winner);
    }

    [Fact]
    public void Stalemate()
    {
        var game = new ChessGame("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");

        Assert.Equal(GameStatus.Stalemate, game.Status);
        Assert.Null(game.Winner);
        Assert.False(game.IsInCheck(Color.Black));
        Assert.Empty(game.GetLegalMoves());
        Assert.Equal("1/2-1/2", game.ResultToken);
    }

    [Fact]
    public void CastlingBothSides()
    {
        var kingside = new ChessGame("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        Assert.True(TestHelpers.HasMove(kingside, "e1", "g1"));
        Assert.True(TestHelpers.HasMove(kingside, "e1", "c1"));
        Assert.Equal("O-O", TestHelpers.SanFor(kingside, "e1", "g1"));
        Assert.Equal(Color.White, kingside[Squares.Index(6, 0)]?.Color);
        Assert.Equal(PieceType.Rook, kingside[Squares.Index(5, 0)]?.Type);
        Assert.Null(kingside[Squares.Index(7, 0)]);
        Assert.Equal(CastlingRights.None, kingside.Castling & CastlingRights.WhiteBoth);
        Assert.NotEqual(CastlingRights.None, kingside.Castling & CastlingRights.BlackBoth);

        var queenside = new ChessGame("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        Assert.Equal("O-O-O", TestHelpers.SanFor(queenside, "e1", "c1"));
        Assert.Equal(Color.White, queenside[Squares.Index(2, 0)]?.Color);
        Assert.Equal(PieceType.Rook, queenside[Squares.Index(3, 0)]?.Type);
        Assert.Null(queenside[Squares.Index(0, 0)]);
    }

    [Fact]
    public void CastlingThroughCheckIsIllegal()
    {
        var game = new ChessGame("r3kr2/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        Assert.False(TestHelpers.HasMove(game, "e1", "g1"));
        Assert.True(TestHelpers.HasMove(game, "e1", "c1"));
    }

    [Fact]
    public void CastlingOutOfCheckIsIllegal()
    {
        var game = new ChessGame("4r1k1/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        Assert.True(game.IsInCheck(Color.White));
        Assert.False(TestHelpers.HasMove(game, "e1", "g1"));
        Assert.False(TestHelpers.HasMove(game, "e1", "c1"));
    }

    [Fact]
    public void CastlingRightsAreNotRestoredAfterKingMoves()
    {
        var game = new ChessGame("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
        TestHelpers.Play(game, "e1", "e2");
        TestHelpers.Play(game, "e8", "e7");
        TestHelpers.Play(game, "e2", "e1");
        TestHelpers.Play(game, "e7", "e8");

        Assert.Equal(CastlingRights.None, game.Castling);
        Assert.False(TestHelpers.HasMove(game, "e1", "g1"));
        Assert.False(TestHelpers.HasMove(game, "e1", "c1"));
    }

    [Fact]
    public void CapturingRookRemovesCastlingRight()
    {
        var game = new ChessGame("4k3/8/8/8/8/8/6b1/R3K2R b KQ - 0 1");
        TestHelpers.Play(game, "g2", "h1");

        Assert.Equal(CastlingRights.WhiteQueenSide, game.Castling & CastlingRights.WhiteBoth);
        Assert.False(TestHelpers.HasMove(game, "e1", "g1"));

        Assert.True(game.Undo());
        Assert.Equal(CastlingRights.WhiteBoth, game.Castling & CastlingRights.WhiteBoth);
    }

    [Fact]
    public void EnPassantCapture()
    {
        var game = new ChessGame("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3");
        Assert.True(TestHelpers.HasMove(game, "e5", "f6"));

        Assert.Equal("exf6", TestHelpers.SanFor(game, "e5", "f6"));
        Assert.Equal(Color.White, game[Squares.Index(5, 5)]?.Color);
        Assert.Equal(PieceType.Pawn, game[Squares.Index(5, 5)]?.Type);
        Assert.Null(game[Squares.Index(5, 4)]);
        Assert.Equal(-1, game.EnPassantSquare);
        Assert.Equal(1, game.Ply);
    }

    [Fact]
    public void EnPassantThatExposesKingIsIllegal()
    {
        var game = new ChessGame("8/8/8/K2pP2r/8/8/8/7k w - d6 0 1");

        Assert.False(TestHelpers.HasMove(game, "e5", "d6"));
    }

    [Fact]
    public void UndoRestoresEnPassantPosition()
    {
        var game = new ChessGame("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3");
        var fen = game.ToFen();
        TestHelpers.Play(game, "e5", "f6");
        Assert.True(game.Undo());

        Assert.Equal(fen, game.ToFen());
        Assert.Equal(Squares.Index(5, 5), game.EnPassantSquare);
        Assert.Equal(PieceType.Pawn, game[Squares.Index(5, 4)]?.Type);
        Assert.Equal(PieceType.Pawn, game[Squares.Index(4, 4)]?.Type);
    }

    [Fact]
    public void PromotionOffersAllPieces()
    {
        var game = new ChessGame("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
        var promotions = game.GetLegalMoves()
            .Where(move => move.From == Squares.Index(0, 6) && move.To == Squares.Index(0, 7))
            .Select(move => move.Promotion)
            .ToHashSet();

        Assert.Equal(4, promotions.Count);
        Assert.Contains(PieceType.Queen, promotions);
        Assert.Contains(PieceType.Rook, promotions);
        Assert.Contains(PieceType.Bishop, promotions);
        Assert.Contains(PieceType.Knight, promotions);
    }

    [Fact]
    public void PromotionSanAndBoard()
    {
        var queenGame = new ChessGame("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
        Assert.Equal("a8=Q+", TestHelpers.SanFor(queenGame, "a7", "a8", PieceType.Queen));
        Assert.Equal(PieceType.Queen, queenGame[Squares.Index(0, 7)]?.Type);
        Assert.Equal(Color.White, queenGame[Squares.Index(0, 7)]?.Color);

        var knightGame = new ChessGame("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
        Assert.Equal("a8=N", TestHelpers.SanFor(knightGame, "a7", "a8", PieceType.Knight));
        Assert.Equal(PieceType.Knight, knightGame[Squares.Index(0, 7)]?.Type);
    }

    [Fact]
    public void FiftyMoveRule()
    {
        var game = new ChessGame("7k/8/8/8/8/8/8/R3K3 w - - 99 50");
        Assert.Equal(GameStatus.InProgress, game.Status);

        TestHelpers.Play(game, "a1", "a2");

        Assert.Equal(100, game.HalfmoveClock);
        Assert.Equal(GameStatus.DrawFiftyMove, game.Status);
        Assert.Null(game.Winner);
        Assert.Equal("1/2-1/2", game.ResultToken);
    }

    [Fact]
    public void CheckmateTakesPriorityOverFiftyMoveRule()
    {
        var game = new ChessGame("7k/8/5KQ1/8/8/8/8/8 w - - 99 100");
        var result = TestHelpers.Play(game, "g6", "g7");

        Assert.Equal("Qg7#", result.San);
        Assert.Equal(100, game.HalfmoveClock);
        Assert.Equal(GameStatus.Checkmate, game.Status);
        Assert.Equal(Color.White, game.Winner);
    }

    [Fact]
    public void ThreefoldRepetition()
    {
        var game = new ChessGame();
        for (var cycle = 0; cycle < 2; cycle++)
        {
            TestHelpers.Play(game, "g1", "f3");
            TestHelpers.Play(game, "g8", "f6");
            TestHelpers.Play(game, "f3", "g1");
            TestHelpers.Play(game, "f6", "g8");
        }

        Assert.Equal(8, game.Ply);
        Assert.Equal(GameStatus.DrawThreefoldRepetition, game.Status);
        Assert.Null(game.Winner);
        Assert.True(game.Undo());
        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.True(game.Redo());
        Assert.Equal(GameStatus.DrawThreefoldRepetition, game.Status);
    }

    [Theory]
    [InlineData("8/8/8/8/8/8/7k/4K3 w - - 0 1")]
    [InlineData("8/8/8/8/8/8/7k/4KB2 w - - 0 1")]
    [InlineData("5b1k/8/8/8/8/8/8/2B1K3 w - - 0 1")]
    public void InsufficientMaterialDraws(string fen)
    {
        var game = new ChessGame(fen);

        Assert.Equal(GameStatus.DrawInsufficientMaterial, game.Status);
        Assert.Null(game.Winner);
        Assert.Equal("1/2-1/2", game.ResultToken);
    }

    [Theory]
    [InlineData("5b1k/8/8/8/8/8/8/3BK3 w - - 0 1")]
    [InlineData("5n1k/8/8/8/8/8/8/2B1K3 w - - 0 1")]
    [InlineData("4k3/8/8/8/8/8/8/1N2K1N1 w - - 0 1")]
    [InlineData("4k3/8/8/8/8/8/8/2B1KB2 w - - 0 1")]
    public void SufficientMaterialDoesNotDraw(string fen)
    {
        var game = new ChessGame(fen);

        Assert.NotEqual(GameStatus.DrawInsufficientMaterial, game.Status);
    }

    [Fact]
    public void CheckDetection()
    {
        var game = new ChessGame("4k3/8/8/8/8/8/4R3/4K3 b - - 0 1");

        Assert.True(game.IsInCheck(Color.Black));
        Assert.False(game.IsInCheck(Color.White));
        Assert.Equal(GameStatus.InProgress, game.Status);
    }

    [Fact]
    public void PinnedPieceCannotExposeKing()
    {
        var game = new ChessGame("4r2k/8/8/8/8/8/4R3/4K3 w - - 0 1");

        Assert.False(TestHelpers.HasMove(game, "e2", "a2"));
        Assert.True(TestHelpers.HasMove(game, "e2", "e8"));
    }

    [Fact]
    public void SanDisambiguatesByFile()
    {
        var first = new ChessGame("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1");
        Assert.Equal("Nbd2", TestHelpers.SanFor(first, "b1", "d2"));

        var second = new ChessGame("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1");
        Assert.Equal("Nfd2", TestHelpers.SanFor(second, "f3", "d2"));
    }

    [Fact]
    public void SanDisambiguatesByRank()
    {
        var first = new ChessGame("R7/8/8/8/8/8/7k/R3K3 w - - 0 1");
        Assert.Equal("R1a4", TestHelpers.SanFor(first, "a1", "a4"));

        var second = new ChessGame("R7/8/8/8/8/8/7k/R3K3 w - - 0 1");
        Assert.Equal("R8a4", TestHelpers.SanFor(second, "a8", "a4"));
    }

    [Fact]
    public void UndoRedoRestoresEverything()
    {
        var game = new ChessGame();
        var initial = game.ToFen();
        TestHelpers.Play(game, "e2", "e4");
        var afterFirst = game.ToFen();
        TestHelpers.Play(game, "e7", "e5");

        Assert.True(game.Undo());
        Assert.Equal(afterFirst, game.ToFen());
        Assert.Equal(1, game.Ply);
        Assert.True(game.CanRedo);

        Assert.True(game.Redo());
        Assert.Equal(2, game.Ply);
        Assert.Equal("e5", game.LastSan);

        Assert.True(game.Undo());
        Assert.True(game.Undo());
        Assert.Equal(initial, game.ToFen());
        Assert.False(game.CanUndo);
        Assert.Equal(GameStatus.InProgress, game.Status);
    }

    [Fact]
    public void NewMoveAfterUndoTruncatesRedo()
    {
        var game = new ChessGame();
        TestHelpers.Play(game, "e2", "e4");
        TestHelpers.Play(game, "e7", "e5");
        Assert.True(game.Undo());
        TestHelpers.Play(game, "d7", "d5");

        Assert.False(game.CanRedo);
        Assert.Equal(2, game.Ply);
        Assert.Equal(2, game.History.Count);
        Assert.Equal("d5", game.LastSan);
    }

    [Fact]
    public void UndoAfterCheckmateRestoresGame()
    {
        var game = new ChessGame();
        TestHelpers.Play(game, "f2", "f3");
        TestHelpers.Play(game, "e7", "e5");
        TestHelpers.Play(game, "g2", "g4");
        TestHelpers.Play(game, "d8", "h4");
        Assert.Equal(GameStatus.Checkmate, game.Status);

        Assert.True(game.Undo());
        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.Null(game.Winner);
        Assert.True(game.CanRedo);
        Assert.False(game.IsInCheck(Color.White));
    }

    [Fact]
    public void RejectsIllegalMoves()
    {
        var game = new ChessGame();
        Assert.False(game.TryMakeMove(new Move(Squares.Index(4, 1), Squares.Index(4, 3))).Success);
        Assert.False(game.TryMakeMove(new Move(Squares.Index(0, 0), Squares.Index(0, 2))).Success);

        TestHelpers.Play(game, "e2", "e4");
        Assert.False(game.TryMakeMove(new Move(Squares.Index(4, 6), Squares.Index(4, 4))).Success);
    }

    [Fact]
    public void InitialBoardIsCorrect()
    {
        var game = new ChessGame();

        Assert.Equal(new Piece(PieceType.Rook, Color.White), game[Squares.Index(0, 0)]);
        Assert.Equal(new Piece(PieceType.King, Color.White), game[Squares.Index(4, 0)]);
        Assert.Equal(new Piece(PieceType.Rook, Color.Black), game[Squares.Index(0, 7)]);
        Assert.Equal(new Piece(PieceType.King, Color.Black), game[Squares.Index(4, 7)]);
        Assert.Null(game[Squares.Index(4, 3)]);
        Assert.Equal(20, game.GetLegalMoves().Count);
    }

    [Fact]
    public void PgnExport()
    {
        var game = new ChessGame();
        TestHelpers.Play(game, "f2", "f3");
        TestHelpers.Play(game, "e7", "e5");
        TestHelpers.Play(game, "g2", "g4");
        TestHelpers.Play(game, "d8", "h4");

        var pgn = game.ToPgn("Bianco", "Nero");

        Assert.Contains("[Result \"0-1\"]", pgn);
        Assert.Contains("[White \"Bianco\"]", pgn);
        Assert.Contains("1. f3 e5 2. g4 Qh4# 0-1", pgn);
    }

    [Fact]
    public void PgnExportWithCustomStart()
    {
        var game = new ChessGame("7k/8/8/8/8/8/8/R3K3 w - - 0 1");
        Assert.Contains("[SetUp \"1\"]", game.ToPgn());
        Assert.Contains("[FEN \"7k/8/8/8/8/8/8/R3K3 w - - 0 1\"]", game.ToPgn());
        Assert.Contains("[Result \"*\"]", game.ToPgn());
    }
}
