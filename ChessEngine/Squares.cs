namespace ChessEngine;

public static class Squares
{
    public const int Count = 64;

    public static int Index(int file, int rank) => rank * 8 + file;

    public static int File(int square) => square & 7;

    public static int Rank(int square) => square >> 3;

    public static bool IsValid(int file, int rank) =>
        file is >= 0 and < 8 && rank is >= 0 and < 8;

    public static bool IsValid(int square) => square is >= 0 and < 64;

    public static string Name(int square) =>
        $"{(char)('a' + File(square))}{Rank(square) + 1}";

    public static bool TryParse(string? name, out int square)
    {
        square = -1;
        if (name is not { Length: 2 })
        {
            return false;
        }

        var file = char.ToLowerInvariant(name[0]) - 'a';
        var rank = name[1] - '1';
        if (!IsValid(file, rank))
        {
            return false;
        }

        square = Index(file, rank);
        return true;
    }
}
