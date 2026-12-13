// Copyright (c) Files Community
// Licensed under the MIT License.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace DevWinUI;

/// <summary>
/// Represents an item for Status Center operation tasks.
/// <br/>
/// Handles all operation's functionality and UI.
/// </summary>
public sealed partial class StatusCenterItem : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	private readonly StatusCenterViewModel _viewModel;

	private StatusCenterItemProgressModel? _lastProgressValue;

	private int _ProgressPercentage;
	public int ProgressPercentage
	{
		get => _ProgressPercentage;
		set
		{
			ProgressPercentageText = $"{value}%";
			SetProperty(ref _ProgressPercentage, value);
		}
	}

	private string? _Header;
	public string? Header
	{
		get => _Header;
		set => SetProperty(ref _Header, value);
	}

    // Currently, shown on the tooltip
    private string? _SubHeader;
	public string? SubHeader
	{
		get => _SubHeader;
		set => SetProperty(ref _SubHeader, value);
	}

	private string? _Message;
	public string? Message
	{
		get => _Message;
		set => SetProperty(ref _Message, value);
	}

	private string? _SpeedText;
	public string? SpeedText
	{
		get => _SpeedText;
		set => SetProperty(ref _SpeedText, value);
	}

	private string? _ProgressPercentageText;
	public string? ProgressPercentageText
	{
		get => _ProgressPercentageText;
		set => SetProperty(ref _ProgressPercentageText, value);
	}

	// Gets or sets the value that represents the current processing item name.
	private string? _CurrentProcessingItemName;
	public string? CurrentProcessingItemName
	{
		get => _CurrentProcessingItemName;
		set => SetProperty(ref _CurrentProcessingItemName, value);
	}

	// This property is basically handled by an UI element - ToggleButton
	private bool _IsExpanded;
	public bool IsExpanded
	{
		get => _IsExpanded;
		set
		{
			AnimatedIconState = value ? "NormalOn" : "NormalOff";

			SetProperty(ref _IsExpanded, value);
		}
	}

	// This property is used for AnimatedIcon state
	private string? _AnimatedIconState;
	public string? AnimatedIconState
	{
		get => _AnimatedIconState;
		set => SetProperty(ref _AnimatedIconState, value);
	}

	// If true, the expand chevron is shown.
	// This property will be false basically if the proper progress report is not supported in the operation.
	private bool _IsSpeedAndProgressAvailable;
	public bool IsSpeedAndProgressAvailable
	{
		get => _IsSpeedAndProgressAvailable;
		set => SetProperty(ref _IsSpeedAndProgressAvailable, value);
	}

	// This property will be true basically if the operation was canceled or the operation doesn't support proper progress update.
	private bool _IsIndeterminateProgress;
	public bool IsIndeterminateProgress
	{
		get => _IsIndeterminateProgress;
		set => SetProperty(ref _IsIndeterminateProgress, value);
	}

	// This property will be true if the item card is for in-progress and the operation supports pausing.
	private bool _IsPausable;
	public bool IsPausable
	{
		get => _IsPausable;
		set
		{
			SetProperty(ref _IsPausable, value);
			OnPropertyChanged(nameof(HasActions));
		}
	}

	public bool HasActions => IsCancelable || IsPausable;

	private bool _IsPaused;
	public bool IsPaused
	{
		get => _IsPaused;
		set
		{
			if (!SetProperty(ref _IsPaused, value) || !IsInProgress)
				return;

			ItemKind = value ? StatusCenterItemKind.Paused : StatusCenterItemKind.InProgress;
			OnPropertyChanged(nameof(SpeedGraphState));
			OnPropertyChanged(nameof(PauseButtonText));
			OnPropertyChanged(nameof(PauseButtonIconGlyph));
			_viewModel.NotifyChanges();
		}
	}

	public GraphState SpeedGraphState => IsPaused ? GraphState.Warning : GraphState.Normal;

	public string PauseButtonText => IsPaused ? Strings.StatusCenterItem_Resume.GetLocalized() : Strings.StatusCenterItem_Pause.GetLocalized();

	public string PauseButtonIconGlyph => IsPaused ? "\uE768" : "\uE769";

	public Func<Task>? OnPauseAsync { get; set; }

	public Func<Task>? OnResumeAsync { get; set; }

	// This property will be true if the item card is for in-progress and the operation supports cancellation token also.
	private bool _IsCancelable;
	public bool IsCancelable
	{
		get => _IsCancelable;
		set
		{
			SetProperty(ref _IsCancelable, value);
			OnPropertyChanged(nameof(HasActions));
		}
	}

	private StatusCenterItemProgressModel _Progress = null!;
	public StatusCenterItemProgressModel Progress
	{
		get => _Progress;
		set => SetProperty(ref _Progress, value);
	}

	public ReturnResult OperationReturnResult { get; set; }

	private StatusCenterItemKind _ItemKind;
	public StatusCenterItemKind ItemKind
	{
		get => _ItemKind;
		set => SetProperty(ref _ItemKind, value);
	}

	private StatusCenterItemIconKind _ItemIconKind;
	private string? _iconPathMarkup;

	public StatusCenterItemIconKind ItemIconKind
	{
		get => _ItemIconKind;
		set
		{
			SetProperty(ref _ItemIconKind, value);

			_iconPathMarkup = GetIconPathMarkup(value);
			_IconSource = ConvertIconKind(_iconPathMarkup);
			OnPropertyChanged(nameof(IconSource));
			OnPropertyChanged(nameof(IconElement));
		}
	}

	private IconSource? _IconSource;

	public IconSource? IconSource
	{
		get => _IconSource;
		set
		{
			_iconPathMarkup = null;
			if (SetProperty(ref _IconSource, value))
				OnPropertyChanged(nameof(IconElement));
		}
	}

	public IconElement? IconElement
	{
		get
		{
			if (_iconPathMarkup is { Length: > 0 } markup)
				return new PathIcon { Data = GeneralHelper.GetGeometryFromString(markup) };

			return IconSource switch
			{
				PathIconSource { Data: { } data } => new PathIcon { Data = data },
				{ } iconSource => iconSource.CreateIconElement(),
				_ => null,
			};
		}
	}

	public long TotalSize { get; set; }

	public long TotalItemsCount { get; set; }

	public bool IsInProgress { get; set; }

	public Func<StatusCenterItem, StatusCenterItemProgressModel, (string Header, string SubHeader, string Message)>? UpdateStrings { get; set; }

	public SizeUnitTypes SizeUnitFormat => _viewModel.SizeUnitFormat;

	private double _IconBackgroundCircleBorderOpacity;
	public double IconBackgroundCircleBorderOpacity
	{
		get => _IconBackgroundCircleBorderOpacity;
		set => SetProperty(ref _IconBackgroundCircleBorderOpacity, value);
	}

	public CancellationToken CancellationToken
		=> _operationCancellationToken?.Token ?? default;

	public string? HeaderTooltip
		=> string.IsNullOrWhiteSpace(SubHeader) ? Header : SubHeader;

	public readonly Progress<StatusCenterItemProgressModel> ProgressEventSource;

	private readonly CancellationTokenSource? _operationCancellationToken;

	public ObservableCollection<Vector2> SpeedGraphValues { get; } = [];

	public ICommand PauseCommand { get; }

	public ICommand CancelCommand { get; }

	public ICommand RemoveCommand { get; }

	internal StatusCenterItem(
		StatusCenterViewModel viewModel,
		string header,
		string subHeader,
		ReturnResult status,
		bool canProvideProgress = false,
		long itemsCount = 0,
		long totalSize = 0,
		CancellationTokenSource? operationCancellationToken = default)
	{
		_viewModel = viewModel;
		_operationCancellationToken = operationCancellationToken;
		Header = header;
		SubHeader = subHeader;
		OperationReturnResult = status;
		ProgressEventSource = new Progress<StatusCenterItemProgressModel>(ReportProgress);
		Progress = new(ProgressEventSource, status: ReturnResult.InProgress);
		IsCancelable = _operationCancellationToken is not null;
		TotalItemsCount = itemsCount;
		TotalSize = totalSize;
		IconBackgroundCircleBorderOpacity = 1;
		AnimatedIconState = "NormalOff";
		PauseCommand = DelegateCommand.Create(ExecutePauseCommandAsync);
		CancelCommand = DelegateCommand.Create(ExecuteCancelCommand);
		RemoveCommand = DelegateCommand.Create(ExecuteRemoveCommand);

		// Get the graph color
		if (Application.Current.Resources["App.Theme.FillColorAttentionBrush"] is not SolidColorBrush accentBrush)
			return;

		switch (OperationReturnResult)
		{
			case ReturnResult.InProgress:
				{
					IsSpeedAndProgressAvailable = canProvideProgress;
					IsInProgress = true;
					IsIndeterminateProgress = !canProvideProgress;
					IconBackgroundCircleBorderOpacity = 0.1d;
					ItemKind = StatusCenterItemKind.InProgress;

					break;
				}
			case ReturnResult.Success:
				{
					ItemKind = StatusCenterItemKind.Successful;
					ItemIconKind = StatusCenterItemIconKind.Successful;

					break;
				}
			case ReturnResult.Failed:
				{
					ItemKind = StatusCenterItemKind.Error;
					ItemIconKind = StatusCenterItemIconKind.Error;

					break;
				}
			case ReturnResult.Cancelled:
				{
					IconBackgroundCircleBorderOpacity = 0.1d;
					ItemKind = StatusCenterItemKind.Canceled;

					break;
				}
		}

		OnPropertyChanged(nameof(HeaderTooltip));
	}

	private static string? GetIconPathMarkup(StatusCenterItemIconKind iconKind) => iconKind switch
	{
		StatusCenterItemIconKind.Copy => Application.Current.Resources["App.Theme.PathIcon.ActionCopy"] as string,
		StatusCenterItemIconKind.Move => Application.Current.Resources["App.Theme.PathIcon.ActionMove"] as string,
		StatusCenterItemIconKind.Delete => Application.Current.Resources["App.Theme.PathIcon.ActionDelete"] as string,
		StatusCenterItemIconKind.Recycle => Application.Current.Resources["App.Theme.PathIcon.ActionDelete"] as string,
		StatusCenterItemIconKind.Extract => Application.Current.Resources["App.Theme.PathIcon.ActionExtract"] as string,
		StatusCenterItemIconKind.Compress => Application.Current.Resources["App.Theme.PathIcon.ActionExtract"] as string,
		StatusCenterItemIconKind.Successful => Application.Current.Resources["App.Theme.PathIcon.ActionSuccess"] as string,
		StatusCenterItemIconKind.Error => Application.Current.Resources["App.Theme.PathIcon.ActionInfo"] as string,
		StatusCenterItemIconKind.Git => Application.Current.Resources["App.Theme.PathIcon.ActionGit"] as string,
		StatusCenterItemIconKind.InstallFont => Application.Current.Resources["App.Theme.PathIcon.ActionInstallFont"] as string,
		_ => string.Empty,
	};

	private static PathIconSource? ConvertIconKind(string? pathMarkup)
	{
		if (string.IsNullOrEmpty(pathMarkup))
			return null;

		return new PathIconSource { Data = GeneralHelper.GetGeometryFromString(pathMarkup) };
	}

	private void ReportProgress(StatusCenterItemProgressModel value)
	{
		_lastProgressValue = value;

		// The operation has been canceled or paused.
		// Do update neither progress value nor text.
		if (CancellationToken.IsCancellationRequested || IsPaused)
			return;

		// Update status code
		if (value.Status is ReturnResult status)
			OperationReturnResult = status;

		// Update the percentage and processing item name
		if (value.Percentage is double p)
		{
			if (ProgressPercentage != value.Percentage)
				ProgressPercentage = (int)p;

			if (CurrentProcessingItemName != value.FileName)
				CurrentProcessingItemName = value.FileName;
		}

		// Set total count
		if (TotalItemsCount < value.ItemsCount)
			TotalItemsCount = value.ItemsCount;

		// Set total size
		if (TotalSize < value.TotalSize)
			TotalSize = value.TotalSize;

		UpdateCardStrings(value);
		OnPropertyChanged(nameof(HeaderTooltip));

		if (!IsSpeedAndProgressAvailable)
		{
			if (!IsIndeterminateProgress && value.EnumerationCompleted)
				Header = $"{Header} ({ProgressPercentage}%)";

			_viewModel.NotifyChanges();
			return;
		}

		// Graph item point
		Vector2 point;

		// Set speed text and percentage
		switch (value.TotalSize, value.ItemsCount)
		{
			// In progress, displaying processed size
			case (not 0, _):
				ProgressPercentage = Math.Clamp((int)(value.ProcessedSize * 100.0 / value.TotalSize), 0, 100);

				point = new((float)(value.ProcessedSize * 100.0 / value.TotalSize), (float)value.ProcessingSizeSpeed);

				break;
			// In progress, displaying items count
			case (_, not 0):
				ProgressPercentage = Math.Clamp((int)(value.ProcessedItemsCount * 100.0 / value.ItemsCount), 0, 100);

				point = new((float)(value.ProcessedItemsCount * 100.0 / value.ItemsCount), (float)value.ProcessingItemsCountSpeed);

				break;
			default:
				point = new(ProgressPercentage, (float)value.ProcessingItemsCountSpeed);
				break;
		}

		UpdateSpeedText(value);

		// 'debounce' updates a bit so the graph isn't too noisy
		if (SpeedGraphValues.Count == 0 || (point.X - SpeedGraphValues[^1].X) > 0.5)
			SpeedGraphValues?.Add(point);

		// Add percentage to the header
		if (!IsIndeterminateProgress && value.EnumerationCompleted)
			Header = $"{Header} ({ProgressPercentage}%)";

		// Update the status center UI
		_viewModel.NotifyChanges();
	}

	public void UpdateCardStrings(StatusCenterItemProgressModel? progressValue = null)
	{
		if (UpdateStrings is not { } update || progressValue is null)
			return;

		var (header, subHeader, message) = update(this, progressValue);

		Header = header;
		SubHeader = subHeader;
		Message = message;
	}

	internal void RefreshSizeStrings()
	{
		if (_lastProgressValue is not { } progress)
			return;

		UpdateSpeedText(progress);
		UpdateCardStrings(progress);
	}

	private void UpdateSpeedText(StatusCenterItemProgressModel value)
		=> SpeedText = (value.TotalSize, value.ItemsCount, value.ProcessedSize, value.ProcessedItemsCount) switch
		{
			(not 0, _, _, _) => Strings.StatusCenterItem_PerSecondFormat.GetLocalized(value.ProcessingSizeSpeed.ToSizeString(_viewModel.SizeUnitFormat)),
			(0, not 0, _, _) => Strings.StatusCenterItem_ItemsPerSecondFormat.GetLocalized(value.ProcessingItemsCountSpeed),
			(_, _, not 0, _) => Strings.StatusCenterItem_PerSecondFormat.GetLocalized(value.ProcessingSizeSpeed.ToSizeString(_viewModel.SizeUnitFormat)),
			(_, _, _, not 0) => Strings.StatusCenterItem_ItemsPerSecondFormat.GetLocalized(value.ProcessingItemsCountSpeed),
			_ => Strings.StatusCenterItem_NotAvailable.GetLocalized(),
		};

	public async Task ExecutePauseCommandAsync()
	{
		if (!IsPausable || !IsInProgress)
			return;

		IsPaused = !IsPaused;

		var callback = IsPaused ? OnPauseAsync : OnResumeAsync;
		if (callback is not null)
			await callback();
	}

	public void ExecuteCancelCommand()
	{
		if (IsCancelable)
		{
			_operationCancellationToken?.Cancel();
			IsIndeterminateProgress = true;
			IsCancelable = false;
			IsExpanded = false;
			IsSpeedAndProgressAvailable = false;
			Header = Strings.StatusCenterItem_CancelingFormat.GetLocalized(Header);
		}
	}

	private void ExecuteRemoveCommand()
	{
		_viewModel.RemoveItem(this);
	}

	private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		=> PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

	private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
			return false;

		field = value;
		OnPropertyChanged(propertyName);
		return true;
	}
}
