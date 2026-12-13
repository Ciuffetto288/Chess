using ChessEngine;

namespace ChessApp;

public static class ChessSymbols
{
    public static string Asset(Piece piece) => Asset(piece.Type, piece.Color);

    public static string Asset(PieceType type, Color color)
    {
        var symbol = type switch
        {
            PieceType.Pawn => "P",
            PieceType.Knight => "N",
            PieceType.Bishop => "B",
            PieceType.Rook => "R",
            PieceType.Queen => "Q",
            PieceType.King => "K",
            _ => "P"
        };
        var side = color == Color.White ? "w" : "b";
        return $"pieces/cburnett/{side}{symbol}.svg";
    }

    public static int MaterialValue(PieceType type) => type switch
    {
        PieceType.Pawn => 1,
        PieceType.Knight => 3,
        PieceType.Bishop => 3,
        PieceType.Rook => 5,
        PieceType.Queen => 9,
        _ => 0
    };

    public static string PieceName(Piece piece) =>
        $"{PieceName(piece.Type)} {ColorAdjective(piece.Type, piece.Color)}";

    private static string ColorAdjective(PieceType type, Color color) =>
        type is PieceType.Queen or PieceType.Rook
            ? color == Color.White ? "bianca" : "nera"
            : color == Color.White ? "bianco" : "nero";

    public static string PieceName(PieceType type) => type switch
    {
        PieceType.Pawn => "Pedone",
        PieceType.Knight => "Cavallo",
        PieceType.Bishop => "Alfiere",
        PieceType.Rook => "Torre",
        PieceType.Queen => "Donna",
        PieceType.King => "Re",
        _ => "Pezzo"
    };
}
