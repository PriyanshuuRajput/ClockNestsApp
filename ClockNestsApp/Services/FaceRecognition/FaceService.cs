//using Microsoft.ML.OnnxRuntime;
//using Microsoft.ML.OnnxRuntime.Tensors;
//using SkiaSharp;
//using System.Security.Cryptography;

//namespace ClockNestsApp.Services.FaceRecognition;

//// Setup
////  NuGet : Microsoft.ML.OnnxRuntime, SkiaSharp
////  Models: copy BOTH files into Resources/Raw (Build Action: MauiAsset)
////            arcface.onnx                          (112x112 input, 512-d output)
////            face_detection_yunet_2023mar.onnx     (face detector, OpenCV Zoo)
////  DI    : builder.Services.AddSingleton<FaceService>();

//public enum FaceStatus
//{
//    Success,
//    NoFace,
//    MultipleFaces,
//    FaceTooSmall,
//    NotRegistered,
//    NotMatched,
//    SampleLimitReached
//}

//public sealed record FaceResult(FaceStatus Status, double Score = 0)
//{
//    public bool IsSuccess => Status == FaceStatus.Success;
//}

//public sealed class FaceService : IDisposable
//{
//    private const int FaceSize = 112;
//    private const int MaxSamples = 5;
//    private const string DetectorFile = "face_detection_yunet_2023mar.onnx";
//    private const string RecognizerFile = "arcface.onnx";
//    private const string TemplateFile = "face-template.bin";
//    private const string KeyName = "face_template_encryption_key";

//    /// <summary>Cosine similarity needed to accept a match. ArcFace genuine pairs on phone photos are often 0.4-0.7,
//    /// so 0.65 rejects real users. Start at 0.45, tune with real photos (raise it for stricter security).</summary>
//    public double Threshold { get; set; } = 0.45;

//    public int MinFacePixels { get; set; } = 80;
//    public float MinDetectionScore { get; set; } = 0.8f;

//    private readonly string _templatePath = Path.Combine(FileSystem.AppDataDirectory, TemplateFile);
//    private readonly SemaphoreSlim _gate = new(1, 1);      // guards the template file
//    private readonly SemaphoreSlim _initGate = new(1, 1);  // guards model loading

//    private YuNetDetector? _detector;
//    private InferenceSession? _recognizer;
//    private string? _recognizerInput;

//    // ----- Public API -------------------------------------------------------

//    public async Task<byte[]?> CapturePhotoAsync()
//    {
//        if (!MediaPicker.Default.IsCaptureSupported)
//            throw new NotSupportedException("Camera capture is not supported.");

//        var photo = await MediaPicker.Default.CapturePhotoAsync();
//        if (photo is null) return null;

//        await using var stream = await photo.OpenReadAsync();
//        using var memory = new MemoryStream();
//        await stream.CopyToAsync(memory);
//        return memory.ToArray();
//    }

//    public bool IsFaceRegistered() => File.Exists(_templatePath);

//    /// <summary>
//    /// Takes the RAW camera photo (detection + alignment happen inside).
//    /// append=false replaces the registration; append=true adds another sample (up to 5, use different angles).
//    /// </summary>
//    public async Task<FaceResult> RegisterFaceAsync(byte[] photo, bool append = false)
//    {
//        var (status, embedding) = await ExtractEmbeddingAsync(photo);
//        if (embedding is null) return new FaceResult(status);

//        await _gate.WaitAsync();
//        try
//        {
//            var samples = append ? await LoadSamplesAsync() : new List<float[]>();

//            if (samples.Count > 0 && samples[0].Length != embedding.Length)
//                samples.Clear(); // model changed since last registration

//            if (samples.Count >= MaxSamples)
//                return new FaceResult(FaceStatus.SampleLimitReached);

//            samples.Add(embedding);
//            await SaveSamplesAsync(samples);
//            return new FaceResult(FaceStatus.Success);
//        }
//        finally { _gate.Release(); }
//    }

//    public async Task<int> GetSampleCountAsync()
//    {
//        await _gate.WaitAsync();
//        try { return (await LoadSamplesAsync()).Count; }
//        finally { _gate.Release(); }
//    }

//    /// <summary>Takes the RAW camera photo. Compares against every registered sample and uses the best score.</summary>
//    public async Task<FaceResult> VerifyFaceAsync(byte[] photo)
//    {
//        List<float[]> samples;
//        await _gate.WaitAsync();
//        try { samples = await LoadSamplesAsync(); }
//        finally { _gate.Release(); }

