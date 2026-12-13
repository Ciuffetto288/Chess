using System.Text;

namespace ChessEngine;

public sealed class ChessGame
{
    public const string StartingFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    private static readonly (int Df, int Dr)[] KnightOffsets =
    {
        (1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2)
    };

    private static readonly (int Df, int Dr)[] KingOffsets =
    {
        (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)
    };

    private static readonly (int Df, int Dr)[] BishopDirections =
    {
        (1, 1), (1, -1), (-1, -1), (-1, 1)
    };

    private static readonly (int Df, int Dr)[] RookDirections =
    {
        (1, 0), (0, 1), (-1, 0), (0, -1)
    };

    private readonly Piece?[] _board = new Piece?[Squares.Count];
    private readonly List<MoveRecord> _records = new();
    private readonly Dictionary<string, int> _repetition = new(StringComparer.Ordinal);

    private string _initialFen = StartingFen;
    private Color _sideToMove = Color.White;
    private CastlingRights _castling = CastlingRights.None;
    private int _enPassantSquare = -1;
    private int _halfmoveClock;
    private int _fullmoveNumber = 1;
    private int _ply;

    public ChessGame() : this(StartingFen)
    {
    }

    public ChessGame(string fen)
    {
        LoadFromFen(fen);
        _initialFen = ToFen();
        _ply = 0;
        _records.Clear();
        RebuildRepetition();
        UpdateStatus();
    }

    public GameStatus Status { get; private set; }

    public Color? Winner { get; private set; }

    public Color SideToMove => _sideToMove;

    public CastlingRights Castling => _castling;

    public int EnPassantSquare => _enPassantSquare;

    public int HalfmoveClock => _halfmoveClock;

    public int FullmoveNumber => _fullmoveNumber;

    public int Ply => _ply;

    public string InitialFen => _initialFen;

    public string CurrentFen => ToFen();

    public string PositionKey => ComputePositionKey();

    public IReadOnlyList<Piece?> Board => _board;

    public IReadOnlyList<MoveRecord> History => _records;

    public bool IsGameOver => Status != GameStatus.InProgress;

    public bool CanUndo => _ply > 0;

    public bool CanRedo => _ply < _records.Count;

    public Move? LastMove => _ply > 0 ? _records[_ply - 1].Move : null;

    public string? LastSan => _ply > 0 ? _records[_ply - 1].San : null;

    public string ResultToken => Status switch
    {
        GameStatus.Checkmate => Winner == Color.White ? "1-0" : "0-1",
        GameStatus.Stalemate => "1/2-1/2",
        GameStatus.DrawFiftyMove => "1/2-1/2",
        GameStatus.DrawThreefoldRepetition => "1/2-1/2",
        GameStatus.DrawInsufficientMaterial => "1/2-1/2",
        _ => "*"
    };

    public Piece? this[int square] =>
        Squares.IsValid(square) ? _board[square] : null;

    public static ChessGame FromFen(string fen) => new(fen);

    public static bool TryFromFen(string? fen, out ChessGame? game, out string? error)
    {
        try
        {
            game = new ChessGame(fen ?? string.Empty);
            error = null;
            return true;
        }
        catch (FormatException ex)
        {
            game = null;
            error = ex.Message;
            return false;
        }
    }

    public ChessGame Clone() => new(ToFen());

    public List<Move> GetLegalMoves() => GenerateLegalMoves();

    public int FindKing(Color color)
    {
        for (var square = 0; square < Squares.Count; square++)
        {
            if (_board[square] is { Type: PieceType.King } piece && piece.Color == color)
            {
                return square;
            }
        }

        return -1;
    }

    public bool IsInCheck(Color color)
    {
        var king = FindKing(color);
        return king >= 0 && IsSquareAttacked(king, color.Opposite());
    }

