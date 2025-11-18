using Microsoft.Win32;
using System;
using System.Configuration;
using System.Data;
using System.IO;
using System.Reflection;
using System.Windows;

namespace HazeFrame2Video_WPF
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : System.Windows.Application
    {
        public static string FfmpegPath { get; private set; }
        private static string _tempDirectory;

        protected override void OnStartup(StartupEventArgs e)
        {
            // 创建临时目录
            _tempDirectory = Path.Combine(Path.GetTempPath(), "HazeFrame2Video_" + Guid.NewGuid().ToString());
            Directory.CreateDirectory(_tempDirectory);

            // 提取嵌入的FFmpeg
            FfmpegPath = ExtractEmbeddedFfmpeg();

            if (string.IsNullOrEmpty(FfmpegPath) || !File.Exists(FfmpegPath))
            {
                MessageBox.Show("无法提取内置的FFmpeg组件，程序无法启动。", "错误",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
                return;
            }

            base.OnStartup(e);
        }

        private string ExtractEmbeddedFfmpeg()
        {
            string tempPath = Path.Combine(_tempDirectory, "ffmpeg.exe");

            try
            {
                var assembly = Assembly.GetExecutingAssembly();

                // 尝试不同的资源名称
                string[] possibleResourceNames =
                {
                    "HazeFrame2Video_WPF.Resources.ffmpeg.exe",
                    "HazeFrame2Video_WPF.ffmpeg.exe",
                    "Resources.ffmpeg.exe",
                    "ffmpeg.exe"
                };

                foreach (string resourceName in possibleResourceNames)
                {
                    using (var stream = assembly.GetManifestResourceStream(resourceName))
                    {
                        if (stream != null)
                        {
                            using (var fileStream = File.Create(tempPath))
                            {
                                stream.CopyTo(fileStream);
                            }
                            return tempPath;
                        }
                    }
                }

                // 如果没找到，列出所有资源名称用于调试
                Console.WriteLine("可用的嵌入资源:");
                foreach (string resource in assembly.GetManifestResourceNames())
                {
                    Console.WriteLine("  " + resource);
                }

                return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"提取FFmpeg时出错: {ex.Message}", "错误",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // 清理临时文件
            try
            {
                if (File.Exists(FfmpegPath))
                {
                    File.Delete(FfmpegPath);
                }
                if (Directory.Exists(_tempDirectory))
                {
                    Directory.Delete(_tempDirectory, true);
                }
            }
            catch (Exception ex)
            {
                // 忽略清理错误
                Console.WriteLine($"清理临时文件时出错: {ex.Message}");
            }

            base.OnExit(e);
        }
    }

}
