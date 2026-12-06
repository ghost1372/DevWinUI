using System.Windows.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using InputActivationListener = Microsoft.UI.Input.InputActivationListener;
using InputActivationListenerActivationChangedEventArgs = Microsoft.UI.Input.InputActivationListenerActivationChangedEventArgs;
using InputActivationState = Microsoft.UI.Input.InputActivationState;
using PointerDeviceType = Microsoft.UI.Input.PointerDeviceType;
using VirtualKey = Windows.System.VirtualKey;

namespace DevWinUI;

[TemplatePart(Name = ContentHostPartName, Type = typeof(ContentControl))]
[TemplatePart(Name = ParticleHostPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ParticleColorPartName, Type = typeof(Shape))]
[TemplatePart(Name = ParticleAccentColorPartName, Type = typeof(Shape))]
public sealed partial class SpoilerBlock : ContentControl
{
    private const string ContentHostPartName = "PART_ContentHost";
    private const string ParticleHostPartName = "PART_ParticleHost";
    private const string ParticleColorPartName = "PART_ParticleColor";
    private const string ParticleAccentColorPartName = "PART_ParticleAccentColor";

    [ThreadStatic]
    private static List<SpoilerBlock>? _loadedBlocks;

    [ThreadStatic]
    private static bool _isSyncingGroup;

    private readonly SpoilerBlockEngineCommand _revealCommand;
    private readonly SpoilerBlockEngineCommand _hideCommand;
    private readonly SpoilerBlockEngineParticlePalette _palette;
    private readonly SpoilerBlockEngineRevealGate _revealGate = new();
    private readonly SpoilerBlockEngineVersion _version = new();

    private UIElement? _contentHost;
    private FrameworkElement? _particleHost;

    private DispatcherQueueTimer? _autoHideTimer;
    private InputActivationListener? _activationListener;
    private XamlRoot? _watchedXamlRoot;

    private Vector2? _revealOrigin;
    private Vector2? _lastRevealOrigin;

    private bool _loaded;
    private bool _isPointerOver;
    private bool _isPressed;
    private bool _isSpaceDown;
    private bool _isHolding;
    private bool _isHovering;
    private bool _isKeyHolding;
    private bool _isTemporaryReveal;
    private bool _pendingTemporary;
    private bool _hideInstantly;
    private bool _isInViewport = true;

    public SpoilerBlock()
    {
        DefaultStyleKey = typeof(SpoilerBlock);

        _palette = new SpoilerBlockEngineParticlePalette(OnParticleFillChanged);
        _debounce = new SpoilerBlockEngineDebouncer(ResizeDebounce, OnDebounceElapsed);

        _revealCommand = new SpoilerBlockEngineCommand(Reveal, CanExecuteReveal);
        _hideCommand = new SpoilerBlockEngineCommand(Hide, CanExecuteHide);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += OnSizeChanged;
        IsEnabledChanged += OnIsEnabledChanged;
        EffectiveViewportChanged += OnEffectiveViewportChanged;
        DataContextChanged += OnDataContextChanged;
        RegisterPropertyChangedCallback(CornerRadiusProperty, OnCornerRadiusChanged);
    }

    public event EventHandler<bool>? IsRevealedChanged;

    public event EventHandler<SpoilerBlockRevealingEventArgs>? Revealing;

    public ICommand RevealCommand
    {
        get { return _revealCommand; }
    }

    public ICommand HideCommand
    {
        get { return _hideCommand; }
    }

    private bool IsTemporaryInputActive
    {
        get { return _isHolding || _isHovering || _isKeyHolding; }
    }

    public void Reveal()
    {
        RequestReveal(SpoilerBlockRevealSource.Programmatic, null, false);
    }

