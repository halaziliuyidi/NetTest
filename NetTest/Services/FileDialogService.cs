using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace NetTest.Services
{
    public interface IFileDialogService
    {
        Task<string?> ShowSaveFileDialogAsync(string defaultFileName, string title = "保存文件");
        Task<string?> ShowOpenFileDialogAsync(string title = "选择文件");
    }

    public class FileDialogService : IFileDialogService
    {
        private static TopLevel? GetTopLevel()
        {
            return TopLevel.GetTopLevel(Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow : null);
        }

        public async Task<string?> ShowSaveFileDialogAsync(string defaultFileName, string title = "保存文件")
        {
            var topLevel = GetTopLevel();
            if (topLevel?.StorageProvider == null)
                return null;

            var fileTypeChoices = new List<FilePickerFileType>
            {
                new("JSON 文件") { Patterns = new[] { "*.json" } },
                new("文本文件") { Patterns = new[] { "*.txt" } },
                new("所有文件") { Patterns = new[] { "*.*" } }
            };

            var options = new FilePickerSaveOptions
            {
                Title = title,
                SuggestedFileName = defaultFileName,
                FileTypeChoices = fileTypeChoices,
                ShowOverwritePrompt = true
            };

            var result = await topLevel.StorageProvider.SaveFilePickerAsync(options);
            return result?.Path.LocalPath;
        }

        public async Task<string?> ShowOpenFileDialogAsync(string title = "选择文件")
        {
            var topLevel = GetTopLevel();
            if (topLevel?.StorageProvider == null)
                return null;

            var fileTypeChoices = new List<FilePickerFileType>
            {
                new("JSON 文件") { Patterns = new[] { "*.json" } },
                new("文本文件") { Patterns = new[] { "*.txt" } },
                new("所有文件") { Patterns = new[] { "*.*" } }
            };

            var options = new FilePickerOpenOptions
            {
                Title = title,
                FileTypeFilter = fileTypeChoices,
                AllowMultiple = false
            };

            var result = await topLevel.StorageProvider.OpenFilePickerAsync(options);
            return result.Count > 0 ? result[0].Path.LocalPath : null;
        }
    }
}
