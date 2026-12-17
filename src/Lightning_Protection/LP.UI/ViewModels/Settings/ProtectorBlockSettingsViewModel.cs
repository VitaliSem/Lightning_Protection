using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using LP.Core.Constants;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Interfaces;
using LP.Core.Models.Base;
using LP.Core.Models.Settings;
using LP.Core.Services;
using LP.UI.Infrastructure;
using LP.UI.Resources;
using LP.UI.Services;

namespace LP.UI.ViewModels.Settings;

/// <summary>The lightning protector block of the Building tab: its name and its built-in or external look.</summary>
public class ProtectorBlockSettingsViewModel : ObservableObject
{
    private enum Notice
    {
        None,
        NoBlocks,
        LoadFailed,
        Conflict
    }

    private readonly IDrawingSettingsRepository _drawingSettings;
    private readonly IDialogService _dialogService;
    private readonly Action _changed;

    private string _name = LightningProtectorBlockConstants.DefaultName;
    private string _nameError = "";
    private BlockSource? _source;
    private string _drawingPath = "";
    private bool _hasBrowsed;
    private BlockDefinitionItemViewModel? _selectedDefinition;
    private Notice _notice = Notice.None;
    private string _noticeDetail = "";
    private string _conflictBlock = "";

    public ProtectorBlockSettingsViewModel(IDrawingSettingsRepository drawingSettings, IDialogService dialogService, Action changed)
    {
        _drawingSettings = drawingSettings ?? throw new ArgumentNullException(nameof(drawingSettings));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _changed = changed ?? throw new ArgumentNullException(nameof(changed));

        BrowseCommand = new RelayCommand(Browse);
        AssignCommand = new RelayCommand(Assign, () => SelectedDefinition is not null);
        ResetToBuiltInCommand = new RelayCommand(ResetToBuiltIn, () => !IsBuiltIn);
    }

    public string Name
    {
        get => _name;
        set
        {
            if (!SetProperty(ref _name, value ?? ""))
                return;

            ValidateName();
            _changed();
        }
    }

    public string NameError
    {
        get => _nameError;
        private set
        {
            if (SetProperty(ref _nameError, value))
                OnPropertyChanged(nameof(HasNameError));
        }
    }

    public bool HasNameError => NameError.Length > 0;

