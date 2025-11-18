using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;

namespace HazeFrame2Video_WPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ObservableCollection<ImageFileInfo> _imageFilesCollection = new ObservableCollection<ImageFileInfo>();
        private ListCollectionView _imagesView;
        private string selectedFolder = string.Empty;
        private string _currentSortProperty = "Index";
        private ListSortDirection _currentSortDirection = ListSortDirection.Ascending;
        private string _lastExportedFilePath = string.Empty;
        private string _lastSelectedFolder = string.Empty;
        public MainWindow()
        {
            InitializeComponent();

            // 初始化排序视图
            _imagesView = new ListCollectionView(_imageFilesCollection);
            FileListView.ItemsSource = _imagesView;
            
            // 默认按序号排序
            ApplySorting("Index", ListSortDirection.Ascending);

            // 初始化打开文件夹按钮状态
            OpenFolder.IsEnabled = false;

            // 窗口加载时更新按钮状态
            UpdateButtonStates();


        }
        private void mainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateEstimation();
            
        }   
        private void UpdateButtonStates()
        {
            // 当有图片文件时启用创建视频按钮，否则禁用
            CreateVideoButton.IsEnabled = _imageFilesCollection.Count > 0;

            // 只有当有导出文件时才启用打开文件夹按钮
            OpenFolder.IsEnabled = !string.IsNullOrEmpty(_lastExportedFilePath) && File.Exists(_lastExportedFilePath);

            // 可选：根据按钮状态改变外观提示
            if (CreateVideoButton.IsEnabled)
            {
                CreateVideoButton.Background = System.Windows.Media.Brushes.AliceBlue;
                CreateVideoButton.Foreground = System.Windows.Media.Brushes.Black;
                CreateVideoButton.Content = "🎬创建视频";
            }
            else
            {
                CreateVideoButton.Background = System.Windows.Media.Brushes.LightGray;
                CreateVideoButton.Foreground = System.Windows.Media.Brushes.Gray;
                CreateVideoButton.Content = "🎬创建视频 (请先选择图片)";
            }

            if (OpenFolder.IsEnabled)
            {
                OpenFolder.Background = System.Windows.Media.Brushes.AliceBlue;
                OpenFolder.Foreground = System.Windows.Media.Brushes.Black;
                OpenFolder.Content = "📂";
            }
            else
            {
                OpenFolder.Background = System.Windows.Media.Brushes.LightGray;
                OpenFolder.Foreground = System.Windows.Media.Brushes.Gray;
                OpenFolder.Content = "📂";
            }
        }
        private void SelectFolderButton_Click(object sender, RoutedEventArgs e)
        {
            using (System.Windows.Forms.FolderBrowserDialog dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "选择包含图片的文件夹";
                dialog.ShowNewFolderButton = true;

                // 如果有记忆的源文件夹就使用，否则使用系统默认
                if (!string.IsNullOrEmpty(_lastSelectedFolder) && Directory.Exists(_lastSelectedFolder))
                {
                    dialog.SelectedPath = _lastSelectedFolder;
                }
                // 如果_lastSelectedFolder为空，对话框会从默认位置开始（通常是桌面或文档）

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    // 更新源文件夹记忆
                    _lastSelectedFolder = dialog.SelectedPath;
                    LoadImagesFromFolder(dialog.SelectedPath);
                }
            }
        }

        private void Window_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                string folderPath = string.Empty;

                if (files.Length == 1 && Directory.Exists(files[0]))
                {
                    folderPath = files[0];
                }
                else
                {
                    folderPath = Path.GetDirectoryName(files[0]);
                }

                if (!string.IsNullOrEmpty(folderPath) && Directory.Exists(folderPath))
                {
                    // 更新源文件夹记忆
                    _lastSelectedFolder = folderPath;
                    ClearExportState();
                    LoadImagesFromFolder(folderPath);
                }
            }
        }

        private async void LoadImagesFromFolder(string folderPath)
        {
            try
            {
                selectedFolder = folderPath;
                StatusText.Text = "正在加载图片...";

                ClearExportState();

                _imageFilesCollection.Clear();

                string[] imageExtensions = { "*.jpg", "*.jpeg", "*.png", "*.bmp", "*.tiff", "*.tif" };
                var files = new List<string>();

                foreach (string extension in imageExtensions)
                {
                    files.AddRange(Directory.GetFiles(folderPath, extension));
                }

                // 按文件名排序
                files = files.OrderBy(f => f).ToList();

                // 异步加载图片信息
                await Task.Run(() =>
                {
                    int index = 1;
                    foreach (string file in files)
                    {
                        var imageInfo = CreateImageFileInfo(file, index);
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            _imageFilesCollection.Add(imageInfo);
                        });
                        index++;
                    }
                });

                // 重新应用当前排序
                ApplySorting(_currentSortProperty, _currentSortDirection);

                DropAreaText.Text = $"已选择文件夹: {Path.GetFileName(folderPath)} ({_imageFilesCollection.Count} 张图片)";
                StatusText.Text = $"加载完成，共 {_imageFilesCollection.Count} 张图片";
                UpdateEstimation();
                // 更新按钮状态
                UpdateButtonStates();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载图片时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "加载失败，请重试";
                // 恢复默认提示文字
                DropAreaText.Text = "拖放文件夹或点击选择";

                // 确保按钮状态正确
                UpdateButtonStates();
            }
        }
        private void ClearExportState()
        {
            _lastExportedFilePath = string.Empty;
            ProgressBar.Value = 0;
            OpenFolder.IsEnabled = false;
            UpdateEstimation();
        }
        private ImageFileInfo CreateImageFileInfo(string filePath, int index)
        {
            var info = new ImageFileInfo
            {
                FilePath = filePath,
                FileName = Path.GetFileName(filePath),
                Index = index,
                Width = 0,
                Height = 0,
                Dimensions = "加载中..."
            };

            try
            {
                var fileInfo = new FileInfo(filePath);
                info.FileSizeBytes = fileInfo.Length;
                info.FileSize = FormatFileSize(fileInfo.Length);

                // 加载图片尺寸
                using (var bitmap = new Bitmap(filePath))
                {
                    info.Width = bitmap.Width;
                    info.Height = bitmap.Height;
                    info.Dimensions = $"{bitmap.Width} × {bitmap.Height}";
                }

                // 创建缩略图
                info.Thumbnail = CreateThumbnail(filePath);
            }
            catch (Exception ex)
            {
                info.Dimensions = "无法读取";
                info.FileSize = "未知";
                Console.WriteLine($"加载图片信息失败 {filePath}: {ex.Message}");
            }

            return info;
        }

        private BitmapImage CreateThumbnail(string filePath)
        {
            try
            {
                var bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.UriSource = new Uri(filePath);
                bitmapImage.DecodePixelWidth = 80;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                bitmapImage.Freeze();
                return bitmapImage;
            }
            catch
            {
                // 返回null，XAML中会显示空白
                return null;
            }
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            int order = 0;
            double len = bytes;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        // 列标题点击排序
        private void SortColumn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is GridViewColumnHeader header && header.Tag != null)
            {
                string sortBy = header.Tag.ToString();

                // 如果点击的是当前排序列，则切换方向
                if (_currentSortProperty == sortBy)
                {
                    _currentSortDirection = _currentSortDirection == ListSortDirection.Ascending
                        ? ListSortDirection.Descending
                        : ListSortDirection.Ascending;
                }
                else
                {
                    // 新的排序列，默认升序
                    _currentSortProperty = sortBy;
                    _currentSortDirection = ListSortDirection.Ascending;
                }

                ApplySorting(_currentSortProperty, _currentSortDirection);
            }
        }

        private void ApplySorting(string propertyName, ListSortDirection direction)
        {
            _imagesView.SortDescriptions.Clear();
            _imagesView.SortDescriptions.Add(new SortDescription(propertyName, direction));
            _currentSortProperty = propertyName;
            _currentSortDirection = direction;

            // 更新状态栏显示当前排序方式
            string directionText = direction == ListSortDirection.Ascending ? "升序" : "降序";
            string propertyText = GetPropertyDisplayName(propertyName);
            StatusText.Text = $"按{propertyText}{directionText}排序";
        }

        private string GetPropertyDisplayName(string propertyName)
        {
            switch (propertyName)
            {
                case "FileName": return "文件名";
                case "Dimensions": return "尺寸";
                case "FileSizeBytes": return "文件大小";
                case "Index": return "序号";
                default: return propertyName;
            }
        }

        // 右键菜单功能
        private void MenuItem_ShowInExplorer(object sender, RoutedEventArgs e)
        {
            if (FileListView.SelectedItem is ImageFileInfo selectedFile)
            {
                try
                {
                    Process.Start("explorer.exe", $"/select,\"{selectedFile.FilePath}\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"无法在资源管理器中显示: {ex.Message}", "错误",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void MenuItem_RemoveFile(object sender, RoutedEventArgs e)
        {
            if (FileListView.SelectedItem is ImageFileInfo selectedFile)
            {
                _imageFilesCollection.Remove(selectedFile);
                UpdateEstimation();
                StatusText.Text = $"已移除文件: {selectedFile.FileName}";
            }
        }

        // 右键菜单排序选项
        private void MenuItem_SortByNameAsc(object sender, RoutedEventArgs e)
        {
            ApplySorting("FileName", ListSortDirection.Ascending);
        }

        private void MenuItem_SortByNameDesc(object sender, RoutedEventArgs e)
        {
            ApplySorting("FileName", ListSortDirection.Descending);
        }

        private void MenuItem_SortByIndexAsc(object sender, RoutedEventArgs e)
        {
            ApplySorting("Index", ListSortDirection.Ascending);
        }

        private void MenuItem_SortByIndexDesc(object sender, RoutedEventArgs e)
        {
            ApplySorting("Index", ListSortDirection.Descending);
        }
        private bool IsControlsInitialized()
        {
            return DurationText != null &&
                   FileSizeText != null &&
                   ResolutionInfoText != null &&
                   FrameCountText != null;
        }
        // 原有的其他方法保持不变
        private void UpdateEstimation()
        {
            // 安全检查
            if (!IsControlsInitialized())
            {
                return;
            }
            if (_imageFilesCollection.Count == 0)
            {
                DurationText.Text = "预估时长: --";
                FileSizeText.Text = "预估大小: --";
                ResolutionInfoText.Text = "分辨率: --";
                FrameCountText.Text = "总帧数: --";
                return;
            }

            try
            {
                // 安全地获取第一张图片
                var firstImage = _imageFilesCollection.FirstOrDefault();
                if (firstImage == null)
                {
                    ShowDefaultEstimation();
                    return;
                }

                // 检查图片信息是否已加载完成
                if (firstImage.Width == 0 || firstImage.Height == 0 || string.IsNullOrEmpty(firstImage.Dimensions))
                {
                    // 图片信息还在加载中，显示基础信息
                    ResolutionInfoText.Text = "分辨率: 加载中...";

                    double frameRate = GetSelectedFrameRate();
                    double duration = _imageFilesCollection.Count / frameRate;
                    DurationText.Text = $"预估时长: {duration:F1} 秒";
                    FileSizeText.Text = "预估大小: 计算中...";
                    FrameCountText.Text = $"总帧数: {_imageFilesCollection.Count}";
                }
                else
                {
                    // 图片信息已加载完成，显示完整信息
                    ResolutionInfoText.Text = $"分辨率: {firstImage.Width} × {firstImage.Height}";

                    double frameRate = GetSelectedFrameRate();
                    double duration = _imageFilesCollection.Count / frameRate;
                    DurationText.Text = $"预估时长: {duration:F1} 秒";

                    double estimatedSizeMB = EstimateFileSize(duration, firstImage.Width, firstImage.Height);
                    FileSizeText.Text = $"预估大小: {estimatedSizeMB:F1} MB";

                    FrameCountText.Text = $"总帧数: {_imageFilesCollection.Count}";
                }
            }
            catch (Exception ex)
            {
                // 记录错误但不影响用户体验
                Console.WriteLine($"更新预估信息时出错: {ex.Message}");
                ShowDefaultEstimation();
            }

        }
        private void ShowDefaultEstimation()
        {
            if (_imageFilesCollection.Count == 0)
            {
                DurationText.Text = "预估时长: --";
                FileSizeText.Text = "预估大小: --";
                ResolutionInfoText.Text = "分辨率: --";
                FrameCountText.Text = "总帧数: --";
            }
            else
            {
                double frameRate = GetSelectedFrameRate();
                DurationText.Text = $"预估时长: {_imageFilesCollection.Count / frameRate:F1} 秒";
                FileSizeText.Text = "预估大小: 计算中...";
                ResolutionInfoText.Text = "分辨率: 加载中...";
                FrameCountText.Text = $"总帧数: {_imageFilesCollection.Count}";
            }
        }
        private double EstimateFileSize(double duration, int width, int height)
        {
            // 基于分辨率的更准确估算
            double baseSizePerMinute = (width * height) / (1920.0 * 1080.0) * 100.0; // 相对于1080p的比例
            double qualityFactor = GetQualityFactor();

            return (duration / 60.0) * baseSizePerMinute * qualityFactor;
        }

        private double GetQualityFactor()
        {
            int selectedIndex = QualityComboBox.SelectedIndex;
            switch (selectedIndex)
            {
                case 0: return 1.5;
                case 1: return 1.0;
                case 2: return 0.6;
                default: return 1.0;
            }
        }

        private double GetSelectedFrameRate()
        {
            ComboBoxItem selectedItem = (ComboBoxItem)FrameRateComboBox.SelectedItem;
            return double.Parse(selectedItem.Content.ToString());
        }

        private int GetSelectedQuality()
        {
            ComboBoxItem selectedItem = (ComboBoxItem)QualityComboBox.SelectedItem;
            return int.Parse(selectedItem.Tag.ToString());
        }

        private async void CreateVideoButton_Click(object sender, RoutedEventArgs e)
        {
            if (_imageFilesCollection.Count == 0)
            {
                MessageBox.Show("请先选择包含图片的文件夹", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog();

            // 设置过滤器，包含所有格式但默认选中用户选择的
            string selectedFormat = GetSelectedFormat();
            saveDialog.Filter = GetCompleteFileFilter(selectedFormat);
            saveDialog.FileName = $"output{GetFileExtension(selectedFormat)}";
            saveDialog.DefaultExt = GetFileExtension(selectedFormat);

            // 设置保存对话框的初始目录
            if (!string.IsNullOrEmpty(_lastSelectedFolder) && Directory.Exists(_lastSelectedFolder))
            {
                // 优先使用当前选择的源图片文件夹
                saveDialog.InitialDirectory = _lastSelectedFolder;
            }
            else
            {
                // 如果没有源文件夹记忆，使用"我的视频"文件夹
                saveDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            }

            if (saveDialog.ShowDialog() == true)
            {
                await CreateVideoAsync(saveDialog.FileName);
            }
        }
        private string GetCompleteFileFilter(string selectedFormat)
        {
            // 提供所有格式选项，但默认选中用户选择的
            var filters = new Dictionary<string, string>
    {
        { "MP4", "MP4文件|*.mp4" },
        { "AVI", "AVI文件|*.avi" },
        { "MOV", "MOV文件|*.mov" }
    };

            // 构建过滤器字符串，将用户选择的格式放在第一位
            string selectedFilter = filters[selectedFormat];
            var otherFilters = filters.Where(f => f.Key != selectedFormat)
                                     .Select(f => f.Value);

            return $"{selectedFilter}|{string.Join("|", otherFilters)}";
        }

        private string GetSelectedFormat()
        {
            if (FormatComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                return selectedItem.Content.ToString();
            }
            return "MP4";
        }

        private string GetFileExtension(string format)
        {
            switch (format.ToUpper())
            {
                case "MP4": return ".mp4";
                case "AVI": return ".avi";
                case "MOV": return ".mov";
                default: return ".mp4";
            }
        }
        private async Task CreateVideoAsync(string outputPath)
        {
            try
            {
                CreateVideoButton.IsEnabled = false;
                ProgressBar.Value = 0;
                StatusText.Text = "正在准备视频合成...";

                // 保存导出路径
                _lastExportedFilePath = outputPath;

                // 按当前排序顺序获取文件列表
                var sortedFiles = _imagesView.Cast<ImageFileInfo>().Select(f => f.FilePath).ToList();

                string tempDir = Path.GetTempPath();
                string fileListPath = Path.Combine(tempDir, "filelist_" + Guid.NewGuid().ToString() + ".txt");

                using (StreamWriter writer = new StreamWriter(fileListPath))
                {
                    foreach (string file in sortedFiles)
                    {
                        writer.WriteLine($"file '{file.Replace("'", "'\\''")}'");
                        writer.WriteLine($"duration {1.0 / GetSelectedFrameRate()}");
                    }
                }

                string arguments = BuildFFmpegArguments(fileListPath, outputPath);

                ProcessStartInfo processStartInfo = new ProcessStartInfo
                {
                    FileName = App.FfmpegPath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (Process process = new Process())
                {
                    process.StartInfo = processStartInfo;
                    process.EnableRaisingEvents = true;

                    process.ErrorDataReceived += (s, args) =>
                    {
                        if (!string.IsNullOrEmpty(args.Data))
                        {
                            UpdateProgressFromOutput(args.Data);
                        }
                    };

                    process.Start();
                    process.BeginErrorReadLine();

                    await Task.Run(() => process.WaitForExit());

                    if (process.ExitCode == 0)
                    {
                        StatusText.Text = $"✅ 视频创建完成: {Path.GetFileName(outputPath)}";
                        MessageBox.Show($"视频已成功创建！\n保存位置: {outputPath}", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
                        // 导出成功后启用打开文件夹按钮
                        OpenFolder.IsEnabled = true;
                    }
                    else
                    {
                        StatusText.Text = "❌ 视频创建失败";
                        MessageBox.Show("视频创建过程中出现错误", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        _lastExportedFilePath = string.Empty; // 清除失败的路径
                    }
                }

                if (File.Exists(fileListPath))
                    File.Delete(fileListPath);
            }
            catch (Exception ex)
            {
                StatusText.Text = $"❌ 错误: {ex.Message}";
                MessageBox.Show($"创建视频时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                _lastExportedFilePath = string.Empty; // 清除失败的路径
            }
            finally
            {
                CreateVideoButton.IsEnabled = true;
                UpdateButtonStates();
            }
        }

        private string BuildFFmpegArguments(string fileListPath, string outputPath)
        {
            double frameRate = GetSelectedFrameRate();
            int crf = GetSelectedQuality();
            string resolution = GetSelectedResolution();

            string arguments = $"-f concat -safe 0 -i \"{fileListPath}\" " +
                              $"-r {frameRate} " +
                              $"-c:v libx264 -crf {crf} -pix_fmt yuv420p ";

            if (resolution != "原始尺寸")
            {
                arguments += $"-s {resolution} ";
            }

            arguments += $"\"{outputPath}\" -y";

            return arguments;
        }

        private string GetSelectedResolution()
        {
            ComboBoxItem selectedItem = (ComboBoxItem)ResolutionComboBox.SelectedItem;
            return selectedItem.Content.ToString();
        }

        private void UpdateProgressFromOutput(string output)
        {
            if (output.Contains("frame="))
            {
                int currentFrame = 0;
                var match = System.Text.RegularExpressions.Regex.Match(output, @"frame=\s*(\d+)");

                if (match.Success)
                {
                    int.TryParse(match.Groups[1].Value, out currentFrame);
                }

                if (currentFrame > 0 && _imageFilesCollection.Count > 0)
                {
                    double progress = (double)currentFrame / _imageFilesCollection.Count * 100;

                    Dispatcher.Invoke(() =>
                    {
                        ProgressBar.Value = Math.Min(progress, 100);
                        StatusText.Text = $"正在处理: {currentFrame}/{_imageFilesCollection.Count} 帧 ({ProgressBar.Value:F1}%)";
                    });
                }
            }
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateEstimation();
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(_lastExportedFilePath))
                {
                    MessageBox.Show("还没有导出的视频文件，请先创建视频。", "提示",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 检查导出文件是否还存在
                if (!File.Exists(_lastExportedFilePath))
                {
                    MessageBox.Show("导出的视频文件不存在，可能已被移动或删除。", "错误",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                    _lastExportedFilePath = string.Empty; // 清除无效路径
                    UpdateButtonStates();
                    return;
                }

                // 获取文件所在目录
                string directoryPath = Path.GetDirectoryName(_lastExportedFilePath);

                if (Directory.Exists(directoryPath))
                {
                    // 方法1：在资源管理器中打开并选中文件
                    Process.Start("explorer.exe", $"/select,\"{_lastExportedFilePath}\"");

                    // 方法2：只打开文件夹（不选中文件），取消注释下面这行：
                    // Process.Start("explorer.exe", directoryPath);

                    StatusText.Text = $"📂 已打开输出文件夹: {Path.GetFileName(directoryPath)}";
                }
                else
                {
                    MessageBox.Show("输出文件夹不存在。", "错误",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                    _lastExportedFilePath = string.Empty;
                    OpenFolder.IsEnabled = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开文件夹时出错: {ex.Message}", "错误",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "❌ 打开文件夹失败";
            }
        }
    }
}