using System.Diagnostics;

namespace ChessEngine;

public enum AiDifficulty
{
    Easy = 0,
    Medium,
    Hard
}

public sealed class ChessAi
{
    private const int Infinity = 1_000_000;
    private const int MateScore = 100_000;
    private const int MaxQuiescenceDepth = 6;

    private static readonly int[] PieceValues = { 0, 100, 320, 330, 500, 900, 0 };

    private static readonly int[] PawnTable =
    {
        0, 0, 0, 0, 0, 0, 0, 0,
        50, 50, 50, 50, 50, 50, 50, 50,
        10, 10, 20, 30, 30, 20, 10, 10,
        5, 5, 10, 25, 25, 10, 5, 5,
        0, 0, 0, 20, 20, 0, 0, 0,
        5, -5, -10, 0, 0, -10, -5, 5,
        5, 10, 10, -20, -20, 10, 10, 5,
        0, 0, 0, 0, 0, 0, 0, 0
    };

    private static readonly int[] KnightTable =
    {
        -50, -40, -30, -30, -30, -30, -40, -50,
        -40, -20, 0, 0, 0, 0, -20, -40,
        -30, 0, 10, 15, 15, 10, 0, -30,
        -30, 5, 15, 20, 20, 15, 5, -30,
        -30, 0, 15, 20, 20, 15, 0, -30,
        -30, 5, 10, 15, 15, 10, 5, -30,
        -40, -20, 0, 5, 5, 0, -20, -40,
        -50, -40, -30, -30, -30, -30, -40, -50
    };

    private static readonly int[] BishopTable =
    {
        -20, -10, -10, -10, -10, -10, -10, -20,
        -10, 0, 0, 0, 0, 0, 0, -10,
        -10, 0, 5, 10, 10, 5, 0, -10,
        -10, 5, 5, 10, 10, 5, 5, -10,
        -10, 0, 10, 10, 10, 10, 0, -10,
        -10, 10, 10, 10, 10, 10, 10, -10,
        -10, 5, 0, 0, 0, 0, 5, -10,
        -20, -10, -10, -10, -10, -10, -10, -20
    };

    private static readonly int[] RookTable =
    {
        0, 0, 0, 0, 0, 0, 0, 0,
        5, 10, 10, 10, 10, 10, 10, 5,
        -5, 0, 0, 0, 0, 0, 0, -5,
        -5, 0, 0, 0, 0, 0, 0, -5,
        -5, 0, 0, 0, 0, 0, 0, -5,
        -5, 0, 0, 0, 0, 0, 0, -5,
        -5, 0, 0, 0, 0, 0, 0, -5,
        0, 0, 0, 5, 5, 0, 0, 0
    };

    private static readonly int[] QueenTable =
    {
        -20, -10, -10, -5, -5, -10, -10, -20,
        -10, 0, 0, 0, 0, 0, 0, -10,
        -10, 0, 5, 5, 5, 5, 0, -10,
        -5, 0, 5, 5, 5, 5, 0, -5,
        0, 0, 5, 5, 5, 5, 0, -5,
        -10, 5, 5, 5, 5, 5, 0, -10,
        -10, 0, 5, 0, 0, 0, 0, -10,
        -20, -10, -10, -5, -5, -10, -10, -20
    };

    private static readonly int[] KingMiddleTable =
    {
        -30, -40, -40, -50, -50, -40, -40, -30,
        -30, -40, -40, -50, -50, -40, -40, -30,
        -30, -40, -40, -50, -50, -40, -40, -30,
        -30, -40, -40, -50, -50, -40, -40, -30,
        -20, -30, -30, -40, -40, -30, -30, -20,
        -10, -20, -20, -20, -20, -20, -20, -10,
        20, 20, 0, 0, 0, 0, 20, 20,
        20, 30, 10, 0, 0, 10, 30, 20
    };

    private static readonly int[] KingEndTable =
    {
        -50, -40, -30, -20, -20, -30, -40, -50,
        -30, -20, -10, 0, 0, -10, -20, -30,
        -30, -10, 20, 30, 30, 20, -10, -30,
        -30, -10, 30, 40, 40, 30, -10, -30,
        -30, -10, 30, 40, 40, 30, -10, -30,
        -30, -10, 20, 30, 30, 20, -10, -30,
        -30, -30, 0, 0, 0, 0, -30, -30,
        -50, -30, -30, -30, -30, -30, -30, -50
    };

    private readonly Stopwatch _clock = new();
    private readonly Random _random;
    private CancellationToken _cancellationToken;
    private int _timeLimitMs;
    private int _nodes;

    public ChessAi() : this(null)
    {
    }

