using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

public static class PreparePaintedCombatAtlases
{
    public const int CellSize = 496;
    public const int GroundBaseline = 456;
    private static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

    private sealed class SpriteFrame
    {
        public byte[] Pixels;
        public int Width;
        public int Height;
        public Rectangle Bounds;
        public int OffsetX;
        public int OffsetY;
    }

    /// <summary>
    /// Converts the painted approval plates to a RGBA atlas and matching Unity sprite metadata.
    /// The project's imported painted Idle.png provides the scale reference.
    /// </summary>
    public static void Run(string clip, string frontPath, string rearPath, string idleAtlasPath, string outputDirectory,
        string previewPath, int[] frontRowBounds = null, int[] rearRowBounds = null,
        int[][] frontColumnBounds = null, int[][] rearColumnBounds = null)
    {
        bool stance = clip == "CombatIdle";
        if (!stance && clip != "Attack_01" && clip != "Attack_02" && clip != "Hurt" && clip != "Death")
            throw new ArgumentException("Unknown painted combat clip.", nameof(clip));

        int frameCount = stance ? 1 : 4;
        var frames = new SpriteFrame[8, frameCount];
        if (stance)
        {
            using var sheet = new Bitmap(frontPath);
            string[] layout = { "S", "SE", "E", "NE", "N", "NW", "W", "SW" };
            for (int index = 0; index < layout.Length; index++)
                frames[Array.IndexOf(Compass, layout[index]), 0] = Extract(sheet, index % 4, index / 4, 2, frontRowBounds, frontColumnBounds);
        }
        else
        {
            LoadRows(frontPath, new[] { "S", "SE", "E" }, frames, frontRowBounds, frontColumnBounds);
            LoadRows(rearPath, new[] { "N", "NE" }, frames, rearRowBounds, rearColumnBounds);
            for (int index = 1; index <= 3; index++)
                for (int frame = 0; frame < frameCount; frame++)
                    frames[8 - index, frame] = Mirror(frames[index, frame]);
        }

        using var idleAtlas = new Bitmap(idleAtlasPath);
        if (idleAtlas.Height != 8 * idleAtlas.Width)
            throw new ArgumentException("The approved Idle atlas must have eight equally sized directions.", nameof(idleAtlasPath));

        for (int direction = 0; direction < 8; direction++)
        {
            var idle = GetIdleBounds(idleAtlas, direction);
            PlaceFrames(frames, direction, idle, idleAtlas.Width, clip);
        }

        Directory.CreateDirectory(outputDirectory);
        string png = Path.Combine(outputDirectory, clip + ".png");
        using var atlas = BuildAtlas(frames);
        using (var stream = new MemoryStream())
        {
            atlas.Save(stream, ImageFormat.Png);
            File.WriteAllBytes(png, stream.ToArray());
        }
        WriteMetadata(png + ".meta", idleAtlasPath + ".meta", clip, frameCount);
        if (!string.IsNullOrEmpty(previewPath)) WritePreview(atlas, previewPath, frameCount);
    }

    private static void LoadRows(string path, string[] directions, SpriteFrame[,] frames, int[] rowBounds, int[][] columnBounds)
    {
        using var sheet = new Bitmap(path);
        for (int row = 0; row < directions.Length; row++)
            for (int frame = 0; frame < frames.GetLength(1); frame++)
                frames[Array.IndexOf(Compass, directions[row]), frame] = Extract(sheet, frame, row, directions.Length, rowBounds, columnBounds);
    }

    private static Rectangle GetIdleBounds(Bitmap atlas, int direction)
    {
        int size = atlas.Width;
        using var cell = atlas.Clone(new Rectangle(0, direction * size, size, size), PixelFormat.Format32bppArgb);
        var data = cell.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int count = size * size;
        var bytes = new byte[count * 4];
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        cell.UnlockBits(data);
        return Bounds(bytes, size, size);
    }

