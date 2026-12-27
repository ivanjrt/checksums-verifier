using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace ChecksumVerifier
{
    public partial class MainWindow : Window
    {
        private static readonly Brush GreenBrush = new SolidColorBrush(Color.FromRgb(0x4A, 0xDE, 0x80));
        private static readonly Brush RedBrush = new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71));
        private static readonly Brush BannerGreen = new SolidColorBrush(Color.FromArgb(0x33, 0x4A, 0xDE, 0x80));
        private static readonly Brush BannerRed = new SolidColorBrush(Color.FromArgb(0x33, 0xF8, 0x71, 0x71));

        // name -> how to compute. Everything except CRC32 is built into .NET.
        private static readonly string[] Algorithms = { "MD5", "SHA1", "SHA256", "SHA384", "SHA512", "CRC32" };

        private string _filePath;
        private string _computedHash;
        private int _computeGeneration; // guards against stale async results

        public MainWindow()
        {
            InitializeComponent();
            // Title carries the assembly version, e.g. "Checksum Verifier v1.0.0"
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            Title = string.Format("Checksum Verifier v{0}.{1}.{2}", v.Major, v.Minor, v.Build);
            foreach (var algo in Algorithms)
                AlgorithmCombo.Items.Add(algo);
            AlgorithmCombo.SelectedIndex = 0; // MD5
        }

        // ---------- file selection ----------

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Select a file to checksum"
            };
            if (dlg.ShowDialog(this) == true)
                LoadFile(dlg.FileName);
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            _computeGeneration++;          // invalidate any in-flight compute
            _filePath = null;
            _computedHash = null;
            FilePathText.Text = "No file selected";
            FilePathText.Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x9D, 0xB0)); // muted
            ExpectedBox.Text = "";
            ComputedBox.Text = "";
            MatchBanner.Visibility = Visibility.Collapsed;
            AlgorithmCombo.SelectedIndex = 0; // MD5 (may fire SelectionChanged; harmless with no file)
        }

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
            e.Handled = true;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0 && File.Exists(files[0]))
                LoadFile(files[0]);
            e.Handled = true;
        }

        private void LoadFile(string path)
        {
            _filePath = path;
            _computedHash = null;
            FilePathText.Text = path;
            FilePathText.Foreground = Brushes.Black;
            ComputeHashAsync();
            EvaluateMatch();
        }

        // ---------- checksum computation ----------

        private async void ComputeHashAsync()
        {
            var path = _filePath;
            var algo = (string)AlgorithmCombo.SelectedItem;
            if (string.IsNullOrEmpty(path) || algo == null) return;

            int gen = ++_computeGeneration;
            ComputedBox.Text = "Computing...";
            MatchBanner.Visibility = Visibility.Collapsed;

            try
            {
                // Hash on a background thread so big files don't freeze the UI.
                string hash = await Task.Run(() => ComputeHash(path, algo));
                if (gen != _computeGeneration) return; // a newer compute started
                _computedHash = hash;
                ComputedBox.Text = hash;
            }
            catch (Exception ex)
            {
                if (gen != _computeGeneration) return;
                _computedHash = null;
                ComputedBox.Text = "Error: " + ex.Message;
            }
            EvaluateMatch();
        }

        private static string ComputeHash(string path, string algo)
        {
            if (algo == "CRC32") return ComputeCrc32(path);
            using (var stream = File.OpenRead(path))
            {
                switch (algo)
                {
                    case "MD5": return ToHex(MD5.Create().ComputeHash(stream));
                    case "SHA1": return ToHex(SHA1.Create().ComputeHash(stream));
                    case "SHA256": return ToHex(SHA256.Create().ComputeHash(stream));
                    case "SHA384": return ToHex(SHA384.Create().ComputeHash(stream));
                    case "SHA512": return ToHex(SHA512.Create().ComputeHash(stream));
                    default: throw new NotSupportedException(algo);
                }
            }
        }

        private static readonly char[] HexChars = "0123456789abcdef".ToCharArray();

        private static string ToHex(byte[] bytes)
        {
            var chars = new char[bytes.Length * 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                chars[i * 2] = HexChars[bytes[i] >> 4];
                chars[i * 2 + 1] = HexChars[bytes[i] & 0xF];
            }
            return new string(chars);
        }

        // Standard CRC-32 (IEEE, same as zip/gzip/PNG), computed streaming.
        private static readonly uint[] CrcTable = BuildCrcTable();

        private static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                table[i] = c;
            }
            return table;
        }

        private static string ComputeCrc32(string path)
        {
            uint crc = 0xFFFFFFFFu;
            var buffer = new byte[81920];
            using (var stream = File.OpenRead(path))
            {
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    for (int i = 0; i < read; i++)
                        crc = CrcTable[(crc ^ buffer[i]) & 0xFF] ^ (crc >> 8);
                }
            }
            return (crc ^ 0xFFFFFFFFu).ToString("x8");
        }

        // ---------- events / match evaluation ----------

        private void AlgorithmCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_filePath != null)
                ComputeHashAsync();
            EvaluateMatch();
        }

        private void ExpectedBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            EvaluateMatch();
        }

        private void EvaluateMatch()
        {
            string expected = (ExpectedBox.Text ?? "").Trim();
            string computed = _computedHash;

            if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(computed))
            {
                MatchBanner.Visibility = Visibility.Collapsed;
                return;
            }

            bool match = string.Equals(expected, computed, StringComparison.OrdinalIgnoreCase);
            MatchBanner.Visibility = Visibility.Visible;
            MatchBanner.Background = match ? BannerGreen : BannerRed;
            MatchIcon.Foreground = match ? GreenBrush : RedBrush;
            MatchIcon.Text = match ? "\u2713" : "\u2717"; // check / cross
            MatchText.Foreground = match ? GreenBrush : RedBrush;
            MatchText.Text = match ? "MATCH \u2014 checksum verified" : "NO MATCH \u2014 checksums differ";
        }
    }
}