using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Lab4.Core;

namespace laba_1
{
    public partial class MainWindow : Window
    {
        private List<EnemyIcon> enemyIcons = new List<EnemyIcon>();
        private EnemyIcon? selectedIcon;
        private CEnemyTemplateList enemyList = new CEnemyTemplateList();

        public MainWindow()
        {
            InitializeComponent();
        }

        // ---------- Иконки ----------

        private void ChooseFolderButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            if (dlg.ShowDialog() == true)
            {
                LoadIconsFromFolder(dlg.FolderName);
            }
        }

        public void LoadIconsFromFolder(string path)
        {
            enemyIcons.Clear();
            IconsListBox.Items.Clear();
            selectedIcon = null;
            SelectedIconTextBlock.Text = "—";

            string[] extensions = { ".png", ".jpg", ".jpeg" };
            var files = Directory.GetFiles(path)
                .Where(f => extensions.Contains(Path.GetExtension(f).ToLower()))
                .ToList();

            foreach (string file in files)
            {
                var icon = new EnemyIcon
                {
                    Name = Path.GetFileName(file),
                    ImagePath = file
                };
                enemyIcons.Add(icon);

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(file, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 128;
                bitmap.EndInit();

                var image = new Image
                {
                    Source = bitmap,
                    Width = 64,
                    Height = 64,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(5),
                    Tag = icon
                };
                IconsListBox.Items.Add(image);
            }
        }

        private void IconsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IconsListBox.SelectedItem is Image image && image.Tag is EnemyIcon icon)
            {
                selectedIcon = icon;
                SelectedIconTextBlock.Text = icon.Name;
            }
        }

        // ---------- Противники ----------

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            string name = NameTextBox.Text.Trim();
            if (name == "")
            {
                MessageBox.Show("Введи имя противника.");
                return;
            }
            if (enemyList.GetEnemyByName(name) != null)
            {
                MessageBox.Show("Противник с таким именем уже есть.");
                return;
            }
            if (selectedIcon == null)
            {
                MessageBox.Show("Выбери иконку в сетке.");
                return;
            }

            if (!IsUnsignedInteger(BaseLifeTextBox.Text.Trim()) ||
                !IsUnsignedInteger(BaseGoldTextBox.Text.Trim()))
            {
                MessageBox.Show("Здоровье и золото должны быть целыми числами не меньше 0.");
                return;
            }
            if (!TryParseModifier(LifeModifierTextBox.Text, out decimal lifeModifier) || lifeModifier < 0 ||
                !TryParseModifier(GoldModifierTextBox.Text, out decimal goldModifier) || goldModifier < 0)
            {
                MessageBox.Show("Модификаторы должны быть числами не меньше 0.");
                return;
            }
            if (!TryParseDouble(SpawnChanceTextBox.Text, out double spawnChance) ||
                !double.IsFinite(spawnChance) || spawnChance < 0 || spawnChance > 100)
            {
                MessageBox.Show("Шанс появления должен быть числом от 0 до 100.");
                return;
            }

            CEnemyTemplate enemy;
            switch (EnemyTypeBox.SelectedIndex)
            {
                case 1:
                    if (!int.TryParse(SpecialPropertyBox.Text, out int armor) || armor is < 0 or > 99)
                    {
                        MessageBox.Show("Укажи броню от 0 до 99%.");
                        return;
                    }
                    enemy = new CArmoredEnemyTemplate { Armor = armor };
                    break;
                case 2:
                    if (!int.TryParse(SpecialPropertyBox.Text, out int healing) || healing is < 1 or > 100)
                    {
                        MessageBox.Show("Укажи лечение от 1 до 100%.");
                        return;
                    }
                    enemy = new CHealingEnemyTemplate { HealingPercent = healing };
                    break;
                default:
                    enemy = new CNormalEnemyTemplate();
                    break;
            }

            enemy.Name = name;
            enemy.IconName = selectedIcon.Name;
            enemy.BaseLife = BaseLifeTextBox.Text.Trim();
            enemy.BaseGold = BaseGoldTextBox.Text.Trim();
            enemy.LifeModifier = lifeModifier;
            enemy.GoldModifier = goldModifier;
            enemy.SpawnChance = spawnChance;
            enemyList.AddEnemy(enemy);

            RefreshEnemiesList();
            NameTextBox.Clear();
        }

        private void EnemyTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SpecialPropertyPanel is null)
                return;

            SpecialPropertyPanel.Visibility = EnemyTypeBox.SelectedIndex == 0
                ? Visibility.Collapsed
                : Visibility.Visible;
            SpecialPropertyLabel.Text = EnemyTypeBox.SelectedIndex == 1 ? "Броня, %" : "Лечение, %";
            SpecialPropertyBox.Text = "25";
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            int index = EnemiesListBox.SelectedIndex;
            if (index < 0)
            {
                MessageBox.Show("Выбери противника в списке.");
                return;
            }

            enemyList.DeleteEnemyByIndex(index);
            RefreshEnemiesList();
        }

        private void EnemiesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int index = EnemiesListBox.SelectedIndex;
            if (index < 0)
            {
                EnemyInfoTextBlock.Text = "";
                return;
            }

            CEnemyTemplate enemy = enemyList.GetEnemyByIndex(index);
            string type = enemy switch
            {
                CArmoredEnemyTemplate armored => $"Бронированный · броня {armored.Armor}%",
                CHealingEnemyTemplate healing => $"Лечащийся · лечение {healing.HealingPercent}%",
                _ => "Обычный"
            };
            EnemyInfoTextBlock.Text =
                $"{type}\n" +
                $"Иконка: {enemy.IconName}\n" +
                $"Здоровье: {enemy.BaseLife} (x{enemy.LifeModifier})\n" +
                $"Золото: {enemy.BaseGold} (x{enemy.GoldModifier})\n" +
                $"Шанс появления: {enemy.SpawnChance}%";
        }

        // ListBox только отображает данные, хранит их CEnemyTemplateList
        private void RefreshEnemiesList()
        {
            EnemiesListBox.ItemsSource = null;
            EnemiesListBox.ItemsSource = enemyList.GetListOfEnemyNames();
            EnemyInfoTextBlock.Text = "";
        }

        // ---------- JSON ----------

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                FileName = "enemies",
                DefaultExt = ".json",
                Filter = "JSON files (*.json)|*.json"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    enemyList.SaveToJson(dlg.FileName);
                    MessageBox.Show("Список сохранён.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось сохранить: " + ex.Message);
                }
            }
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                DefaultExt = ".json",
                Filter = "JSON files (*.json)|*.json"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    enemyList.LoadFromJson(dlg.FileName);
                    RefreshEnemiesList();
                }
                catch (Exception ex)
                {
                    // битый или чужой JSON: список при этом остаётся прежним
                    MessageBox.Show("Не удалось загрузить файл: " + ex.Message);
                }
            }
        }

        // ---------- Вспомогательное ----------

        private static bool IsUnsignedInteger(string text) =>
            text.Length > 0 && text.All(c => c is >= '0' and <= '9');

        private static bool TryParseModifier(string text, out decimal value) =>
            decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        // принимает и запятую, и точку
        private static bool TryParseDouble(string text, out double value)
        {
            return double.TryParse(text.Trim().Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}