    public void Hide()
    {
        IsRevealed = false;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        ReleaseParticles();

        _contentHost = GetTemplateChild(ContentHostPartName) as UIElement;
        _particleHost = GetTemplateChild(ParticleHostPartName) as FrameworkElement;
        _palette.Attach(GetTemplateChild(ParticleColorPartName) as Shape, GetTemplateChild(ParticleAccentColorPartName) as Shape);

        UpdateVisualState(false);

        if (_loaded)
        {
            RebuildParticles();
        }
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;

        if (RevealMode == SpoilerBlockRevealMode.Hover && e.Pointer.PointerDeviceType != PointerDeviceType.Touch)
        {
            _isHovering = true;
            RequestReveal(SpoilerBlockRevealSource.Pointer, e.GetCurrentPoint(this).Position, true);
        }

        UpdateVisualState(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        _isPressed = false;

        if (_isHovering)
        {
            _isHovering = false;
            EndTemporaryReveal();
        }

        UpdateVisualState(true);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);
        _isPressed = true;

        var holds = RevealMode == SpoilerBlockRevealMode.PressAndHold
            || (RevealMode == SpoilerBlockRevealMode.Hover && e.Pointer.PointerDeviceType == PointerDeviceType.Touch);

        if (holds && !IsRevealed)
        {
            CapturePointer(e.Pointer);
            _isHolding = true;
            RequestReveal(SpoilerBlockRevealSource.Pointer, e.GetCurrentPoint(this).Position, true);
            e.Handled = true;
        }

        UpdateVisualState(true);
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        _isPressed = false;
        StopHolding(e.Pointer);
        UpdateVisualState(true);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        _isPressed = false;
        _isPointerOver = false;
        StopHolding(e.Pointer);
        UpdateVisualState(true);
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPressed = false;
        StopHolding(null);
        UpdateVisualState(true);
    }

    protected override void OnTapped(TappedRoutedEventArgs e)
    {
        base.OnTapped(e);

        if (RevealMode == SpoilerBlockRevealMode.Click && !IsRevealed)
        {
            RequestReveal(SpoilerBlockRevealSource.Pointer, e.GetPosition(this), false);
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled)
        {
            return;
        }

        var activationKey = e.Key == VirtualKey.Enter || e.Key == VirtualKey.Space;

        if (RevealMode != SpoilerBlockRevealMode.Click && activationKey)
        {
            if (!_isKeyHolding && !IsRevealed)
            {
                _isKeyHolding = true;
                _isPressed = true;
                UpdateVisualState(true);
                RequestReveal(SpoilerBlockRevealSource.Keyboard, null, true);
            }

            e.Handled = true;
            return;
        }

        if (!IsRevealed)
        {
            if (e.Key == VirtualKey.Enter)
            {
                RequestReveal(SpoilerBlockRevealSource.Keyboard, null, false);
                e.Handled = true;
            }
            else if (e.Key == VirtualKey.Space)
            {
                _isSpaceDown = true;
                _isPressed = true;
                UpdateVisualState(true);
                e.Handled = true;
            }
        }
        else if (e.Key == VirtualKey.Escape
            && ReferenceEquals(e.OriginalSource, this)
            && (CanUserHide || _isTemporaryReveal))
        {
            IsRevealed = false;
            e.Handled = true;
        }
    }

    protected override void OnKeyUp(KeyRoutedEventArgs e)
    {
        base.OnKeyUp(e);

        if (e.Handled)
        {
            return;
        }

        var activationKey = e.Key == VirtualKey.Enter || e.Key == VirtualKey.Space;

        if (_isKeyHolding && activationKey)
        {
            _isKeyHolding = false;
            _isPressed = false;
            EndTemporaryReveal();
            UpdateVisualState(true);
            e.Handled = true;
            return;
        }

        if (e.Key != VirtualKey.Space || !_isSpaceDown)
        {
            return;
        }

        _isSpaceDown = false;
        _isPressed = false;
        e.Handled = true;

        if (!IsRevealed)
        {
            RequestReveal(SpoilerBlockRevealSource.Keyboard, null, false);
        }

        UpdateVisualState(true);
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (_isSpaceDown || _isKeyHolding)
        {
            _isSpaceDown = false;
            _isKeyHolding = false;
            _isPressed = false;
            UpdateVisualState(true);
        }

        EndTemporaryReveal();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SpoilerBlockAutomationPeer(this);
    }

    private async void RequestReveal(SpoilerBlockRevealSource source, Point? origin, bool temporary)
    {
        var programmatic = source == SpoilerBlockRevealSource.Programmatic;

        if (IsRevealed || _revealGate.IsPending || (!IsEnabled && !programmatic))
        {
            return;
        }

        var version = _version.Value;

        if (!await _revealGate.ConfirmAsync(this, Revealing, source) || IsRevealed || version != _version.Value || (!_loaded && !programmatic))
        {
            return;
        }

        if (temporary && !programmatic && source != SpoilerBlockRevealSource.Automation && !IsTemporaryInputActive)
        {
            return;
        }

        _revealOrigin = origin.HasValue
            ? new Vector2((float)origin.Value.X, (float)origin.Value.Y)
            : null;
        _pendingTemporary = temporary;
        IsRevealed = true;
    }

