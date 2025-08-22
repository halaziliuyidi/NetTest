using Avalonia.Controls;
using NetTest.ViewModels;
using System;

namespace NetTest
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            try
            {
                InitializeComponent();
                DataContext = new MainViewModel();
            }
            catch (Exception ex)
            {
                // 记录异常详细信息
                Console.WriteLine($"MainWindow初始化错误: {ex}");
                throw;
            }
        }
    }
}