//        if (samples.Count == 0)
//            return new FaceResult(FaceStatus.NotRegistered);

//        var (status, probe) = await ExtractEmbeddingAsync(photo);
//        if (probe is null) return new FaceResult(status);

//        var best = samples.Where(s => s.Length == probe.Length).Select(s => Cosine(s, probe)).DefaultIfEmpty(-1).Max();

//        return new FaceResult(best >= Threshold ? FaceStatus.Success : FaceStatus.NotMatched, best);
//    }

//    public async Task DeleteFaceAsync()
//    {
//        await _gate.WaitAsync();
//        try { if (File.Exists(_templatePath)) File.Delete(_templatePath); }
//        finally { _gate.Release(); }
//    }

//    // ----- Pipeline: decode -> detect -> align -> embed ----------------------

//    private async Task<(FaceStatus Status, float[]? Embedding)> ExtractEmbeddingAsync(byte[] photo)
//    {
//        await EnsureModelsAsync();

//        // Heavy work off the UI thread.
//        return await Task.Run<(FaceStatus, float[]?)>(() =>
//        {
//            using var image = DecodeOriented(photo);
//            var faces = _detector!.Detect(image, MinDetectionScore);

//            if (faces.Count == 0) return (FaceStatus.NoFace, null);
//            if (faces.Count > 1) return (FaceStatus.MultipleFaces, null); // never guess which face to trust

//            var face = faces[0];
//            if (Math.Min(face.W, face.H) < MinFacePixels) return (FaceStatus.FaceTooSmall, null);

//            using var aligned = Align(image, face.Landmarks);
//            return (FaceStatus.Success, Embed(aligned));
//        });
//    }

//    private async Task EnsureModelsAsync()
//    {
//        if (_recognizer is not null)
//            return;

//        await _initGate.WaitAsync();

//        try
//        {
//            if (_recognizer is not null)
//                return;

//            var detectorBytes = await ReadAssetAsync(DetectorFile);
//            var recognizerBytes = await ReadAssetAsync(RecognizerFile);

//            // Initialize ONNX sessions away from the UI thread.
//            var sessions = await Task.Run(() =>
//            {
//                var detector = new YuNetDetector(detectorBytes);

//                try
//                {
//                    var recognizer = new InferenceSession(recognizerBytes);
//                    var inputName = recognizer.InputMetadata.Keys.First();

//                    return (detector, recognizer, inputName);
//                }
//                catch
//                {
//                    detector.Dispose();
//                    throw;
//                }
//            });

//            _detector = sessions.detector;
//            _recognizer = sessions.recognizer;
//            _recognizerInput = sessions.inputName;
//        }
//        finally
//        {
//            _initGate.Release();
//        }
//    }
//    private static async Task<string> CopyAssetToCacheAsync(string name)
//    {
//        var path = Path.Combine(FileSystem.CacheDirectory, name);
//        if (File.Exists(path)) return path;

//        var tmp = path + ".tmp";
//        await using (var src = await FileSystem.OpenAppPackageFileAsync(name))
//        await using (var dst = File.Create(tmp))
//            await src.CopyToAsync(dst);

//        File.Move(tmp, path, true);
//        return path;
//    }

//    private static async Task<byte[]> ReadAssetAsync(string name)
//    {
//        await using var stream = await FileSystem.OpenAppPackageFileAsync(name);
//        using var ms = new MemoryStream();
//        await stream.CopyToAsync(ms);
//        return ms.ToArray();
//    }

//    private float[] Embed(SKBitmap aligned112)
//    {
//        // ArcFace input: RGB, (x - 127.5) / 127.5, NCHW.
//        const int n = FaceSize * FaceSize;
//        var px = aligned112.Pixels;
//        var data = new float[3 * n];
//        for (var i = 0; i < n; i++)
//        {
//            var p = px[i];
//            data[i] = (p.Red - 127.5f) / 127.5f;
//            data[n + i] = (p.Green - 127.5f) / 127.5f;
//            data[2 * n + i] = (p.Blue - 127.5f) / 127.5f;
//        }

