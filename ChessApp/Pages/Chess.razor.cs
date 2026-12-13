using ChessEngine;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ChessApp.Pages;

public sealed partial class Chess : IDisposable
{
    private enum GameMode
    {
        TwoPlayers,
        Computer
    }

    private enum ColorChoice
    {
        White,
        Black,
        Random
    }

    private enum DifficultyLevel
    {
        Easy,
        Medium,
        Hard
    }

    private enum AppDialog
    {
        None,
        Promotion,
        Resign,
        Draw,
        NewGame
    }

    private sealed record StatusView(string CssClass, string Label, string Title, string Detail);

    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    private readonly ChessAi _ai = new();
    private ChessGame _game = new();
    private List<Move> _legalMoves = new();
    private List<Move> _selectedMoves = new();
    private int? _selectedSquare;

    private GameMode _mode = GameMode.Computer;
    private GameMode _selectedMode = GameMode.Computer;
    private Color _humanColor = Color.White;
    private ColorChoice _selectedColor = ColorChoice.White;
    private DifficultyLevel _difficulty = DifficultyLevel.Medium;
    private DifficultyLevel _selectedDifficulty = DifficultyLevel.Medium;
    private Color _orientation = Color.White;

    private bool _isThinking;
    private bool _soundEnabled = true;
    private bool _isDark = true;
    private bool _disposed;
    private int _gameVersion;
    private CancellationTokenSource? _aiCts;

    private int? _viewPly;
    private ChessGame? _reviewGame;

    private bool _manualGameOver;
    private string? _manualResultText;
    private Color? _manualWinner;

    private AppDialog _dialog;
    private List<Move> _pendingPromotions = new();
    private Color _promotionColor = Color.White;
    private string? _toast;

    protected override void OnInitialized()
    {
        _legalMoves = _game.GetLegalMoves();
    }

    private Color TopColor => _orientation == Color.White ? Color.Black : Color.White;

    private Color BottomColor => TopColor.Opposite();

    private IReadOnlyList<Piece?> DisplayBoard =>
        _viewPly is not null && _reviewGame is not null ? _reviewGame.Board : _game.Board;

    private Color DisplaySideToMove =>
        _viewPly is not null && _reviewGame is not null ? _reviewGame.SideToMove : _game.SideToMove;

    private int DisplayPly => _viewPly ?? _game.Ply;

    private Move? DisplayLastMove => _viewPly switch
    {
        0 => null,
        null => _game.LastMove,
        _ => _game.History[_viewPly.Value - 1].Move
    };

    private int? DisplayCheckSquare
    {
        get
        {
            var game = _viewPly is not null && _reviewGame is not null ? _reviewGame : _game;
            return game.IsInCheck(game.SideToMove) ? game.FindKing(game.SideToMove) : null;
        }
    }

    private bool EffectiveGameOver => _manualGameOver || _game.IsGameOver;

    private bool IsHumanTurn => !EffectiveGameOver
        && (_mode == GameMode.TwoPlayers || _game.SideToMove == _humanColor);

    private bool DisplayInteractive => _viewPly is null
        && IsHumanTurn
        && !_isThinking
        && _dialog == AppDialog.None;

    private bool IsReviewing => _viewPly is not null;

