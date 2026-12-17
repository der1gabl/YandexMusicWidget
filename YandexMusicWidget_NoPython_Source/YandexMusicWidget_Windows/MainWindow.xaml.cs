using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Windows.Media.Control;

namespace YandexMusicWidget;

public partial class MainWindow : Window
{
    private GlobalSystemMediaTransportControlsSessionManager? manager;
    private GlobalSystemMediaTransportControlsSession? session;
    private readonly System.Windows.Threading.DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => { await InitializeMediaAsync(); timer.Tick += async (_, _) => await RefreshAsync(); timer.Start(); };
    }

    private async Task InitializeMediaAsync()
    {
        try
        {
            manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            Status.Text = "Не удалось подключиться к Windows Media Controls";
            Artist.Text = ex.Message;
        }
    }

    private async Task RefreshAsync()
    {
        if (manager is null) return;
        try
        {
            var sessions = manager.GetSessions();
            session = sessions.FirstOrDefault(s =>
                (s.SourceAppUserModelId ?? "").Contains("yandex", StringComparison.OrdinalIgnoreCase))
                ?? sessions.FirstOrDefault();

            if (session is null)
            {
                TrackTitle.Text = "Яндекс Музыка";
                Artist.Text = "Открой приложение и включи трек";
                Status.Text = "Медиасессия пока не найдена";
                PlayButton.Content = "▶";
                return;
            }

            var props = await session.TryGetMediaPropertiesAsync();
            TrackTitle.Text = string.IsNullOrWhiteSpace(props.Title) ? "Без названия" : props.Title;
            Artist.Text = string.IsNullOrWhiteSpace(props.Artist) ? "Яндекс Музыка" : props.Artist;
            var playback = session.GetPlaybackInfo();
            PlayButton.Content = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing ? "Ⅱ" : "▶";
            Status.Text = "Управление через Windows · Перетащи окно мышью";
        }
        catch { Status.Text = "Ожидание данных плеера…"; }
    }

    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        if (session is not null) await session.TryTogglePlayPauseAsync();
        await RefreshAsync();
    }
    private async void Previous_Click(object sender, RoutedEventArgs e)
    {
        if (session is not null) await session.TrySkipPreviousAsync();
        await RefreshAsync();
    }
    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        if (session is not null) await session.TrySkipNextAsync();
        await RefreshAsync();
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
