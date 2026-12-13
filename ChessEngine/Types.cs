namespace ChessEngine;

public enum Color
{
    White = 0,
    Black = 1
}

public static class ColorExtensions
{
    public static Color Opposite(this Color color) => color == Color.White ? Color.Black : Color.White;
}

public enum PieceType
{
    None = 0,
    Pawn,
    Knight,
    Bishop,
    Rook,
    Queen,
    King
}

public readonly record struct Piece(PieceType Type, Color Color)
{
    public char Symbol => Type switch
    {
        PieceType.Pawn => 'p',
        PieceType.Knight => 'n',
        PieceType.Bishop => 'b',
        PieceType.Rook => 'r',
        PieceType.Queen => 'q',
        PieceType.King => 'k',
        _ => ' '
    };

    public char FenChar => Color == Color.White
        ? char.ToUpperInvariant(Symbol)
        : Symbol;
}

[Flags]
public enum CastlingRights
{
    None = 0,
    WhiteKingSide = 1,
    WhiteQueenSide = 2,
    BlackKingSide = 4,
    BlackQueenSide = 8,
    WhiteBoth = WhiteKingSide | WhiteQueenSide,
    BlackBoth = BlackKingSide | BlackQueenSide,
    All = WhiteBoth | BlackBoth
}

public enum MoveKind
{
    Normal = 0,
    DoublePawnPush,
    EnPassant,
    Castle
}

public readonly record struct Move(
    int From,
    int To,
    PieceType Promotion = PieceType.None,
    MoveKind Kind = MoveKind.Normal)
{
    public bool IsPromotion => Promotion != PieceType.None;
}

public enum GameStatus
{
    InProgress = 0,
    Checkmate,
    Stalemate,
    DrawFiftyMove,
    DrawThreefoldRepetition,
    DrawInsufficientMaterial
}

public sealed record MoveRecord(
    int Ply,
    Move Move,
    string San,
    string FenBefore,
    string FenAfter,
    Piece MovedPiece,
    Piece? CapturedPiece,
    bool GivesCheck,
    bool IsCheckmate,
    string PositionKeyAfter);

public readonly record struct MoveResult(bool Success, string? San, string? Error)
{
    public static MoveResult Ok(string san) => new(true, san, null);

    public static MoveResult Fail(string error) => new(false, null, error);
}
