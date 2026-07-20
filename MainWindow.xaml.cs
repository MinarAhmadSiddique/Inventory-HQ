using InventoryHQ.Views;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace InventoryHQ
{
    public partial class MainWindow : Window
    {
        private readonly DashBoardView _dashboard = new DashBoardView();
        private readonly ItemsView _items = new ItemsView();
        private readonly SalesView _sales = new SalesView();
        private readonly ToolsView _tools = new ToolsView();
        private readonly EmployeesView _employees = new EmployeesView();

        public MainWindow()
        {
            InitializeComponent();

            MainContent.Content = _dashboard;
        }

        private void Nav_Dashboard(object sender, RoutedEventArgs e)
            => MainContent.Content = _dashboard;

        private void Nav_Items(object sender, RoutedEventArgs e)
            => MainContent.Content = _items;

        private void Nav_Sales(object sender, RoutedEventArgs e)
            => MainContent.Content = _sales;

        private void Nav_Tools(object sender, RoutedEventArgs e)
            => MainContent.Content = _tools;

        private void Nav_Employees(object sender, RoutedEventArgs e)
            => MainContent.Content = _employees;
    }
}