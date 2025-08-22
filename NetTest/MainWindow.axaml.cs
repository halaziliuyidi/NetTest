using Avalonia.Controls;
using Avalonia.Input;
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

        private void OnWindowPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            // 检查点击的元素是否是测试结果列表或其子元素
            var hitTest = e.Source as Control;
            var isListBoxOrChild = false;

            // 向上遍历视觉树，检查是否点击在 ListBox 内
            while (hitTest != null)
            {
                if (hitTest is ListBox)
                {
                    isListBoxOrChild = true;
                    break;
                }
                hitTest = hitTest.Parent as Control;
            }

            // 如果点击的不是测试结果列表，则取消选中状态
            if (!isListBoxOrChild && DataContext is MainViewModel viewModel)
            {
                viewModel.SelectedTestResult = null;
            }
        }
    }
}