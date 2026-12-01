using IconFont.Maui.FontAwesome;

namespace ClockNestsApp.Controls;

public partial class FormView : ContentView	
{
    private static readonly Color Cyan = Color.FromArgb("#1899B5");
    private static readonly Color Danger = Color.FromArgb("#D93045");
    private static readonly Color IdleBorder = Color.FromArgb("#E2E8F0");
    private static readonly Color IdleFill = Color.FromArgb("#F7F9FB");
    private static readonly Color IdleIcon = Color.FromArgb("#94A3B8");
    private static readonly Color IdleLabel = Color.FromArgb("#64748B");
    private bool _hidden = true;   
    private bool _floated;
    private bool _syncing;
    public event EventHandler? Completed;
    public event EventHandler? ActionTapped;

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
           nameof(Text), typeof(string), typeof(FormView), string.Empty,
           defaultBindingMode: BindingMode.TwoWay,
           propertyChanged: (b, _, n) => ((FormView)b).OnTextPropertyChanged(n as string));

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder), typeof(string), typeof(FormView), string.Empty,
        propertyChanged: (b, _, n) => ((FormView)b).FloatLabel.Text = n as string);

    public static readonly BindableProperty HintProperty = BindableProperty.Create(
        nameof(Hint), typeof(string), typeof(FormView), string.Empty,
        propertyChanged: (b, _, _) => ((FormView)b).RefreshVisual());

    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(FormView), string.Empty,
        propertyChanged: (b, _, n) =>
        {
            var c = (FormView)b;
            c.IconLabel.Text = n as string;
            c.IconLabel.IsVisible = !string.IsNullOrEmpty(n as string);
        });

    public static readonly BindableProperty KeyboardProperty = BindableProperty.Create(
        nameof(Keyboard), typeof(Keyboard), typeof(FormView), Keyboard.Default,
        propertyChanged: (b, _, n) => ((FormView)b).Input.Keyboard = (Keyboard)n);

    public static readonly BindableProperty ReturnTypeProperty = BindableProperty.Create(
        nameof(ReturnType), typeof(ReturnType), typeof(FormView), ReturnType.Default,
        propertyChanged: (b, _, n) => ((FormView)b).Input.ReturnType = (ReturnType)n);

    public static readonly BindableProperty IsPasswordProperty = BindableProperty.Create(
        nameof(IsPassword), typeof(bool), typeof(FormView), false,
        propertyChanged: (b, _, _) =>
        {
            var c = (FormView)b;
            c.Input.IsPassword = c.IsPassword && c._hidden;
            c.RefreshVisual();
        });

    public static readonly BindableProperty ErrorTextProperty = BindableProperty.Create(
        nameof(ErrorText), typeof(string), typeof(FormView), string.Empty,
        propertyChanged: (b, _, n) =>
        {
            var c = (FormView)b;
            c.ErrorLabel.Text = n as string;
            c.ErrorLabel.IsVisible = !string.IsNullOrEmpty(n as string);
            c.RefreshVisual();
        });

    public static readonly BindableProperty ActionIconProperty = BindableProperty.Create(
        nameof(ActionIcon), typeof(string), typeof(FormView), string.Empty,
        propertyChanged: (b, _, _) => ((FormView)b).RefreshVisual());

    public static readonly BindableProperty IsActionActiveProperty = BindableProperty.Create(
        nameof(IsActionActive), typeof(bool), typeof(FormView), false,
        propertyChanged: (b, _, _) => ((FormView)b).RefreshVisual());

    public string ActionIcon { get => (string)GetValue(ActionIconProperty); set => SetValue(ActionIconProperty, value); }
    public bool IsActionActive { get => (bool)GetValue(IsActionActiveProperty); set => SetValue(IsActionActiveProperty, value); }
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    public string Hint { get => (string)GetValue(HintProperty); set => SetValue(HintProperty, value); }
    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public Keyboard Keyboard { get => (Keyboard)GetValue(KeyboardProperty); set => SetValue(KeyboardProperty, value); }
    public ReturnType ReturnType { get => (ReturnType)GetValue(ReturnTypeProperty); set => SetValue(ReturnTypeProperty, value); }
    public bool IsPassword { get => (bool)GetValue(IsPasswordProperty); set => SetValue(IsPasswordProperty, value); }
    public string ErrorText { get => (string)GetValue(ErrorTextProperty); set => SetValue(ErrorTextProperty, value); }

    public FormView()
    {
        InitializeComponent();
    }

    public new bool Focus() => Input.Focus();
    public new void Unfocus() => Input.Unfocus();

    public async Task ShakeAsync()
    {
        Frame.CancelAnimations();
        foreach (var x in new double[] { -8, 8, -6, 6, -3, 3, 0 })
            await Frame.TranslateToAsync(x, 0, 45);
    }


    private void OnFrameTapped(object? sender, TappedEventArgs e) => Input.Focus();

    private void OnInputFocused(object? sender, FocusEventArgs e) => RefreshVisual();

    private void OnInputUnfocused(object? sender, FocusEventArgs e) => RefreshVisual();

    private void OnInputCompleted(object? sender, EventArgs e) => Completed?.Invoke(this, EventArgs.Empty);

    private void OnInputTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncing) return;

        _syncing = true;
        Text = e.NewTextValue ?? string.Empty;
        _syncing = false;

        if (!string.IsNullOrEmpty(ErrorText))
            ErrorText = string.Empty;  

        RefreshVisual();
    }

    private void OnActionTapped(object? sender, TappedEventArgs e)
    {
        if (!IsPassword && !string.IsNullOrEmpty(ActionIcon))
        {
            ActionTapped?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (IsPassword)
        {
            _hidden = !_hidden;
            Input.IsPassword = _hidden;
            RefreshVisual();
        }
        else
        {
            Input.Text = string.Empty;
            Input.Focus();
        }
    }

    private void OnTextPropertyChanged(string? value)
    {
        if (_syncing) return;

        _syncing = true;
        if (Input.Text != value)
            Input.Text = value;
        _syncing = false;

        RefreshVisual();
    }


    private void RefreshVisual()
    {
        bool focused = Input.IsFocused;
        bool hasText = !string.IsNullOrEmpty(Input.Text);
        bool hasError = !string.IsNullOrEmpty(ErrorText);

        Color accent = hasError ? Danger : focused ? Cyan : IdleBorder;

        Frame.Stroke = accent;
        Frame.StrokeThickness = focused || hasError ? 1.8 : 1;
        Frame.BackgroundColor = focused ? Colors.White : IdleFill;

        IconLabel.TextColor = hasError ? Danger : focused ? Cyan : IdleIcon;
        FloatLabel.TextColor = hasError ? Danger : focused ? Cyan : IdleLabel;

        Input.Placeholder = focused && !hasText ? Hint : string.Empty;

        if (IsPassword)
        {
            ActionLabel.IsVisible = true;
            ActionLabel.Text = _hidden ? FontAwesomeSolid.Eye : FontAwesomeSolid.EyeSlash;
        }
        else if (!string.IsNullOrEmpty(ActionIcon))
        {
            ActionLabel.IsVisible = true;
            ActionLabel.Text = ActionIcon;
            ActionLabel.TextColor = IsActionActive ? Cyan : Danger;
        }
        else
        {
            ActionLabel.IsVisible = focused && hasText;
            ActionLabel.Text = FontAwesomeSolid.CircleXmark;
        }

        UpdateFloat(focused || hasText);
    }

    private void UpdateFloat(bool shouldFloat)
    {
        if (shouldFloat == _floated) return;
        _floated = shouldFloat;

        double y = shouldFloat ? -14 : 0;
        double scale = shouldFloat ? 0.8 : 1;

        FloatLabel.CancelAnimations();

        if (!IsLoaded)
        {
            FloatLabel.TranslationY = y;
            FloatLabel.Scale = scale;
            return;
        }

        _ = Task.WhenAll(
            FloatLabel.TranslateToAsync(0, y, 160, Easing.CubicOut),
            FloatLabel.ScaleToAsync(scale, 160, Easing.CubicOut));
    }
}