using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Image = SixLabors.ImageSharp.Image;

namespace ClockNestsApp.Services.FaceRecognition
{
    public sealed class FaceService : IDisposable
    {
        // Cosine similarity needed to accept a match. Tune with real users (typically 0.35 to 0.5).
        private const float MatchThreshold = 0.40f;

        private InferenceSession? _detector;
        private InferenceSession? _embedder;
        private string _detInput = "", _embInput = "";
        private readonly SemaphoreSlim _lock = new(1, 1);

        private async Task EnsureLoadedAsync()
        {
            if (_embedder != null) return;
            await _lock.WaitAsync();
            try
            {
                if (_embedder != null) return;
                _detector = new InferenceSession(await ReadAssetAsync("face_detector.onnx"));
                var emb = new InferenceSession(await ReadAssetAsync("face_embedder.onnx"));
                _detInput = "input";
                _embInput = emb.InputMetadata.Keys.First();
                _embedder = emb;
            }
            finally { _lock.Release(); }
        }

        private static async Task<byte[]> ReadAssetAsync(string name)
        {
            using var s = await FileSystem.OpenAppPackageFileAsync(name);
            using var ms = new MemoryStream();
            await s.CopyToAsync(ms);
            return ms.ToArray();
        }

        // ---------- Embedding ----------

        /// <summary>Returns a normalized 512-d embedding, or null if no face is found.</summary>
        public async Task<float[]?> GetEmbeddingAsync(byte[] imageBytes)
        {
            await EnsureLoadedAsync();
            return await Task.Run(() =>
            {
                using var img = Image.Load<Rgb24>(imageBytes);
                img.Mutate(x => x.AutoOrient());              // respect EXIF rotation from the camera

                var box = DetectFace(img);
                if (box is null) return null;

                using var face = CropFace(img, box.Value);
                return Embed(face);
            });
        }

        private (float X1, float Y1, float X2, float Y2)? DetectFace(Image<Rgb24> img)
        {
            using var small = img.Clone(x => x.Resize(320, 240));
            var input = new DenseTensor<float>(new[] { 1, 3, 240, 320 });

            small.ProcessPixelRows(acc =>
            {
                for (int y = 0; y < acc.Height; y++)
                {
                    var row = acc.GetRowSpan(y);
                    for (int x = 0; x < row.Length; x++)
                    {
                        input[0, 0, y, x] = (row[x].R - 127f) / 128f;
                        input[0, 1, y, x] = (row[x].G - 127f) / 128f;
                        input[0, 2, y, x] = (row[x].B - 127f) / 128f;
                    }
                }
            });

            using var results = _detector!.Run(new[] { NamedOnnxValue.CreateFromTensor(_detInput, input) });
            var scores = results.First(r => r.Name == "scores").AsTensor<float>();
            var boxes = results.First(r => r.Name == "boxes").AsTensor<float>();

            int best = -1; float bestScore = 0.7f;            // min confidence
            for (int i = 0; i < scores.Dimensions[1]; i++)
            {
                float s = scores[0, i, 1];
                if (s > bestScore) { bestScore = s; best = i; }
            }
            if (best < 0) return null;

            // Boxes are normalized corners (0..1)
            return (boxes[0, best, 0] * img.Width, boxes[0, best, 1] * img.Height,
                    boxes[0, best, 2] * img.Width, boxes[0, best, 3] * img.Height);
        }

        private static Image<Rgb24> CropFace(Image<Rgb24> img, (float X1, float Y1, float X2, float Y2) b)
        {
            float cx = (b.X1 + b.X2) / 2, cy = (b.Y1 + b.Y2) / 2;
            float side = Math.Max(b.X2 - b.X1, b.Y2 - b.Y1) * 1.15f;

            var rect = Rectangle.Intersect(
                new Rectangle((int)(cx - side / 2), (int)(cy - side / 2), (int)side, (int)side),
                new Rectangle(0, 0, img.Width, img.Height));

            return img.Clone(x => x.Crop(rect).Resize(112, 112));
        }

        private float[] Embed(Image<Rgb24> face112)
        {
            var input = new DenseTensor<float>(new[] { 1, 3, 112, 112 });
            face112.ProcessPixelRows(acc =>
            {
                for (int y = 0; y < acc.Height; y++)
                {
                    var row = acc.GetRowSpan(y);
                    for (int x = 0; x < row.Length; x++)
                    {
                        input[0, 0, y, x] = (row[x].R - 127.5f) / 127.5f;
                        input[0, 1, y, x] = (row[x].G - 127.5f) / 127.5f;
                        input[0, 2, y, x] = (row[x].B - 127.5f) / 127.5f;
                    }
                }
            });

            using var results = _embedder!.Run(new[] { NamedOnnxValue.CreateFromTensor(_embInput, input) });
            var v = results.First().AsEnumerable<float>().ToArray();

            float norm = MathF.Sqrt(v.Sum(f => f * f));
            for (int i = 0; i < v.Length; i++) v[i] /= norm;
            return v;
        }

        public static float Similarity(float[] a, float[] b)
        {
            float dot = 0;
            for (int i = 0; i < a.Length; i++) dot += a[i] * b[i];
            return dot;   // both are L2-normalized, so dot product = cosine similarity
        }

        // ---------- Template storage ----------

        private static string Key(int employeeId) => $"face_template_{employeeId}";

        public async Task SaveTemplateAsync(int employeeId, float[] embedding)
        {
            var bytes = new byte[embedding.Length * sizeof(float)];
            Buffer.BlockCopy(embedding, 0, bytes, 0, bytes.Length);
            await SecureStorage.Default.SetAsync(Key(employeeId), Convert.ToBase64String(bytes));
        }

        public async Task<float[]?> LoadTemplateAsync(int employeeId)
        {
            var s = await SecureStorage.Default.GetAsync(Key(employeeId));
            if (string.IsNullOrEmpty(s)) return null;
            var bytes = Convert.FromBase64String(s);
            var f = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, f, 0, bytes.Length);
            return f;
        }

        public async Task<bool> HasTemplateAsync(int employeeId) => await LoadTemplateAsync(employeeId) != null;

        // ---------- Verify ----------

        public async Task<(bool Ok, float Score, string? Error)> VerifyAsync(int employeeId, byte[] photo)
        {
            var template = await LoadTemplateAsync(employeeId);
            if (template == null) return (false, 0, "Face is not registered on this device.");

            var emb = await GetEmbeddingAsync(photo);
            if (emb == null) return (false, 0, "No face detected. Try again in better light.");

            float score = Similarity(template, emb);
            return score >= MatchThreshold
                ? (true, score, null)
                : (false, score, "Face did not match.");
        }

        public void Dispose() { _detector?.Dispose(); _embedder?.Dispose(); }
    }
}