//        var tensor = new DenseTensor<float>(data, new[] { 1, 3, FaceSize, FaceSize });
//        using var results = _recognizer!.Run(new[] { NamedOnnxValue.CreateFromTensor(_recognizerInput!, tensor) });
//        var v = results.First().AsEnumerable<float>().ToArray();

//        var norm = MathF.Sqrt(v.Sum(x => x * x));
//        if (norm < 1e-12f) throw new InvalidOperationException("The face model returned an invalid embedding.");
//        for (var i = 0; i < v.Length; i++) v[i] /= norm;
//        return v;
//    }

//    private static double Cosine(float[] a, float[] b)
//    {
//        double dot = 0;
//        for (var i = 0; i < a.Length; i++) dot += a[i] * b[i]; // both L2-normalised
//        return dot;
//    }

//    // ----- Encrypted template storage ---------------------------------------
//    // File = nonce(12) | tag(16) | ciphertext;  plaintext = count(int) | dim(int) | floats

//    private async Task<List<float[]>> LoadSamplesAsync()
//    {
//        if (!File.Exists(_templatePath)) return new List<float[]>();

//        try
//        {
//            var blob = await File.ReadAllBytesAsync(_templatePath);
//            if (blob.Length < 28) throw new InvalidDataException("Invalid face template.");

//            var key = await GetEncryptionKeyAsync();
//            var plain = new byte[blob.Length - 28];
//            using (var aes = new AesGcm(key, 16))
//                aes.Decrypt(blob.AsSpan(0, 12), blob.AsSpan(28), blob.AsSpan(12, 16), plain);

//            var count = BitConverter.ToInt32(plain, 0);
//            var dim = BitConverter.ToInt32(plain, 4);
//            if (count < 1 || count > MaxSamples ||
//                dim < 1 || dim > 4096 ||
//                plain.Length != 8 + count * dim * sizeof(float))
//            {
//                throw new InvalidDataException("Invalid face template data.");
//            }
//            var list = new List<float[]>(count);
//            for (var i = 0; i < count; i++)
//            {
//                var v = new float[dim];
//                Buffer.BlockCopy(plain, 8 + i * dim * sizeof(float), v, 0, dim * sizeof(float));
//                list.Add(v);
//            }
//            return list;
//        }
//        catch (Exception ex) when (ex is CryptographicException or InvalidDataException or ArgumentException or OverflowException)
//        {
//            // e.g. app data restored from backup but the SecureStorage key wasn't: treat as "not registered"
//            return new List<float[]>();
//        }
//    }

//    private async Task SaveSamplesAsync(List<float[]> samples)
//    {
//        var dim = samples[0].Length;
//        var plain = new byte[8 + samples.Count * dim * sizeof(float)];
//        BitConverter.GetBytes(samples.Count).CopyTo(plain, 0);
//        BitConverter.GetBytes(dim).CopyTo(plain, 4);
//        for (var i = 0; i < samples.Count; i++)
//            Buffer.BlockCopy(samples[i], 0, plain, 8 + i * dim * sizeof(float), dim * sizeof(float));

//        var key = await GetEncryptionKeyAsync();
//        var nonce = RandomNumberGenerator.GetBytes(12);
//        var tag = new byte[16];
//        var cipher = new byte[plain.Length];
//        using (var aes = new AesGcm(key, 16))
//            aes.Encrypt(nonce, plain, cipher, tag);

//        var blob = new byte[28 + cipher.Length];
//        nonce.CopyTo(blob, 0);
//        tag.CopyTo(blob, 12);
//        cipher.CopyTo(blob, 28);
//        await File.WriteAllBytesAsync(_templatePath, blob);
//    }

//    private static async Task<byte[]> GetEncryptionKeyAsync()
//    {
//        var saved = await SecureStorage.Default.GetAsync(KeyName);
//        if (!string.IsNullOrEmpty(saved)) return Convert.FromBase64String(saved);

//        var key = RandomNumberGenerator.GetBytes(32);
//        await SecureStorage.Default.SetAsync(KeyName, Convert.ToBase64String(key));
//        return key;
//    }

//    // ----- Image decode (applies EXIF rotation: phone photos are often sideways) ------

//    private static SKBitmap DecodeOriented(byte[] bytes)
//    {
//        using var data = SKData.CreateCopy(bytes);
//        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException("Invalid face image.");
//        var bmp = SKBitmap.Decode(codec) ?? throw new InvalidDataException("Invalid face image.");