    private void StopHolding(Pointer? pointer)
    {
        if (!_isHolding)
        {
            return;
        }

        _isHolding = false;

        if (pointer != null)
        {
            ReleasePointerCapture(pointer);
        }

        EndTemporaryReveal();
    }

    private void EndTemporaryReveal()
    {
        if (_isTemporaryReveal && IsRevealed && !IsTemporaryInputActive)
        {
            IsRevealed = false;
        }
    }

    private void HideInstantly()
    {
        if (!IsRevealed)
        {
            return;
        }

        _hideInstantly = true;
        IsRevealed = false;
    }

    private void OnIsRevealedChanged(bool revealed)
    {
        _debounce?.Stop();
        _isPressed = false;
        _isSpaceDown = false;

        var instant = _hideInstantly || !_loaded;
        _hideInstantly = false;

        _isTemporaryReveal = revealed && _pendingTemporary;
        _pendingTemporary = false;

        var origin = _revealOrigin;
        _revealOrigin = null;

        var focusState = FocusState;

        if (revealed)
        {
            _lastRevealOrigin = origin;

            if (instant)
            {
                ReleaseParticles();
            }
            else
            {
                PlayRevealEffects(origin);
            }

            StartAutoHide();
        }
        else
        {
            _autoHideTimer?.Stop();
        }

        UpdateVisualState(!instant);
        UpdateTabStop();

        if (revealed && !CanUserHide && !_isTemporaryReveal && focusState != FocusState.Unfocused)
        {
            FocusContent(focusState);
        }

        if (!revealed)
        {
            RebuildParticles(!instant, _lastRevealOrigin);
        }

        _revealCommand.RaiseCanExecuteChanged();
        _hideCommand.RaiseCanExecuteChanged();
        RaiseAutomationChanges(true);
        IsRevealedChanged?.Invoke(this, revealed);
        SyncGroup(revealed);
    }

    private void OnRevealModeChanged()
    {
        _isHolding = false;
        _isHovering = false;
        _isKeyHolding = false;

        if (_isTemporaryReveal && IsRevealed)
        {
            IsRevealed = false;
        }

        UpdateTabStop();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _loaded = true;

        _loadedBlocks ??= [];

        if (!_loadedBlocks.Contains(this))
        {
            _loadedBlocks.Add(this);
        }

        UpdateWindowWatchers();

        if (IsRevealed)
        {
            StartAutoHide();
        }
        else
        {
            RebuildParticles();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _loaded = false;
        _isHolding = false;
        _isHovering = false;
        _isKeyHolding = false;

        _debounce?.Stop();
        _autoHideTimer?.Stop();
        _loadedBlocks?.Remove(this);

        DetachWindowWatchers();
        ReleaseParticles();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_loaded || IsRevealed)
        {
            return;
        }

        if (_container is null)
        {
            RebuildParticles();
        }
        else
        {
            UpdateParticleBounds();
            ScheduleRebuild();
        }
    }

    private void OnCornerRadiusChanged(DependencyObject sender, DependencyProperty dp)
    {
        UpdateParticleBounds();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateVisualState(true);
        UpdateParticlePlayback();
    }

    private void OnEffectiveViewportChanged(FrameworkElement sender, EffectiveViewportChangedEventArgs args)
    {
        var viewport = args.EffectiveViewport;

        var inViewport = viewport.Width > 0
            && viewport.Height > 0
            && viewport.X < ActualWidth
            && viewport.Y < ActualHeight
            && viewport.X + viewport.Width > 0
            && viewport.Y + viewport.Height > 0;

        if (inViewport != _isInViewport)
        {
            _isInViewport = inViewport;
            UpdateParticlePlayback();
        }
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (_version.TrackDataContext(args.NewValue, out var hadPrevious) && ResetOnDataContextChanged && hadPrevious)
        {
            HideInstantly();
        }
    }

