using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// The ffmpeg montage of the flashback video (15 s), built from photos of the Mer de Glace timelapse:
/// 1850 held, the years in between flashing by, 2019 held, then 1850 and 2019 side by side.
/// Each photo is a framed card slowly zooming on the dusk gradient of the level, with the years in the HUD font.
/// No Unity code here (FlashbackVideoBuilder runs it), so it can be tested outside the editor.
/// </summary>
public static class FlashbackMontage
{
    public const int Width = 1920, Height = 1080, Fps = 30;

    /// <summary>A photo taken from the timelapse: the year, when it is fully shown, and the photo's area.</summary>
    public struct Still
    {
        public string year;
        public float time;
        public int x, y, w, h;
        public int frames;
    }

    // the photos sit between y 138 and 942 of the timelapse (year above, caption below); 1850 is narrower
    public static readonly Still[] Stills =
    {
        new Still { year = "1850", time = 2.2f, x = 360, y = 138, w = 1260, h = 804, frames = 120 },
        new Still { year = "1900", time = 5f, x = 0, y = 138, w = 1920, h = 804, frames = 17 },
        new Still { year = "1914", time = 8f, x = 0, y = 138, w = 1920, h = 804, frames = 17 },
        new Still { year = "1920", time = 11f, x = 0, y = 138, w = 1920, h = 804, frames = 17 },
        new Still { year = "1949", time = 14f, x = 0, y = 138, w = 1920, h = 804, frames = 17 },
        new Still { year = "1990", time = 17f, x = 0, y = 138, w = 1920, h = 804, frames = 17 },
        new Still { year = "2011", time = 20f, x = 0, y = 138, w = 1920, h = 804, frames = 17 },
        new Still { year = "2019", time = 23f, x = 0, y = 138, w = 1920, h = 804, frames = 111 },
    };

    /// <summary>Last part: 1850 and 2019 side by side.</summary>
    public const int SplitFrames = 117;
    public const string Caption = "MER DE GLACE, MONT BLANC";

    // colours of the level: dusk sky, HUD accent, card border
    const string SkyTop = "0x3A2050", SkyBottom = "0x8A5060";
    const string Accent = "0xFFD140", Paper = "0xF3E6D0";
    // slight warm, dusky grade so the photos sit in the level's light
    const string Grade = "colorbalance=rs=0.04:bs=0.05:rh=0.04:bh=-0.02,eq=saturation=0.88:contrast=1.04";

    const int CardHeight = 680, CardTop = 220, Border = 10;
    const int SplitHeight = 536, SplitTop = 262, SplitLeft = 80, SplitRight = 980;

    /// <summary>Name of the extracted photo of Stills[i], in the work folder.</summary>
    public static string StillFile(int i) => $"still_{i}.png";

    /// <summary>ffmpeg arguments that extract Stills[i] from the timelapse into the work folder.</summary>
    public static string ExtractArgs(int i, string timelapse)
    {
        Still s = Stills[i];
        return $"-v error -y -ss {F(s.time)} -i \"{timelapse}\" -frames:v 1 -vf crop={s.w}:{s.h}:{s.x}:{s.y} {StillFile(i)}";
    }

    /// <summary>ffmpeg arguments of the montage, run in the work folder (photos, font.ttf and graph.txt in it).</summary>
    public static string EncodeArgs(string output)
    {
        var args = new StringBuilder("-v error -y");
        for (int i = 0; i < Stills.Length; i++) args.Append(" -i ").Append(StillFile(i));
        // the first and last photos again, for the side by side part
        args.Append(" -i ").Append(StillFile(0)).Append(" -i ").Append(StillFile(Stills.Length - 1));
        args.Append(" -filter_complex_script graph.txt -map [v] -an -c:v libx264 -preset slow -crf 20 -pix_fmt yuv420p -movflags +faststart ");
        args.Append('"').Append(output).Append('"');
        return args.ToString();
    }

    public static int TotalFrames
    {
        get
        {
            int n = SplitFrames;
            foreach (var s in Stills) n += s.frames;
            return n;
        }
    }

