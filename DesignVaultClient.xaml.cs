using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.ComponentModel;

namespace UGRacing.SolidWorksAddIn
{
    public partial class DesignVaultClient : UserControl
    {
        private const string FILESHARE_LOCATION = @"S:\UGR\UGR-DesignVault";
        private const string VERSION_NUMBER = "004.100.000";
        private const int CHAR_MAX = 22;

        public DesignVaultClient()
        {
            InitializeComponent();

            // Only run initialization code when not in design mode
            if (!DesignerProperties.GetIsInDesignMode(this))
            {
                Loaded += DesignVaultClient_Loaded;
            }
        }

        private void DesignVaultClient_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCars();
            CheckVersion();
        }

        private void CheckVersion()
        {
            try
            {
                string versionFilePath = Path.Combine(FILESHARE_LOCATION,
                    @"Background [DO NOT OPEN]\Text Documents\version_number.txt");

                if (File.Exists(versionFilePath))
                {
                    string fileVersion = File.ReadAllText(versionFilePath).Trim();
                    if (fileVersion != VERSION_NUMBER)
                    {
                        MessageBox.Show(
                            $"Expected version: {fileVersion}\n" +
                            $"Found version: {VERSION_NUMBER}\n\n" +
                            "Please try again in 5mins (Noah is realistically stressing atm).",
                            "Version Mismatch Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error checking version: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadCars()
        {
            try
            {
                var cars = GetValidCarFolders(FILESHARE_LOCATION);
                CarComboBox.ItemsSource = cars;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading cars: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<string> GetValidCarFolders(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                    return new List<string>();

                var folders = Directory.GetDirectories(path)
                    .Select(d => new DirectoryInfo(d).Name)
                    .Where(name => Regex.IsMatch(name, @"^UGRX?\d{2}$"))
                    .OrderBy(name => name)
                    .ToList();

                return folders;
            }
            catch (Exception e)
            {
                Debug.WriteLine($"Error reading {path}: {e.Message}");
                return new List<string>();
            }
        }

        private List<string> GetFolderNames(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                    return new List<string>();

                return Directory.GetDirectories(path)
                    .Select(d => new DirectoryInfo(d).Name)
                    .ToList();
            }
            catch (Exception e)
            {
                Debug.WriteLine($"Error reading {path}: {e.Message}");
                return new List<string>();
            }
        }

        private void CarComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Prevent running in design mode
            if (DesignerProperties.GetIsInDesignMode(this))
                return;

            if (CarComboBox.SelectedItem == null)
            {
                ItemTypeComboBox.ItemsSource = null;
                return;
            }

            string selectedCar = CarComboBox.SelectedItem.ToString();
            string basePath = Path.Combine(FILESHARE_LOCATION, selectedCar);
            string assembliesPath = Path.Combine(basePath, $"{selectedCar} Assemblies");
            string componentsPath = Path.Combine(basePath, $"{selectedCar} Components");

            var assemblies = GetFolderNames(assembliesPath);
            var components = GetFolderNames(componentsPath);
            var allItems = assemblies.Concat(components).ToList();

            var pattern = new Regex(@"^[A-Z0-9]{3} - .+$");
            var validItems = allItems.Where(f => pattern.IsMatch(f))
                                     .OrderBy(f => f)
                                     .ToList();

            ItemTypeComboBox.ItemsSource = validItems;
            ItemTypeComboBox.SelectedIndex = -1;
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            // Validate inputs
            if (CarComboBox.SelectedItem == null ||
                ItemTypeComboBox.SelectedItem == null ||
                string.IsNullOrWhiteSpace(DescriptionTextBox.Text))
            {
                MessageBox.Show("Please fill out all fields.", "Missing Info",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string car = CarComboBox.SelectedItem.ToString();
            string itemType = ItemTypeComboBox.SelectedItem.ToString();
            string description = DescriptionTextBox.Text.Trim().ToUpper();
            bool handed = HandedCheckBox.IsChecked ?? false;

            string prefix = itemType.Substring(0, 3).ToUpper();
            string basePath = Path.Combine(FILESHARE_LOCATION, car);

            // Find target path
            string assembliesPath = Path.Combine(basePath, $"{car} Assemblies", itemType);
            string componentsPath = Path.Combine(basePath, $"{car} Components", itemType);

            string targetBasePath;
            if (Directory.Exists(assembliesPath))
                targetBasePath = assembliesPath;
            else if (Directory.Exists(componentsPath))
                targetBasePath = componentsPath;
            else
            {
                MessageBox.Show("Item type folder not found.", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Show confirmation dialog
            ShowConfirmationDialog(car, prefix, description, handed, targetBasePath);
        }

        private void ShowConfirmationDialog(string car, string prefix, string description,
            bool handed, string targetBasePath)
        {
            string previewBase = $"{car}-{prefix}-XXXXX - {description}";
            string previewVersion = $"{car}-{prefix}-XXXXX-001 - {description}";

            string message = "You're about to create the following item(s):\n\n";

            if (handed)
            {
                message += $"{previewVersion} (LHS)\n";
                message += $"{previewVersion} (RHS)";
            }
            else
            {
                message += previewVersion;
            }

            var result = MessageBox.Show(message, "Confirm Item Creation",
                MessageBoxButton.OKCancel, MessageBoxImage.Question);

            if (result == MessageBoxResult.OK)
            {
                CreateFolders(car, prefix, description, handed, targetBasePath, openAfter: false);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            // Navigate back to main menu
            var parent = this.Parent;
            while (parent != null && !(parent is UGRTaskPane))
            {
                parent = LogicalTreeHelper.GetParent(parent);
            }

            if (parent is UGRTaskPane taskPane)
            {
                // Use reflection to call the private ShowMainMenu method
                var method = taskPane.GetType().GetMethod("ShowMainMenu",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                method?.Invoke(taskPane, null);
            }
        }

        private void CreateFolders(string car, string prefix, string description,
            bool handed, string targetBasePath, bool openAfter)
        {
            try
            {
                // Get existing serials
                var existingFolders = GetFolderNames(targetBasePath);
                var serialPattern = new Regex($@"{Regex.Escape(car)}-{Regex.Escape(prefix)}-(\d{{5}})");
                var usedSerials = existingFolders
                    .Select(f => serialPattern.Match(f))
                    .Where(m => m.Success)
                    .Select(m => int.Parse(m.Groups[1].Value))
                    .OrderBy(s => s)
                    .ToList();

                List<(string baseFolder, string versionFolder)> foldersToCreate;
                string openPath = "";

                if (handed)
                {
                    // Find next available odd/even pair
                    int lhsSerial = 1;
                    int rhsSerial = 2;

                    for (int i = 1; i < 99999; i += 2)
                    {
                        if (!usedSerials.Contains(i) && !usedSerials.Contains(i + 1))
                        {
                            lhsSerial = i;
                            rhsSerial = i + 1;
                            break;
                        }
                    }

                    string serialStrLhs = lhsSerial.ToString("D5");
                    string serialStrRhs = rhsSerial.ToString("D5");

                    string baseLhs = $"{car}-{prefix}-{serialStrLhs} - {description} (LHS)";
                    string baseRhs = $"{car}-{prefix}-{serialStrRhs} - {description} (RHS)";
                    string versionLhs = $"{car}-{prefix}-{serialStrLhs}-001 - {description} (LHS)";
                    string versionRhs = $"{car}-{prefix}-{serialStrRhs}-001 - {description} (RHS)";

                    foldersToCreate = new List<(string, string)>
                    {
                        (baseLhs, versionLhs),
                        (baseRhs, versionRhs)
                    };

                    openPath = Path.Combine(targetBasePath, baseLhs);
                }
                else
                {
                    int lastUsed = usedSerials.Any() ? usedSerials.Max() : 0;
                    int nextSerial = (lastUsed % 2 == 0) ? lastUsed + 1 : lastUsed + 2;
                    string serialStr = nextSerial.ToString("D5");

                    string baseName = $"{car}-{prefix}-{serialStr} - {description}";
                    string versionName = $"{car}-{prefix}-{serialStr}-001 - {description}";

                    foldersToCreate = new List<(string, string)> { (baseName, versionName) };
                    openPath = Path.Combine(targetBasePath, baseName);
                }

                // Create folders
                foreach (var (baseFolder, versionFolder) in foldersToCreate)
                {
                    string parentPath = Path.Combine(targetBasePath, baseFolder);
                    string versionPath = Path.Combine(parentPath, versionFolder);

                    Directory.CreateDirectory(parentPath);
                    Directory.CreateDirectory(versionPath);

                    // Create subfolders for components
                    if (prefix.EndsWith("C"))
                    {
                        string[] subfolders = { "Other" };
                        foreach (var subfolder in subfolders)
                        {
                            Directory.CreateDirectory(Path.Combine(versionPath, subfolder));
                        }
                    }
                }

                MessageBox.Show($"{foldersToCreate.Count} item(s) created successfully.",
                    "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                if (openAfter && Directory.Exists(openPath))
                {
                    Process.Start("explorer.exe", openPath);
                }

                // Clear form
                CarComboBox.SelectedIndex = -1;
                ItemTypeComboBox.SelectedIndex = -1;
                DescriptionTextBox.Clear();
                HandedCheckBox.IsChecked = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}