    private static Rectangle Bounds(byte[] pixels, int width, int height)
    {
        int left = width, right = 0, top = height, bottom = 0;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (pixels[(y * width + x) * 4 + 3] < 128) continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x + 1);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y + 1);
            }

        if (right <= left || bottom <= top)
            throw new InvalidOperationException("No subject was found in an animation cell.");
        return Rectangle.FromLTRB(left, top, right, bottom);
    }

    private static SpriteFrame Mirror(SpriteFrame frame)
    {
        int width = frame.Width;
        var bytes = new byte[frame.Pixels.Length];
        for (int y = 0; y < frame.Height; y++)
            for (int x = 0; x < width; x++)
                Buffer.BlockCopy(frame.Pixels, (y * width + x) * 4, bytes, (y * width + width - 1 - x) * 4, 4);
        return new SpriteFrame
        {
            Pixels = bytes, Width = width, Height = frame.Height,
            Bounds = Rectangle.FromLTRB(width - frame.Bounds.Right, frame.Bounds.Top, width - frame.Bounds.Left, frame.Bounds.Bottom),
        };
    }

    private static void PlaceFrames(SpriteFrame[,] frames, int direction, Rectangle idle, int idleSize, string clip)
    {
        int count = frames.GetLength(1);
        var first = frames[direction, 0];
        float xScale = (float)idle.Width / first.Bounds.Width;
        float yScale = (float)idle.Height / first.Bounds.Height;
        float scale = Math.Clamp(yScale, xScale * .80f, xScale * 1.24f);
        // A crouch can lower the silhouette and a raised paw can increase it. Use one scale per direction.
        if (clip == "CombatIdle") scale = Math.Max(Math.Min(xScale, yScale), yScale * .73f);
        for (int index = 0; index < count; index++)
        {
            var bounds = frames[direction, index].Bounds;
            scale = Math.Min(scale, Math.Min((CellSize - 12f) / bounds.Width, (GroundBaseline - 8f) / bounds.Height));
        }

        float firstCenter = first.Bounds.Left + first.Bounds.Width * .5f - first.Width * .5f;
        float centerAdjustment = idle.Left + idle.Width * .5f - idleSize * .5f;
        for (int index = 0; index < count; index++)
        {
            var frame = frames[direction, index] = ScaleFrame(frames[direction, index], scale);
            float desired = CellSize * .5f - frame.Width * .5f - firstCenter * scale + centerAdjustment;
            frame.OffsetX = Math.Clamp((int)Math.Round(desired), 4 - frame.Bounds.Left, CellSize - 4 - frame.Bounds.Right);
            frame.OffsetY = GroundBaseline - frame.Bounds.Bottom;
        }
    }

    private static void WriteMetadata(string path, string templatePath, string clip, int columns)
    {
        var template = File.ReadAllText(templatePath).Replace("\r\n", "\n");
        const string spriteHeader = "    sprites:\n";
        const string idHeader = "    nameFileIdTable:\n";
        int spritesStart = template.IndexOf(spriteHeader, StringComparison.Ordinal) + spriteHeader.Length;
        int spritesEnd = template.IndexOf("\n    outline: []", spritesStart, StringComparison.Ordinal);
        int idStart = template.IndexOf(idHeader, spritesEnd, StringComparison.Ordinal) + idHeader.Length;
        int idEnd = template.IndexOf("  mipmapLimitGroupName", idStart, StringComparison.Ordinal);
        if (spritesEnd < 0 || idEnd < 0) throw new InvalidOperationException("Unexpected painted movement atlas metadata.");

        var text = new StringBuilder(template.Substring(0, spritesStart));
        var ids = new StringBuilder();
        string pivot = ((float)(CellSize - GroundBaseline + 24) / CellSize).ToString("0.00000000", CultureInfo.InvariantCulture);
        for (int row = 0; row < Compass.Length; row++)
            for (int frame = 0; frame < columns; frame++)
            {
                string sprite = $"{Compass[row]}_{frame + 1:00}";
                int id = 100000 + row * 100 + frame;
                int y = (Compass.Length - 1 - row) * CellSize;
                text.Append($"    - serializedVersion: 2\n      name: {sprite}\n      rect:\n        serializedVersion: 2\n");
                text.Append($"        x: {frame * CellSize}\n        y: {y}\n        width: {CellSize}\n        height: {CellSize}\n");
                text.Append($"      alignment: 9\n      pivot: {{x: 0.5, y: {pivot}}}\n");
                text.Append("      border: {x: 0, y: 0, z: 0, w: 0}\n      outline: []\n      physicsShape: []\n      tessellationDetail: 0\n      bones: []\n");
                text.Append($"      spriteID: {StableGuid(clip + '/' + sprite)}\n      internalID: {id}\n");
                text.Append("      vertices: []\n      indices:\n      edges: []\n      weights: []\n");
                ids.Append($"      {sprite}: {id}\n");
            }
        text.Append(template.Substring(spritesEnd + 1, idStart - spritesEnd - 1)).Append(ids).Append(template.Substring(idEnd));
        string originalGuid = template.Split('\n')[1];
        File.WriteAllText(path, text.ToString().Replace(originalGuid, "guid: " + StableGuid(clip)));
    }

    private static string StableGuid(string name) =>
        Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes("mrx/painted-sphinx-combat/" + name))).ToLowerInvariant();

    private static void WritePreview(Bitmap atlas, string path, int columns)
    {
        const int tile = 140;
        using var review = new Bitmap(tile * columns, tile * 8, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(review);
        graphics.Clear(Color.FromArgb(204, 197, 174));
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(atlas, new Rectangle(0, 0, review.Width, review.Height));
        review.Save(path, ImageFormat.Png);
    }
    private static SpriteFrame Extract(Bitmap source, int column, int row, int rows, int[] rowBounds, int[][] columnBounds)
    {
        if (columnBounds != null && columnBounds.Length != rows)
            throw new ArgumentException("Source column bounds must be defined per row.", nameof(columnBounds));
        var columnCut = GetCellBounds(column, 4, source.Width, columnBounds?[row]);
        var rowCut = GetCellBounds(row, rows, source.Height, rowBounds);
        var rectangle = Rectangle.FromLTRB(columnCut.start, rowCut.start, columnCut.end, rowCut.end);
        using var cell = source.Clone(rectangle, PixelFormat.Format32bppArgb);
        var data = cell.LockBits(new Rectangle(0, 0, cell.Width, cell.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int width = cell.Width, height = cell.Height, count = width * height;
        var colors = new byte[count * 4];
        Marshal.Copy(data.Scan0, colors, 0, colors.Length);
        cell.UnlockBits(data);

        var corners = new[] { Sample(colors, width, 4, 4), Sample(colors, width, width - 14, 4), Sample(colors, width, 4, height - 14), Sample(colors, width, width - 14, height - 14) };
        var background = new float[count * 3];
        var mask = new byte[count];
        var distance = new float[count];
        for (int y = 0; y < height; y++)
        {
            float vertical = (float)y / (height - 1);
            for (int x = 0; x < width; x++)
            {
                float horizontal = (float)x / (width - 1);
                int pixel = y * width + x;
                float difference = 0;
                for (int channel = 0; channel < 3; channel++)
                {
                    float top = Lerp(corners[0][channel], corners[1][channel], horizontal);
                    float bottom = Lerp(corners[2][channel], corners[3][channel], horizontal);
                    float matte = Lerp(top, bottom, vertical);
                    background[pixel * 3 + channel] = matte;
                    float delta = colors[pixel * 4 + channel] - matte;
                    difference += delta * delta;
                }
                distance[pixel] = (float)Math.Sqrt(difference);
                if (distance[pixel] <= 12.3f) mask[pixel] = 1;
            }
        }

        var queue = new int[count];
        for (int first = 0; first < count; first++)
        {
            if (mask[first] != 1) continue;
            int length = 0;
            bool outside = false;
            float averageDistance = 0;
            Visit(first, 1, 2);
            for (int cursor = 0; cursor < length; cursor++)
            {
                int pixel = queue[cursor];
                int x = pixel % width, y = pixel / width;
                outside |= x == 0 || x == width - 1 || y == 0 || y == height - 1;
                averageDistance += distance[pixel];
                if (x > 0) Visit(pixel - 1, 1, 2);
                if (x + 1 < width) Visit(pixel + 1, 1, 2);
                if (y > 0) Visit(pixel - width, 1, 2);
                if (y + 1 < height) Visit(pixel + width, 1, 2);
            }
            if (outside || length > 65 && averageDistance / length < 7.7f)
                for (int cursor = 0; cursor < length; cursor++) mask[queue[cursor]] = 3;

            void Visit(int location, byte from, byte to)
            {
                if (mask[location] != from) return;
                mask[location] = to;
                queue[length++] = location;
            }
        }

        for (int pixel = 0; pixel < count; pixel++)
        {
            if (mask[pixel] == 3) { colors[pixel * 4 + 3] = 0; continue; }
            int x = pixel % width, y = pixel / width;
            bool atEdge = x == 0 || x + 1 == width || y == 0 || y + 1 == height ||
                mask[pixel - 1] == 3 || mask[pixel + 1] == 3 || mask[pixel - width] == 3 || mask[pixel + width] == 3;
            if (atEdge)
            {
                float alpha = Math.Clamp((distance[pixel] - 10) / 29, 0, 1);
                colors[pixel * 4 + 3] = (byte)Math.Round(alpha * 255);
                if (alpha > .02f && alpha < .99f)
                    for (int channel = 0; channel < 3; channel++)
                    {
                        float matte = background[pixel * 3 + channel];
                        colors[pixel * 4 + channel] = (byte)Math.Round(Math.Clamp(matte + (colors[pixel * 4 + channel] - matte) / alpha, 0, 255));
                    }
            }
        }

        StripNeighborFragments(colors, width, height, queue);
        return new SpriteFrame
        {
            Pixels = colors, Width = width, Height = height,
            Bounds = Bounds(colors, width, height),
        };
    }

    private static (int start, int end) GetCellBounds(int index, int count, int fullSize, int[] cuts)
    {
        if (cuts == null) return (index * fullSize / count, (index + 1) * fullSize / count);
        if (cuts.Length != count + 1 || cuts[index] < 0 || cuts[index + 1] <= cuts[index] || cuts[index + 1] > fullSize)
            throw new ArgumentException("Source cell bounds must be ordered inside the plate.", nameof(cuts));
        return (cuts[index], cuts[index + 1]);
    }

    // A painted paw or decoration may spill a few pixels into the neighboring source cell.
    // Keep detached effects in the interior and only discard their small fragments on the cut.
    private static void StripNeighborFragments(byte[] colors, int width, int height, int[] queue)
    {
        var visited = new bool[width * height];
        int maxFragmentArea = width * height / 100;
        for (int index = 0; index < visited.Length; index++)
        {
            int length = 0;
            Visit(index);
            bool touchesCut = false;
            for (int cursor = 0; cursor < length; cursor++)
            {
                int pixel = queue[cursor], x = pixel % width, y = pixel / width;
                touchesCut |= x < 4 || x >= width - 4 || y < 4 || y >= height - 4;
                if (x > 0) Visit(pixel - 1);
                if (x < width - 1) Visit(pixel + 1);
                if (y > 0) Visit(pixel - width);
                if (y < height - 1) Visit(pixel + width);
            }
            if (touchesCut && length < maxFragmentArea)
                for (int cursor = 0; cursor < length; cursor++)
                    colors[queue[cursor] * 4 + 3] = 0;

            void Visit(int pixel)
            {
                if (visited[pixel] || colors[pixel * 4 + 3] == 0) return;
                visited[pixel] = true;
                queue[length++] = pixel;
            }
        }
    }

    private static float[] Sample(byte[] data, int width, int left, int top)
    {
        var result = new float[3];
        for (int channel = 0; channel < 3; channel++)
        {
            var values = new byte[100];
            for (int y = 0; y < 10; y++)
                for (int x = 0; x < 10; x++) values[y * 10 + x] = data[((top + y) * width + left + x) * 4 + channel];
            Array.Sort(values);
            result[channel] = values[50];
        }
        return result;
    }

    private static float Lerp(float first, float second, float fraction) => first + (second - first) * fraction;

    private static SpriteFrame ScaleFrame(SpriteFrame frame, float scale)
    {
        using var source = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppArgb);
        var original = source.LockBits(new Rectangle(0, 0, source.Width, source.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(frame.Pixels, 0, original.Scan0, frame.Pixels.Length);
        source.UnlockBits(original);
        int width = (int)Math.Round(frame.Width * scale), height = (int)Math.Round(frame.Height * scale);
        using var reduced = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var painter = Graphics.FromImage(reduced))
        {
            painter.CompositingMode = CompositingMode.SourceCopy;
            painter.InterpolationMode = InterpolationMode.HighQualityBicubic;
            painter.DrawImage(source, new Rectangle(0, 0, width, height), new Rectangle(0, 0, source.Width, source.Height), GraphicsUnit.Pixel);
        }
        var scaled = reduced.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var pixels = new byte[width * height * 4];
        Marshal.Copy(scaled.Scan0, pixels, 0, pixels.Length);
        reduced.UnlockBits(scaled);
        return new SpriteFrame
        {
            Pixels = pixels, Width = width, Height = height,
            Bounds = Bounds(pixels, width, height),
        };
    }

    private static Bitmap BuildAtlas(SpriteFrame[,] frames)
    {
        int columns = frames.GetLength(1), rows = frames.GetLength(0);
        var atlas = new Bitmap(columns * CellSize, rows * CellSize, PixelFormat.Format32bppArgb);
        var data = atlas.LockBits(new Rectangle(0, 0, atlas.Width, atlas.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        var atlasData = new byte[atlas.Width * atlas.Height * 4];
        for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                var frame = frames[row, column];
                for (int y = 0; y < frame.Height; y++)
                    for (int x = 0; x < frame.Width; x++)
                    {
                        int pixel = (y * frame.Width + x) * 4;
                        byte alpha = frame.Pixels[pixel + 3];
                        if (alpha == 0) continue;
                        int spriteX = x + frame.OffsetX, spriteY = y + frame.OffsetY;
                        if (spriteX < 0 || spriteX >= CellSize || spriteY < 0 || spriteY >= CellSize)
                        {
                            if (alpha > 128) throw new InvalidOperationException($"Trim would clip {Compass[row]}_{column + 1:00} at {spriteX},{spriteY}.");
                            continue;
                        }
                        int atlasPixel = ((row * CellSize + spriteY) * atlas.Width + column * CellSize + spriteX) * 4;
                        Array.Copy(frame.Pixels, pixel, atlasData, atlasPixel, 4);
                    }
            }
        Marshal.Copy(atlasData, 0, data.Scan0, atlasData.Length);
        atlas.UnlockBits(data);
        return atlas;
    }
}
