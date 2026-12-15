namespace ClockNestsApp.Controls;

public partial class MenuRow : ContentView
{
	public MenuRow()
	{
		InitializeComponent();
	}
    static BindableProperty P<T>(string name, T def) =>
        BindableProperty.Create(name, typeof(T), typeof(MenuRow), def);

    public static readonly BindableProperty TitleProperty = P("Title", "");
    public static readonly BindableProperty GlyphProperty = P("Glyph", "");
    public static readonly BindableProperty RouteProperty = P("Route", "");
    public static readonly BindableProperty IconColorProperty = P("IconColor", Color.FromArgb("#168FAE"));
    public static readonly BindableProperty IconBackgroundProperty = P("IconBackground", Color.FromArgb("#DDF7FC"));
    public static readonly BindableProperty TitleColorProperty = P("TitleColor", Color.FromArgb("#25394A"));
    public static readonly BindableProperty ShowChevronProperty = P("ShowChevron", true);
    public static readonly BindableProperty ShowDividerProperty = P("ShowDivider", true);

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    public string Route { get => (string)GetValue(RouteProperty); set => SetValue(RouteProperty, value); }
    public Color IconColor { get => (Color)GetValue(IconColorProperty); set => SetValue(IconColorProperty, value); }
    public Color IconBackground { get => (Color)GetValue(IconBackgroundProperty); set => SetValue(IconBackgroundProperty, value); }
    public Color TitleColor { get => (Color)GetValue(TitleColorProperty); set => SetValue(TitleColorProperty, value); }
    public bool ShowChevron { get => (bool)GetValue(ShowChevronProperty); set => SetValue(ShowChevronProperty, value); }
    public bool ShowDivider { get => (bool)GetValue(ShowDividerProperty); set => SetValue(ShowDividerProperty, value); }

    public event EventHandler? Clicked;

    private async void OnTapped(object? sender, TappedEventArgs e)
    {
        Clicked?.Invoke(this, EventArgs.Empty);
        if (!string.IsNullOrEmpty(Route))
            await Shell.Current.GoToAsync(Route);
    }
}