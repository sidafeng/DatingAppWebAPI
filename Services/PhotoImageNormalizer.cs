using System.ComponentModel.DataAnnotations;
using SkiaSharp;
namespace DatingWebAPI.Services
{
    internal static class PhotoImageNormalizer
    {
        public static byte[] Normalize(byte[] bytes)
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
                throw new ValidationException("Choose a valid JPG or PNG photo.");
            int w = codec.Info.Width, h = codec.Info.Height;
            if (w < 1 || h < 1 || (long)w * h > 36_000_000)
                throw new ValidationException("Choose a photo no larger than 36 megapixels.");
            using var source = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
            if (codec.GetPixels(source.Info, source.GetPixels()) != SKCodecResult.Success)
                throw new ValidationException("This photo could not be read. Choose another JPG or PNG.");
            bool swap = (int)codec.EncodedOrigin >= 5;
            int orientedW = swap ? h : w, orientedH = swap ? w : h;
            double scale = Math.Min(1, 1600d / Math.Max(orientedW, orientedH));
            int width = Math.Max(1, (int)(orientedW * scale)), height = Math.Max(1, (int)(orientedH * scale));
            using var bitmap = new SKBitmap(new SKImageInfo(width, height));
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.White);
                canvas.Scale((float)width / orientedW, (float)height / orientedH);
                SKMatrix matrix = codec.EncodedOrigin switch
                {
                    SKEncodedOrigin.TopRight => new SKMatrix(-1,0,w,0,1,0,0,0,1),
                    SKEncodedOrigin.BottomRight => new SKMatrix(-1,0,w,0,-1,h,0,0,1),
                    SKEncodedOrigin.BottomLeft => new SKMatrix(1,0,0,0,-1,h,0,0,1),
                    SKEncodedOrigin.LeftTop => new SKMatrix(0,1,0,1,0,0,0,0,1),
                    SKEncodedOrigin.RightTop => new SKMatrix(0,-1,h,1,0,0,0,0,1),
                    SKEncodedOrigin.RightBottom => new SKMatrix(0,-1,h,-1,0,w,0,0,1),
                    SKEncodedOrigin.LeftBottom => new SKMatrix(0,1,0,-1,0,w,0,0,1),
                    _ => SKMatrix.Identity
                };
                canvas.Concat(matrix);
                canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
            }
            using var image = SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 85);
            // Encoding from decoded pixels keeps EXIF/GPS and other original metadata out of storage.
            return encoded.ToArray();
        }
    }
}
