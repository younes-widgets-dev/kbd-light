using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading;

namespace KbdLight
{
    // Extra app-made effects, palettes, playlists and the smooth colour fader.
    static class Fx2
    {
        public static readonly string[] Names = { "Comet", "Wave", "Ripple", "Twinkle", "Breathe 2 colours", "Meteor", "Ocean", "Lava", "Disco", "Colour wheel", "Gradient sweep", "Palette cycle", "Candy", "Neon", "Sunset", "Forest", "Ice", "Plasma", "Glitch", "Playlist", "Starry night", "Smart", "Adaptive Color", "Immersion", "Dark (Off)", "AI Aura Lighting", "Rain", "Laser", "Flash", "Campfire", "Rainbow pulse", "Waterfall", "Gold shimmer", "Matrix", "Sonar", "Pendulum", "Hypnotic", "Christmas", "Valentine", "Alarm", "Traffic light" };
        public static readonly string[] Help = {
            "A bright flash that fades into a long tail, again and again. Intensity = tail length, Randomness = how uneven the timing is.",
            "Colour and brightness swell like a wave through your palette. Direction and Speed change the flow.",
            "Pulses spread out like ripples on water, shifting through the palette.",
            "Soft background colour with random sparkles of Colour 2. Randomness = how often.",
            "Breathes slowly from Colour 1 to Colour 2 and back, dimming a little in between.",
            "Quick bright streaks that leave a tail, each one in the next palette colour.",
            "Deep blues and greens drifting like moving water.",
            "Slow molten reds and oranges with occasional bright flares.",
            "Random bright colours on a beat. Transition = how softly it changes, Randomness = how wild the colours are.",
            "A colour wheel you control: Intensity sets how rich (saturated) the colours are.",
            "Sweeps through the chosen palette in one direction (not back and forth).",
            "Steps through the palette colours one by one. Transition = fade time between them.",
            "Sweet pink, purple and mint pastels drifting slowly.",
            "Hot neon pink, cyan and green.",
            "Orange, pink and purple like a sunset sky.",
            "Greens and golden light like sun through leaves.",
            "Icy white, pale blue and deep blue.",
            "Smoothly morphing colours from overlapping waves.",
            "Colours hold, then jump and flicker like a glitching screen. Randomness = how often.",
            "Plays your list of effects one after another (see the Playlist tab), fading between them.",
            "Deep night blue with stars that twinkle on and off.",
            "Follows how hard your laptop is working: cool blue when relaxed, green, yellow, then red when hot (CPU temperature, or CPU load if the temperature cannot be read). An approximation, not ASUS's own logic.",
            "Follows the colours on your screen (low-rate screen sampling). EXPERIMENTAL. Protected video may read as black.",
            "Reacts to the sound playing on this laptop: colour, colour cycle or gradient, with Sensitivity and Decay rate.",
            "Lights off (black).",
            "Screen mood: picks the most vivid colour on screen and eases to it slowly, lifted by sound. An approximation, not ASUS's AI. EXPERIMENTAL.",
            "Blue-cyan droplets flash and fade.",
            "Fast sharp laser flashes.",
            "Sharp bright flashes on a beat.",
            "Deep orange and red campfire glow with crackles.",
            "The colour wheel turning while the brightness pulses.",
            "A fast cool cascade of blues and ice colours.",
            "Warm gold with a glittering shimmer.",
            "Green code-green with random bright pulses.",
            "A sonar ping that fades out, then silence, then the next ping.",
            "Swings smoothly from Colour 1 to Colour 2 and back, both fully bright.",
            "Fast swirling, shifting colours.",
            "Red and green, softly fading.",
            "A heartbeat in pinks and reds.",
            "Hard red and white alarm flashing.",
            "Green, then yellow, then red, then repeat."
        };
        public static readonly string[] PalNames = { "Rainbow", "Fire", "Ocean", "Forest", "Neon", "Pastel", "Sunset", "Ice", "Lava", "Candy", "My own colours (Custom palette box)", "Colour 1 to Colour 2" };
        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
        static readonly Color[][] Pals = {
            new Color[] { C(255,0,0), C(255,160,0), C(255,255,0), C(0,220,0), C(0,200,255), C(0,60,255), C(180,0,255) },
            new Color[] { C(40,0,0), C(200,20,0), C(255,120,0), C(255,220,60), C(255,120,0), C(160,10,0) },
            new Color[] { C(0,20,80), C(0,80,200), C(0,200,220), C(0,230,160), C(0,100,200) },
            new Color[] { C(0,60,10), C(20,150,40), C(120,220,40), C(230,220,100), C(20,120,40) },
            new Color[] { C(255,0,150), C(120,0,255), C(0,220,255), C(0,255,120), C(255,0,150) },
            new Color[] { C(255,170,200), C(190,170,255), C(160,220,255), C(180,255,220), C(255,240,170) },
            new Color[] { C(255,90,0), C(255,40,100), C(160,30,200), C(40,20,120), C(255,120,40) },
            new Color[] { C(255,255,255), C(160,220,255), C(40,120,255), C(10,40,160), C(160,220,255) },
            new Color[] { C(30,0,0), C(160,0,0), C(255,60,0), C(255,160,20), C(200,20,0) },
            new Color[] { C(255,80,170), C(190,90,255), C(120,240,200), C(255,200,230), C(255,80,170) }
        };
        public static Color[] PalOf(Snap s, int idx)
        {
            if (idx >= 0 && idx < Pals.Length) return Pals[idx];
            if (idx == 10 && s.PalCustom != null && s.PalCustom.Length >= 2) return s.PalCustom;
            return new Color[] { s.C1, s.C2 };
        }
        public static Color Sample(Color[] p, double x)
        {
            x = x - Math.Floor(x); if (p.Length == 1) return p[0];
            double q = x * p.Length; int i = (int)q % p.Length; double f = q - Math.Floor(q); f = f * f * (3 - 2 * f);
            return Fx.Lerp(p[i], p[(i + 1) % p.Length], f);
        }
        public static Color PalCol(Snap s, double x) { return Sample(PalOf(s, s.PalIdx), x); }
        public static double H(long n) { unchecked { uint x = (uint)(n * 2654435761L + 12345L); x ^= x >> 13; x *= 1274126177u; x ^= x >> 16; return x / 4294967296.0; } }
        static double Dir(Snap s, double raw) { double f = raw - Math.Floor(raw); if (s.Dir == 1) return 1 - f; if (s.Dir == 2) return 1 - Math.Abs(f * 2 - 1); return f; }
        static double Tri(double f) { f = f - Math.Floor(f); return 1 - Math.Abs(f * 2 - 1); }
        static double st, rn, mx, cf, imS; static Color adC = Color.Black, aiC = Color.Black;
        static Color Boost(Color c, int pct) { if (pct <= 0) return c; double h, sa, v; Rgb2Hsv(c, out h, out sa, out v); sa = Math.Min(1, sa * (1 + pct / 100.0)); v = Math.Min(1, v * (1 + pct / 200.0)); return Fx.Hsv(h, sa, v); }
        public static void Rgb2Hsv(Color c, out double h, out double s, out double v) { double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn; v = mx; s = mx <= 0 ? 0 : d / mx; if (d <= 0) h = 0; else if (mx == r) h = 60 * (((g - b) / d + 6) % 6); else if (mx == g) h = 60 * ((b - r) / d + 2); else h = 60 * ((r - g) / d + 4); }
        static Color Sample2(Color[] p, double x, bool cyc) { if (cyc) return Sample(p, x); x = Math.Max(0, Math.Min(0.9999, x)); double q = x * (p.Length - 1); int i = (int)q; return Fx.Lerp(p[i], p[i + 1], q - i); }
        static Random rnd = new Random(); static double tw, lastT, glitchNext, glitchVal; static Color glitchCol = Color.White;
        static Color Drift(Snap s, double t, Color[] pal)
        {
            double k = s.Speed / 5.0; double x = 0.5 + 0.25 * Math.Sin(t * 0.31 * k) + 0.15 * Math.Sin(t * 0.77 * k + 1) + 0.1 * Math.Sin(t * 1.3 * k + 2);
            if (s.Dir == 1) x = 1 - x; double v = 0.78 + 0.22 * Math.Sin(t * 0.5 * k + s.Rand / 20.0);
            return Fx.Scale(Sample(pal, x), v);
        }
        public static bool Has(string fx) { return Array.IndexOf(Names, fx) >= 0; }
        public static Color Eval(Snap s, string fx, double t)
        {
            double sp = s.Speed, k = Math.Max(1, s.Int), rr = s.Rand / 100.0; double dt = Math.Max(0.02, Math.Min(1, t - lastT)); lastT = t;
            switch (fx)
            {
                case "Comet":
                    {
                        double per = 3.2 / (0.4 + sp * 0.2); long n = (long)Math.Floor(t / per); double ph = (t / per) % 1; double j = H(n) * rr; ph = Math.Max(0, ph - j * 0.0);
                        double v = ph < 0.05 ? ph / 0.05 : Math.Exp(-(ph - 0.05) * (16.0 / k)); double hd = ph < 0.05 ? ph / 0.05 : 0;
                        Color col = PalCol(s, H(n) * rr + n * 0.13 * (rr > 0 ? 1 : 0)); return Fx.Scale(Fx.Lerp(col, Color.White, hd * 0.6), 0.04 + 0.96 * v);
                    }
                case "Wave":
                    { double ph = Dir(s, t * sp * 0.07); double v = 0.55 + 0.45 * Math.Sin(2 * Math.PI * ph * (1 + k / 3.0)); return Fx.Scale(PalCol(s, 0.5 + 0.5 * Math.Sin(2 * Math.PI * ph)), v); }
                case "Ripple":
                    { double per = 2.5 / (0.4 + sp * 0.18); double ph = Dir(s, t / per); double w = 0.04 + 0.02 * k; double v = Math.Exp(-Math.Pow((ph - 0.3) / w, 2)) + 0.6 * Math.Exp(-Math.Pow((ph - 0.55) / (w * 1.5), 2)); return Fx.Scale(PalCol(s, ph), 0.08 + 0.92 * Math.Min(1, v)); }
                case "Twinkle":
                    {
                        double p = 0.02 * k * (s.TickMs / 100.0) * (sp / 5.0) * (0.4 + rr * 1.2); tw = Math.Max(tw * Math.Pow(0.5, dt / 0.25), rnd.NextDouble() < p ? 0.5 + rnd.NextDouble() * 0.5 : 0);
                        return Fx.Lerp(Fx.Scale(s.C1, 0.25), s.C2, tw);
                    }
                case "Breathe 2 colours":
                    { double x = Fx.Lerp(Color.Black, Color.White, 0).R; double ph = Dir(s, t * sp * 0.05); double u = Tri(ph); u = u * u * (3 - 2 * u); Color c = Fx.Lerp(s.C1, s.C2, u); return Fx.Scale(c, 0.4 + 0.6 * Math.Abs(2 * u - 1) * 0 + 0.6 * (0.5 + 0.5 * Math.Cos(2 * Math.PI * ph * 2))); }
                case "Meteor":
                    {
                        double per = 1.6 / (0.4 + sp * 0.2); long n = (long)Math.Floor(t / per); double ph = (t / per) % 1; double v = ph < 0.03 ? ph / 0.03 : Math.Exp(-(ph - 0.03) * (9.0 / (0.5 + k * 0.3))) * (0.85 + 0.15 * rnd.NextDouble());
                        return Fx.Scale(PalCol(s, n * 0.21 + H(n) * rr * 0.5), 0.03 + 0.97 * v);
                    }
                case "Ocean": return Drift(s, t, Pals[2]);
                case "Lava": { Color c = Drift(s, t, Pals[8]); if (rnd.NextDouble() < 0.01 * rr * (s.TickMs / 100.0) + 0.002) glitchVal = 1; glitchVal *= 0.9; return Fx.Lerp(c, Color.FromArgb(255, 230, 120), glitchVal * 0.7); }
                case "Disco":
                    {
                        double per = 1.2 / (0.3 + sp * 0.25); long n = (long)Math.Floor(t / per); double u = (t / per) % 1; double tf = Math.Max(0.02, Math.Min(1, s.Trans / per)); double a = (n * 0.1618 + rr * H(n)) , b = ((n - 1) * 0.1618 + rr * H(n - 1));
                        Color cur = Fx.Hsv(a * 360, 1, 1), prev = Fx.Hsv(b * 360, 1, 1); double f = Math.Min(1, u / tf); f = f * f * (3 - 2 * f); return Fx.Lerp(prev, cur, f);
                    }
                case "Colour wheel": return Fx.Hsv(Dir(s, t * sp * 0.04) * 360, 0.3 + 0.7 * k / 10.0, 1);
                case "Gradient sweep": { double ph = (t * sp * 0.05); double x = s.Dir == 1 ? -ph : ph; if (s.Dir == 2) x = Tri(ph) * 0.99; return PalCol(s, x); }
                case "Palette cycle":
                    {
                        double per = 3.0 / (0.3 + sp * 0.25); long n = (long)Math.Floor(t / per); double u = (t / per) % 1; if (s.Dir == 1) n = -n; double tf = Math.Max(0.05, Math.Min(1, s.Trans / per)); double f = Math.Min(1, u / tf); f = f * f * (3 - 2 * f);
                        int st = 6; return Fx.Lerp(PalCol(s, (n - 1.0) / st), PalCol(s, n / (double)st), f);
                    }
                case "Candy": return Drift(s, t, Pals[9]);
                case "Neon": return Drift(s, t, Pals[4]);
                case "Sunset": return Drift(s, t, Pals[6]);
                case "Forest": return Drift(s, t, Pals[3]);
                case "Ice": return Drift(s, t, Pals[7]);
                case "Plasma": { double a = Math.Sin(t * 0.7 * sp / 5) + Math.Sin(t * 1.3 * sp / 5 + 2) + Math.Sin(t * 0.43 * sp / 5 + k); return Fx.Hsv(180 + 60 * a, 1, 0.75 + 0.25 * Math.Sin(t * 0.9 * sp / 5)); }
                case "Glitch":
                    {
                        if (t >= glitchNext) { double hold = (0.15 + (1 - rr) * 1.5) / (0.3 + sp * 0.15) * (0.3 + rnd.NextDouble()); glitchNext = t + hold; glitchCol = PalCol(s, rnd.NextDouble()); glitchVal = rnd.NextDouble() < rr * 0.35 ? 0.0 : 1.0; }
                        return Fx.Scale(glitchCol, glitchVal < 0.5 ? 0.02 : 0.8 + 0.2 * rnd.NextDouble());
                    }

                case "Starry night": { double p = 0.03 * k * (s.TickMs / 100.0) * (0.5 + rr); st = Math.Max(st * Math.Pow(0.5, dt / 0.45), rnd.NextDouble() < p ? 0.4 + rnd.NextDouble() * 0.6 : 0); Color bg = Fx.Scale(Color.FromArgb(10, 25, 110), 0.55 + 0.25 * Math.Sin(t * 0.3 * sp / 5)); return Fx.Lerp(bg, Color.White, st); }
                case "Smart": { double c = Src.TempC(); double x = c < 0 ? Src.Cpu() : (c - s.TempLo) / Math.Max(5.0, s.TempHi - s.TempLo); return Sample2(new Color[] { C(0, 90, 255), C(0, 220, 160), C(255, 230, 0), C(255, 120, 0), C(255, 0, 0) }, Math.Max(0, Math.Min(1, x)), false); }
                case "Adaptive Color": { Color tg = Src.Screen(s.AdRate, false); adC = Fx.Lerp(adC, Boost(tg, s.AdBoost), 1 - Math.Pow(0.5, dt / (0.08 + s.AdSmooth / 100.0 * 1.2))); return adC; }
                case "AI Aura Lighting": { Color tg = Src.Screen(s.AdRate, true); aiC = Fx.Lerp(aiC, Boost(tg, s.AdBoost + 40), 1 - Math.Pow(0.5, dt / (0.4 + s.AdSmooth / 100.0 * 1.5))); double pk = Math.Min(1, Src.AudioPeak() * 1.5); return Fx.Scale(aiC, 0.75 + 0.25 * pk); }
                case "Immersion":
                    {
                        double lv = Math.Min(1, Src.AudioPeak() * (s.ImSens / 25.0) * 1.6); double tau = 0.04 + s.ImDecay / 100.0 * 1.5; imS = Math.Max(lv, imS * Math.Exp(-dt / tau));
                        Color col = s.ImMode == 1 ? Fx.Hsv(t * s.Speed * 12, 1, 1) : (s.ImMode == 2 ? PalCol(s, imS * 0.85) : s.C1); return Fx.Scale(col, 0.08 + 0.92 * imS);
                    }
                case "Dark (Off)": return Color.Black;
                case "Rain": { double p = 0.05 * k * (s.TickMs / 100.0) * (0.4 + rr); rn = Math.Max(rn * Math.Pow(0.5, dt / 0.18), rnd.NextDouble() < p ? 0.5 + rnd.NextDouble() * 0.5 : 0); return Fx.Lerp(Fx.Scale(C(0, 40, 120), 0.5), C(120, 230, 255), rn); }
                case "Laser": { double per = 0.9 / (0.3 + sp * 0.25); double ph = (t / per) % 1; return Fx.Scale(PalCol(s, 0), 0.03 + 0.97 * Math.Exp(-ph * 12)); }
                case "Flash": { double per = 1.6 / (0.3 + sp * 0.25); double ph = (t / per) % 1; return ph < 0.08 ? Fx.Lerp(PalCol(s, H((long)(t / per))), Color.White, 0.5) : Fx.Scale(s.C1, 0.04); }
                case "Campfire": { cf += (rnd.NextDouble() - cf) * 0.3; double v2 = 0.45 + 0.55 * cf; return Fx.Scale(Color.FromArgb(255, (int)(50 + 70 * cf), 0), v2); }
                case "Rainbow pulse": { double ph = (t * sp * 0.15) % 1; double u = 1 - Math.Abs(ph * 2 - 1); return Fx.Scale(Fx.Hsv(t * sp * 12, 1, 1), 0.3 + 0.7 * u * u * (3 - 2 * u)); }
                case "Waterfall": { double x = -(t * sp * 0.12); Color[] ic = Pals[7]; return Sample2(new Color[] { C(0, 30, 160), C(0, 140, 255), C(200, 240, 255), C(0, 140, 255) }, x, true); }
                case "Gold shimmer": { double v = 0.65 + 0.2 * Math.Sin(t * 3 * sp / 5) + 0.15 * Math.Sin(t * 7.3 * sp / 5 + 1) * (0.5 + rr); return Fx.Scale(Color.FromArgb(255, 175, 25), Math.Max(0.2, Math.Min(1, v))); }
                case "Matrix": { double p = 0.05 * k * (s.TickMs / 100.0) * (0.4 + rr); mx = Math.Max(mx * Math.Pow(0.5, dt / 0.3), rnd.NextDouble() < p ? 1 : 0); return Fx.Lerp(Fx.Scale(C(0, 255, 70), 0.18), C(190, 255, 200), mx); }
                case "Sonar": { double per = 3.0 / (0.3 + sp * 0.2); double ph = (t / per) % 1; double v = ph < 0.03 ? ph / 0.03 : Math.Exp(-(ph - 0.03) * 5); return Fx.Scale(C(0, 255, 100), 0.03 + 0.97 * v); }
                case "Pendulum": { double x = 0.5 + 0.5 * Math.Sin(2 * Math.PI * t * sp * 0.04); if (s.Dir == 1) x = 1 - x; return Fx.Lerp(s.C1, s.C2, x); }
                case "Hypnotic": { double h = (t * sp * 9) % 360 + 90 * Math.Sin(t * 0.9) + 40 * Math.Sin(t * 2.3); return Fx.Hsv(h, 0.85 + 0.15 * Math.Sin(t * 1.7), 0.65 + 0.35 * Math.Sin(t * 2.1 * sp / 5)); }
                case "Christmas": { double per = 3.0 / (0.3 + sp * 0.25); double u = 0.5 + 0.5 * Math.Sin(2 * Math.PI * t / per); return Fx.Lerp(C(255, 0, 0), C(0, 200, 30), u); }
                case "Valentine": { double p = (t * (0.4 + sp * 0.1)) % 1; double kk = Math.Exp(-Math.Pow((p - 0.1) / 0.04, 2)) + 0.7 * Math.Exp(-Math.Pow((p - 0.3) / 0.05, 2)); return Fx.Scale(Fx.Lerp(C(255, 20, 120), C(255, 0, 40), kk), 0.1 + 0.9 * Math.Min(1, kk)); }
                case "Alarm": return ((int)(t * sp * 0.9)) % 2 == 0 ? Color.Red : Color.FromArgb(255, 235, 235);
                case "Traffic light": { double per = 3.0 / (0.3 + sp * 0.2); double u = (t / per) % 3; return u < 1 ? C(0, 255, 0) : (u < 1.5 ? C(255, 220, 0) : C(255, 0, 0)); }
                case "Playlist":
                    {
                        if (s.Play.Count == 0) return s.C1; double tot = 0; foreach (var p in s.Play) tot += p.Value; double pos = t % tot, acc = 0;
                        for (int i = 0; i < s.Play.Count; i++)
                        {
                            double d = s.Play[i].Value; if (pos < acc + d)
                            {
                                Color cur = Fx.Eval(s, s.Play[i].Key, t); double left = acc + d - pos; double tr = Math.Min(s.Trans, d / 2);
                                if (tr > 0.05 && left < tr && s.Play.Count > 1) { Color nx = Fx.Eval(s, s.Play[(i + 1) % s.Play.Count].Key, t); double f = 1 - left / tr; f = f * f * (3 - 2 * f); return Fx.Lerp(cur, nx, f); }
                                return cur;
                            }
                            acc += d;
                        }
                        return s.C1;
                    }
            }
            return s.C1;
        }
        // which option rows matter for which effect (null = all enabled)
        public static string Uses(string fx)
        {
            switch (fx)
            {
                case "Comet": case "Meteor": return "pal speed int rand";
                case "Wave": case "Ripple": case "Gradient sweep": return "pal speed int dir";
                case "Twinkle": return "c1 c2 speed int rand";
                case "Breathe 2 colours": return "c1 c2 speed dir";
                case "Disco": return "speed rand trans";
                case "Colour wheel": return "speed int dir";
                case "Palette cycle": return "pal speed dir trans";
                case "Ocean": case "Lava": case "Candy": case "Neon": case "Sunset": case "Forest": case "Ice": return "speed rand dir";
                case "Plasma": return "speed int";
                case "Glitch": return "pal speed rand";
                case "Playlist": return "trans";
            }
            return null;
        }
        public static List<KeyValuePair<string, double>> ParsePlay(string t)
        {
            var l = new List<KeyValuePair<string, double>>();
            foreach (string line in (t ?? "").Split(new char[] { '|', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = line.Trim().Split(','); string n = p[0].Trim(); if (n == "" || n == "Playlist" || Array.IndexOf(Fx.Names, n) < 0) continue;
                double sec = 20; if (p.Length > 1) double.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out sec); if (sec < 1) sec = 1; if (sec > 3600) sec = 3600; l.Add(new KeyValuePair<string, double>(n, sec));
            }
            return l;
        }
        public static Color[] ParsePal(string t)
        {
            var l = new List<Color>(); foreach (string x in (t ?? "").Split(new char[] { '|', ',', ';', ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)) { string h = x.Trim().TrimStart('#'); if (h.Length == 6) l.Add(Snap.Hex(h, Color.Black)); }
            return l.ToArray();
        }
    }

    // Smooth fade between two colours with many small steps, cancelable, rate limited.
    static class Fader
    {
        static int gen; public static int LastSteps, LastMs; public static int Sent;
        public static void To(Color from, Color to, int ms, int steps, Func<Color, bool> send, Action<Color> done)
        {
            int my = Interlocked.Increment(ref gen);
            steps = Math.Max(2, Math.Min(100, steps)); int interval = Math.Max(8, ms / steps); steps = Math.Max(2, Math.Min(steps, ms / interval)); LastSteps = steps; LastMs = ms;
            if (ms < 30) { send(to); if (done != null) done(to); return; }
            Thread th = new Thread(delegate ()
            {
                DateTime t0 = DateTime.UtcNow; Color last = from;
                for (int i = 1; i <= steps; i++)
                {
                    if (gen != my) return; double x = (double)i / steps; x = x * x * (3 - 2 * x); Color c = Fx.Lerp(from, to, x); Sent++;
                    if (!send(c)) { if (done != null) done(last); return; }
                    last = c; double wait = ms * i / (double)steps - (DateTime.UtcNow - t0).TotalMilliseconds; if (wait > 0) Thread.Sleep((int)wait);
                }
                if (gen == my && done != null) done(to);
            }); th.IsBackground = true; th.Start();
        }
        public static void Cancel() { Interlocked.Increment(ref gen); }
    }
}
