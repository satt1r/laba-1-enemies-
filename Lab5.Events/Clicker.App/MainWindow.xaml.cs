using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Threading;
using TimedClicker.Core;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Clicker.Core;
using Microsoft.Win32;
using Lab4.Core;

namespace Clicker.App;

public partial class MainWindow : Window
{
    private static readonly BigNumber Zero = new("0");
    private readonly GameSession session = new();
    private readonly ISaveList<Player> playerSaver = new PlayerSaver();
    private string iconsFolder = Path.Combine(AppContext.BaseDirectory, "Assets", "icons");
    private string? displayedIconPath;
    private string? templateIconFolder;
    private bool initialized;
    private readonly Stopwatch clock = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Dictionary<Collectable, Button> sphereButtons = new();

    public MainWindow()
    {
        InitializeComponent();
        session.EnemySpawned += OnEnemySpawned;
        session.EnemyDamaged += OnEnemyDamaged;
        session.BonusSphereAdded += OnBonusSphereAdded;
        session.BonusSphereRemoved += OnBonusSphereRemoved;
        BonusScene.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnBonusSphereClick));
        timer.Tick += OnTick;
        Closed += OnClosed;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        Advance();
        RefreshGame();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        session.EnemySpawned -= OnEnemySpawned;
        session.EnemyDamaged -= OnEnemyDamaged;
        session.BonusSphereAdded -= OnBonusSphereAdded;
        session.BonusSphereRemoved -= OnBonusSphereRemoved;
        BonusScene.RemoveHandler(Button.ClickEvent, new RoutedEventHandler(OnBonusSphereClick));
        timer.Tick -= OnTick;
        timer.Stop();
        clock.Stop();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (initialized)
            return;

        initialized = true;
        LoadGame(Path.Combine(AppContext.BaseDirectory, "Assets", "templates", "enemies.lab4.json"));
    }

    private void LoadJson_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "JSON files (*.json)|*.json", CheckFileExists = true };
        if (dialog.ShowDialog(this) == true)
            LoadGame(dialog.FileName);
    }

    private void LoadGame(string path)
    {
        try
        {
            EnemyCatalog catalog = EnemyCatalog.LoadFromJson(path);
            templateIconFolder = Path.GetDirectoryName(path);
            session.LoadCatalog(catalog);
            SaveProgressButton.IsEnabled = true;
            LoadProgressButton.IsEnabled = true;
            clock.Restart();
            timer.Start();

            TemplatesValue.Text = $"{Path.GetFileName(path)} · {catalog.Count} шт.";
            TemplatesValue.ToolTip = path;
            RefreshGame();
            StatusText.Text = "Новая игра. Нажимай на противника, зарабатывай золото и улучшай урон.";
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        {
            StatusText.Text = "Не удалось загрузить шаблоны: " + exception.Message;
        }
        finally
        {
            templateIconFolder = null;
        }
    }

    private void SaveProgress_Click(object sender, RoutedEventArgs e)
    {
        if (!session.HasCatalog)
            return;

        var dialog = new SaveFileDialog { Filter = "JSON files (*.json)|*.json", DefaultExt = ".json",
            FileName = "progress.json" };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            playerSaver.Save(session.Player, dialog.FileName);
            StatusText.Text = "Прогресс сохранён.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = "Не удалось сохранить прогресс: " + exception.Message;
        }
    }

    private void LoadProgress_Click(object sender, RoutedEventArgs e)
    {
        if (!session.HasCatalog)
            return;

        var dialog = new OpenFileDialog { Filter = "JSON files (*.json)|*.json", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            Player player = playerSaver.Load(dialog.FileName);
            session.RestorePlayer(player);
            RefreshGame();
            StatusText.Text = "Прогресс загружен.";
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            StatusText.Text = "Не удалось загрузить прогресс: " + exception.Message;
        }
    }

    private void ChooseIcons_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Выбери папку с иконками противников" };
        if (dialog.ShowDialog(this) != true)
            return;

        iconsFolder = dialog.FolderName;
        displayedIconPath = null;
        if (session.HasCatalog)
            RefreshIcon(session.CurrentEnemy.IconName);
    }

    private void Attack_Click(object sender, RoutedEventArgs e)
    {
        if (!session.HasCatalog)
            return;

        Advance();
        session.Attack(out _);
        RefreshGame();
    }

    private void Upgrade_Click(object sender, RoutedEventArgs e)
    {
        if (!session.HasCatalog)
            return;

        Advance();
        bool upgraded = session.TryUpgrade();
        RefreshGame();
        StatusText.Text = upgraded ? "Урон улучшен!" : "Недостаточно золота для улучшения.";
    }

    private void RefreshGame()
    {
        if (!session.HasCatalog)
            return;

        Player player = session.Player;
        SetNumber(GoldValue, player.Gold);
        SetNumber(DamageValue, session.EffectiveDamage);
        SetNumber(LevelValue, player.Level);
        SetNumber(VictoriesValue, session.DefeatedEnemies);
        SetNumber(PriceValue, player.UpgradeCost);
        AttackButton.IsEnabled = session.CanAttack;
        CooldownValue.Text = $"Интервал атак: {session.EffectiveAttackInterval:F2} с\nДо атаки: {player.AttackCooldown.Remaining:F2} с";
        CooldownUpgradeButton.IsEnabled = player.CanUpgradeCooldown;
        CooldownUpgradeButton.Content = player.AttackInterval <= 0.1 ? "Максимальная скорость" : $"Ускорить за {FormatNumber(player.CooldownUpgradeCost)} золота";
        BonusValue.Text = session.Bonuses.Count == 0 ? "Нет активных бонусов" :
            string.Join("\n", session.Bonuses.Select(bonus => $"{bonus.Name}: {bonus.Remaining:F1} с"));
        UpgradeButton.IsEnabled = session.CanUpgrade;
        UpgradeHint.Text = session.CanUpgrade ? "Золота достаточно для покупки" : "Зарабатывай золото в боях";
    }

    private void OnEnemySpawned(object? sender, EnemyEventArgs e)
    {
        IEnemy enemy = e.Enemy;
        StageValue.Text = $"Этап {FormatNumber(e.Stage)}";
        StageValue.ToolTip = $"Этап {e.Stage}";
        EnemyNameText.Text = enemy.Name;
        EnemyNameText.ToolTip = enemy.Name;
        EnemyTypeText.Text = enemy.TypeDescription;
        RefreshEnemyHealth(enemy.Health, enemy.MaxHealth);
        EnemyRewardText.Text = $"Награда: {FormatNumber(enemy.GoldReward)} золота";
        EnemyRewardText.ToolTip = $"Награда: {enemy.GoldReward} золота";
        if (!e.IsReplacement)
        {
            if (templateIconFolder is { } folder && IsIconFileName(enemy.IconName) &&
                File.Exists(Path.Combine(folder, enemy.IconName)))
                iconsFolder = folder;
            displayedIconPath = null;
        }
        RefreshIcon(enemy.IconName);
    }

    private void OnEnemyDamaged(object? sender, EnemyDamagedEventArgs e)
    {
        RefreshEnemyHealth(e.RemainingHealth, e.Enemy.MaxHealth);
        EnemyTypeText.Text = e.Enemy.TypeDescription;
        StatusText.Text = e.IsDefeated
            ? $"Победа! Получено {FormatNumber(e.Reward)} золота. Появился следующий противник."
            : e.Damage > Zero
                ? $"Здоровье противника уменьшилось на {FormatNumber(e.Damage)}."
                : "Противник восстановил здоровье после удара.";
    }

    private void RefreshEnemyHealth(BigNumber health, BigNumber maxHealth)
    {
        EnemyHpText.Text = $"Здоровье: {FormatNumber(health)} / {FormatNumber(maxHealth)}";
        EnemyHpText.ToolTip = $"Здоровье: {health} / {maxHealth}";
        // В int переводится только шкала 0..1000, сами характеристики остаются BigNumber.
        BigNumber progress = health * 1000 / maxHealth;
        EnemyHpBar.Value = int.Parse(progress.ToString(), CultureInfo.InvariantCulture);
    }

    private void Advance()
    {
        double elapsed = clock.Elapsed.TotalSeconds;
        clock.Restart();
        session.Update(elapsed);
    }

    private void CooldownUpgrade_Click(object sender, RoutedEventArgs e)
    {
        if (!session.HasCatalog) return;
        Advance();
        bool upgraded = session.Player.TryUpgradeCooldown();
        RefreshGame();
        StatusText.Text = upgraded ? "Интервал следующих атак уменьшен." : "Улучшение недоступно.";
    }

    private void OnBonusSphereAdded(object? sender, BonusSphereEventArgs e)
    {
        Collectable sphere = e.Sphere;
        var button = new Button { Content = sphere.Label, Width = sphere.Radius * 2, Height = sphere.Radius * 2,
            Padding = new Thickness(0), Background = (Brush)new BrushConverter().ConvertFromString(sphere.Color)!,
            Foreground = Brushes.White, ToolTip = "Собрать бонус " + sphere.Label, Tag = sphere };
        // Круглая форма для каждой сферы; элемент остаётся доступной с клавиатуры кнопкой.
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(sphere.Radius));
        border.SetValue(Border.BackgroundProperty, button.Background);
        border.SetValue(Border.BorderBrushProperty, Brushes.White);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(2));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(content);
        button.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
        button.Clip = new EllipseGeometry(new Point(sphere.Radius, sphere.Radius), sphere.Radius, sphere.Radius);
        Canvas.SetLeft(button, sphere.X - sphere.Radius);
        Canvas.SetTop(button, sphere.Y - sphere.Radius);
        sphereButtons.Add(sphere, button);
        BonusScene.Children.Add(button);
    }

    private void OnBonusSphereRemoved(object? sender, BonusSphereEventArgs e)
    {
        if (sphereButtons.Remove(e.Sphere, out var button))
            BonusScene.Children.Remove(button);
    }

    private void OnBonusSphereClick(object sender, RoutedEventArgs e)
    {
        if (e.Source is not Button { Tag: Collectable sphere }) return;
        Advance();
        if (session.BonusController.Collect(sphere))
            StatusText.Text = "Бонус собран: " + sphere.Label;
        e.Handled = true;
        RefreshGame();
    }

    private void RefreshIcon(string iconName)
    {
        string? path = IsIconFileName(iconName) ? Path.Combine(iconsFolder, iconName) : null;
        if (path is not null && string.Equals(displayedIconPath, path, StringComparison.OrdinalIgnoreCase))
            return;

        displayedIconPath = path;
        EnemyImage.Source = null;
        MissingIcon.Visibility = Visibility.Visible;
        IconHint.Text = "Иконка не найдена. Выбери папку иконок; кнопка атаки работает и без изображения.";
        try
        {
            if (path is null || !File.Exists(path))
                return;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 512;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            EnemyImage.Source = bitmap;
            MissingIcon.Visibility = Visibility.Collapsed;
            IconHint.Text = "Нажимай на иконку, чтобы атаковать";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            ArgumentException or NotSupportedException or FormatException)
        {
            IconHint.Text = "Иконка не читается. Выбери другую папку иконок; атака доступна без изображения.";
        }
    }

    private static bool IsIconFileName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name == Path.GetFileName(name) &&
        name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    private static void SetNumber(TextBlock target, BigNumber value)
    {
        target.Text = FormatNumber(value);
        target.ToolTip = value.ToString();
    }

    private static string FormatNumber(BigNumber value)
    {
        string text = value.ToString();
        return text.Length <= 9 ? text : $"{text[0]}.{text.Substring(1, 2)}e{text.Length - 1}";
    }
}