    public string DefaultText =>
        string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockDefault, LightningProtectorBlockConstants.DefaultName);

    // The look of the draft: built in, or the block of another drawing.
    public bool IsBuiltIn => _source is null;

    public bool IsExternal => _source is not null;

    public string SourceDrawingPath => _source?.DrawingPath ?? "";

    public string SourceBlockName => _source?.BlockName ?? "";

    // The drawing chosen with Browse and its block definitions.
    public string DrawingPath => _drawingPath;

    public ObservableCollection<BlockDefinitionItemViewModel> Definitions { get; } = [];

    public bool IsDrawingHintVisible => !_hasBrowsed;

    public bool HasDefinitions => Definitions.Count > 0;

    public string DefinitionsText =>
        string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockDefinitions, Definitions.Count);

    public BlockDefinitionItemViewModel? SelectedDefinition
    {
        get => _selectedDefinition;
        set
        {
            if (SetProperty(ref _selectedDefinition, value))
                OnPropertyChanged(nameof(AssignHint));
        }
    }

    public string AssignHint => SelectedDefinition is null ? Strings.Settings_ProtectorBlockSelectHint : Strings.Settings_ProtectorBlockApplyHint;

    public string NoticeText => _notice switch
    {
        Notice.NoBlocks => string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockNoBlocks,
            System.IO.Path.GetFileName(_drawingPath), CurrentBlockName),
        Notice.LoadFailed => string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockLoadFailed, _noticeDetail),
        Notice.Conflict => string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockConflict, _conflictBlock, _noticeDetail),
        _ => "",
    };

    public bool HasNotice => _notice != Notice.None;

    public ICommand BrowseCommand { get; }

    public ICommand AssignCommand { get; }

    public ICommand ResetToBuiltInCommand { get; }

    // The block the drawing shows now: the chosen block of another drawing, or the built-in one.
    private string CurrentBlockName => _source?.BlockName ?? LightningProtectorBlockConstants.DefaultName;

    // Shows saved or default settings without marking a change; the definitions of a browsed drawing stay listed.
    public void Show(ApplicationSettings settings)
    {
        _name = settings.ProtectorBlockName ?? "";
        OnPropertyChanged(nameof(Name));
        ValidateName();
        SetSource(settings.BlockSource?.Clone());
    }

    // Empties the chosen drawing and its definitions, as before any Browse.
    public void ClearDrawing()
    {
        ShowDrawing("", null);
        SetNotice(Notice.None);
    }

    public void WriteTo(ApplicationSettings draft)
    {
        draft.ProtectorBlockName = Name;
        draft.BlockSource = _source?.Clone();
    }

    /// <summary>Changes the drawing's protector block from the saved settings to the draft; returns the change made, or null.</summary>
    public OperationResult<ProtectorBlockChange?> ChangeDrawingBlock(ApplicationSettings saved)
    {
        var change = new ProtectorBlockChange
        {
            OldName = saved.ProtectorBlockName,
            NewName = Name,
            OldSource = saved.BlockSource,
            NewSource = _source,
        };

        if (change.IsEmpty)
            return OperationResult<ProtectorBlockChange?>.Ok(null);

        OperationResult<bool> changed = _drawingSettings.ChangeProtectorBlock(change);

        return changed.IsSuccess
            ? OperationResult<ProtectorBlockChange?>.Ok(change)
            : OperationResult<ProtectorBlockChange?>.Fail(
                string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockChangeFailed, changed.Message ?? ""));
    }

    // Undoes the change of a failed apply; returns the failure message, extended when the block stays changed.
    public string ChangeDrawingBlockBack(ProtectorBlockChange? change, string message)
    {
        if (change is null)
            return message;

        OperationResult<bool> back = _drawingSettings.ChangeProtectorBlock(change.Reverse());

        return back.IsSuccess
            ? message
            : string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockChangeBackFailed, message, back.Message ?? "");
    }

    // The texts are read again in the new language.
    public void OnLanguageChanged()
    {
        ValidateName();
        OnPropertyChanged(string.Empty);
    }

    private void Browse()
    {
        var chosen = _dialogService.AskDrawingOpenPath(_drawingPath.Length > 0 ? _drawingPath : SourceDrawingPath);

        if (chosen is null)
            return;

        OperationResult<IReadOnlyList<BlockDefinitionInfo>> loaded = _drawingSettings.GetBlockDefinitions(chosen);

        ShowDrawing(chosen, loaded.IsSuccess ? loaded.Result : null);

        if (!loaded.IsSuccess || loaded.Result is null)
            SetNotice(Notice.LoadFailed, loaded.Message ?? "");
        else
            SetNotice(Definitions.Count == 0 ? Notice.NoBlocks : Notice.None);
    }

    private void ShowDrawing(string path, IReadOnlyList<BlockDefinitionInfo>? definitions)
    {
        _drawingPath = path;
        _hasBrowsed = path.Length > 0;
        Definitions.Clear();
        SelectedDefinition = null;

        foreach (var definition in definitions ?? [])
            Definitions.Add(new BlockDefinitionItemViewModel(definition));

        MarkAssigned();

        OnPropertyChanged(nameof(DrawingPath));
        OnPropertyChanged(nameof(IsDrawingHintVisible));
        OnPropertyChanged(nameof(HasDefinitions));
        OnPropertyChanged(nameof(DefinitionsText));
    }

    // The selected definition becomes the look of the draft, unless it repeats an attribute of the application.
    private void Assign()
    {
        if (SelectedDefinition is not { } selected)
            return;

        var conflicts = LightningProtectorBlockService.FindConflictingTags(selected.Definition.AttributeTags);

        if (conflicts.Count > 0)
        {
            _conflictBlock = selected.Name;
            SetNotice(Notice.Conflict, string.Join(", ", conflicts));
            return;
        }

        SetNotice(Notice.None);
        SetSource(new BlockSource { DrawingPath = _drawingPath, BlockName = selected.Name, Handle = selected.Handle });
        _changed();
    }

    private void ResetToBuiltIn()
    {
        SetSource(null);
        _changed();
    }

    private void SetSource(BlockSource? source)
    {
        _source = source;
        MarkAssigned();

        OnPropertyChanged(nameof(IsBuiltIn));
        OnPropertyChanged(nameof(IsExternal));
        OnPropertyChanged(nameof(SourceDrawingPath));
        OnPropertyChanged(nameof(SourceBlockName));
        OnPropertyChanged(nameof(NoticeText));
    }

    private void MarkAssigned()
    {
        foreach (var item in Definitions)
            item.IsAssigned = _source is not null
                && string.Equals(_source.DrawingPath, _drawingPath, StringComparison.OrdinalIgnoreCase)
                && string.Equals(_source.Handle, item.Handle, StringComparison.OrdinalIgnoreCase);
    }

    private void SetNotice(Notice notice, string detail = "")
    {
        _notice = notice;
        _noticeDetail = detail;
        OnPropertyChanged(nameof(NoticeText));
        OnPropertyChanged(nameof(HasNotice));
    }

    private void ValidateName()
    {
        NameError = BlockNameHelper.Check(Name) switch
        {
            BlockNameError.Empty => Strings.Settings_ProtectorBlockNameEmpty,
            BlockNameError.EdgeSpaces => Strings.Settings_ProtectorBlockNameSpaces,
            BlockNameError.TooLong => string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockNameTooLong,
                LayerConstants.MaxNameLength),
            BlockNameError.InvalidCharacters => string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockNameInvalid,
                LayerConstants.InvalidNameCharacters),
            BlockNameError.Anonymous => string.Format(CultureInfo.InvariantCulture, Strings.Settings_ProtectorBlockNameAnonymous,
                LightningProtectorBlockConstants.AnonymousPrefix),
            _ => "",
        };
    }
}
