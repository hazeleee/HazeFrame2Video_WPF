using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace HazeFrame2Video_WPF
{
    public class ImageFileInfo
    {
        /// <summary>
        /// ss33
        /// </summary>
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public string Dimensions { get; set; }
        public string FileSize { get; set; }
        public int Index { get; set; }
        public BitmapImage Thumbnail { get; set; }
        public long FileSizeBytes { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }
}