    private void UpdateVisualState(bool useTransitions)
    {
        var animate = useTransitions;
        var hidden = !IsRevealed;

        var common = !IsEnabled ? "Disabled"
            : hidden && _isPressed ? "Pressed"
            : hidden && _isPointerOver ? "PointerOver"
            : "Normal";

        var reveal = hidden ? "Hidden" : animate ? "Revealed" : "RevealedInstant";
        var hint = string.IsNullOrEmpty(HintText) ? "HintHidden" : "HintVisible";

        var cover = CoverStyle switch
        {
            SpoilerBlockCoverStyle.Solid => "SolidCover",
            SpoilerBlockCoverStyle.Acrylic => "AcrylicCover",
            _ => "ParticleCover"
        };

        VisualStateManager.GoToState(this, common, animate);
        VisualStateManager.GoToState(this, reveal, animate);
        VisualStateManager.GoToState(this, hint, false);
        VisualStateManager.GoToState(this, cover, false);
    }

    private void UpdateTabStop()
    {
        IsTabStop = !IsRevealed || CanUserHide || RevealMode != SpoilerBlockRevealMode.Click;
    }

    private void FocusContent(FocusState focusState)
    {
        if (_contentHost != null && FocusManager.FindFirstFocusableElement(_contentHost) is Control control)
        {
            control.Focus(focusState);
        }
    }

    private void StartAutoHide()
    {
        _autoHideTimer?.Stop();

        if (!_loaded || !IsRevealed || _isTemporaryReveal || AutoHideDelay <= TimeSpan.Zero)
        {
            return;
        }

        if (_autoHideTimer is null)
        {
            _autoHideTimer = DispatcherQueue.CreateTimer();
            _autoHideTimer.IsRepeating = false;
            _autoHideTimer.Tick += (_, _) =>
            {
                if (IsRevealed && !_isTemporaryReveal)
                {
                    IsRevealed = false;
                }
            };
        }

        _autoHideTimer.Interval = AutoHideDelay;
        _autoHideTimer.Start();
    }

    private void SyncGroup(bool revealed)
    {
        if (_isSyncingGroup || _loadedBlocks is null || string.IsNullOrEmpty(GroupName))
        {
            return;
        }

        var exclusive = GroupMode == SpoilerBlockGroupMode.Exclusive;

        if (exclusive && !revealed)
        {
            return;
        }

        _isSyncingGroup = true;

        try
        {
            foreach (var member in _loadedBlocks.ToArray())
            {
                if (ReferenceEquals(member, this)
                    || member.GroupName != GroupName
                    || !ReferenceEquals(member.XamlRoot, XamlRoot))
                {
                    continue;
                }

                member.IsRevealed = !exclusive && revealed;
            }
        }
        finally
        {
            _isSyncingGroup = false;
        }
    }

    private void UpdateWindowWatchers()
    {
        DetachWindowWatchers();

        if (!_loaded || !HideWhenWindowDeactivated || XamlRoot is null)
        {
            return;
        }

        _watchedXamlRoot = XamlRoot;
        _watchedXamlRoot.Changed += OnXamlRootChanged;

        var windowId = XamlRoot.ContentIslandEnvironment?.AppWindowId ?? default;

        if (windowId.Value != 0)
        {
            _activationListener = InputActivationListener.GetForWindowId(windowId);

            _activationListener?.InputActivationChanged += OnInputActivationChanged;
        }
    }

    private void DetachWindowWatchers()
    {
        _watchedXamlRoot?.Changed -= OnXamlRootChanged;
        _watchedXamlRoot = null;

        _activationListener?.InputActivationChanged -= OnInputActivationChanged;
        _activationListener = null;
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        if (!sender.IsHostVisible)
        {
            DispatcherQueue.TryEnqueue(HideInstantly);
        }
    }

    private void OnInputActivationChanged(InputActivationListener sender, InputActivationListenerActivationChangedEventArgs args)
    {
        if (sender.State == InputActivationState.Deactivated)
        {
            DispatcherQueue.TryEnqueue(HideInstantly);
        }
    }

    private void RaiseAutomationChanges(bool structureChanged)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)
            && !AutomationPeer.ListenerExists(AutomationEvents.StructureChanged))
        {
            return;
        }

        if (FrameworkElementAutomationPeer.FromElement(this) is SpoilerBlockAutomationPeer peer)
        {
            peer.RaiseChanges(structureChanged);
        }
    }

    private bool CanExecuteReveal()
    {
        return !IsRevealed;
    }

    private bool CanExecuteHide()
    {
        return IsRevealed;
    }
}
