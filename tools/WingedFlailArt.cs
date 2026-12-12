// Draws the Winged Flail art: large inventory icon (70x140), small icon (70x70), in-hand sprite (44x72) and its
// bloodied variant, for the plain weapon and the two famed (named) looks. Everything is drawn at K times the size and
// scaled down for smooth edges.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class WingedFlailArt
{
	const float K = 8f;							// supersampling factor
	static readonly Color Outline = Hex("#151311");
	const float OutW = 1.0f;					// outline width in final pixels

	public class Layout
	{
		public float[] Haft;	// butt x, y, top x, y, width at the butt, width at the top
		public float[] Chain;	// start x, y, control x, y, end x, y (end = where the head hangs)
		public int Links;
		public float LinkW;
		public float HeadAngle;	// 0 = hanging straight down
		public float HeadSize;
		public bool HeadBehind;	// head and chain drawn behind the haft
		public float[][] Blood;	// x, y, radius
	}

	// Brass/gold, lit from the left like the rest of the weapon
	static readonly Color[] GoldColors = { Hex("#7a5a1c"), Hex("#f3d98c"), Hex("#c09440"), Hex("#5e4314") };
	static readonly float[] GoldStops = { 0f, 0.35f, 0.65f, 1f };

	// Colors of one look of the weapon
	public class Style
	{
		public Color[] Haft;		// 4 stops across the haft
		public Color Pommel;
		public Color Chain;
		public Color[] Wing;		// 3 stops, top to bottom
		public Color WingEdge;
		public Color[] Core;		// 4 stops across the bell
		public bool LeatherGrip;	// red leather wrapped around the lower haft instead of the lower brass strap
		// The famed looks are richly made; the plain weapon is a soldier's tool:
		public bool Wooden;			// worn wooden haft (grain, a knot, nicks) with iron bands and an iron butt cap
		public bool PlainChain;		// plain iron links only (no leather strap links, no glints)
		public bool Brass = true;	// brass collar, rim and knob on the head, brass straps on the haft (else plain iron)
		public bool Slits = true;	// almond slits through the head's flanges
	}

	// Plain: a worn wooden haft with iron bands, a plain iron chain and a plain iron winged head. The iron is lit like
	// the vanilla Flail's chain and ball: dark, near-black iron with hard warm-white highlights, so it reads on any ground.
	public static readonly Style Plain = new Style {
		Haft = new[] { Hex("#3a2414"), Hex("#8c5d34"), Hex("#5c391d"), Hex("#28170b") }, Pommel = Hex("#3a3d41"), Chain = Hex("#4a4946"),
		Wing = new[] { Hex("#6e6d69"), Hex("#3c3b39"), Hex("#1d1d1c") }, WingEdge = Hex("#d8d3c8"),
		Core = new[] { Hex("#2b2a29"), Hex("#8f8d87"), Hex("#474643"), Hex("#151515") },
		Wooden = true, PlainChain = true, Brass = false, Slits = false };
	// Famed 3, blackened: gunmetal steel with hard, cool highlights after the Eventide flail head, brass fittings,
	// a chain with riveted leather links
	public static readonly Style Blackened = new Style {
		Haft = new[] { Hex("#1c1e21"), Hex("#6a7077"), Hex("#2e3236"), Hex("#141518") }, Pommel = Hex("#2a2d31"), Chain = Hex("#4d5258"),
		Wing = new[] { Hex("#6e747b"), Hex("#383c41"), Hex("#1a1c1f") }, WingEdge = Hex("#b4bcc4"),
		Core = new[] { Hex("#2a2d31"), Hex("#a3aab2"), Hex("#44484e"), Hex("#16181b") } };
	// Famed 1, gilded: blued-black haft, wings of gold, gunmetal centre
	public static readonly Style Gilded = new Style {
		Haft = new[] { Hex("#161b26"), Hex("#62738c"), Hex("#2c3748"), Hex("#10131a") }, Pommel = Hex("#c09440"), Chain = Hex("#5a6067"),
		Wing = new[] { Hex("#f3dc98"), Hex("#b8892f"), Hex("#4e3810") }, WingEdge = Hex("#fff1c0"),
		Core = new[] { Hex("#2a2d31"), Hex("#b3bac2"), Hex("#4a4f55"), Hex("#16181b") } };
	// Famed 2, crimson: red leather grip, polished silver wings with a gilded edge, dark blued centre
	public static readonly Style Crimson = new Style {
		Haft = new[] { Hex("#22252a"), Hex("#8a929a"), Hex("#3e4349"), Hex("#17191c") }, Pommel = Hex("#c09440"), Chain = Hex("#6b7279"),
		Wing = new[] { Hex("#d6dbe0"), Hex("#80878e"), Hex("#2c3035") }, WingEdge = Hex("#e3bb55"),
		Core = new[] { Hex("#141922"), Hex("#7186a3"), Hex("#2a3444"), Hex("#0e1117") }, LeatherGrip = true };

	static Style S = Plain;	// the look being drawn

	static Color Hex(string h, int a = 255) { var c = ColorTranslator.FromHtml(h); return Color.FromArgb(a, c.R, c.G, c.B); }
	static PointF P(double x, double y) { return new PointF((float)(x * K), (float)(y * K)); }
	static Pen MakePen(Color c, double w) { var p = new Pen(c, (float)(w * K)); p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; return p; }

	static LinearGradientBrush Gradient(PointF a, PointF b, Color[] colors, float[] positions)
	{
		var br = new LinearGradientBrush(a, b, colors[0], colors[colors.Length - 1]);
		var blend = new ColorBlend(colors.Length); blend.Colors = colors; blend.Positions = positions;
		br.InterpolationColors = blend;
		return br;
	}

	// ---------------------------------------------------------------- parts

	struct Axis { public double bx, by, dx, dy, nx, ny, len, w, w2; }

	static Axis MakeAxis(float[] h)
	{
		var a = new Axis { bx = h[0], by = h[1], w = h[4], w2 = h[5] };
		double dx = h[2] - h[0], dy = h[3] - h[1];
		a.len = Math.Sqrt(dx * dx + dy * dy);
		a.dx = dx / a.len; a.dy = dy / a.len;
		a.nx = -a.dy; a.ny = a.dx;
		return a;
	}

	// A point on the haft: f = fraction of the length from the butt, s = across (-0.5..0.5 of the local width)
	static PointF On(Axis a, double f, double s, double beyond = 0)
	{
		double w = a.w + (a.w2 - a.w) * f;
		double x = a.bx + a.dx * (a.len * f - beyond) + a.nx * w * s;
		double y = a.by + a.dy * (a.len * f - beyond) + a.ny * w * s;
		return P(x, y);
	}

	static void DrawHaft(Graphics g, Axis a)
	{
		var pts = new[] { On(a, 0, 0.5), On(a, 1, 0.5), On(a, 1, -0.5), On(a, 0, -0.5) };
		// Lit from the upper left
		using (var br = Gradient(On(a, 0, 0.55), On(a, 0, -0.55),
			S.Haft, new[] { 0f, 0.3f, 0.62f, 1f }))
			g.FillPolygon(br, pts);
		if (S.Wooden)
		{
			DrawWoodDetail(g, a);
			using (var pen = MakePen(Outline, OutW)) g.DrawPolygon(pen, pts);
			return;
		}
		// Fuller (a groove down the blade-like haft, as on the picture)
		using (var pen = MakePen(Hex("#1b1d20", 170), a.w * 0.12)) g.DrawLine(pen, On(a, 0.16, -0.08), On(a, 0.7, -0.1));
		using (var pen = MakePen(Hex("#a8b0b8", 150), a.w * 0.06)) g.DrawLine(pen, On(a, 0.16, 0.12), On(a, 0.7, 0.14));
		using (var pen = MakePen(Outline, OutW)) g.DrawPolygon(pen, pts);
	}

	// Wood: grain running along the haft (slightly wavy, uneven), a knot, and a few nicks and dents from use.
	// Fixed positions, so every render of the same look is identical.
	static void DrawWoodDetail(Graphics g, Axis a)
	{
		// Grain: dark streaks and one lighter one, each wandering a little across the haft
		double[][] grain = {	// across position, start, end, wave, alpha
			new[] { 0.28, 0.04, 0.62, 0.04, 200 }, new[] { 0.05, 0.30, 0.97, 0.05, 180 }, new[] { -0.22, 0.02, 0.48, 0.03, 210 },
			new[] { -0.30, 0.55, 0.98, 0.04, 200 }, new[] { 0.14, 0.66, 0.95, 0.03, 170 } };
		foreach (var gr in grain)
			using (var pen = MakePen(Hex("#24140a", (int)gr[4]), Math.Max(0.35, a.w * 0.07)))
			{
				var p = new PointF[9];
				for (int i = 0; i < 9; i++) { double f = gr[1] + (gr[2] - gr[1]) * i / 8; p[i] = On(a, f, gr[0] + gr[3] * Math.Sin(i * 1.7)); }
				g.DrawLines(pen, p);
			}
		using (var pen = MakePen(Hex("#b98a58", 110), Math.Max(0.2, a.w * 0.04)))
			g.DrawLine(pen, On(a, 0.12, 0.36), On(a, 0.58, 0.33));
		// Knot: a dark eye with grain bending around it
		var k = On(a, 0.43, -0.05);
		float kr = (float)(a.w * 0.16 * K);
		using (var b = new SolidBrush(Hex("#1e1008", 210))) g.FillEllipse(b, k.X - kr * 1.4f, k.Y - kr, kr * 2.8f, kr * 2f);
		using (var pen = MakePen(Hex("#2a170b", 150), Math.Max(0.2, a.w * 0.04)))
			g.DrawEllipse(pen, k.X - kr * 2.2f, k.Y - kr * 1.6f, kr * 4.4f, kr * 3.2f);
		// Nicks: small wedges cut into the edges, the wood showing lighter inside
		foreach (var n in new[] { new[] { 0.22, 0.5 }, new[] { 0.36, -0.5 }, new[] { 0.6, 0.5 }, new[] { 0.69, -0.5 } })
		{
			double s = n[1], d = 0.035;
			var tri = new[] { On(a, n[0] - d, s), On(a, n[0] + d, s), On(a, n[0] + d * 0.2, s * 0.55) };
			using (var b = new SolidBrush(Hex("#a77a4a"))) g.FillPolygon(b, tri);
			using (var pen = MakePen(Hex("#1c1008"), Math.Max(0.2, a.w * 0.05))) g.DrawLines(pen, tri);
		}
	}

	// Plain iron band around the wooden haft from f0 to f1, with nail heads
	static void DrawIronBand(Graphics g, Axis a, double f0, double f1, int nails)
	{
		var pts = new[] { On(a, f0, 0.56), On(a, f1, 0.56), On(a, f1, -0.56), On(a, f0, -0.56) };
		using (var br = Gradient(On(a, f0, 0.56), On(a, f0, -0.56),
			new[] { Hex("#2b2e32"), Hex("#868d94"), Hex("#454a50"), Hex("#1b1d20") }, new[] { 0f, 0.3f, 0.65f, 1f }))
			g.FillPolygon(br, pts);
		using (var pen = MakePen(Outline, OutW * 0.8)) g.DrawPolygon(pen, pts);
		for (int i = 0; i < nails; i++)
		{
			var c = On(a, f0 + (f1 - f0) * ((i + 0.5) / nails), 0.18);
			double r = Math.Max(0.5, a.w * 0.1) * K;
			using (var b = new SolidBrush(Hex("#1b1d20"))) g.FillEllipse(b, (float)(c.X - r), (float)(c.Y - r), (float)(2 * r), (float)(2 * r));
			using (var b = new SolidBrush(Hex("#a3aab1"))) g.FillEllipse(b, (float)(c.X - r * 0.5), (float)(c.Y - r * 0.6), (float)(r * 0.7), (float)(r * 0.7));
		}
	}

	// Hand guard on the wooden haft, as on the vanilla Flail: a raised iron collar a third of the way up that stops the
	// hand from sliding up towards the chain. It flares out on its upper side (the side facing the chain), so the
	// lower edge sits close on the wood and the upper edge stands proud of it.
	static void DrawHandGuard(Graphics g, Axis a, double f0, double f1)
	{
		double fm = f0 + (f1 - f0) * 0.45;
		var pts = new[] { On(a, f0, 0.6), On(a, fm, 0.8), On(a, f1, 0.82), On(a, f1, -0.82), On(a, fm, -0.8), On(a, f0, -0.6) };
		using (var br = Gradient(On(a, f0, 0.82), On(a, f0, -0.82),
			new[] { Hex("#26292d"), Hex("#7c838a"), Hex("#3e4247"), Hex("#141619") }, new[] { 0f, 0.3f, 0.65f, 1f }))
			g.FillPolygon(br, pts);
		// A worn, lighter upper rim where it meets the haft above
		using (var pen = MakePen(Hex("#9aa1a8", 150), Math.Max(0.25, a.w * 0.06))) g.DrawLine(pen, On(a, f1, 0.62), On(a, f1, -0.2));
		using (var pen = MakePen(Outline, OutW * 0.8)) g.DrawPolygon(pen, pts);
	}

	// Plain iron butt cap on the wooden haft
	static void DrawButtCap(Graphics g, Axis a)
	{
		double L = a.w * 0.45;
		var pts = new[] { On(a, 0, 0.58, -0.3), On(a, 0, 0.6, L * 0.7), On(a, 0, 0.35, L), On(a, 0, -0.35, L), On(a, 0, -0.6, L * 0.7), On(a, 0, -0.58, -0.3) };
		using (var br = Gradient(On(a, 0, 0.6), On(a, 0, -0.6), new[] { Hex("#2b2e32"), Hex("#7c838a"), Hex("#3e4247"), Hex("#16181b") }, new[] { 0f, 0.3f, 0.65f, 1f }))
			g.FillPolygon(br, pts);
		using (var pen = MakePen(Outline, OutW)) g.DrawPolygon(pen, pts);
	}

	// Brass strap on the haft from f0 to f1, with rivets
	static void DrawStrap(Graphics g, Axis a, double f0, double f1, int rivets)
	{
		var pts = new[] { On(a, f0, 0.56), On(a, f1, 0.56), On(a, f1, -0.12), On(a, f0, -0.12) };
		using (var br = Gradient(On(a, f0, 0.56), On(a, f0, -0.12),
			new[] { Hex("#f0d58a"), Hex("#b8913f"), Hex("#6e5320") }, new[] { 0f, 0.45f, 1f }))
			g.FillPolygon(br, pts);
		using (var pen = MakePen(Hex("#2a1e0c"), OutW * 0.8)) g.DrawPolygon(pen, pts);
		for (int i = 0; i < rivets; i++)
		{
			double f = f0 + (f1 - f0) * ((i + 0.5) / rivets);
			var c = On(a, f, 0.22);
			double r = Math.Max(0.55, a.w * 0.12) * K;
			using (var b = new SolidBrush(Hex("#3a2a10"))) g.FillEllipse(b, (float)(c.X - r), (float)(c.Y - r), (float)(2 * r), (float)(2 * r));
			using (var b = new SolidBrush(Hex("#f6e3a2"))) g.FillEllipse(b, (float)(c.X - r * 0.5), (float)(c.Y - r * 0.6), (float)(r * 0.75), (float)(r * 0.75));
		}
	}

	// Fishtail pommel: the butt flares out into three short points
	static void DrawPommel(Graphics g, Axis a)
	{
		double L = a.w * 0.95;
		var pts = new[] {
			On(a, 0, 0.5, -0.4), On(a, 0, 0.95, L), On(a, 0, 0.42, L * 0.68), On(a, 0, 0, L * 1.08),
			On(a, 0, -0.42, L * 0.68), On(a, 0, -0.95, L), On(a, 0, -0.5, -0.4) };
		using (var b = new SolidBrush(S.Pommel)) g.FillPolygon(b, pts);
		using (var pen = MakePen(Hex("#8a929a"), 0.4)) g.DrawLine(pen, On(a, 0, 0.3, 0.1), On(a, 0, 0.72, L * 0.8));
		using (var pen = MakePen(Outline, OutW)) g.DrawPolygon(pen, pts);
	}

	static PointF Bez(float[] c, double t)
	{
		double u = 1 - t;
		return new PointF((float)(u * u * c[0] + 2 * u * t * c[2] + t * t * c[4]), (float)(u * u * c[1] + 2 * u * t * c[3] + t * t * c[5]));
	}

	// Chain along a quadratic curve: dark iron oval links (every second one seen edge-on); as on the Eventide flail,
	// every third link is a leather strap held by two copper rivets
	static void DrawChain(Graphics g, Layout L)
	{
		for (int i = 0; i < L.Links; i++)
		{
			var a = Bez(L.Chain, (double)i / L.Links); var b = Bez(L.Chain, (double)(i + 1) / L.Links);
			var m = Bez(L.Chain, (i + 0.5) / L.Links);
			double ang = Math.Atan2(b.Y - a.Y, b.X - a.X) * 180 / Math.PI;
			double len = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)) * 1.4;
			var st = g.Save();
			g.TranslateTransform(m.X * K, m.Y * K);
			g.RotateTransform((float)ang);
			if (i % 3 == 1 && !S.PlainChain)
			{
				double sw = L.LinkW * 0.62;	// strap width
				var strap = new RectangleF((float)(-len / 2 * K), (float)(-sw / 2 * K), (float)(len * K), (float)(sw * K));
				using (var br = new SolidBrush(Hex("#3a2a20"))) g.FillRectangle(br, strap);
				using (var pen = MakePen(Outline, L.LinkW * 0.22)) g.DrawRectangle(pen, strap.X, strap.Y, strap.Width, strap.Height);
				double rr = Math.Max(0.35, L.LinkW * 0.14);
				foreach (double f in new[] { -0.22, 0.22 })
				{
					float cx = (float)(f * len * K), r = (float)(rr * K);
					using (var br = new SolidBrush(Hex("#b57a4e"))) g.FillEllipse(br, cx - r, -r, 2 * r, 2 * r);
					using (var br = new SolidBrush(Hex("#e7b48a"))) g.FillEllipse(br, cx - r * 0.55f, -r * 0.6f, r * 0.7f, r * 0.7f);
				}
			}
			else
			{
				double wid = i % 2 == 0 ? L.LinkW : L.LinkW * 0.36;
				var rect = new RectangleF((float)(-len / 2 * K), (float)(-wid / 2 * K), (float)(len * K), (float)(wid * K));
				if (S.PlainChain)
				{
					// As on the vanilla Flail: near-black gaps, dark iron, and a hard warm-white highlight on the upper
					// left of every link (the light comes from the upper left, as on the rest of the weapon)
					using (var pen = MakePen(Hex("#0a0a0a"), L.LinkW * 0.62)) g.DrawEllipse(pen, rect);
					using (var pen = MakePen(S.Chain, L.LinkW * 0.34)) g.DrawEllipse(pen, rect);
					using (var pen = MakePen(Hex("#ece7dc"), L.LinkW * 0.2)) g.DrawArc(pen, rect, 165, 75);
				}
				else
				{
					using (var pen = MakePen(Outline, L.LinkW * 0.55)) g.DrawEllipse(pen, rect);
					using (var pen = MakePen(S.Chain, L.LinkW * 0.27)) g.DrawEllipse(pen, rect);
					// a glint on the upper side of the link
					using (var pen = MakePen(Hex("#b9c0c7", 170), L.LinkW * 0.1)) g.DrawArc(pen, rect, 200, 70);
				}
			}
			g.Restore(st);
		}
	}

	// Ring at the top of the haft that the chain hangs from
	static void DrawRing(Graphics g, Layout L)
	{
		double r = L.LinkW * 0.75;
		var rect = new RectangleF((float)((L.Chain[0] - r) * K), (float)((L.Chain[1] - r) * K), (float)(2 * r * K), (float)(2 * r * K));
		using (var pen = MakePen(Outline, L.LinkW * 0.6)) g.DrawEllipse(pen, rect);
		using (var pen = MakePen(Hex("#3c4046"), L.LinkW * 0.3)) g.DrawEllipse(pen, rect);
	}

	// Almond-shaped slit through a flange (a dark hole), centred at (x, y), w x h units, tilted by `tilt`
	static void DrawSlit(Graphics g, Func<double, double, PointF> H, double x, double y, double w, double h, double tilt)
	{
		using (var path = new GraphicsPath())
		{
			path.AddBezier(H(x - w / 2, y + tilt), H(x - w / 4, y - h + tilt / 2), H(x + w / 4, y - h - tilt / 2), H(x + w / 2, y - tilt));
			path.AddBezier(H(x + w / 2, y - tilt), H(x + w / 4, y + h - tilt / 2), H(x - w / 4, y + h + tilt / 2), H(x - w / 2, y + tilt));
			path.CloseFigure();
			using (var b = new SolidBrush(Hex("#08090a"))) g.FillPath(b, path);
		}
	}

	// The head after the Eventide flail head: a crown of flanges hanging from a shackle. A central ridge plate, two inner
	// flanges curling up into points, and two wide outer wings below them, the flanges pierced by almond slits.
	// Drawn in a 10-unit box (x -5..5, y 0..10 down from the attach point); blackened steel with hard, cool highlights.
	static void DrawHead(Graphics g, Layout L)
	{
		var st = g.Save();
		g.TranslateTransform(L.Chain[4] * K, L.Chain[5] * K);
		g.RotateTransform(L.HeadAngle);
		float u = L.HeadSize * K / 10f;
		// Fittings (collar, rim, knob): brass on the famed looks, iron on the plain one
		var Fit = S.Brass ? GoldColors : S.Core; var FitStops = S.Brass ? GoldStops : new[] { 0f, 0.3f, 0.65f, 1f };
		Func<double, double, PointF> H = (x, y) => new PointF((float)(x * u), (float)(y * u));
		using (var pen = new Pen(Outline, OutW * K) { LineJoin = LineJoin.Round })
		using (var edge = new Pen(S.WingEdge, 0.32f * K) { StartCap = LineCap.Round, EndCap = LineCap.Round })
		{
			// Shackle: the block the last chain link runs through
			var shackle = new[] { H(-0.8, 0), H(0.8, 0), H(0.8, 1.5), H(-0.8, 1.5) };
			using (var b = Gradient(H(-0.8, 0), H(0.8, 0), S.Core, new[] { 0f, 0.3f, 0.65f, 1f })) g.FillPolygon(b, shackle);
			g.DrawPolygon(pen, shackle);
			// Brass collar under it
			var collar = new[] { H(-1.0, 1.4), H(1.0, 1.4), H(1.35, 2.3), H(-1.35, 2.3) };
			using (var b = Gradient(H(-1.35, 0), H(1.35, 0), Fit, FitStops)) g.FillPolygon(b, collar);
			g.DrawPolygon(pen, collar);

			// Outer wings (behind): wide, sweeping out to raised tips and back down to the mouth
			foreach (int s in new[] { -1, 1 })
			{
				using (var path = new GraphicsPath())
				{
					path.AddBezier(H(1.2 * s, 3.6), H(3.0 * s, 4.2), H(4.3 * s, 4.0), H(5.3 * s, 3.0));
					path.AddBezier(H(5.3 * s, 3.0), H(5.0 * s, 5.6), H(3.6 * s, 7.6), H(1.2 * s, 8.5));
					path.CloseFigure();
					using (var br = Gradient(H(0, 3.0), H(0, 8.5), S.Wing, new[] { 0f, 0.45f, 1f })) g.FillPath(br, path);
					g.DrawPath(pen, path);
				}
				g.DrawBezier(edge, H(1.6 * s, 3.85), H(3.0 * s, 4.35), H(4.3 * s, 4.1), H(5.05 * s, 3.25));	// lit upper edge
				if (S.Slits) DrawSlit(g, H, 3.3 * s, 5.5, 1.3, 0.32, 0.15 * s);
			}

			// Inner flanges (in front): narrower, curling up into higher points; the left one catches the light
			foreach (int s in new[] { -1, 1 })
			{
				using (var path = new GraphicsPath())
				{
					path.AddBezier(H(0.6 * s, 2.5), H(1.6 * s, 3.0), H(2.6 * s, 2.7), H(3.3 * s, 1.8));
					path.AddBezier(H(3.3 * s, 1.8), H(3.3 * s, 4.2), H(2.9 * s, 6.9), H(1.7 * s, 8.8));
					path.AddLine(H(1.7 * s, 8.8), H(0.6 * s, 8.8));
					path.CloseFigure();
					var cols = s < 0 ? new[] { S.Core[1], S.Core[2], S.Core[3] } : new[] { S.Core[2], S.Core[3], S.Core[3] };
					using (var br = Gradient(H(0, 1.8), H(0, 8.8), cols, new[] { 0f, 0.5f, 1f })) g.FillPath(br, path);
					g.DrawPath(pen, path);
				}
				g.DrawBezier(edge, H(3.15 * s, 2.2), H(3.15 * s, 4.2), H(2.8 * s, 6.6), H(1.85 * s, 8.4));	// lit outer edge
				if (S.Slits) DrawSlit(g, H, 2.15 * s, 4.9, 0.95, 0.26, 0.1 * s);
			}

			// Central ridge plate, bevelled: light left face, dark right face, a hard highlight on the ridge
			var plate = new[] { H(-0.8, 2.2), H(0.8, 2.2), H(0.75, 9.0), H(-0.75, 9.0) };
			using (var b = Gradient(H(-0.8, 0), H(0.8, 0), S.Core, new[] { 0f, 0.3f, 0.6f, 1f })) g.FillPolygon(b, plate);
			using (var hl = new Pen(Hex("#e9eef2", S.Brass ? 220 : 170), 0.28f * K) { StartCap = LineCap.Round, EndCap = LineCap.Round })
				g.DrawLine(hl, H(-0.25, 2.6), H(-0.22, 8.6));
			g.DrawPolygon(pen, plate);

			// Brass rim along the mouth, and a brass knob under it
			var rim = new[] { H(-1.9, 8.5), H(1.9, 8.5), H(1.8, 9.2), H(-1.8, 9.2) };
			using (var b = Gradient(H(-1.9, 0), H(1.9, 0), Fit, FitStops)) g.FillPolygon(b, rim);
			g.DrawPolygon(pen, rim);
			var knob = new RectangleF(H(-0.75, 9.1).X, H(-0.75, 9.1).Y, 1.5f * u, 1.1f * u);
			using (var b = Gradient(H(-0.75, 0), H(0.75, 0), Fit, FitStops)) g.FillEllipse(b, knob);
			g.DrawEllipse(pen, knob);

			// Plain iron: hard warm-white highlights where the light from the upper left strikes, like the vanilla
			// Flail's ball - the outer wings' upper edges, the inner flange's point, the ridge plate and the shackle
			if (!S.Brass)
			{
				Action<double, double, double, double, int> spot = (x, y, rx, ry, a) => {
					using (var b = new SolidBrush(Hex("#f2ede2", a))) g.FillEllipse(b, (float)((x - rx) * u), (float)((y - ry) * u), (float)(2 * rx * u), (float)(2 * ry * u));
				};
				spot(-3.3, 4.15, 0.75, 0.38, 255);	// left outer wing, upper edge
				spot(3.9, 3.85, 0.5, 0.3, 200);		// right outer wing, upper edge (less light)
				spot(-2.75, 3.0, 0.42, 0.55, 255);	// left inner flange, near its point
				spot(-0.25, 3.4, 0.3, 0.75, 255);	// ridge plate, top
				spot(-0.25, 6.6, 0.22, 0.45, 180);	// ridge plate, lower
				spot(-0.35, 0.55, 0.3, 0.3, 230);	// shackle
			}
		}
		g.Restore(st);
	}

	// Blood: each spot is a cluster of small irregular drops, dark dried red with a few fresher ones.
	// Drawn only where the weapon already is (SourceAtop-like: clipped to the drawn pixels).
	static void DrawBlood(Graphics g, Bitmap canvas, float[][] spots)
	{
		var rnd = new Random(7);
		using (var mask = new Bitmap(canvas))
		{
			foreach (var s in spots)
			{
				int drops = (int)(s[2] * 5);
				for (int i = 0; i < drops; i++)
				{
					double ang = rnd.NextDouble() * Math.PI * 2, dist = rnd.NextDouble() * s[2];
					double x = s[0] + Math.Cos(ang) * dist, y = s[1] + Math.Sin(ang) * dist * 1.3;
					double r = (0.35 + rnd.NextDouble() * 0.6) * Math.Min(1.4, s[2] * 0.45);
					if (mask.GetPixel(Clamp(x * K, mask.Width), Clamp(y * K, mask.Height)).A < 128)
						continue;
					var col = rnd.NextDouble() < 0.7 ? Hex("#4e0a0a", 225) : Hex("#8e1912", 200);
					using (var b = new SolidBrush(col)) g.FillEllipse(b, (float)((x - r) * K), (float)((y - r * 0.8) * K), (float)(2 * r * K), (float)(1.6 * r * K));
				}
			}
		}
	}

	static int Clamp(double v, int max) { return Math.Max(0, Math.Min(max - 1, (int)v)); }

	// Painted-metal grit: small random light/dark variation per pixel, as on the game's hand-painted items
	static void AddGrit(Bitmap b, int seed)
	{
		var rnd = new Random(seed);
		for (int y = 0; y < b.Height; y++)
			for (int x = 0; x < b.Width; x++)
			{
				var c = b.GetPixel(x, y);
				if (c.A == 0) continue;
				double m = 0.88 + rnd.NextDouble() * 0.2;
				b.SetPixel(x, y, Color.FromArgb(c.A, Math.Min(255, (int)(c.R * m)), Math.Min(255, (int)(c.G * m)), Math.Min(255, (int)(c.B * m))));
			}
	}

	// Red leather wrapped around the haft from f0 to f1: a slightly wider sleeve with diagonal turns
	static void DrawGrip(Graphics g, Axis a, double f0, double f1)
	{
		var pts = new[] { On(a, f0, 0.6), On(a, f1, 0.6), On(a, f1, -0.6), On(a, f0, -0.6) };
		using (var br = Gradient(On(a, f0, 0.6), On(a, f0, -0.6), new[] { Hex("#4a0f0d"), Hex("#b4332a"), Hex("#6e1813"), Hex("#2c0807") }, new[] { 0f, 0.3f, 0.65f, 1f }))
			g.FillPolygon(br, pts);
		int turns = 7;
		using (var pen = MakePen(Hex("#1f0605", 220), Math.Max(0.35, a.w * 0.08)))
			for (int i = 0; i <= turns; i++)
			{
				double f = f0 + (f1 - f0) * i / turns, df = (f1 - f0) / turns * 0.6;
				g.DrawLine(pen, On(a, f, 0.6), On(a, Math.Min(f1, f + df), -0.6));
			}
		using (var pen = MakePen(Outline, OutW)) g.DrawPolygon(pen, pts);
	}

	// Famed glow: the soft red halo vanilla draws around every famed item's inventory icon (measured on the famed
	// Flail and Three-Headed Flail: color 166,66,53, strongest ~110 alpha at the edge, fading out over ~7 px).
	static void AddFamedGlow(Bitmap b) { AddHalo(b, 4, 3, 2.4f, 112, Color.FromArgb(166, 66, 53)); }

	// Plain outline: the soft black rim vanilla draws around every plain item's inventory icon (measured on the
	// Flail and Three-Headed Flail: black, ~145 alpha 1 px out from the weapon, ~35 at 2 px, gone by 3-4 px).
	static void AddPlainOutline(Bitmap b) { AddHalo(b, 1, 2, 3.0f, 95, Color.Black); }

	// A halo behind the weapon: its silhouette blurred (box blur of radius r, `passes` times; three passes are roughly
	// a Gaussian), strengthened by `gain`, capped at `maxAlpha`, in `color`, and drawn underneath the weapon.
	static void AddHalo(Bitmap b, int r, int passes, float gain, int maxAlpha, Color color)
	{
		int w = b.Width, h = b.Height;
		var a = new float[w * h];
		for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) a[y * w + x] = b.GetPixel(x, y).A / 255f;
		var t = new float[w * h];
		for (int pass = 0; pass < passes; pass++)
		{
			for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)	// horizontal
			{
				float s = 0; int n = 0;
				for (int k = -r; k <= r; k++) { int xx = x + k; if (xx >= 0 && xx < w) { s += a[y * w + xx]; } n++; }
				t[y * w + x] = s / n;
			}
			for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)	// vertical
			{
				float s = 0; int n = 0;
				for (int k = -r; k <= r; k++) { int yy = y + k; if (yy >= 0 && yy < h) { s += t[yy * w + x]; } n++; }
				a[y * w + x] = s / n;
			}
		}
		for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
		{
			var c = b.GetPixel(x, y);
			float ga = Math.Min(1f, a[y * w + x] * gain) * (maxAlpha / 255f);	// halo alpha
			float fa = c.A / 255f;											// weapon over halo
			float oa = fa + ga * (1 - fa);
			if (oa <= 0) continue;
			Func<int, int, int> mix = (fc, gc) => (int)Math.Round((fc * fa + gc * ga * (1 - fa)) / oa);
			b.SetPixel(x, y, Color.FromArgb((int)Math.Round(oa * 255), mix(c.R, color.R), mix(c.G, color.G), mix(c.B, color.B)));
		}
	}

	// ---------------------------------------------------------------- whole weapon

	public static void Render(int W, int Hgt, Layout L, string file, bool famedGlow = false, bool plainOutline = false)
	{
		using (var big = new Bitmap((int)(W * K), (int)(Hgt * K), PixelFormat.Format32bppArgb))
		{
			using (var g = Graphics.FromImage(big))
			{
				g.SmoothingMode = SmoothingMode.AntiAlias;
				g.Clear(Color.Transparent);
				var a = MakeAxis(L.Haft);
				if (L.HeadBehind) { DrawChain(g, L); DrawHead(g, L); }
				DrawHaft(g, a);
				if (S.Wooden) DrawButtCap(g, a); else DrawPommel(g, a);
				if (S.LeatherGrip) DrawGrip(g, a, 0.02, 0.34);
				else if (S.Wooden) DrawIronBand(g, a, 0.03, 0.09, 1);
				else DrawStrap(g, a, 0.02, 0.14, 1);
				if (S.Wooden) DrawIronBand(g, a, 0.86, 0.96, 1); else DrawStrap(g, a, 0.73, 0.96, 3);
				if (S.Wooden) DrawHandGuard(g, a, 0.33, 0.38);
				DrawRing(g, L);
				if (!L.HeadBehind) { DrawChain(g, L); DrawHead(g, L); }
				if (L.Blood != null) DrawBlood(g, big, L.Blood);
			}
			using (var small = new Bitmap(W, Hgt, PixelFormat.Format32bppArgb))
			{
				using (var g2 = Graphics.FromImage(small))
				{
					g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
					g2.PixelOffsetMode = PixelOffsetMode.HighQuality;
					g2.Clear(Color.Transparent);
					g2.DrawImage(big, 0, 0, W, Hgt);
				}
				AddGrit(small, Path.GetFileName(file).GetHashCode());	// same grit for the same file name, wherever it is drawn
				if (famedGlow) AddFamedGlow(small);
				if (plainOutline) AddPlainOutline(small);
				small.Save(file, ImageFormat.Png);
			}
		}
	}

	public static void RenderAll(string dir)
	{
		// The plain weapon, then the famed looks (named_01 gilded, named_02 crimson, named_03 blackened)
		RenderSet(dir, Plain, "winged_flail_01", "icon_winged_flail_01");
		RenderSet(dir, Gilded, "winged_flail_01_named_01", "icon_named_winged_flail_01");
		RenderSet(dir, Crimson, "winged_flail_01_named_02", "icon_named_winged_flail_02");
		RenderSet(dir, Blackened, "winged_flail_01_named_03", "icon_named_winged_flail_03");
		S = Plain;
	}

	// One look: large icon <ui>.png, small icon <ui>_70x70.png, in-hand <hand>.png and <hand>_bloodied.png
	static void RenderSet(string dir, Style style, string ui, string handName)
	{
		S = style;
		// Large inventory icon: haft from the lower left up to the top, chain and head hanging down on the right
		Render(70, 140, new Layout { Haft = new float[] { 14, 131, 33, 28, 6.6f, 8.0f }, Chain = new float[] { 34.5f, 22, 55, 16, 51, 92 }, Links = 10, LinkW = 4.3f, HeadAngle = 0, HeadSize = 26 },
			Path.Combine(dir, ui + ".png"), style != Plain, style == Plain);
		// Small icon: closer in on the head
		Render(70, 70, new Layout { Haft = new float[] { 3, 94, 22, 14, 8.6f, 10.4f }, Chain = new float[] { 23.5f, 8, 46, 2, 45, 38 }, Links = 6, LinkW = 5.0f, HeadAngle = 0, HeadSize = 27 },
			Path.Combine(dir, ui + "_70x70.png"), style != Plain, style == Plain);	// inventory icons: famed glow red, plain have a black rim; the in-hand sprite has neither
		// In hand: the vanilla Flail's layout and size (44x72, same placement), as the game shows it: the haft rises from
		// the grip at the lower left, the chain goes over its top and hangs straight down, the head low on the right.
		// The chain is a little longer than the Flail's.
		var hand = new Layout { Haft = new float[] { 7.5f, 65.5f, 30, 9, 4.0f, 4.6f }, Chain = new float[] { 31.5f, 6, 38, 0, 36, 55 }, Links = 10, LinkW = 2.6f, HeadAngle = 0, HeadSize = 13 };
		// The plain look: chunkier links and a slightly bigger head, as on the vanilla Flail, so they read at this size
		if (style == Plain) { hand.LinkW = 3.2f; hand.HeadSize = 14.5f; hand.Chain[2] = 37; hand.Chain[4] = 35; hand.Chain[5] = 54; }
		Render(44, 72, hand, Path.Combine(dir, handName + ".png"));
		// Mostly on the head and wing tips, a little running up the chain
		hand.Blood = new[] { new float[] { 36, 61, 3.4f }, new float[] { 31, 60, 2.0f }, new float[] { 41, 60, 2.0f }, new float[] { 36, 52, 1.6f }, new float[] { 37, 40, 1.3f }, new float[] { 36, 27, 1.1f } };
		Render(44, 72, hand, Path.Combine(dir, handName + "_bloodied.png"));
	}
}
