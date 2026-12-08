using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using TimedClicker.Core;

namespace TimedClicker.App;

public partial class MainWindow : Window
{
    private readonly TimedGame game = new();
    private readonly Stopwatch clock = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Dictionary<Collectable, UIElement[]> sphereVisuals = new();

    public MainWindow()
    {
        InitializeComponent();
        game.addObject += OnAddObject;
        game.removeObject += OnRemoveObject;
        game.scoreGained += OnScoreGained;
        timer.Tick += OnTick;
        Closed += OnClosed;
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        LogList.Items.Clear();
        game.Reset();
        clock.Restart();
        timer.Start();
        Render();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        Advance();
        Render();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        game.addObject -= OnAddObject;
        game.removeObject -= OnRemoveObject;
        game.scoreGained -= OnScoreGained;
        timer.Tick -= OnTick;
        timer.Stop();
        clock.Stop();
    }

    private void Advance()
    {
        double elapsed = clock.Elapsed.TotalSeconds;
        clock.Restart();
        game.Update(elapsed);
        if (!game.IsRunning) { timer.Stop(); clock.Stop(); }
    }

    private void Scene_Click(object sender, MouseButtonEventArgs e)
    {
        if (!clock.IsRunning) return;
        Advance();
        Point point = e.GetPosition(Scene);
        game.Click(point.X, point.Y);
        Render();
    }

    private void OnAddObject(object? sender, CControllerEventArgs e)
    {
        if (e.Object is not { } item) return;
        var shape = new Ellipse { Width = item.Radius * 2, Height = item.Radius * 2,
            Fill = (Brush)new BrushConverter().ConvertFromString(item.Color)!, Stroke = Brushes.White, StrokeThickness = 2,
            IsHitTestVisible = false };
        Canvas.SetLeft(shape, item.X - item.Radius);
        Canvas.SetTop(shape, item.Y - item.Radius);
        var label = new TextBlock { Text = item.Label, Foreground = Brushes.White,
            Width = item.Radius * 2, TextAlignment = TextAlignment.Center, FontWeight = FontWeights.Bold,
            IsHitTestVisible = false };
        Canvas.SetLeft(label, item.X - item.Radius);
        Canvas.SetTop(label, item.Y - 8);
        sphereVisuals.Add(item, new UIElement[] { shape, label });
        Scene.Children.Add(shape);
        Scene.Children.Add(label);
    }

    private void OnRemoveObject(object? sender, CControllerEventArgs e)
    {
        if (e.Object is not { } item || !sphereVisuals.Remove(item, out var visuals)) return;
        foreach (UIElement visual in visuals)
            Scene.Children.Remove(visual);
    }

    private void OnScoreGained(object? sender, CControllerEventArgs e)
    {
        LogList.Items.Add(e.Message);
        LogList.ScrollIntoView(e.Message);
    }

    private void Render()
    {
        Stats.Text = $"Осталось: {game.Remaining:F1} с   •   Очки: {game.Score:F1}   •   Клик через: {game.Player.Cooldown.Remaining:F1} с";
        Hint.Text = game.IsRunning ? "+ — очки; К — быстрее клик; Ж — дольше живут новые сферы; С — чаще появляются. Бонусы действуют до конца раунда." : $"Время вышло! Результат: {game.Score:F1}. Можно начать заново.";
    }
}
