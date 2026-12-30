using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiaSharp;

namespace ClockNestsApp.Services.FaceRecognition
{
    public sealed class FaceService : IDisposable
    {
        private const float MatchThreshold = 0.40f;

        private InferenceSession? _detector;
        private InferenceSession? _embedder;

        private string _detInput = "";
        private string _embInput = "";

        private readonly SemaphoreSlim _lock = new(1, 1);

        private async Task EnsureLoadedAsync()
        {
            if (_embedder != null) return;

            await _lock.WaitAsync();

            try
            {
                if (_embedder != null) return;

                _detector = new InferenceSession(
                    await ReadAssetAsync("face_detector.onnx"));

                var emb = new InferenceSession(
                    await ReadAssetAsync("face_embedder.onnx"));

                _detInput = _detector.InputMetadata.Keys.First();
                _embInput = emb.InputMetadata.Keys.First();

                _embedder = emb;
            }
            finally
            {
                _lock.Release();
            }
        }

        private static async Task<byte[]> ReadAssetAsync(string name)
        {
            using var s = await FileSystem.OpenAppPackageFileAsync(name);
            using var ms = new MemoryStream();

            await s.CopyToAsync(ms);

            return ms.ToArray();
        }

        // ---------- Embedding ----------

        public async Task<float[]?> GetEmbeddingAsync(byte[] imageBytes)
        {
            await EnsureLoadedAsync();

            return await Task.Run(() =>
            {
                using var img = SKBitmap.Decode(imageBytes);

                if (img == null)
                    return null;

                var box = DetectFace(img);

                if (box == null)
                    return null;

                using var face = CropFace(img, box.Value);

                return Embed(face);
            });
        }

        // ---------- Face Detection ----------

        private (float X1, float Y1, float X2, float Y2)?
            DetectFace(SKBitmap img)
        {
            using var small = new SKBitmap(
                320, 240, SKColorType.Rgb888x,
                SKAlphaType.Opaque);

            using (var canvas = new SKCanvas(small))
            {
                canvas.Clear(SKColors.Black);

                canvas.DrawBitmap(
                    img,
                    new SKRect(0, 0, 320, 240));
            }

            var input = new DenseTensor<float>(
                new[] { 1, 3, 240, 320 });

            for (int y = 0; y < 240; y++)
            {
                for (int x = 0; x < 320; x++)
                {
                    var p = small.GetPixel(x, y);

                    input[0, 0, y, x] = (p.Red - 127f) / 128f;
                    input[0, 1, y, x] = (p.Green - 127f) / 128f;
                    input[0, 2, y, x] = (p.Blue - 127f) / 128f;
                }
            }

            using var results = _detector!.Run(
                new[]
                {
                    NamedOnnxValue.CreateFromTensor(
                        _detInput, input)
                });

            var scores = results
                .First(r => r.Name == "scores")
                .AsTensor<float>();

            var boxes = results
                .First(r => r.Name == "boxes")
                .AsTensor<float>();

            int best = -1;
            float bestScore = 0.7f;

            for (int i = 0; i < scores.Dimensions[1]; i++)
            {
                float s = scores[0, i, 1];

                if (s > bestScore)
                {
                    bestScore = s;
                    best = i;
                }
            }

            if (best < 0)
                return null;

            return (
                boxes[0, best, 0] * img.Width,
                boxes[0, best, 1] * img.Height,
                boxes[0, best, 2] * img.Width,
                boxes[0, best, 3] * img.Height
            );
        }

        // ---------- Face Cropping ----------

