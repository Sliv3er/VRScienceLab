// HeadlessSim harness: reads the layout of a world-space canvas (positions, sizes, colours, texts)
// from the simulated scene, estimates how much room every text needs, and writes an HTML preview
// that a browser renders with Arial (metric-compatible with TextMeshPro's default LiberationSans).
// Not part of the Unity project.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeadlessSim
{
    /// <summary>One drawn element of a canvas, in canvas units from the top-left corner.</summary>
    public sealed class UiElement
    {
        public string Name;
        public string Path;
        public float X, Y, Width, Height;
        public Graphic Graphic;
        public Image Image;
        public RawImage RawImage;
        public TMP_Text Text;
        public int Order;

        public float Right => X + Width;
        public float Bottom => Y + Height;
        public bool Contains(float px, float py) => px >= X && px <= Right && py >= Y && py <= Bottom;
        public override string ToString() => $"{Path} [{X:0},{Y:0} {Width:0}x{Height:0}]";
    }

    /// <summary>Width of text set in LiberationSans / Arial (advance widths in 1/1000 em).</summary>
    public static class TextMetrics
    {
        /// <summary>Line height of LiberationSans in em.</summary>
        public const float LineHeight = 1.149f;

        // TextMeshPro's faux bold widens the advance by the font asset's bold spacing (7 %).
        public const float BoldFactor = 1.07f;

        private static readonly Dictionary<char, int> Widths = Build();

        private static Dictionary<char, int> Build()
        {
            var map = new Dictionary<char, int>();
            void Add(string characters, int width) { foreach (char c in characters) map[c] = width; }
            Add(" !,./:;I[\\]ft", 278);
            Add("\"", 355);
            Add("#$0123456789?L_abdeghnopqu", 556);
            Add("%", 889);
            Add("&ABEKPSVXY", 667);
            Add("'", 191);
            Add("()-`r", 333);
            Add("*", 389);
            Add("+<=>~", 584);
            Add("@", 1015);
            Add("CDHNRU", 722);
            Add("FTZ", 611);
            Add("GOQ", 778);
            Add("J", 500);
            Add("Mm", 833);
            Add("W", 944);
            Add("^", 469);
            Add("cksvxyz", 500);
            Add("ijl", 222);
            Add("w", 722);
            Add("{}", 334);
            Add("|", 260);
            Add("\u00B0", 400);
            return map;
        }

        public static string StripTags(string text) => Regex.Replace(text ?? string.Empty, "<[^>]+>", string.Empty);

        /// <summary>Width of one line of text in the units of <paramref name="fontSize"/>.</summary>
        public static float Width(string text, float fontSize, bool bold, float characterSpacing)
        {
            float units = 0f;
            foreach (char c in text) units += Widths.TryGetValue(c, out int w) ? w : 600;
            float width = units * fontSize / 1000f;
            if (bold) width *= BoldFactor;
            width += characterSpacing * 0.01f * fontSize * Math.Max(0, text.Length - 1);
            return width;
        }

        public static float Width(TMP_Text text) => Width(StripTags(text.text), text.fontSize, (text.fontStyle & FontStyles.Bold) != 0, text.characterSpacing);

        /// <summary>Greedy word wrap, as TextMeshPro does it. Returns the lines.</summary>
        public static List<string> Wrap(string text, float fontSize, bool bold, float characterSpacing, float maxWidth)
        {
            var lines = new List<string>();
            foreach (string paragraph in text.Split('\n'))
            {
                string line = string.Empty;
                foreach (string word in paragraph.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Width(candidate, fontSize, bold, characterSpacing) > maxWidth)
                    {
                        lines.Add(line);
                        line = word;
                    }
                    else
                    {
                        line = candidate;
                    }
                }

                lines.Add(line);
            }

            return lines;
        }

        public static float LinePitch(TMP_Text text) => text.fontSize * (LineHeight + text.lineSpacing * 0.01f);

        /// <summary>Estimated size of the inked text block at the text's maximum font size.</summary>
        public static Vector2 InkSize(TMP_Text text, float boxWidth)
        {
            string plain = StripTags(text.text);
            bool bold = (text.fontStyle & FontStyles.Bold) != 0;
            if (text.textWrappingMode == TextWrappingModes.NoWrap)
            {
                string[] lines = plain.Split('\n');
                float widest = lines.Max(l => Width(l, text.fontSize, bold, text.characterSpacing));
                return new Vector2(widest, text.fontSize * LineHeight + (lines.Length - 1) * LinePitch(text));
            }

            List<string> wrapped = Wrap(plain, text.fontSize, bold, text.characterSpacing, boxWidth);
            float width = wrapped.Max(l => Width(l, text.fontSize, bold, text.characterSpacing));
            return new Vector2(width, text.fontSize * LineHeight + (wrapped.Count - 1) * LinePitch(text));
        }
    }

    public static class BoardPreview
    {
        /// <summary>Every active graphic below <paramref name="canvas"/>, in drawing order.</summary>
        public static List<UiElement> Collect(RectTransform canvas)
        {
            var result = new List<UiElement>();
            Vector2 size = canvas.rect.size;
            Visit(canvas, canvas, size, canvas.name, result);
            return result;
        }

        private static void Visit(RectTransform canvas, Transform node, Vector2 canvasSize, string path, List<UiElement> result)
        {
            if (!node.gameObject.activeInHierarchy) return;

            var graphic = node.GetComponent<Graphic>();
            if (graphic != null && node is RectTransform rect)
            {
                Rect local = rect.rect;
                Vector3 topLeft = canvas.InverseTransformPoint(rect.TransformPoint(new Vector3(local.xMin, local.yMax, 0f)));
                Vector3 bottomRight = canvas.InverseTransformPoint(rect.TransformPoint(new Vector3(local.xMax, local.yMin, 0f)));
                result.Add(new UiElement
                {
                    Name = node.name,
                    Path = path,
                    X = topLeft.x + canvasSize.x * 0.5f,
                    Y = canvasSize.y * 0.5f - topLeft.y,
                    Width = bottomRight.x - topLeft.x,
                    Height = topLeft.y - bottomRight.y,
                    Graphic = graphic,
                    Image = graphic as Image,
                    RawImage = graphic as RawImage,
                    Text = graphic as TMP_Text,
                    Order = result.Count,
                });
            }

            for (int i = 0; i < node.childCount; i++)
            {
                Transform child = node.GetChild(i);
                Visit(canvas, child, canvasSize, path + "/" + child.name, result);
            }
        }

        /// <summary>The opaque element drawn behind <paramref name="element"/> at its centre.</summary>
        public static UiElement BackgroundOf(UiElement element, List<UiElement> all)
        {
            float cx = element.X + element.Width * 0.5f, cy = element.Y + element.Height * 0.5f;
            UiElement background = null;
            foreach (UiElement candidate in all)
            {
                if (candidate.Order >= element.Order) break;
                if (candidate.Text != null || candidate.RawImage != null) continue;
                if (candidate.Graphic.color.a < 0.9f) continue;
                if (candidate.Contains(cx, cy)) background = candidate;
            }

            return background;
        }

        private static float Channel(float value) => value <= 0.03928f ? value / 12.92f : (float)Math.Pow((value + 0.055f) / 1.055f, 2.4);

        public static float Luminance(Color color) => 0.2126f * Channel(color.r) + 0.7152f * Channel(color.g) + 0.0722f * Channel(color.b);

        /// <summary>WCAG contrast ratio between two colours (1 to 21).</summary>
        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05f) / (Math.Min(la, lb) + 0.05f);
        }

        // ------------------------------------------------------------------ HTML

        private static string Css(Color c)
        {
            return string.Format(CultureInfo.InvariantCulture, "rgba({0:0},{1:0},{2:0},{3:0.###})", c.r * 255f, c.g * 255f, c.b * 255f, c.a);
        }

        private static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static string Html(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

        /// <summary>Writes one HTML page with a rendering of each (title, elements) view.</summary>
        public static void WriteHtml(string path, Vector2 canvasSize, IList<KeyValuePair<string, List<UiElement>>> views)
        {
            var html = new StringBuilder();
            html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Information board preview</title><style>\n");
            html.Append("body{margin:16px;background:#7d8791;font-family:Arial,'Liberation Sans',Helvetica,sans-serif}\n");
            html.Append("h2{font:600 15px Arial;color:#fff;margin:14px 0 6px}\n");
            html.Append(".frame{position:relative;overflow:hidden;border:10px solid #12263f;border-radius:8px;background:#000}\n");
            html.Append($".board{{position:absolute;left:0;top:0;width:{F(canvasSize.x)}px;height:{F(canvasSize.y)}px;transform-origin:0 0;overflow:hidden}}\n");
            html.Append(".e{position:absolute;box-sizing:border-box}\n.t{position:absolute;display:flex}\n.t>span{display:block}\n");
            html.Append(".over{outline:4px solid #ff2a2a;outline-offset:1px}\n#report{background:#fff;padding:10px;font:13px Consolas,monospace;white-space:pre-wrap}\n");
            html.Append("</style></head><body>\n");

            foreach (KeyValuePair<string, List<UiElement>> view in views)
            {
                html.Append("<h2>").Append(Html(view.Key)).Append("</h2>\n<div class=\"frame\"><div class=\"board\">\n");
                foreach (UiElement e in view.Value)
                {
                    string box = $"left:{F(e.X)}px;top:{F(e.Y)}px;width:{F(e.Width)}px;height:{F(e.Height)}px;";
                    if (e.Text != null)
                    {
                        TMP_Text t = e.Text;
                        int alignment = (int)t.alignment;
                        string justify = (alignment & 2) != 0 ? "center" : ((alignment & 4) != 0 ? "flex-end" : "flex-start");
                        string align = (alignment & 0x100) != 0 ? "flex-start" : ((alignment & 0x400) != 0 ? "flex-end" : "center");
                        string textAlign = (alignment & 2) != 0 ? "center" : ((alignment & 4) != 0 ? "right" : "left");
                        bool wrap = t.textWrappingMode != TextWrappingModes.NoWrap;
                        bool bold = (t.fontStyle & FontStyles.Bold) != 0;
                        string style = $"font-size:{F(t.fontSize)}px;line-height:{F(TextMetrics.LineHeight + t.lineSpacing * 0.01f)};color:{Css(t.color)};" +
                                       $"font-weight:{(bold ? 700 : 400)};letter-spacing:{F(t.characterSpacing * 0.01f)}em;text-align:{textAlign};" +
                                       (wrap ? "white-space:pre-wrap;width:100%;" : "white-space:pre;");
                        html.Append($"<div class=\"t\" data-name=\"{Html(e.Path)}\" style=\"{box}justify-content:{justify};align-items:{align}\">");
                        if (t.text.Contains("<pos="))
                        {
                            // Column layout written with TextMeshPro <pos=N%> tags.
                            html.Append($"<span style=\"{style}position:relative;width:100%\">");
                            foreach (string row in t.text.Split('\n'))
                            {
                                html.Append("<span style=\"display:block;position:relative;height:" + F(TextMetrics.LineHeight + t.lineSpacing * 0.01f) + "em\">");
                                foreach (Match match in Regex.Matches("<pos=0%>" + row, "<pos=([0-9.]+)%>([^<]*)"))
                                {
                                    html.Append($"<span style=\"position:absolute;left:{match.Groups[1].Value}%\">{Html(match.Groups[2].Value)}</span>");
                                }

                                html.Append("</span>");
                            }

                            html.Append("</span>");
                        }
                        else
                        {
                            html.Append($"<span style=\"{style}\">{Html(TextMetrics.StripTags(t.text)).Replace("\n", "<br>")}</span>");
                        }

                        html.Append("</div>\n");
                    }
                    else if (e.RawImage != null)
                    {
                        // The generated PNG is embedded, so the preview is a single self-contained file.
                        string asset = e.RawImage.texture != null ? AssetDatabase.GetAssetPath(e.RawImage.texture) : string.Empty;
                        string source = !string.IsNullOrEmpty(asset) && File.Exists(asset) ? "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(asset)) : string.Empty;
                        html.Append($"<img class=\"e\" alt=\"\" src=\"{source}\" style=\"{box}\">\n");
                    }
                    else if (e.Image != null)
                    {
                        string radius = e.Image.sprite == null ? "0" : (e.Image.type == Image.Type.Sliced ? "20px" : "50%");
                        html.Append($"<div class=\"e\" style=\"{box}background:{Css(e.Image.color)};border-radius:{radius}\"></div>\n");
                    }
                }

                html.Append("</div></div>\n");
            }

            // The browser measures every text with real font metrics and reports what does not fit.
            html.Append("<h2>Text fit report (measured by the browser)</h2><pre id=\"report\"></pre>\n<script>\n");
            html.Append($"var W={F(canvasSize.x)},H={F(canvasSize.y)};\n");
            html.Append(@"var scale=Math.min(1,(window.innerWidth-52)/W);
document.querySelectorAll('.frame').forEach(function(f){f.style.width=(W*scale)+'px';f.style.height=(H*scale)+'px';});
document.querySelectorAll('.board').forEach(function(b){b.style.transform='scale('+scale+')';});
function check(){var lines=[],n=0;document.querySelectorAll('.t').forEach(function(d){n++;var s=d.firstElementChild;var o=d.getBoundingClientRect(),i=s.getBoundingClientRect();
var dw=(i.width-o.width)/scale,dh=(i.height-o.height)/scale;if(s.style.position==='relative')return;
if(dw>0.5||dh>0.5){d.classList.add('over');lines.push(d.dataset.name+'  over by '+dw.toFixed(1)+' x '+dh.toFixed(1)+'  '+JSON.stringify(s.textContent));}});
document.getElementById('report').textContent=n+' texts measured, '+lines.length+' do not fit'+(lines.length?':\n'+lines.join('\n'):'.');}
if(document.fonts&&document.fonts.ready){document.fonts.ready.then(check);}else{check();}
</script></body></html>
");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, html.ToString(), new UTF8Encoding(false));
        }
    }
}
