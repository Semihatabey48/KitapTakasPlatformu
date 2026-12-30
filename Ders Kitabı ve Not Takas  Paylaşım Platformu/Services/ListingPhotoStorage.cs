using SkiaSharp;

namespace KitapTakasPlatformu.Services
{
    public interface IListingPhotoStorage
    {
        // Fotoğrafları doğrulayıp kaydeder. Hata varsa hiçbir dosya kaydedilmez.
        Task<(List<string> FileNames, string? Error)> SaveAsync(IReadOnlyCollection<IFormFile> files);
        void Delete(IEnumerable<string> fileNames);
    }

    public class ListingPhotoStorage : IListingPhotoStorage
    {
        public const int MaxPhotos = 5;
        public const int MaxFileMegabytes = 5;
        private const int MaxSide = 1600;
        private const long MaxPixels = 60_000_000;

        private readonly string _folder;
        private readonly ILogger<ListingPhotoStorage> _logger;

        public ListingPhotoStorage(IWebHostEnvironment env, ILogger<ListingPhotoStorage> logger)
        {
            _folder = Path.Combine(env.WebRootPath, "uploads", "listings");
            _logger = logger;
        }

        public async Task<(List<string> FileNames, string? Error)> SaveAsync(IReadOnlyCollection<IFormFile> files)
        {
            var images = new List<byte[]>();
            foreach (var file in files)
            {
                if (file.Length > MaxFileMegabytes * 1024 * 1024)
                    return (new(), $"\"{file.FileName}\" çok büyük. Her fotoğraf en fazla {MaxFileMegabytes} MB olabilir.");

                using var buffer = new MemoryStream();
                await file.CopyToAsync(buffer);
                var jpeg = ToCleanJpeg(buffer.ToArray());
                if (jpeg == null)
                    return (new(), $"\"{file.FileName}\" geçerli bir JPG, PNG veya WebP fotoğrafı değil.");
                images.Add(jpeg);
            }

            var names = new List<string>();
            try
            {
                Directory.CreateDirectory(_folder);
                foreach (var image in images)
                {
                    var name = $"{Guid.NewGuid():N}.jpg";
                    names.Add(name);
                    await File.WriteAllBytesAsync(Path.Combine(_folder, name), image);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Fotoğraf kaydedilemedi, klasör yazma iznini kontrol edin: {Folder}", _folder);
                Delete(names);
                return (new(), "Fotoğraflar şu anda kaydedilemiyor. Lütfen daha sonra tekrar deneyin.");
            }
            return (names, null);
        }

        public void Delete(IEnumerable<string> fileNames)
        {
            foreach (var name in fileNames)
            {
                try
                {
                    File.Delete(Path.Combine(_folder, Path.GetFileName(name)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.LogWarning(ex, "İlan fotoğrafı silinemedi: {FileName}", name);
                }
            }
        }

        // Fotoğrafı küçültüp yeniden JPEG'e çevirir. Böylece resim olmayan içerik elenir ve
        // telefonların fotoğrafa gömdüğü konum (EXIF/GPS) bilgisi herkese açık yayınlanmaz.
        private static byte[]? ToCleanJpeg(byte[] data)
        {
            using var skData = SKData.CreateCopy(data);
            using var codec = SKCodec.Create(skData);
            if (codec == null
                || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp)
                || (long)codec.Info.Width * codec.Info.Height > MaxPixels)
                return null;

            var size = codec.GetScaledDimensions(Math.Min(1f, (float)MaxSide / Math.Max(codec.Info.Width, codec.Info.Height)));
            using var bitmap = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
            if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
                return null;

            var scale = Math.Min(1f, (float)MaxSide / Math.Max(size.Width, size.Height));
            int w = Math.Max(1, (int)(size.Width * scale)), h = Math.Max(1, (int)(size.Height * scale));

            // EXIF silineceği için telefonun yön bilgisi piksellere uygulanır
            var origin = codec.EncodedOrigin;
            var matrix = origin switch
            {
                SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
                SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
                SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
                _ => SKMatrix.Identity
            };
            bool swapped = origin >= SKEncodedOrigin.LeftTop;

            using var surface = SKSurface.Create(new SKImageInfo(swapped ? h : w, swapped ? w : h));
            using var image = SKImage.FromBitmap(bitmap);
            surface.Canvas.Clear(SKColors.White);
            surface.Canvas.SetMatrix(matrix);
            surface.Canvas.DrawImage(image, new SKRect(0, 0, w, h), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

            using var result = surface.Snapshot();
            using var encoded = result.Encode(SKEncodedImageFormat.Jpeg, 85);
            return encoded.ToArray();
        }
    }
}