//        var angle = codec.EncodedOrigin switch
//        {
//            SKEncodedOrigin.RightTop => 90,
//            SKEncodedOrigin.BottomRight => 180,
//            SKEncodedOrigin.LeftBottom => 270,
//            _ => 0
//        };
//        if (angle == 0) return bmp;

//        var swap = angle != 180;
//        var rotated = new SKBitmap(swap ? bmp.Height : bmp.Width, swap ? bmp.Width : bmp.Height);
//        using (var canvas = new SKCanvas(rotated))
//        {
//            canvas.Translate(rotated.Width / 2f, rotated.Height / 2f);
//            canvas.RotateDegrees(angle);
//            canvas.Translate(-bmp.Width / 2f, -bmp.Height / 2f);
//            canvas.DrawBitmap(bmp, 0, 0);
//        }
//        bmp.Dispose();
//        return rotated;
//    }

//    // ----- Alignment: 5 landmarks -> standard 112x112 face --------------------------

//    private static readonly SKPoint[] Template =
//    {
//        new(38.2946f, 51.6963f), // left eye (image-left)
//        new(73.5318f, 51.5014f), // right eye
//        new(56.0252f, 71.7366f), // nose
//        new(41.5493f, 92.3655f), // left mouth corner
//        new(70.7299f, 92.2041f)  // right mouth corner
//    };

//    private static SKBitmap Align(SKBitmap src, SKPoint[] lm)
//    {
//        // Least-squares similarity transform (scale + rotation + translation).
//        double msx = lm.Average(p => p.X), msy = lm.Average(p => p.Y);
//        double mdx = Template.Average(p => p.X), mdy = Template.Average(p => p.Y);

//        double numA = 0, numB = 0, den = 0;

//        for (var i = 0; i < 5; i++)
//        {
//            double sx = lm[i].X - msx, sy = lm[i].Y - msy;
//            double dx = Template[i].X - mdx, dy = Template[i].Y - mdy;

//            numA += sx * dx + sy * dy;
//            numB += sx * dy - sy * dx;
//            den += sx * sx + sy * sy;
//        }

//        if (den < 1e-8)
//            throw new InvalidOperationException(
//                "Face landmarks are invalid. Please capture another photo.");

//        var a = (float)(numA / den);
//        var b = (float)(numB / den);

//        var matrix = new SKMatrix
//        {
//            ScaleX = a,
//            SkewX = -b,
//            TransX = (float)(mdx - (a * msx - b * msy)),
//            SkewY = b,
//            ScaleY = a,
//            TransY = (float)(mdy - (b * msx + a * msy)),
//            Persp2 = 1
//        };

//        var dst = new SKBitmap(
//            FaceSize,
//            FaceSize,
//            SKColorType.Bgra8888,
//            SKAlphaType.Premul);

//        using var canvas = new SKCanvas(dst);
//        using var paint = new SKPaint { IsAntialias = true };

//        canvas.Clear(SKColors.Black);
//        canvas.SetMatrix(matrix);

//        // No FilterQuality property: compatible with older SkiaSharp APIs.
//        canvas.DrawBitmap(src, 0f, 0f, paint);

//        return dst;
//    }

//    // ----- Face detector (YuNet) ----------------------------------------------------

//    private sealed record DetectedFace(float Score, float X, float Y, float W, float H, SKPoint[] Landmarks);

//    private sealed class YuNetDetector : IDisposable
//    {
//        private const int InputSize = 640;
//        private static readonly int[] Strides = { 8, 16, 32 };

//        private readonly InferenceSession _session;
//        private readonly string _inputName;

//        public YuNetDetector(byte[] modelBytes)
//        {
//            _session = new InferenceSession(modelBytes);
//            _inputName = _session.InputMetadata.Keys.First();
//        }

//        public List<DetectedFace> Detect(SKBitmap image, float minScore)
//        {
//            // Letterbox into 640x640, keeping aspect ratio.
//            var scale = Math.Min((float)InputSize / image.Width, (float)InputSize / image.Height);
//            var newW = (int)Math.Round(image.Width * scale);
//            var newH = (int)Math.Round(image.Height * scale);
//            var padX = (InputSize - newW) / 2f;
//            var padY = (InputSize - newH) / 2f;

//            using var canvasBmp = new SKBitmap(
//                InputSize,
//                InputSize,
//                SKColorType.Bgra8888,
//                SKAlphaType.Premul);

