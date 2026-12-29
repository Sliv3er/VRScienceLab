using System.IO;
using UnityEditor;
using UnityEngine;

namespace VRScienceLab.Module2.EditorTools
{
    /// <summary>
    /// Draws the few textures the laboratory needs (floor and ceiling tiles, brushed metal,
    /// window sky, safety signs, the scientific wall diagrams and the pictograms of the information
    /// board) and saves them as PNG assets, so the project does not depend on any downloaded texture.
    /// </summary>
    public static class ProceduralTextureFactory
    {
        private const string TextureFolder = Module2SceneBuilder.ModuleRoot + "/Textures/Generated";

        // ------------------------------------------------------------------
        // Surfaces
        // ------------------------------------------------------------------

        public static Texture2D FloorTiles()
        {
            const int size = 256;
            var canvas = new Canvas(size, size, new Color(0.93f, 0.94f, 0.95f));
            var random = new System.Random(11);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float noise = (float)random.NextDouble() * 0.035f;
                    canvas.Multiply(x, y, 0.965f + noise);
                }
            }

            // One tile per texture repeat: grout line along two edges.
            Color grout = new Color(0.70f, 0.73f, 0.76f);
            canvas.FillRect(0, 0, size, 3, grout);
            canvas.FillRect(0, 0, 3, size, grout);
            return Save("Floor_Tiles", canvas, true);
        }

        public static Texture2D CeilingTiles()
        {
            const int size = 128;
            var canvas = new Canvas(size, size, new Color(0.97f, 0.97f, 0.98f));
            Color joint = new Color(0.82f, 0.84f, 0.86f);
            canvas.FillRect(0, 0, size, 2, joint);
            canvas.FillRect(0, 0, 2, size, joint);
            return Save("Ceiling_Tiles", canvas, true);
        }

        public static Texture2D BrushedMetal()
        {
            const int size = 128;
            var canvas = new Canvas(size, size, Color.white);
            var random = new System.Random(5);
            for (int y = 0; y < size; y++)
            {
                float line = 0.90f + (float)random.NextDouble() * 0.10f;
                for (int x = 0; x < size; x++)
                {
                    canvas.Set(x, y, new Color(line, line, line));
                }
            }

            return Save("Brushed_Metal", canvas, true);
        }

        public static Texture2D SkyGradient()
        {
            const int width = 8;
            const int height = 128;
            var canvas = new Canvas(width, height, Color.white);
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                Color color = Color.Lerp(new Color(0.86f, 0.93f, 0.98f), new Color(0.42f, 0.68f, 0.95f), t);
                for (int x = 0; x < width; x++) canvas.Set(x, y, color);
            }

            return Save("Window_Sky", canvas, false);
        }

        // ------------------------------------------------------------------
        // Signs (pictograms only, no text)
        // ------------------------------------------------------------------

        /// <summary>Yellow warning triangle with three heat waves: hot surface.</summary>
        public static Texture2D HotSurfaceSign()
        {
            const int size = 128;
            var canvas = new Canvas(size, size, new Color(0.98f, 0.80f, 0.10f));
            Color black = new Color(0.08f, 0.08f, 0.08f);
            canvas.Triangle(new Vector2(64, 118), new Vector2(8, 14), new Vector2(120, 14), black);
            canvas.Triangle(new Vector2(64, 100), new Vector2(24, 23), new Vector2(104, 23), new Color(0.98f, 0.80f, 0.10f));
            for (int i = -1; i <= 1; i++)
            {
                float x = 64 + i * 14;
                canvas.Line(new Vector2(x - 3, 34), new Vector2(x + 3, 46), 2.2f, black);
                canvas.Line(new Vector2(x + 3, 46), new Vector2(x - 3, 58), 2.2f, black);
                canvas.Line(new Vector2(x - 3, 58), new Vector2(x + 3, 70), 2.2f, black);
            }

            canvas.FillRect(34, 28, 60, 4, black);
            return Save("Sign_HotSurface", canvas, false);
        }

        /// <summary>Blue mandatory-action disc with safety goggles.</summary>
        public static Texture2D GogglesSign()
        {
            const int size = 128;
            var canvas = new Canvas(size, size, Color.white);
            Color blue = new Color(0.05f, 0.33f, 0.68f);
            canvas.Disc(new Vector2(64, 64), 60, blue);
            canvas.Disc(new Vector2(44, 62), 17, Color.white);
            canvas.Disc(new Vector2(84, 62), 17, Color.white);
            canvas.Disc(new Vector2(44, 62), 11, blue);
            canvas.Disc(new Vector2(84, 62), 11, blue);
            canvas.FillRect(58, 60, 12, 6, Color.white);
            canvas.Line(new Vector2(27, 66), new Vector2(12, 74), 4f, Color.white);
            canvas.Line(new Vector2(101, 66), new Vector2(116, 74), 4f, Color.white);
            return Save("Sign_Goggles", canvas, false);
        }

        /// <summary>Blue mandatory-action disc with a lab coat.</summary>
        public static Texture2D LabCoatSign()
        {
            const int size = 128;
            var canvas = new Canvas(size, size, Color.white);
            Color blue = new Color(0.05f, 0.33f, 0.68f);
            canvas.Disc(new Vector2(64, 64), 60, blue);
            canvas.FillRect(42, 22, 44, 66, Color.white);
            canvas.Triangle(new Vector2(42, 88), new Vector2(22, 60), new Vector2(42, 62), Color.white);
            canvas.Triangle(new Vector2(86, 88), new Vector2(106, 60), new Vector2(86, 62), Color.white);
            canvas.Triangle(new Vector2(64, 62), new Vector2(54, 88), new Vector2(74, 88), blue);
            canvas.Line(new Vector2(64, 22), new Vector2(64, 62), 2f, blue);
            canvas.Disc(new Vector2(64, 98), 9, Color.white);
            return Save("Sign_LabCoat", canvas, false);
        }

        // ------------------------------------------------------------------
        // Scientific diagrams for the wall frames (graphics only)
        // ------------------------------------------------------------------

        /// <summary>Periodic-table style grid of element blocks.</summary>
        public static Texture2D PeriodicGrid()
        {
            const int width = 512;
            const int height = 320;
            var canvas = new Canvas(width, height, new Color(0.96f, 0.97f, 0.98f));
            Color[] groups =
            {
                new Color(0.93f, 0.42f, 0.38f), new Color(0.96f, 0.67f, 0.32f), new Color(0.98f, 0.85f, 0.40f),
                new Color(0.47f, 0.76f, 0.55f), new Color(0.36f, 0.68f, 0.86f), new Color(0.50f, 0.52f, 0.82f),
                new Color(0.74f, 0.52f, 0.80f),
            };
            // Rows and the columns they occupy, like the real table.
            int[][] rows =
            {
                new[] { 0, 17 },
                new[] { 0, 1, 12, 13, 14, 15, 16, 17 },
                new[] { 0, 1, 12, 13, 14, 15, 16, 17 },
                null, null, null, null,
            };
            const int cell = 24;
            const int originX = 28;
            for (int r = 0; r < 7; r++)
            {
                int y = height - 46 - r * (cell + 3);
                for (int c = 0; c < 18; c++)
                {
                    if (rows[r] != null && System.Array.IndexOf(rows[r], c) < 0) continue;
                    Color color = c == 0 ? groups[0] : c == 1 ? groups[1] : c < 12 ? groups[4] : c < 15 ? groups[3] : c < 17 ? groups[2] : groups[6];
                    canvas.FillRect(originX + c * (cell + 2), y, cell, cell, color);
                    canvas.FillRect(originX + c * (cell + 2) + 3, y + cell - 7, 8, 3, new Color(1f, 1f, 1f, 0.75f));
                }
            }

            for (int r = 0; r < 2; r++)
            {
                int y = 30 - r * (cell + 3) + 20;
                for (int c = 3; c < 17; c++)
                {
                    canvas.FillRect(originX + c * (cell + 2), y - 14, cell, cell, r == 0 ? groups[5] : groups[1]);
                }
            }

            canvas.FillRect(0, height - 14, width, 14, new Color(0.10f, 0.55f, 0.70f));
            return Save("Diagram_PeriodicGrid", canvas, false);
        }

        /// <summary>Ball-and-stick molecule built from hexagonal rings.</summary>
        public static Texture2D Molecule()
        {
            const int width = 320;
            const int height = 400;
            var canvas = new Canvas(width, height, new Color(0.07f, 0.11f, 0.15f));
            Color bond = new Color(0.72f, 0.80f, 0.86f);
            Color carbon = new Color(0.20f, 0.78f, 0.92f);
            Color oxygen = new Color(0.95f, 0.38f, 0.32f);
            Color nitrogen = new Color(0.98f, 0.80f, 0.30f);

            Vector2[] centers = { new Vector2(118, 250), new Vector2(202, 250), new Vector2(160, 177) };
            const float radius = 48f;
            foreach (Vector2 center in centers)
            {
                for (int i = 0; i < 6; i++)
                {
                    Vector2 a = center + Polar(radius, 30 + i * 60);
                    Vector2 b = center + Polar(radius, 30 + (i + 1) * 60);
                    canvas.Line(a, b, 3.5f, bond);
                }
            }

            canvas.Line(centers[2] + Polar(radius, 270), new Vector2(160, 84), 3.5f, bond);
            canvas.Line(new Vector2(160, 84), new Vector2(118, 52), 3.5f, bond);
            canvas.Line(new Vector2(160, 84), new Vector2(204, 52), 3.5f, bond);
            canvas.Line(centers[0] + Polar(radius, 150), new Vector2(42, 300), 3.5f, bond);
            canvas.Line(centers[1] + Polar(radius, 30), new Vector2(280, 300), 3.5f, bond);

            foreach (Vector2 center in centers)
            {
                for (int i = 0; i < 6; i++) canvas.Disc(center + Polar(radius, 30 + i * 60), 9, carbon);
            }

            canvas.Disc(new Vector2(160, 84), 11, nitrogen);
            canvas.Disc(new Vector2(118, 52), 12, oxygen);
            canvas.Disc(new Vector2(204, 52), 12, oxygen);
            canvas.Disc(new Vector2(42, 300), 12, oxygen);
            canvas.Disc(new Vector2(280, 300), 11, nitrogen);
            canvas.FillRect(0, height - 12, width, 12, new Color(0.10f, 0.75f, 0.90f));
            return Save("Diagram_Molecule", canvas, false);
        }

        /// <summary>Heating curve: temperature against time with two plateaus.</summary>
        public static Texture2D HeatingCurve()
        {
            const int width = 400;
            const int height = 300;
            var canvas = new Canvas(width, height, new Color(0.96f, 0.97f, 0.98f));
            Color grid = new Color(0.84f, 0.87f, 0.90f);
            Color axis = new Color(0.20f, 0.24f, 0.28f);
            for (int i = 1; i < 8; i++) canvas.FillRect(50 + i * 40, 40, 1, 220, grid);
            for (int i = 1; i < 6; i++) canvas.FillRect(50, 40 + i * 40, 320, 1, grid);
            canvas.FillRect(50, 40, 2, 222, axis);
            canvas.FillRect(50, 40, 322, 2, axis);

            Vector2[] curve =
            {
                new Vector2(50, 60), new Vector2(110, 110), new Vector2(170, 110),
                new Vector2(250, 205), new Vector2(320, 205), new Vector2(368, 245),
            };
            for (int i = 0; i < curve.Length - 1; i++)
            {
                bool plateau = Mathf.Approximately(curve[i].y, curve[i + 1].y);
                canvas.Line(curve[i], curve[i + 1], 4f, plateau ? new Color(0.10f, 0.62f, 0.80f) : new Color(0.92f, 0.36f, 0.26f));
            }

            foreach (Vector2 point in curve) canvas.Disc(point, 5, axis);
            canvas.FillRect(0, height - 12, width, 12, new Color(0.92f, 0.36f, 0.26f));
            return Save("Diagram_HeatingCurve", canvas, false);
        }

        // ------------------------------------------------------------------
        // Information board pictograms
        // ------------------------------------------------------------------

        /// <summary>Pictograms drawn for the laboratory information board.</summary>
        public enum BoardIconKind
        {
            Emblem,
            Safety,
            Equipment,
            Instructions,
            Status,
            Notices,
            Measurements,
            Scale,
            Heating,
            Thermometer,
            Cabinet,
            Robot,
        }

        /// <summary>
        /// Section pictogram: a rounded tile in <paramref name="tile"/> on <paramref name="background"/>
        /// (the colour of the surface it is placed on), drawn in <paramref name="ink"/> with details
        /// in <paramref name="accent"/>. 128 x 128 px, shown at about 60 mm on the board.
        /// </summary>
        /// <param name="variant">Suffix of the texture name, for a second colour scheme of the same pictogram (the texture file is named after the kind and the variant).</param>
        public static Texture2D BoardIcon(BoardIconKind kind, Color background, Color tile, Color ink, Color accent, string variant = "")
        {
            const int size = 128;
            var canvas = new Canvas(size, size, background);
            canvas.RoundedRect(4, 4, size - 8, size - 8, 26, tile);
            var c = new Vector2(64f, 64f);

            switch (kind)
            {
                case BoardIconKind.Emblem:
                    // Atom: three orbits around a nucleus.
                    for (int i = 0; i < 3; i++) canvas.Ellipse(c, 44f, 17f, i * 60f, 2.4f, ink);
                    canvas.Disc(c, 9.5f, accent);
                    break;

                case BoardIconKind.Safety:
                    // Shield with a check mark.
                    canvas.RoundedRect(34, 62, 60, 40, 8, ink);
                    canvas.Triangle(new Vector2(34f, 70f), new Vector2(94f, 70f), new Vector2(64f, 22f), ink);
                    canvas.Line(new Vector2(49f, 66f), new Vector2(60f, 53f), 4.5f, tile);
                    canvas.Line(new Vector2(60f, 53f), new Vector2(80f, 82f), 4.5f, tile);
                    break;

                case BoardIconKind.Equipment:
                    // Erlenmeyer flask with liquid.
                    canvas.FillRect(55, 76, 18, 26, ink);
                    canvas.Line(new Vector2(49f, 102f), new Vector2(79f, 102f), 3.5f, ink);
                    canvas.Triangle(new Vector2(55f, 78f), new Vector2(73f, 78f), new Vector2(100f, 28f), ink);
                    canvas.Triangle(new Vector2(55f, 78f), new Vector2(100f, 28f), new Vector2(28f, 28f), ink);
                    canvas.Triangle(new Vector2(44f, 48f), new Vector2(84f, 48f), new Vector2(92f, 33f), accent);
                    canvas.Triangle(new Vector2(44f, 48f), new Vector2(92f, 33f), new Vector2(36f, 33f), accent);
                    break;

                case BoardIconKind.Instructions:
                    // Numbered list: three bullets with their lines.
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 90f - i * 26f;
                        canvas.Disc(new Vector2(38f, y), 6.5f, accent);
                        canvas.Line(new Vector2(54f, y), new Vector2(96f, y), 4.2f, ink);
                    }

                    break;

                case BoardIconKind.Status:
                    // Activity trace.
                    Vector2[] trace =
                    {
                        new Vector2(22f, 60f), new Vector2(44f, 60f), new Vector2(55f, 88f), new Vector2(70f, 34f),
                        new Vector2(81f, 60f), new Vector2(106f, 60f),
                    };
                    for (int i = 0; i < trace.Length - 1; i++) canvas.Line(trace[i], trace[i + 1], 4.2f, i == 2 || i == 1 || i == 3 ? accent : ink);
                    break;

                case BoardIconKind.Notices:
                    // Attention triangle.
                    canvas.Triangle(new Vector2(64f, 104f), new Vector2(24f, 30f), new Vector2(104f, 30f), ink);
                    canvas.Line(new Vector2(64f, 82f), new Vector2(64f, 56f), 5f, tile);
                    canvas.Disc(new Vector2(64f, 42f), 5.5f, tile);
                    break;

                case BoardIconKind.Measurements:
                    // Bar chart on a base line.
                    canvas.Line(new Vector2(26f, 30f), new Vector2(102f, 30f), 3.2f, ink);
                    canvas.FillRect(34, 34, 14, 28, ink);
                    canvas.FillRect(57, 34, 14, 60, accent);
                    canvas.FillRect(80, 34, 14, 44, ink);
                    break;

                case BoardIconKind.Scale:
                    canvas.RoundedRect(26, 28, 76, 20, 6, ink);
                    canvas.FillRect(52, 34, 24, 8, accent);
                    canvas.Line(new Vector2(64f, 48f), new Vector2(64f, 70f), 4.5f, ink);
                    canvas.Line(new Vector2(28f, 76f), new Vector2(100f, 76f), 5f, ink);
                    canvas.RoundedRect(46, 82, 36, 20, 5, accent);
                    break;

                case BoardIconKind.Heating:
                    canvas.RoundedRect(30, 24, 68, 18, 5, ink);
                    canvas.Line(new Vector2(24f, 48f), new Vector2(104f, 48f), 5f, ink);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 42f + i * 22f;
                        canvas.Line(new Vector2(x, 60f), new Vector2(x + 7f, 72f), 3.2f, accent);
                        canvas.Line(new Vector2(x + 7f, 72f), new Vector2(x - 3f, 86f), 3.2f, accent);
                        canvas.Line(new Vector2(x - 3f, 86f), new Vector2(x + 4f, 100f), 3.2f, accent);
                    }

                    break;

                case BoardIconKind.Thermometer:
                    canvas.Line(new Vector2(64f, 44f), new Vector2(64f, 100f), 9f, ink);
                    canvas.Disc(new Vector2(64f, 36f), 18f, ink);
                    canvas.Line(new Vector2(64f, 44f), new Vector2(64f, 98f), 4.5f, tile);
                    canvas.Disc(new Vector2(64f, 36f), 11f, accent);
                    canvas.Line(new Vector2(64f, 36f), new Vector2(64f, 76f), 4.5f, accent);
                    break;

                case BoardIconKind.Cabinet:
                    canvas.RoundedRect(30, 20, 68, 88, 7, ink);
                    canvas.FillRect(36, 26, 26, 76, tile);
                    canvas.FillRect(66, 26, 26, 76, tile);
                    canvas.Line(new Vector2(57f, 58f), new Vector2(57f, 72f), 2.6f, accent);
                    canvas.Line(new Vector2(71f, 58f), new Vector2(71f, 72f), 2.6f, accent);
                    canvas.Line(new Vector2(38f, 44f), new Vector2(60f, 44f), 1.8f, ink);
                    canvas.Line(new Vector2(68f, 44f), new Vector2(90f, 44f), 1.8f, ink);
                    canvas.Line(new Vector2(38f, 84f), new Vector2(60f, 84f), 1.8f, ink);
                    canvas.Line(new Vector2(68f, 84f), new Vector2(90f, 84f), 1.8f, ink);
                    break;
            }

            if (kind == BoardIconKind.Robot)
            {
                // Robot head: antenna, head with two eyes, neck.
                canvas.Line(new Vector2(64f, 88f), new Vector2(64f, 102f), 2.8f, ink);
                canvas.Disc(new Vector2(64f, 104f), 6f, accent);
                canvas.RoundedRect(30, 42, 68, 46, 12, ink);
                canvas.FillRect(22, 56, 8, 18, ink);
                canvas.FillRect(98, 56, 8, 18, ink);
                canvas.Disc(new Vector2(50f, 66f), 7f, tile);
                canvas.Disc(new Vector2(78f, 66f), 7f, tile);
                canvas.Disc(new Vector2(50f, 66f), 3.5f, accent);
                canvas.Disc(new Vector2(78f, 66f), 3.5f, accent);
                canvas.RoundedRect(48, 24, 32, 14, 5, ink);
            }

            return Save("Board_Icon_" + kind + variant, canvas, false);
        }

        private static Vector2 Polar(float radius, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius);
        }

        // ------------------------------------------------------------------
        // Saving
        // ------------------------------------------------------------------

        private static Texture2D Save(string name, Canvas canvas, bool repeat)
        {
            Module2SceneBuilder.EnsureFolder(TextureFolder);
            string path = $"{TextureFolder}/{name}.png";

            var texture = new Texture2D(canvas.Width, canvas.Height, TextureFormat.RGBA32, false);
            texture.SetPixels(canvas.Pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Minimal software rasteriser (origin bottom-left, like Texture2D).</summary>
        private class Canvas
        {
            public readonly int Width;
            public readonly int Height;
            public readonly Color[] Pixels;

            public Canvas(int width, int height, Color background)
            {
                Width = width;
                Height = height;
                Pixels = new Color[width * height];
                for (int i = 0; i < Pixels.Length; i++) Pixels[i] = background;
            }

            public void Set(int x, int y, Color color)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                int index = y * Width + x;
                Color existing = Pixels[index];
                Pixels[index] = new Color(
                    Mathf.Lerp(existing.r, color.r, color.a),
                    Mathf.Lerp(existing.g, color.g, color.a),
                    Mathf.Lerp(existing.b, color.b, color.a), 1f);
            }

            public void Multiply(int x, int y, float factor)
            {
                int index = y * Width + x;
                Color c = Pixels[index];
                Pixels[index] = new Color(c.r * factor, c.g * factor, c.b * factor, 1f);
            }

            public void FillRect(int x, int y, int width, int height, Color color)
            {
                for (int j = y; j < y + height; j++)
                {
                    for (int i = x; i < x + width; i++) Set(i, j, color);
                }
            }

            /// <summary>Filled rectangle with rounded corners.</summary>
            public void RoundedRect(int x, int y, int width, int height, int radius, Color color)
            {
                radius = Mathf.Min(radius, Mathf.Min(width, height) / 2);
                FillRect(x + radius, y, width - 2 * radius, height, color);
                FillRect(x, y + radius, radius, height - 2 * radius, color);
                FillRect(x + width - radius, y + radius, radius, height - 2 * radius, color);
                Disc(new Vector2(x + radius, y + radius), radius, color);
                Disc(new Vector2(x + width - radius, y + radius), radius, color);
                Disc(new Vector2(x + radius, y + height - radius), radius, color);
                Disc(new Vector2(x + width - radius, y + height - radius), radius, color);
            }

            /// <summary>Outline of an ellipse turned by <paramref name="degrees"/> around its centre.</summary>
            public void Ellipse(Vector2 center, float radiusX, float radiusY, float degrees, float halfWidth, Color color)
            {
                const int steps = 48;
                float turn = degrees * Mathf.Deg2Rad;
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                Vector2 previous = Vector2.zero;
                for (int i = 0; i <= steps; i++)
                {
                    float angle = i * 2f * Mathf.PI / steps;
                    float px = Mathf.Cos(angle) * radiusX, py = Mathf.Sin(angle) * radiusY;
                    var point = new Vector2(center.x + px * cos - py * sin, center.y + px * sin + py * cos);
                    if (i > 0) Line(previous, point, halfWidth, color);
                    previous = point;
                }
            }

            public void Disc(Vector2 center, float radius, Color color)
            {
                int minX = Mathf.FloorToInt(center.x - radius - 1);
                int maxX = Mathf.CeilToInt(center.x + radius + 1);
                int minY = Mathf.FloorToInt(center.y - radius - 1);
                int maxY = Mathf.CeilToInt(center.y + radius + 1);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                        float coverage = Mathf.Clamp01(radius - distance + 0.5f);
                        if (coverage > 0f) Set(x, y, new Color(color.r, color.g, color.b, color.a * coverage));
                    }
                }
            }

            public void Line(Vector2 a, Vector2 b, float halfWidth, Color color)
            {
                int minX = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - halfWidth - 1);
                int maxX = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + halfWidth + 1);
                int minY = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - halfWidth - 1);
                int maxY = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + halfWidth + 1);
                Vector2 ab = b - a;
                float lengthSquared = Mathf.Max(ab.sqrMagnitude, 0.0001f);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared);
                        float distance = Vector2.Distance(p, a + ab * t);
                        float coverage = Mathf.Clamp01(halfWidth - distance + 0.5f);
                        if (coverage > 0f) Set(x, y, new Color(color.r, color.g, color.b, color.a * coverage));
                    }
                }
            }

            public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
            {
                int minX = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
                int maxX = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
                int minY = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
                int maxY = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float d1 = Cross(p, a, b);
                        float d2 = Cross(p, b, c);
                        float d3 = Cross(p, c, a);
                        bool negative = d1 < 0 || d2 < 0 || d3 < 0;
                        bool positive = d1 > 0 || d2 > 0 || d3 > 0;
                        if (!(negative && positive)) Set(x, y, color);
                    }
                }
            }

            private static float Cross(Vector2 p, Vector2 a, Vector2 b)
            {
                return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            }
        }
    }
}