    public MoveResult TryMakeMove(Move move)
    {
        if (IsGameOver)
        {
            return MoveResult.Fail("La partita è terminata.");
        }

        var legalMoves = GenerateLegalMoves();
        if (!legalMoves.Contains(move))
        {
            return MoveResult.Fail("Mossa illegale.");
        }

        var fenBefore = ToFen();
        var san = BuildSan(move, legalMoves);
        var movedPiece = _board[move.From]!.Value;
        var capturedPiece = move.Kind == MoveKind.EnPassant
            ? _board[move.To - 8 * (movedPiece.Color == Color.White ? 1 : -1)]
            : _board[move.To];

        if (_ply < _records.Count)
        {
            _records.RemoveRange(_ply, _records.Count - _ply);
        }

        MakeMoveInternal(move);
        var keyAfter = ComputePositionKey();
        _repetition[keyAfter] = _repetition.GetValueOrDefault(keyAfter) + 1;
        _ply++;
        UpdateStatus();
        var record = new MoveRecord(
            _ply,
            move,
            san,
            fenBefore,
            ToFen(),
            movedPiece,
            capturedPiece,
            IsInCheck(_sideToMove),
            Status == GameStatus.Checkmate,
            keyAfter);
        _records.Add(record);
        return MoveResult.Ok(san);
    }

    public bool Undo()
    {
        if (_ply == 0)
        {
            return false;
        }

        var record = _records[_ply - 1];
        LoadFromFen(record.FenBefore);
        _ply--;
        RebuildRepetition();
        UpdateStatus();
        return true;
    }

    public bool Redo()
    {
        if (_ply >= _records.Count)
        {
            return false;
        }

        var record = _records[_ply];
        LoadFromFen(record.FenAfter);
        _ply++;
        RebuildRepetition();
        UpdateStatus();
        return true;
    }

    public long Perft(int depth)
    {
        if (depth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(depth));
        }

