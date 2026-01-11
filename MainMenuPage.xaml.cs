using System;
using System.Windows;
using System.Windows.Controls;

namespace UGRacing.SolidWorksAddIn
{
    /// <summary>
    /// Interaction logic for MainMenuView.xaml
    /// </summary>
    public partial class MainMenuView : UserControl
    {
        public event EventHandler NavigateToDesignVault;
        public event EventHandler NavigateToForum;

        public MainMenuView()
        {
            InitializeComponent();
        }

        private void DesignVaultButton_Click(object sender, RoutedEventArgs e)
        {
            NavigateToDesignVault?.Invoke(this, EventArgs.Empty);
        }

        private void ForumButton_Click(object sender, RoutedEventArgs e)
        {
            NavigateToForum?.Invoke(this, EventArgs.Empty);
        }
    }
}