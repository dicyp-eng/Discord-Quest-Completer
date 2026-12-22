using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

/// <summary>
/// WebP to ICO converter using WPF/WIC.
/// Compiles with: csc /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll makeico.cs
/// Usage: makeico.exe input.webp output.ico
/// </summary>
class MakeIco {
    static int Main(string[] args) {
        if (args.Length < 2) {
            Console.Error.WriteLine("Uso: makeico.exe <input.webp> <output.ico>");
            return 1;
        }
        string input = args[0];
        string output = args[1];
        if (!File.Exists(input)) {
            Console.Error.WriteLine("Arquivo não encontrado: " + input);
            return 1;
        }
        try {
            ConvertWebPToIco(input, output);
            Console.WriteLine("OK: " + output);
            return 0;
        }
        catch (Exception ex) {
            Console.Error.WriteLine("Erro: " + ex.Message);
            return 1;
        }
    }

    static void ConvertWebPToIco(string webpPath, string icoPath) {
        var uri = new Uri(webpPath, UriKind.Absolute);
        var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count == 0) throw new Exception("Nenhum frame na imagem");
        var frame = decoder.Frames[0];

        // Ensure 32bpp BGRA (with alpha)
        BitmapSource source;
        if (frame.Format != PixelFormats.Bgra32) {
            source = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        } else {
            source = frame;
        }

        int w = source.PixelWidth;
        int h = source.PixelHeight;
        if (w != h) {
            int m = Math.Max(w, h);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen()) {
                dc.DrawImage(source, new System.Windows.Rect(0, 0, m, m));
            }
            var rb = new RenderTargetBitmap(m, m, 96, 96, PixelFormats.Bgra32);
            rb.Render(dv);
            source = rb;
            w = h = m;
        }

        int[] sizes = { 16, 32, 48, 256 };
        var entries = new System.Collections.Generic.List<IcoEntry>();
        foreach (int sz in sizes) {
            if (sz > w) continue;
            var scaled = ScaleBitmap(source, sz, sz);
            byte[] png = EncodePng(scaled);
            entries.Add(new IcoEntry { Size = sz, PngData = png });
        }
        if (entries.Count == 0) throw new Exception("Nenhum tamanho válido gerado");

        WriteIco(icoPath, entries);
    }

    static BitmapSource ScaleBitmap(BitmapSource src, int w, int h) {
        var tb = new TransformedBitmap();
        tb.BeginInit();
        tb.Source = src;
        tb.Transform = new System.Windows.Media.ScaleTransform((double)w / src.PixelWidth, (double)h / src.PixelHeight);
        tb.EndInit();
        return tb;
    }

    static byte[] EncodePng(BitmapSource bmp) {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using (var ms = new MemoryStream()) {
            enc.Save(ms);
            return ms.ToArray();
        }
    }

    static void WriteIco(string path, System.Collections.Generic.List<IcoEntry> entries) {
        using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write)) {
            using (var bw = new BinaryWriter(fs)) {
                // ICONDIR (6 bytes)
                bw.Write((short)0);           // Reserved
                bw.Write((short)1);           // Type = 1 (ICO)
                bw.Write((short)entries.Count); // Count

                // ICONDIRENTRY for each image (16 bytes each)
                long dataOffset = 6 + entries.Count * 16;
                foreach (var e in entries) {
                    bw.Write((byte)e.Size);       // Width (0 = 256)
                    bw.Write((byte)e.Size);       // Height
                    bw.Write((byte)0);            // Color count
                    bw.Write((byte)0);            // Reserved
                    bw.Write((short)0);           // Planes
                    bw.Write((short)32);          // Bit count
                    bw.Write(e.PngData.Length);   // Size in bytes
                    bw.Write((int)dataOffset);    // Offset
                    dataOffset += e.PngData.Length;
                }

                // Image data
                foreach (var e in entries) {
                    bw.Write(e.PngData);
                }
            }
        }
    }

    class IcoEntry {
        public int Size;
        public byte[] PngData;
    }
}