    /// <summary>The filter graph (contents of graph.txt).</summary>
    public static string Graph()
    {
        var g = new StringBuilder();
        var segments = new List<string>();
        var text = new List<string>();
        float t = 0f;

        for (int i = 0; i < Stills.Length; i++)
        {
            Still s = Stills[i];
            int w = Even(s.w * CardHeight / (float)s.h);
            float seconds = s.frames / (float)Fps;
            g.Append($"[{i}:v]{Card(w, CardHeight, s.frames, 0.06f)}[k{i}];");
            g.Append($"{Sky(seconds)}[g{i}];");
            g.Append($"[g{i}][k{i}]overlay=(W-w)/2:{CardTop}:shortest=1[s{i}];");
            segments.Add($"[s{i}]");

            bool last = i == Stills.Length - 1;
            text.Add(Text(s.year, 130, last ? Accent : "white", "(w-tw)/2", "60", t, t + seconds));
            text.Add(Text(Caption, 38, Paper, "(w-tw)/2", "950", t, t + seconds));
            t += seconds;
        }

        // side by side: both photos cropped to the same frame
        int n = Stills.Length;
        Still past = Stills[0];
        int splitW = Even(past.w * SplitHeight / (float)past.h);
        float splitSeconds = SplitFrames / (float)Fps;
        g.Append($"[{n}:v]{Card(splitW, SplitHeight, SplitFrames, 0.04f)}[kl];");
        g.Append($"[{n + 1}:v]crop={past.w}:{past.h}:(iw-{past.w})/2:0,{Card(splitW, SplitHeight, SplitFrames, 0.04f)}[kr];");
        g.Append($"{Sky(splitSeconds)}[gs];");
        g.Append($"[gs][kl]overlay={SplitLeft}:{SplitTop}:shortest=1[gl];");
        g.Append($"[gl][kr]overlay={SplitRight}:{SplitTop}:shortest=1[ss];");
        segments.Add("[ss]");

        int cardOuter = splitW + 2 * Border;
        text.Add(Text(Stills[0].year, 96, "white", $"{SplitLeft + cardOuter / 2}-tw/2", "130", t, t + splitSeconds));
        text.Add(Text(Stills[n - 1].year, 96, Accent, $"{SplitRight + cardOuter / 2}-tw/2", "130", t, t + splitSeconds));
        t += splitSeconds;

        g.Append(string.Join("", segments)).Append($"concat=n={segments.Count}:v=1:a=0,vignette=angle=PI/5,");
        g.Append(string.Join(",", text));
        g.Append($",fade=t=in:st=0:d=0.5,fade=t=out:st={F(t - 0.7f)}:d=0.7,format=yuv420p[v]");
        return g.ToString();
    }

    // a photo as a framed card of w x h (border not included), slowly zooming in by `zoom` over its frames
    static string Card(int w, int h, int frames, float zoom) =>
        $"scale={w * 3}:{h * 3}:flags=lanczos,setsar=1," +
        $"zoompan=z='1+{F(zoom / frames, "0.000000")}*on':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d={frames}:s={w}x{h}:fps={Fps}," +
        $"{Grade},pad={w + 2 * Border}:{h + 2 * Border}:{Border}:{Border}:color={Paper},setsar=1";

    // the level's dusk sky as a still vertical gradient
    static string Sky(float seconds) =>
        $"gradients=s={Width}x{Height}:c0={SkyTop}:c1={SkyBottom}:x0=0:y0=0:x1=0:y1={Height}:nb_colors=2:speed=0:r={Fps}:d={F(seconds + 0.2f)},setsar=1";

    static string Text(string text, int size, string color, string x, string y, float from, float to) =>
        $"drawtext=fontfile=font.ttf:text='{text}':fontsize={size}:fontcolor={color}:x={x}:y={y}" +
        $":shadowcolor=black@0.55:shadowx=4:shadowy=4:enable='between(t,{F(from)},{F(to - 0.001f)})'";

    static int Even(float v) => 2 * (int)System.Math.Round(v / 2f);

    static string F(float v, string format = "0.###") => v.ToString(format, CultureInfo.InvariantCulture);
}