    private bool HumanHasMoves
    {
        get
        {
            for (var i = 0; i < _game.Ply; i++)
            {
                if (_game.History[i].MovedPiece.Color == _humanColor)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private bool CanUndoNow => _game.CanUndo
        && !_manualGameOver
        && !_isThinking
        && (_mode == GameMode.TwoPlayers || HumanHasMoves);

    private bool CanRedoNow => _game.CanRedo
        && !_manualGameOver
        && !_isThinking;

    private bool CanResign => !EffectiveGameOver && !_isThinking && !IsReviewing;

    private bool CanDrawOffer => !EffectiveGameOver && !_isThinking && IsHumanTurn && !IsReviewing;

    private StatusView Status
    {
        get
        {
            if (IsReviewing)
            {
                return new("is-review", "Revisione", $"Mossa {_viewPly} di {_game.Ply}",
                    "Naviga la cronologia o premi Live per continuare.");
            }

            if (_manualGameOver)
            {
                var title = _manualWinner is { } winner
                    ? $"Vince il {ColorName(winner)}"
                    : "Patta concordata";
                return new("is-over", "Conclusa", title, _manualResultText ?? "Partita conclusa.");
            }

            if (_game.Status == GameStatus.InProgress)
            {
                var check = _game.IsInCheck(_game.SideToMove);
                var css = _isThinking ? "is-thinking" : check ? "is-check" : "is-playing";
                var title = _isThinking ? "Computer sta pensando" : $"{ColorName(_game.SideToMove)} muove";
                var detail = check ? "Il re è sotto scacco." : string.Empty;
                return new(css, check ? "Scacco" : "In corso", title, detail);
            }

            return _game.Status switch
            {
                GameStatus.Checkmate => new("is-over", "Conclusa", "Scacco matto",
                    $"Vince il {ColorName(_game.Winner!.Value)}."),
                GameStatus.Stalemate => new("is-over", "Conclusa", "Stallo",
                    "Nessuna mossa legale: è patta."),
                GameStatus.DrawFiftyMove => new("is-over", "Conclusa", "Patta per 50 mosse",
                    "Regola delle 50 mosse."),
                GameStatus.DrawThreefoldRepetition => new("is-over", "Conclusa", "Patta per ripetizione",
                    "Triplice ripetizione della posizione."),
                GameStatus.DrawInsufficientMaterial => new("is-over", "Conclusa", "Patta per materiale",
                    "Materiale insufficiente per il matto."),
                _ => new("is-playing", "In corso", "Partita", string.Empty)
            };
        }
    }

    private string NewGameSummary => _mode == GameMode.TwoPlayers
        ? "Due giocatori"
        : $"Computer · {DifficultyLabel(_difficulty)} · Tu: {ColorName(_humanColor)}";

    private void OpenNewGame()
    {
        _selectedMode = _mode;
        if (_mode == GameMode.Computer)
        {
            _selectedColor = _humanColor == Color.White ? ColorChoice.White : ColorChoice.Black;
        }
        _selectedDifficulty = _difficulty;
        _dialog = AppDialog.NewGame;
    }

    private void StartNewGame()
    {
        CancelAi();
        _mode = _selectedMode;
        _humanColor = _selectedMode == GameMode.Computer
            ? _selectedColor switch
            {
                ColorChoice.White => Color.White,
                ColorChoice.Black => Color.Black,
                _ => Random.Shared.Next(2) == 0 ? Color.White : Color.Black
            }
            : Color.White;
        _orientation = _mode == GameMode.Computer ? _humanColor : Color.White;
        _difficulty = _selectedDifficulty;
        _game = new ChessGame();
        ResetForNewPosition();
        StateHasChanged();
        _ = MaybeStartAiAsync();
    }

    private void ResetForNewPosition()
    {
        _gameVersion++;
        _selectedSquare = null;
        _selectedMoves.Clear();
        _legalMoves = _game.GetLegalMoves();
        _viewPly = null;
        _reviewGame = null;
        _manualGameOver = false;
        _manualResultText = null;
        _manualWinner = null;
        _dialog = AppDialog.None;
        _pendingPromotions.Clear();
    }

    private void ResetHistoryUi()
    {
        _gameVersion++;
        _selectedSquare = null;
        _selectedMoves.Clear();
        _legalMoves = _game.GetLegalMoves();
        _viewPly = null;
        _reviewGame = null;
        _dialog = AppDialog.None;
        _pendingPromotions.Clear();
    }

    private void OnSquareClicked(int square)
    {
        if (!DisplayInteractive)
        {
            return;
        }

        if (_selectedSquare == square)
        {
            ClearSelection();
            return;
        }

        if (_selectedSquare is not null)
        {
            var matches = _selectedMoves.Where(move => move.To == square).ToList();
            if (matches.Count > 0)
            {
                if (matches.Count > 1)
                {
                    OpenPromotion(matches);
                }
                else
                {
                    PlayHumanMove(matches[0]);
                }

                return;
            }
        }

        var piece = _game[square];
        if (piece is { } current
            && current.Color == _game.SideToMove
            && (_mode == GameMode.TwoPlayers || current.Color == _humanColor))
        {
            _selectedSquare = square;
            _selectedMoves = _legalMoves.Where(move => move.From == square).ToList();
            return;
        }

        ClearSelection();
    }

    private void OnMoveDropped((int From, int To) drop)
    {
        if (!DisplayInteractive)
        {
            return;
        }

        var matches = _legalMoves
            .Where(move => move.From == drop.From && move.To == drop.To)
            .ToList();

        if (matches.Count > 1)
        {
            OpenPromotion(matches);
        }
        else if (matches.Count == 1)
        {
            PlayHumanMove(matches[0]);
        }
        else
        {
            ClearSelection();
        }
    }

    private void PlayHumanMove(Move move)
    {
        var result = _game.TryMakeMove(move);
        if (!result.Success)
        {
            ClearSelection();
            _ = ShowToastAsync(result.Error ?? "Mossa non valida.");
            return;
        }

        CompleteMove(result);
    }

    private void CompleteMove(MoveResult result)
    {
        _gameVersion++;
        _selectedSquare = null;
        _selectedMoves.Clear();
        _legalMoves = _game.GetLegalMoves();
        _viewPly = null;
        _reviewGame = null;
        _dialog = AppDialog.None;

        if (_game.Ply > 0)
        {
            _ = PlaySoundAsync(GetMoveSound(_game.History[_game.Ply - 1]));
        }

        if (!EffectiveGameOver && _mode == GameMode.Computer && _game.SideToMove != _humanColor)
        {
            _ = MaybeStartAiAsync();
        }
    }

    private string GetMoveSound(MoveRecord record)
    {
        if (_game.IsGameOver || record.IsCheckmate)
        {
            return "end";
        }

        if (record.GivesCheck)
        {
            return "check";
        }

        if (record.Move.Kind == MoveKind.Castle)
        {
            return "castle";
        }

        return record.CapturedPiece is not null ? "capture" : "move";
    }

    private void ClearSelection()
    {
        _selectedSquare = null;
        _selectedMoves.Clear();
    }

    private void OpenPromotion(List<Move> moves)
    {
        _pendingPromotions = moves;
        _promotionColor = _game[moves[0].From]?.Color ?? _game.SideToMove;
        _dialog = AppDialog.Promotion;
        ClearSelection();
    }

    private void ChoosePromotion(PieceType type)
    {
        var move = _pendingPromotions.FirstOrDefault(candidate => candidate.Promotion == type);
        if (move.Promotion != type)
        {
            return;
        }

        _dialog = AppDialog.None;
        _pendingPromotions.Clear();
        PlayHumanMove(move);
    }

    private async Task MaybeStartAiAsync()
    {
        if (_disposed
            || _isThinking
            || _viewPly is not null
            || _mode != GameMode.Computer
            || EffectiveGameOver
            || _game.SideToMove == _humanColor
            || _game.Status != GameStatus.InProgress)
        {
            return;
        }

        _isThinking = true;
        ClearSelection();
        await InvokeAsync(StateHasChanged);

        var cts = new CancellationTokenSource();
        _aiCts = cts;
        var version = ++_gameVersion;
        var snapshot = _game.Clone();
        var difficulty = MapDifficulty(_difficulty);

        try
        {
            await Task.Delay(30, cts.Token);
            if (_disposed || cts.IsCancellationRequested || version != _gameVersion)
            {
                return;
            }

            var move = await Task.Run(
                () => _ai.FindBestMove(snapshot, difficulty, cts.Token),
                cts.Token);

            if (_disposed || cts.IsCancellationRequested || version != _gameVersion)
            {
                return;
            }

            if (move is not { } chosen)
            {
                return;
            }

            var result = _game.TryMakeMove(chosen);
            if (!result.Success)
            {
                await ShowToastAsync(result.Error ?? "Mossa del computer non valida.");
                return;
            }

            CompleteMove(result);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            await ShowToastAsync($"Errore del motore: {ex.Message}");
        }
        finally
        {
            if (ReferenceEquals(_aiCts, cts))
            {
                _aiCts = null;
                _isThinking = false;
            }

            cts.Dispose();
            if (!_disposed)
            {
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    private void CancelAi()
    {
        _aiCts?.Cancel();
        _aiCts = null;
        _isThinking = false;
        _gameVersion++;
    }

    private void UndoMove()
    {
        if (!CanUndoNow)
        {
            return;
        }

        CancelAi();
        _game.Undo();
        if (_mode == GameMode.Computer)
        {
            while (_game.CanUndo && _game.SideToMove != _humanColor)
            {
                _game.Undo();
            }
        }

        ResetHistoryUi();
        _ = MaybeStartAiAsync();
    }

    private void RedoMove()
    {
        if (!CanRedoNow)
        {
            return;
        }

        CancelAi();
        _game.Redo();
        if (_mode == GameMode.Computer)
        {
            while (_game.CanRedo && _game.SideToMove != _humanColor)
            {
                _game.Redo();
            }
        }

        ResetHistoryUi();
        _ = MaybeStartAiAsync();
    }

    private void ReviewPly(int ply)
    {
        if (_isThinking || ply < 0 || ply > _game.Ply)
        {
            return;
        }

        if (ply == _game.Ply)
        {
            ExitReview();
            return;
        }

        var fen = ply == 0 ? _game.InitialFen : _game.History[ply - 1].FenAfter;
        if (!ChessGame.TryFromFen(fen, out var review, out _) || review is null)
        {
            return;
        }

        _viewPly = ply;
        _reviewGame = review;
        ClearSelection();
    }

    private void ExitReview()
    {
        _viewPly = null;
        _reviewGame = null;
        if (!_isThinking && !EffectiveGameOver && _mode == GameMode.Computer && _game.SideToMove != _humanColor)
        {
            _ = MaybeStartAiAsync();
        }
    }

    private void ToggleOrientation()
    {
        _orientation = _orientation.Opposite();
    }

    private bool IsActiveColor(Color color) =>
        _viewPly is null && !EffectiveGameOver && _game.SideToMove == color;

    private bool IsThinkingFor(Color color) =>
        _isThinking && _mode == GameMode.Computer && color != _humanColor;

    private bool IsInCheckDisplay(Color color) =>
        _viewPly is not null && _reviewGame is not null
            ? _reviewGame.IsInCheck(color)
            : _game.IsInCheck(color);

    private string PlayerName(Color color)
    {
        if (_mode == GameMode.TwoPlayers)
        {
            return ColorName(color);
        }

        return color == _humanColor ? "Tu" : "Computer";
    }

    private IReadOnlyList<Piece> CapturedPieces(Color color)
    {
        var captured = new List<Piece>();
        for (var i = 0; i < DisplayPly; i++)
        {
            var record = _game.History[i];
            if (record.MovedPiece.Color == color && record.CapturedPiece is { } piece)
            {
                captured.Add(piece);
            }
        }

        captured.Sort((first, second) =>
            ChessSymbols.MaterialValue(second.Type).CompareTo(ChessSymbols.MaterialValue(first.Type)));
        return captured;
    }

    private int MaterialAdvantage(Color color)
    {
        var difference = 0;
        foreach (var piece in DisplayBoard)
        {
            if (piece is not { } value)
            {
                continue;
            }

            var amount = ChessSymbols.MaterialValue(value.Type);
            difference += value.Color == color ? amount : -amount;
        }

        return Math.Max(0, difference);
    }

    private void AskResign()
    {
        if (!CanResign)
        {
            return;
        }

        _dialog = AppDialog.Resign;
    }

    private void ConfirmResign()
    {
        if (EffectiveGameOver)
        {
            _dialog = AppDialog.None;
            return;
        }

        var resigning = _mode == GameMode.Computer ? _humanColor : _game.SideToMove;
        var winner = resigning.Opposite();
        var text = _mode == GameMode.Computer
            ? "Hai abbandonato. Vittoria del computer."
            : $"{ColorName(resigning)} abbandona. Vittoria del {ColorName(winner).ToLowerInvariant()}.";
        SetManualResult(text, winner);
        _dialog = AppDialog.None;
        _ = PlaySoundAsync("end");
    }

    private void OfferDraw()
    {
        if (!CanDrawOffer)
        {
            return;
        }

        if (_mode == GameMode.TwoPlayers)
        {
            _dialog = AppDialog.Draw;
            return;
        }

        var whiteEvaluation = ChessAi.EvaluateForWhite(_game);
        var computerEvaluation = _humanColor == Color.White ? -whiteEvaluation : whiteEvaluation;
        if (computerEvaluation <= 80)
        {
            SetManualResult("Patta concordata. Il computer accetta.", null);
            _ = PlaySoundAsync("end");
        }
        else
        {
            _ = ShowToastAsync("Il computer rifiuta la patta.");
        }
    }

    private void ConfirmDraw()
    {
        if (EffectiveGameOver)
        {
            _dialog = AppDialog.None;
            return;
        }

        SetManualResult("Patta concordata.", null);
        _ = PlaySoundAsync("end");
    }

    private void SetManualResult(string text, Color? winner)
    {
        _manualGameOver = true;
        _manualResultText = text;
        _manualWinner = winner;
        _viewPly = null;
        _reviewGame = null;
        _dialog = AppDialog.None;
        ClearSelection();
        _gameVersion++;
    }

    private void CloseDialogs()
    {
        _dialog = AppDialog.None;
        _pendingPromotions.Clear();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            var theme = await Js.InvokeAsync<string>("chessApp.getTheme");
            if ((theme == "dark") != _isDark)
            {
                _isDark = theme == "dark";
                StateHasChanged();
            }
        }
        catch
        {
        }
    }

    private async Task ToggleThemeAsync()
    {
        _isDark = !_isDark;
        try
        {
            await Js.InvokeVoidAsync("chessApp.setTheme", _isDark ? "dark" : "light");
        }
        catch
        {
        }
    }

    private async Task ToggleSoundAsync()
    {
        _soundEnabled = !_soundEnabled;
        if (_soundEnabled)
        {
            await PlaySoundAsync("move");
        }
    }

    private async Task PlaySoundAsync(string kind)
    {
        if (!_soundEnabled || _disposed)
        {
            return;
        }

        try
        {
            await Js.InvokeVoidAsync("chessApp.playSound", kind);
        }
        catch
        {
        }
    }

    private async Task ShowToastAsync(string message)
    {
        if (_disposed)
        {
            return;
        }

        _toast = message;
        await InvokeAsync(StateHasChanged);
        await Task.Delay(2600);
        if (!_disposed && _toast == message)
        {
            _toast = null;
            await InvokeAsync(StateHasChanged);
        }
    }

    private static AiDifficulty MapDifficulty(DifficultyLevel difficulty) => difficulty switch
    {
        DifficultyLevel.Easy => AiDifficulty.Easy,
        DifficultyLevel.Medium => AiDifficulty.Medium,
        _ => AiDifficulty.Hard
    };

    private static string ColorName(Color color) => color == Color.White ? "Bianco" : "Nero";

    private static string DifficultyLabel(DifficultyLevel difficulty) => difficulty switch
    {
        DifficultyLevel.Easy => "Facile",
        DifficultyLevel.Medium => "Media",
        _ => "Difficile"
    };

    public void Dispose()
    {
        _disposed = true;
        _aiCts?.Cancel();
    }
}