    public ChessAi(int? seed)
    {
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    public static int EvaluateForWhite(ChessGame game)
    {
        var score = 0;
        var whiteBishops = 0;
        var blackBishops = 0;
        var whitePawnsByFile = new int[8];
        var blackPawnsByFile = new int[8];
        var nonPawnMaterial = 0;

        for (var square = 0; square < Squares.Count; square++)
        {
            if (game[square] is not { } piece)
            {
                continue;
            }

            if (piece.Type == PieceType.Pawn)
            {
                if (piece.Color == Color.White)
                {
                    whitePawnsByFile[Squares.File(square)]++;
                }
                else
                {
                    blackPawnsByFile[Squares.File(square)]++;
                }
            }
            else if (piece.Type is not PieceType.King)
            {
                nonPawnMaterial += PieceValues[(int)piece.Type];
            }

            if (piece.Type == PieceType.Bishop)
            {
                if (piece.Color == Color.White)
                {
                    whiteBishops++;
                }
                else
                {
                    blackBishops++;
                }
            }

            var tableValue = piece.Type switch
            {
                PieceType.Pawn => TableValue(PawnTable, square, piece.Color),
                PieceType.Knight => TableValue(KnightTable, square, piece.Color),
                PieceType.Bishop => TableValue(BishopTable, square, piece.Color),
                PieceType.Rook => TableValue(RookTable, square, piece.Color),
                PieceType.Queen => TableValue(QueenTable, square, piece.Color),
                PieceType.King => TableValue(
                    nonPawnMaterial <= 1800 ? KingEndTable : KingMiddleTable,
                    square,
                    piece.Color),
                _ => 0
            };

            var value = PieceValues[(int)piece.Type] + tableValue;
            score += piece.Color == Color.White ? value : -value;
        }

        if (whiteBishops >= 2)
        {
            score += 30;
        }

        if (blackBishops >= 2)
        {
            score -= 30;
        }

        for (var file = 0; file < 8; file++)
        {
            if (whitePawnsByFile[file] > 1)
            {
                score -= 12 * (whitePawnsByFile[file] - 1);
            }

            if (blackPawnsByFile[file] > 1)
            {
                score += 12 * (blackPawnsByFile[file] - 1);
            }

            var leftFile = file - 1;
            var rightFile = file + 1;
            var whiteNeighbors = (leftFile >= 0 ? whitePawnsByFile[leftFile] : 0)
                + (rightFile < 8 ? whitePawnsByFile[rightFile] : 0);
            var blackNeighbors = (leftFile >= 0 ? blackPawnsByFile[leftFile] : 0)
                + (rightFile < 8 ? blackPawnsByFile[rightFile] : 0);

            if (whitePawnsByFile[file] > 0 && whiteNeighbors == 0)
            {
                score -= 10;
            }

            if (blackPawnsByFile[file] > 0 && blackNeighbors == 0)
            {
                score += 10;
            }
        }

        return score;
    }

    public Move? FindBestMove(
        ChessGame position,
        AiDifficulty difficulty = AiDifficulty.Medium,
        CancellationToken cancellationToken = default)
    {
        var config = GetConfig(difficulty);
        var game = position.Clone();
        var rootMoves = game.GenerateLegalMoves();
        if (rootMoves.Count == 0)
        {
            return null;
        }

        if (rootMoves.Count == 1)
        {
            return rootMoves[0];
        }

        if (config.RandomChance > 0 && _random.NextDouble() < config.RandomChance)
        {
            return rootMoves[_random.Next(rootMoves.Count)];
        }

        _nodes = 0;
        _timeLimitMs = config.TimeMs;
        _cancellationToken = cancellationToken;
        _clock.Restart();

        var bestMove = rootMoves[0];
        var bestScore = -Infinity;

        try
        {
            OrderMoves(game, rootMoves);
            for (var depth = 1; depth <= config.MaxDepth; depth++)
            {
                Move? iterationBest = null;
                var iterationScore = -Infinity;
                var alpha = -Infinity;
                var beta = Infinity;

                foreach (var move in rootMoves)
                {
                    var undo = game.MakeMoveInternal(move);
                    int score;
                    try
                    {
                        score = -Search(game, depth - 1, -beta, -alpha, 1);
                    }
                    finally
                    {
                        game.UnmakeMoveInternal(move, undo);
                    }

                    if (score > iterationScore)
                    {
                        iterationScore = score;
                        iterationBest = move;
                    }

                    if (score > alpha)
                    {
                        alpha = score;
                    }
                }

                if (iterationBest is { } found)
                {
                    bestMove = found;
                    bestScore = iterationScore;
                }

                if (Math.Abs(bestScore) > MateScore - 1000)
                {
                    break;
                }

                if (_clock.ElapsedMilliseconds >= _timeLimitMs)
                {
                    break;
                }
            }
        }
        catch (SearchTimeoutException)
        {
        }
        finally
        {
            _clock.Stop();
            _cancellationToken = default;
        }

        return bestMove;
    }

    private int Search(ChessGame game, int depth, int alpha, int beta, int ply)
    {
        CheckTime();
        if (depth <= 0)
        {
            return Quiescence(game, alpha, beta, ply, 0);
        }

        var moves = game.GenerateLegalMoves();
        if (moves.Count == 0)
        {
            return game.IsInCheck(game.SideToMove)
                ? -MateScore + ply
                : 0;
        }

        if (game.HalfmoveClock >= 100)
        {
            return 0;
        }

        OrderMoves(game, moves);
        var best = -Infinity;
        foreach (var move in moves)
        {
            var undo = game.MakeMoveInternal(move);
            int score;
            try
            {
                score = -Search(game, depth - 1, -beta, -alpha, ply + 1);
            }
            finally
            {
                game.UnmakeMoveInternal(move, undo);
            }

            if (score > best)
            {
                best = score;
            }

            if (best > alpha)
            {
                alpha = best;
            }

            if (alpha >= beta)
            {
                break;
            }
        }

        return best;
    }

    private int Quiescence(ChessGame game, int alpha, int beta, int ply, int quiescenceDepth)
    {
        CheckTime();
        var inCheck = game.IsInCheck(game.SideToMove);
        var standPat = Evaluate(game);

        if (!inCheck)
        {
            if (standPat >= beta)
            {
                return beta;
            }

            if (standPat > alpha)
            {
                alpha = standPat;
            }

            if (quiescenceDepth >= MaxQuiescenceDepth)
            {
                return alpha;
            }
        }

        var moves = game.GenerateLegalMoves();
        if (moves.Count == 0)
        {
            return inCheck ? -MateScore + ply : 0;
        }

        if (inCheck)
        {
            if (quiescenceDepth >= MaxQuiescenceDepth)
            {
                return standPat;
            }
        }
        else
        {
            var captures = new List<Move>(moves.Count);
            foreach (var move in moves)
            {
                if (move.IsPromotion
                    || move.Kind == MoveKind.EnPassant
                    || game[move.To] is not null)
                {
                    captures.Add(move);
                }
            }

            if (captures.Count == 0)
            {
                return alpha;
            }

            moves = captures;
        }

        OrderMoves(game, moves);
        var best = inCheck ? -Infinity : alpha;
        foreach (var move in moves)
        {
            var undo = game.MakeMoveInternal(move);
            int score;
            try
            {
                score = -Quiescence(game, -beta, -alpha, ply + 1, quiescenceDepth + 1);
            }
            finally
            {
                game.UnmakeMoveInternal(move, undo);
            }

            if (score > best)
            {
                best = score;
            }

            if (best > alpha)
            {
                alpha = best;
            }

            if (alpha >= beta)
            {
                break;
            }
        }

        return best;
    }

    private void CheckTime()
    {
        if ((++_nodes & 1023) == 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (_clock.ElapsedMilliseconds >= _timeLimitMs)
            {
                throw new SearchTimeoutException();
            }
        }
    }

    private static int Evaluate(ChessGame game)
    {
        var whiteScore = EvaluateForWhite(game);
        return game.SideToMove == Color.White ? whiteScore : -whiteScore;
    }

    private static void OrderMoves(ChessGame game, List<Move> moves)
    {
        moves.Sort((first, second) => ScoreMove(game, second).CompareTo(ScoreMove(game, first)));
    }

    private static int ScoreMove(ChessGame game, Move move)
    {
        var score = 0;
        if (move.Kind == MoveKind.EnPassant)
        {
            score += 1000;
        }
        else if (game[move.To] is { } captured)
        {
            var attacker = game[move.From];
            score += PieceValues[(int)captured.Type] * 10
                - (attacker is { } piece ? PieceValues[(int)piece.Type] : 0);
        }

        if (move.IsPromotion)
        {
            score += PieceValues[(int)move.Promotion] * 10;
        }

        return score;
    }

    private static int TableValue(int[] table, int square, Color color)
    {
        var file = Squares.File(square);
        var rank = Squares.Rank(square);
        var index = color == Color.White
            ? (7 - rank) * 8 + file
            : rank * 8 + file;
        return table[index];
    }

    private static (int MaxDepth, int TimeMs, double RandomChance) GetConfig(AiDifficulty difficulty) =>
        difficulty switch
        {
            AiDifficulty.Easy => (1, 250, 0.35),
            AiDifficulty.Medium => (2, 900, 0.08),
            _ => (4, 2200, 0.0)
        };

    private sealed class SearchTimeoutException : Exception
    {
    }
}