        private static SKBitmap CropFace(
            SKBitmap img,
            (float X1, float Y1, float X2, float Y2) b)
        {
            float cx = (b.X1 + b.X2) / 2f;
            float cy = (b.Y1 + b.Y2) / 2f;

            float side = Math.Max(
                b.X2 - b.X1,
                b.Y2 - b.Y1) * 1.15f;

            int left = (int)(cx - side / 2);
            int top = (int)(cy - side / 2);

            int right = (int)(cx + side / 2);
            int bottom = (int)(cy + side / 2);

            left = Math.Max(0, left);
            top = Math.Max(0, top);

            right = Math.Min(img.Width, right);
            bottom = Math.Min(img.Height, bottom);

            int width = right - left;
            int height = bottom - top;

            if (width <= 0 || height <= 0)
                throw new InvalidOperationException(
                    "Invalid face crop.");

            var face = new SKBitmap(
                112, 112,
                SKColorType.Rgb888x,
                SKAlphaType.Opaque);

            using var canvas = new SKCanvas(face);

            canvas.Clear(SKColors.Black);

            canvas.DrawBitmap(
                img,
                new SKRect(left, top, right, bottom),
                new SKRect(0, 0, 112, 112));

            return face;
        }

        // ---------- Face Embedding ----------

        private float[] Embed(SKBitmap face112)
        {
            var input = new DenseTensor<float>(
                new[] { 1, 3, 112, 112 });

            for (int y = 0; y < 112; y++)
            {
                for (int x = 0; x < 112; x++)
                {
                    var p = face112.GetPixel(x, y);

                    input[0, 0, y, x] =
                        (p.Red - 127.5f) / 127.5f;

                    input[0, 1, y, x] =
                        (p.Green - 127.5f) / 127.5f;

                    input[0, 2, y, x] =
                        (p.Blue - 127.5f) / 127.5f;
                }
            }

            using var results = _embedder!.Run(
                new[]
                {
                    NamedOnnxValue.CreateFromTensor(
                        _embInput, input)
                });

            var v = results
                .First()
                .AsEnumerable<float>()
                .ToArray();

            float norm = MathF.Sqrt(
                v.Sum(f => f * f));

            if (norm > 0)
            {
                for (int i = 0; i < v.Length; i++)
                    v[i] /= norm;
            }

            return v;
        }

        // ---------- Similarity ----------

        public static float Similarity(float[] a, float[] b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException(
                    "Embedding sizes do not match.");

            float dot = 0;

            for (int i = 0; i < a.Length; i++)
                dot += a[i] * b[i];

            return dot;
        }

        // ---------- Template Storage ----------

        private static string Key(int employeeId) =>
            $"face_template_{employeeId}";

        public async Task SaveTemplateAsync(
            int employeeId, float[] embedding)
        {
            var bytes = new byte[
                embedding.Length * sizeof(float)];

            Buffer.BlockCopy(
                embedding, 0,
                bytes, 0,
                bytes.Length);

            await SecureStorage.Default.SetAsync(
                Key(employeeId),
                Convert.ToBase64String(bytes));
        }

        public async Task<float[]?> LoadTemplateAsync(
            int employeeId)
        {
            var s = await SecureStorage.Default.GetAsync(
                Key(employeeId));

            if (string.IsNullOrEmpty(s))
                return null;

            var bytes = Convert.FromBase64String(s);

            var f = new float[
                bytes.Length / sizeof(float)];

            Buffer.BlockCopy(
                bytes, 0,
                f, 0,
                bytes.Length);

            return f;
        }

        public async Task<bool> HasTemplateAsync(
            int employeeId) =>
            await LoadTemplateAsync(employeeId) != null;

        // ---------- Verification ----------

        public async Task<(bool Ok, float Score, string? Error)>
            VerifyAsync(int employeeId, byte[] photo)
        {
            var template = await LoadTemplateAsync(employeeId);

            if (template == null)
                return (false, 0,
                    "Face is not registered on this device.");

            var emb = await GetEmbeddingAsync(photo);

            if (emb == null)
                return (false, 0,
                    "No face detected. Try again in better light.");

            float score = Similarity(template, emb);

            return score >= MatchThreshold
                ? (true, score, null)
                : (false, score, "Face did not match.");
        }

        public void Dispose()
        {
            _detector?.Dispose();
            _embedder?.Dispose();
            _lock.Dispose();
        }
    }
}