        return PerftInternal(depth);
    }

    public string ToFen()
    {
        var builder = new StringBuilder(96);
        for (var rank = 7; rank >= 0; rank--)
        {
            var empty = 0;
            for (var file = 0; file < 8; file++)
            {
                var piece = _board[Squares.Index(file, rank)];
                if (piece is null)
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                {
                    builder.Append(empty);
                    empty = 0;
                }

                builder.Append(piece.Value.FenChar);
            }

            if (empty > 0)
            {
                builder.Append(empty);
            }

            if (rank > 0)
            {
                builder.Append('/');
            }
        }

        builder.Append(' ');
        builder.Append(_sideToMove == Color.White ? 'w' : 'b');
        builder.Append(' ');
        if (_castling == CastlingRights.None)
        {
            builder.Append('-');
        }
        else
        {
            if ((_castling & CastlingRights.WhiteKingSide) != 0)
            {
                builder.Append('K');
            }

            if ((_castling & CastlingRights.WhiteQueenSide) != 0)
            {
                builder.Append('Q');
            }

            if ((_castling & CastlingRights.BlackKingSide) != 0)
            {
                builder.Append('k');
            }

            if ((_castling & CastlingRights.BlackQueenSide) != 0)
            {
                builder.Append('q');
            }
        }

        builder.Append(' ');
        builder.Append(_enPassantSquare >= 0 ? Squares.Name(_enPassantSquare) : "-");
        builder.Append(' ');
        builder.Append(_halfmoveClock);
        builder.Append(' ');
        builder.Append(_fullmoveNumber);
        return builder.ToString();
    }

    public string ToPgn(string white = "Bianco", string black = "Nero", string? result = null)
    {
        var token = result ?? ResultToken;
        var builder = new StringBuilder();
        builder.AppendLine("[Event \"Partita\"]");
        builder.AppendLine("[Site \"Scacchi\"]");
        builder.AppendLine($"[Date \"{DateTime.UtcNow:yyyy.MM.dd}\"]");
        builder.AppendLine($"[White \"{EscapePgn(white)}\"]");
        builder.AppendLine($"[Black \"{EscapePgn(black)}\"]");
        builder.AppendLine($"[Result \"{EscapePgn(token)}\"]");

        if (!string.Equals(_initialFen, StartingFen, StringComparison.Ordinal))
        {
            builder.AppendLine("[SetUp \"1\"]");
            builder.AppendLine($"[FEN \"{EscapePgn(_initialFen)}\"]");
        }

        builder.AppendLine();
        for (var i = 0; i < _ply; i++)
        {
            if (i % 2 == 0)
            {
                builder.Append(i / 2 + 1).Append(". ");
            }

            builder.Append(_records[i].San);
            if (i < _ply - 1)
            {
                builder.Append(' ');
            }
        }

        if (token.Length > 0)
        {
            if (_ply > 0)
            {
                builder.Append(' ');
            }

            builder.Append(token);
        }

        return builder.ToString();
    }

    internal List<Move> GenerateLegalMoves()
    {
        var pseudoLegal = GeneratePseudoLegalMoves();
        var legal = new List<Move>(pseudoLegal.Count);
        var mover = _sideToMove;
        foreach (var move in pseudoLegal)
        {
            var undo = MakeMoveInternal(move);
            if (!IsInCheck(mover))
            {
                legal.Add(move);
            }

            UnmakeMoveInternal(move, undo);
        }

        return legal;
    }

    internal UndoInfo MakeMoveInternal(Move move)
    {
        var piece = _board[move.From] ?? throw new InvalidOperationException("Casa di partenza vuota.");
        var mover = piece.Color;
        Piece? captured = null;
        var capturedSquare = -1;

        if (move.Kind == MoveKind.EnPassant)
        {
            var direction = mover == Color.White ? 1 : -1;
            capturedSquare = move.To - 8 * direction;
            captured = _board[capturedSquare];
            _board[capturedSquare] = null;
        }
        else if (_board[move.To] is { } target)
        {
            captured = target;
            capturedSquare = move.To;
        }

        _board[move.From] = null;
        _board[move.To] = move.IsPromotion ? new Piece(move.Promotion, mover) : piece;

        if (move.Kind == MoveKind.Castle)
        {
            if (mover == Color.White)
            {
                if (move.To == 6)
                {
                    _board[5] = _board[7];
                    _board[7] = null;
                }
                else if (move.To == 2)
                {
                    _board[3] = _board[0];
                    _board[0] = null;
                }
            }
            else
            {
                if (move.To == 62)
                {
                    _board[61] = _board[63];
                    _board[63] = null;
                }
                else if (move.To == 58)
                {
                    _board[59] = _board[56];
                    _board[56] = null;
                }
            }
        }

        var undo = new UndoInfo(
            captured,
            capturedSquare,
            _castling,
            _enPassantSquare,
            _halfmoveClock,
            _fullmoveNumber,
            _sideToMove);

        RevokeCastlingForMovedPiece(piece, move.From);
        if (captured is { Type: PieceType.Rook } rook)
        {
            RevokeCastlingForCapturedRook(rook.Color, capturedSquare);
        }

        _enPassantSquare = move.Kind == MoveKind.DoublePawnPush ? (move.From + move.To) / 2 : -1;
        _halfmoveClock = piece.Type == PieceType.Pawn || captured is not null ? 0 : _halfmoveClock + 1;
        if (mover == Color.Black)
        {
            _fullmoveNumber++;
        }

        _sideToMove = mover.Opposite();
        return undo;
    }

    internal void UnmakeMoveInternal(Move move, UndoInfo undo)
    {
        _sideToMove = undo.SideToMove;
        _castling = undo.Castling;
        _enPassantSquare = undo.EnPassant;
        _halfmoveClock = undo.Halfmove;
        _fullmoveNumber = undo.Fullmove;

        var piece = _board[move.To] ?? throw new InvalidOperationException("Casa di arrivo vuota.");
        if (move.IsPromotion)
        {
            piece = new Piece(PieceType.Pawn, piece.Color);
        }

        _board[move.From] = piece;
        _board[move.To] = null;

        if (undo.CapturedSquare >= 0)
        {
            _board[undo.CapturedSquare] = undo.CapturedPiece;
        }

        if (move.Kind == MoveKind.Castle)
        {
            if (piece.Color == Color.White)
            {
                if (move.To == 6)
                {
                    _board[7] = _board[5];
                    _board[5] = null;
                }
                else if (move.To == 2)
                {
                    _board[0] = _board[3];
                    _board[3] = null;
                }
            }
            else
            {
                if (move.To == 62)
                {
                    _board[63] = _board[61];
                    _board[61] = null;
                }
                else if (move.To == 58)
                {
                    _board[56] = _board[59];
                    _board[59] = null;
                }
            }
        }
    }

    internal bool IsSquareAttacked(int square, Color byColor)
    {
        var file = Squares.File(square);
        var rank = Squares.Rank(square);

        var pawnRank = byColor == Color.White ? rank - 1 : rank + 1;
        if (pawnRank is >= 0 and < 8)
        {
            if (file > 0 && IsPieceAt(Squares.Index(file - 1, pawnRank), PieceType.Pawn, byColor))
            {
                return true;
            }

            if (file < 7 && IsPieceAt(Squares.Index(file + 1, pawnRank), PieceType.Pawn, byColor))
            {
                return true;
            }
        }

        foreach (var (df, dr) in KnightOffsets)
        {
            var nf = file + df;
            var nr = rank + dr;
            if (Squares.IsValid(nf, nr) && IsPieceAt(Squares.Index(nf, nr), PieceType.Knight, byColor))
            {
                return true;
            }
        }

        foreach (var (df, dr) in KingOffsets)
        {
            var nf = file + df;
            var nr = rank + dr;
            if (Squares.IsValid(nf, nr) && IsPieceAt(Squares.Index(nf, nr), PieceType.King, byColor))
            {
                return true;
            }
        }

        if (HasSlidingAttacker(file, rank, byColor, BishopDirections, PieceType.Bishop))
        {
            return true;
        }

        return HasSlidingAttacker(file, rank, byColor, RookDirections, PieceType.Rook);
    }

    private List<Move> GeneratePseudoLegalMoves()
    {
        var moves = new List<Move>(48);
        for (var square = 0; square < Squares.Count; square++)
        {
            if (_board[square] is not { } piece || piece.Color != _sideToMove)
            {
                continue;
            }

            switch (piece.Type)
            {
                case PieceType.Pawn:
                    GeneratePawnMoves(moves, square, piece.Color);
                    break;
                case PieceType.Knight:
                    AddStepMoves(moves, square, piece.Color, KnightOffsets);
                    break;
                case PieceType.Bishop:
                    AddSlidingMoves(moves, square, piece.Color, BishopDirections);
                    break;
                case PieceType.Rook:
                    AddSlidingMoves(moves, square, piece.Color, RookDirections);
                    break;
                case PieceType.Queen:
                    AddSlidingMoves(moves, square, piece.Color, BishopDirections);
                    AddSlidingMoves(moves, square, piece.Color, RookDirections);
                    break;
                case PieceType.King:
                    AddStepMoves(moves, square, piece.Color, KingOffsets);
                    break;
            }
        }

        AddCastlingMoves(moves);
        return moves;
    }

    private void GeneratePawnMoves(List<Move> moves, int from, Color color)
    {
        var direction = color == Color.White ? 1 : -1;
        var file = Squares.File(from);
        var rank = Squares.Rank(from);
        var startRank = color == Color.White ? 1 : 6;
        var promotionRank = color == Color.White ? 7 : 0;
        var nextRank = rank + direction;

        if (nextRank is < 0 or > 7)
        {
            return;
        }

        var oneStep = Squares.Index(file, nextRank);
        if (_board[oneStep] is null)
        {
            AddPawnMove(moves, from, oneStep, nextRank == promotionRank, MoveKind.Normal);
            if (rank == startRank)
            {
                var twoStep = Squares.Index(file, rank + 2 * direction);
                if (_board[twoStep] is null)
                {
                    moves.Add(new Move(from, twoStep, PieceType.None, MoveKind.DoublePawnPush));
                }
            }
        }

        for (var df = -1; df <= 1; df += 2)
        {
            var targetFile = file + df;
            if (targetFile is < 0 or > 7)
            {
                continue;
            }

            var to = Squares.Index(targetFile, nextRank);
            if (to == _enPassantSquare)
            {
                var capturedSquare = Squares.Index(targetFile, rank);
                if (_board[capturedSquare] is { } captured
                    && captured.Type == PieceType.Pawn
                    && captured.Color != color)
                {
                    moves.Add(new Move(from, to, PieceType.None, MoveKind.EnPassant));
                }

                continue;
            }

            if (_board[to] is { } target && target.Color != color)
            {
                AddPawnMove(moves, from, to, nextRank == promotionRank, MoveKind.Normal);
            }
        }
    }

    private static void AddPawnMove(List<Move> moves, int from, int to, bool promotion, MoveKind kind)
    {
        if (!promotion)
        {
            moves.Add(new Move(from, to, PieceType.None, kind));
            return;
        }

        moves.Add(new Move(from, to, PieceType.Queen, kind));
        moves.Add(new Move(from, to, PieceType.Rook, kind));
        moves.Add(new Move(from, to, PieceType.Bishop, kind));
        moves.Add(new Move(from, to, PieceType.Knight, kind));
    }

    private void AddStepMoves(
        List<Move> moves,
        int from,
        Color color,
        ReadOnlySpan<(int Df, int Dr)> offsets)
    {
        var file = Squares.File(from);
        var rank = Squares.Rank(from);
        foreach (var (df, dr) in offsets)
        {
            var nf = file + df;
            var nr = rank + dr;
            if (!Squares.IsValid(nf, nr))
            {
                continue;
            }

            var to = Squares.Index(nf, nr);
            if (_board[to] is not { } target || target.Color != color)
            {
                moves.Add(new Move(from, to));
            }
        }
    }

    private void AddSlidingMoves(
        List<Move> moves,
        int from,
        Color color,
        ReadOnlySpan<(int Df, int Dr)> directions)
    {
        var file = Squares.File(from);
        var rank = Squares.Rank(from);
        foreach (var (df, dr) in directions)
        {
            var nf = file + df;
            var nr = rank + dr;
            while (Squares.IsValid(nf, nr))
            {
                var to = Squares.Index(nf, nr);
                if (_board[to] is not { } target)
                {
                    moves.Add(new Move(from, to));
                }
                else
                {
                    if (target.Color != color)
                    {
                        moves.Add(new Move(from, to));
                    }

                    break;
                }

                nf += df;
                nr += dr;
            }
        }
    }

    private void AddCastlingMoves(List<Move> moves)
    {
        var enemy = _sideToMove.Opposite();
        if (_sideToMove == Color.White)
        {
            if ((_castling & CastlingRights.WhiteKingSide) != 0
                && IsPieceAt(4, PieceType.King, Color.White)
                && IsPieceAt(7, PieceType.Rook, Color.White)
                && _board[5] is null
                && _board[6] is null
                && !IsSquareAttacked(4, enemy)
                && !IsSquareAttacked(5, enemy)
                && !IsSquareAttacked(6, enemy))
            {
                moves.Add(new Move(4, 6, PieceType.None, MoveKind.Castle));
            }

            if ((_castling & CastlingRights.WhiteQueenSide) != 0
                && IsPieceAt(4, PieceType.King, Color.White)
                && IsPieceAt(0, PieceType.Rook, Color.White)
                && _board[1] is null
                && _board[2] is null
                && _board[3] is null
                && !IsSquareAttacked(4, enemy)
                && !IsSquareAttacked(3, enemy)
                && !IsSquareAttacked(2, enemy))
            {
                moves.Add(new Move(4, 2, PieceType.None, MoveKind.Castle));
            }
        }
        else
        {
            if ((_castling & CastlingRights.BlackKingSide) != 0
                && IsPieceAt(60, PieceType.King, Color.Black)
                && IsPieceAt(63, PieceType.Rook, Color.Black)
                && _board[61] is null
                && _board[62] is null
                && !IsSquareAttacked(60, enemy)
                && !IsSquareAttacked(61, enemy)
                && !IsSquareAttacked(62, enemy))
            {
                moves.Add(new Move(60, 62, PieceType.None, MoveKind.Castle));
            }

            if ((_castling & CastlingRights.BlackQueenSide) != 0
                && IsPieceAt(60, PieceType.King, Color.Black)
                && IsPieceAt(56, PieceType.Rook, Color.Black)
                && _board[57] is null
                && _board[58] is null
                && _board[59] is null
                && !IsSquareAttacked(60, enemy)
                && !IsSquareAttacked(59, enemy)
                && !IsSquareAttacked(58, enemy))
            {
                moves.Add(new Move(60, 58, PieceType.None, MoveKind.Castle));
            }
        }
    }

    private bool HasSlidingAttacker(
        int file,
        int rank,
        Color byColor,
        ReadOnlySpan<(int Df, int Dr)> directions,
        PieceType slider)
    {
        foreach (var (df, dr) in directions)
        {
            var nf = file + df;
            var nr = rank + dr;
            while (Squares.IsValid(nf, nr))
            {
                var piece = _board[Squares.Index(nf, nr)];
                if (piece is { } found)
                {
                    if (found.Color == byColor
                        && (found.Type == slider || found.Type == PieceType.Queen))
                    {
                        return true;
                    }

                    break;
                }

                nf += df;
                nr += dr;
            }
        }

        return false;
    }

    private bool IsPieceAt(int square, PieceType type, Color color) =>
        _board[square] is { } piece && piece.Type == type && piece.Color == color;

    private void RevokeCastlingForMovedPiece(Piece piece, int from)
    {
        if (piece.Type == PieceType.King)
        {
            _castling &= piece.Color == Color.White
                ? ~CastlingRights.WhiteBoth
                : ~CastlingRights.BlackBoth;
            return;
        }

        if (piece.Type != PieceType.Rook)
        {
            return;
        }

        _castling &= from switch
        {
            0 => ~CastlingRights.WhiteQueenSide,
            7 => ~CastlingRights.WhiteKingSide,
            56 => ~CastlingRights.BlackQueenSide,
            63 => ~CastlingRights.BlackKingSide,
            _ => CastlingRights.All
        };
    }

    private void RevokeCastlingForCapturedRook(Color color, int square)
    {
        if (color == Color.White)
        {
            if (square == 0)
            {
                _castling &= ~CastlingRights.WhiteQueenSide;
            }
            else if (square == 7)
            {
                _castling &= ~CastlingRights.WhiteKingSide;
            }
        }
        else
        {
            if (square == 56)
            {
                _castling &= ~CastlingRights.BlackQueenSide;
            }
            else if (square == 63)
            {
                _castling &= ~CastlingRights.BlackKingSide;
            }
        }
    }

    private string BuildSan(Move move, List<Move> legalMoves)
    {
        var piece = _board[move.From] ?? throw new InvalidOperationException("Mossa senza pezzo.");
        var builder = new StringBuilder(10);

        if (move.Kind == MoveKind.Castle)
        {
            builder.Append(move.To > move.From ? "O-O" : "O-O-O");
        }
        else
        {
            var capture = move.Kind == MoveKind.EnPassant || _board[move.To] is not null;
            if (piece.Type == PieceType.Pawn)
            {
                if (capture)
                {
                    builder.Append((char)('a' + Squares.File(move.From))).Append('x');
                }

                builder.Append(Squares.Name(move.To));
                if (move.IsPromotion)
                {
                    builder.Append('=').Append(PieceLetter(move.Promotion));
                }
            }
            else
            {
                builder.Append(PieceLetter(piece.Type));
                var ambiguous = new List<Move>(2);
                foreach (var candidate in legalMoves)
                {
                    if (candidate.From == move.From || candidate.To != move.To)
                    {
                        continue;
                    }

                    if (_board[candidate.From] is { } other
                        && other.Type == piece.Type
                        && other.Color == piece.Color)
                    {
                        ambiguous.Add(candidate);
                    }
                }

                if (ambiguous.Count > 0)
                {
                    var sameFile = false;
                    var sameRank = false;
                    foreach (var candidate in ambiguous)
                    {
                        if (Squares.File(candidate.From) == Squares.File(move.From))
                        {
                            sameFile = true;
                        }

                        if (Squares.Rank(candidate.From) == Squares.Rank(move.From))
                        {
                            sameRank = true;
                        }
                    }

                    if (!sameFile)
                    {
                        builder.Append((char)('a' + Squares.File(move.From)));
                    }
                    else if (!sameRank)
                    {
                        builder.Append((char)('1' + Squares.Rank(move.From)));
                    }
                    else
                    {
                        builder.Append(Squares.Name(move.From));
                    }
                }

                if (capture)
                {
                    builder.Append('x');
                }

                builder.Append(Squares.Name(move.To));
            }
        }

        var undo = MakeMoveInternal(move);
        var givesCheck = IsInCheck(_sideToMove);
        var givesMate = givesCheck && GenerateLegalMoves().Count == 0;
        UnmakeMoveInternal(move, undo);

        if (givesMate)
        {
            builder.Append('#');
        }
        else if (givesCheck)
        {
            builder.Append('+');
        }

        return builder.ToString();
    }

    private static char PieceLetter(PieceType type) => type switch
    {
        PieceType.Knight => 'N',
        PieceType.Bishop => 'B',
        PieceType.Rook => 'R',
        PieceType.Queen => 'Q',
        PieceType.King => 'K',
        _ => ' '
    };

    private void UpdateStatus()
    {
        var legalMoves = GenerateLegalMoves();
        if (legalMoves.Count == 0)
        {
            if (IsInCheck(_sideToMove))
            {
                Status = GameStatus.Checkmate;
                Winner = _sideToMove.Opposite();
            }
            else
            {
                Status = GameStatus.Stalemate;
                Winner = null;
            }

            return;
        }

        if (_halfmoveClock >= 100)
        {
            Status = GameStatus.DrawFiftyMove;
            Winner = null;
            return;
        }

        var key = ComputePositionKey();
        if (_repetition.TryGetValue(key, out var count) && count >= 3)
        {
            Status = GameStatus.DrawThreefoldRepetition;
            Winner = null;
            return;
        }

        if (IsInsufficientMaterial())
        {
            Status = GameStatus.DrawInsufficientMaterial;
            Winner = null;
            return;
        }

        Status = GameStatus.InProgress;
        Winner = null;
    }

    private bool IsInsufficientMaterial()
    {
        var minorCount = 0;
        var whiteBishops = 0;
        var blackBishops = 0;
        var whiteBishopSquareColor = -1;
        var blackBishopSquareColor = -1;

        for (var square = 0; square < Squares.Count; square++)
        {
            if (_board[square] is not { } piece)
            {
                continue;
            }

            switch (piece.Type)
            {
                case PieceType.King:
                    break;
                case PieceType.Knight:
                    minorCount++;
                    break;
                case PieceType.Bishop:
                    minorCount++;
                    var squareColor = (Squares.File(square) + Squares.Rank(square)) & 1;
                    if (piece.Color == Color.White)
                    {
                        whiteBishops++;
                        whiteBishopSquareColor = squareColor;
                    }
                    else
                    {
                        blackBishops++;
                        blackBishopSquareColor = squareColor;
                    }

                    break;
                default:
                    return false;
            }
        }

        if (minorCount <= 1)
        {
            return true;
        }

        return minorCount == 2
            && whiteBishops == 1
            && blackBishops == 1
            && whiteBishopSquareColor == blackBishopSquareColor;
    }

    private string ComputePositionKey()
    {
        var fen = ToFen();
        var lastSpace = fen.LastIndexOf(' ');
        var secondLastSpace = fen.LastIndexOf(' ', lastSpace - 1);
        return fen[..secondLastSpace];
    }

    private static string PositionKeyFromFen(string fen)
    {
        var parts = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 4
            ? $"{parts[0]} {parts[1]} {parts[2]} {parts[3]}"
            : fen;
    }

    private void RebuildRepetition()
    {
        _repetition.Clear();
        var initialKey = PositionKeyFromFen(_initialFen);
        _repetition[initialKey] = 1;
        for (var i = 0; i < _ply; i++)
        {
            var key = _records[i].PositionKeyAfter;
            _repetition[key] = _repetition.GetValueOrDefault(key) + 1;
        }
    }

    private long PerftInternal(int depth)
    {
        if (depth == 0)
        {
            return 1;
        }

        var moves = GenerateLegalMoves();
        if (depth == 1)
        {
            return moves.Count;
        }

        long nodes = 0;
        foreach (var move in moves)
        {
            var undo = MakeMoveInternal(move);
            nodes += PerftInternal(depth - 1);
            UnmakeMoveInternal(move, undo);
        }

        return nodes;
    }

    private void LoadFromFen(string fen)
    {
        if (string.IsNullOrWhiteSpace(fen))
        {
            throw new FormatException("FEN vuoto.");
        }

        var parts = fen.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            throw new FormatException("FEN incompleto.");
        }

        Array.Clear(_board, 0, _board.Length);
        var ranks = parts[0].Split('/');
        if (ranks.Length != 8)
        {
            throw new FormatException("Il FEN deve contenere 8 traverse.");
        }

        var whiteKings = 0;
        var blackKings = 0;
        for (var row = 0; row < 8; row++)
        {
            var rank = 7 - row;
            var file = 0;
            foreach (var symbol in ranks[row])
            {
                if (symbol is >= '1' and <= '8')
                {
                    file += symbol - '0';
                    if (file > 8)
                    {
                        throw new FormatException("Traversa FEN non valida.");
                    }

                    continue;
                }

                var piece = ParsePiece(symbol)
                    ?? throw new FormatException($"Pezzo FEN non valido: {symbol}.");
                if (file > 7)
                {
                    throw new FormatException("Traversa FEN non valida.");
                }

                if (piece.Type == PieceType.King)
                {
                    if (piece.Color == Color.White)
                    {
                        whiteKings++;
                    }
                    else
                    {
                        blackKings++;
                    }
                }

                _board[Squares.Index(file, rank)] = piece;
                file++;
            }

            if (file != 8)
            {
                throw new FormatException("Traversa FEN non valida.");
            }
        }

        if (whiteKings != 1 || blackKings != 1)
        {
            throw new FormatException("La posizione deve avere un re per colore.");
        }

        _sideToMove = parts[1] switch
        {
            "w" => Color.White,
            "b" => Color.Black,
            _ => throw new FormatException("Tratto FEN non valido.")
        };

        _castling = ParseCastling(parts[2]);

        if (parts[3] == "-")
        {
            _enPassantSquare = -1;
        }
        else if (Squares.TryParse(parts[3], out var enPassant)
                 && Squares.Rank(enPassant) is 2 or 5)
        {
            _enPassantSquare = enPassant;
        }
        else
        {
            throw new FormatException("En passant FEN non valido.");
        }

        _halfmoveClock = 0;
        if (parts.Length > 4 && (!int.TryParse(parts[4], out _halfmoveClock) || _halfmoveClock < 0))
        {
            throw new FormatException("Contatore delle mosse FEN non valido.");
        }

        _fullmoveNumber = 1;
        if (parts.Length > 5 && (!int.TryParse(parts[5], out _fullmoveNumber) || _fullmoveNumber < 1))
        {
            throw new FormatException("Numero di mossa FEN non valido.");
        }
    }

    private static Piece? ParsePiece(char symbol)
    {
        var color = char.IsUpper(symbol) ? Color.White : Color.Black;
        return char.ToLowerInvariant(symbol) switch
        {
            'p' => new Piece(PieceType.Pawn, color),
            'n' => new Piece(PieceType.Knight, color),
            'b' => new Piece(PieceType.Bishop, color),
            'r' => new Piece(PieceType.Rook, color),
            'q' => new Piece(PieceType.Queen, color),
            'k' => new Piece(PieceType.King, color),
            _ => null
        };
    }

    private static CastlingRights ParseCastling(string text)
    {
        if (text == "-")
        {
            return CastlingRights.None;
        }

        var rights = CastlingRights.None;
        foreach (var symbol in text)
        {
            rights |= symbol switch
            {
                'K' => CastlingRights.WhiteKingSide,
                'Q' => CastlingRights.WhiteQueenSide,
                'k' => CastlingRights.BlackKingSide,
                'q' => CastlingRights.BlackQueenSide,
                _ => throw new FormatException("Diritti di arrocco FEN non validi.")
            };
        }

        return rights;
    }

    private static string EscapePgn(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");

    internal readonly record struct UndoInfo(
        Piece? CapturedPiece,
        int CapturedSquare,
        CastlingRights Castling,
        int EnPassant,
        int Halfmove,
        int Fullmove,
        Color SideToMove);
}
