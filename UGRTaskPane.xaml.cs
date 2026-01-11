using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace UGRacing.SolidWorksAddIn
{
    /// <summary>
    /// Interaction logic for UGRTaskPane.xaml
    /// </summary>
    public partial class UGRTaskPane : UserControl
    {
        private MainMenuView mainMenuView;

        public UGRTaskPane()
        {
            InitializeComponent();

            // Show main menu on startup
            ShowMainMenu();
        }

        private void ShowMainMenu()
        {
            if (mainMenuView == null)
            {
                mainMenuView = new MainMenuView();
                mainMenuView.NavigateToDesignVault += OnNavigateToDesignVault;
                mainMenuView.NavigateToForum += OnNavigateToForum;
            }
            ContentArea.Content = mainMenuView;
        }

        private void OnNavigateToDesignVault(object sender, EventArgs e)
        {
            // Navigate to Design Vault
            var designVaultView = new DesignVaultClient();
            ContentArea.Content = designVaultView;
        }

        private void OnNavigateToForum(object sender, EventArgs e)
        {
            // Open forum in browser
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://www.ugracing.co.uk/forum/",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open browser: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
}