//            using (var canvas = new SKCanvas(canvasBmp))
//            {
//                canvas.Clear(SKColors.Black);

//                using var paint = new SKPaint
//                {
//                    IsAntialias = true
//                };

//                canvas.DrawBitmap(
//                    image,
//                    new SKRect(
//                        padX,
//                        padY,
//                        padX + newW,
//                        padY + newH),
//                    new SKRect(
//                        padX,
//                        padY,
//                        padX + newW,
//                        padY + newH),
//                    new SKSamplingOptions(SKFilterMode.Linear),
//                    paint);
//            }

//            // YuNet input: BGR, raw 0-255, NCHW.
//            const int n = InputSize * InputSize;
//            var px = canvasBmp.Pixels;
//            var data = new float[3 * n];
//            for (var i = 0; i < n; i++)
//            {
//                var p = px[i];
//                data[i] = p.Blue;
//                data[n + i] = p.Green;
//                data[2 * n + i] = p.Red;
//            }

//            var tensor = new DenseTensor<float>(data, new[] { 1, 3, InputSize, InputSize });
//            using var outputs = _session.Run(new[] { NamedOnnxValue.CreateFromTensor(_inputName, tensor) });
//            var byName = outputs.ToDictionary(o => o.Name, o => o.AsEnumerable<float>().ToArray());

//            if (!byName.ContainsKey("cls_8"))
//                throw new InvalidOperationException(
//                    "Unexpected YuNet outputs: " + string.Join(", ", byName.Keys) +
//                    ". Use face_detection_yunet_2023mar.onnx.");

//            var candidates = new List<DetectedFace>();
//            foreach (var s in Strides)
//            {
//                var cls = byName[$"cls_{s}"];
//                var obj = byName[$"obj_{s}"];
//                var bbox = byName[$"bbox_{s}"];
//                var kps = byName[$"kps_{s}"];
//                var cols = InputSize / s;

//                for (var i = 0; i < cols * cols; i++)
//                {
//                    var score = MathF.Sqrt(Math.Clamp(cls[i], 0, 1) * Math.Clamp(obj[i], 0, 1));
//                    if (score < minScore) continue;

//                    int r = i / cols, c = i % cols;
//                    var cx = (c + bbox[i * 4]) * s;
//                    var cy = (r + bbox[i * 4 + 1]) * s;
//                    var w = MathF.Exp(bbox[i * 4 + 2]) * s;
//                    var h = MathF.Exp(bbox[i * 4 + 3]) * s;

//                    var lm = new SKPoint[5];
//                    for (var k = 0; k < 5; k++)
//                    {
//                        var lx = (kps[i * 10 + k * 2] + c) * s;
//                        var ly = (kps[i * 10 + k * 2 + 1] + r) * s;
//                        lm[k] = new SKPoint((lx - padX) / scale, (ly - padY) / scale); // back to original image coords
//                    }

//                    candidates.Add(new DetectedFace(score,
//                        (cx - w / 2 - padX) / scale, (cy - h / 2 - padY) / scale, w / scale, h / scale, lm));
//                }
//            }

//            return Nms(candidates, 0.3f);
//        }

//        private static List<DetectedFace> Nms(List<DetectedFace> faces, float iouThreshold)
//        {
//            var kept = new List<DetectedFace>();
//            foreach (var f in faces.OrderByDescending(f => f.Score))
//                if (kept.All(k => Iou(k, f) < iouThreshold))
//                    kept.Add(f);
//            return kept;
//        }

//        private static float Iou(DetectedFace a, DetectedFace b)
//        {
//            var x1 = Math.Max(a.X, b.X);
//            var y1 = Math.Max(a.Y, b.Y);
//            var x2 = Math.Min(a.X + a.W, b.X + b.W);
//            var y2 = Math.Min(a.Y + a.H, b.Y + b.H);
//            var inter = Math.Max(0, x2 - x1) * Math.Max(0, y2 - y1);
//            var union = a.W * a.H + b.W * b.H - inter;
//            return union <= 0 ? 0 : inter / union;
//        }

//        public void Dispose() => _session.Dispose();
//    }

//    public void Dispose()
//    {
//        _detector?.Dispose();
//        _recognizer?.Dispose();
//        _gate.Dispose();
//        _initGate.Dispose();
//    }
//}