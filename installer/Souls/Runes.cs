using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Souls
{
	internal class Runes : FrameworkElement
	{
		private readonly BitmapSource[,] sprites = new BitmapSource[5, 12];

		private readonly Stopwatch timer = Stopwatch.StartNew();

		private double x = 472.0;

		private double y = 140.0;

		private double boom = -9.0;

		private double bx;

		private double by;

		public bool Enabled = true;

		public Point MouseAt = new Point(472.0, 140.0);

		public Runes(BitmapSource bitmap)
		{
			for (int i = 0; i < 5; i++)
			{
				for (int j = 0; j < 12; j++)
				{
					CroppedBitmap croppedBitmap = new CroppedBitmap(bitmap, new Int32Rect(j * 64, i * 64, 64, 64));
					croppedBitmap.Freeze();
					sprites[i, j] = croppedBitmap;
				}
			}
		}

		public void Burst(Point p)
		{
			bx = p.X;
			by = p.Y;
			boom = timer.Elapsed.TotalSeconds;
			InvalidateVisual();
		}

		private static double Frac(double a)
		{
			return a - Math.Floor(a);
		}

		private void Draw(DrawingContext g, double u, double v, double size, int key, int color, double alpha)
		{
			if (!(alpha < 0.025) && !(u < -25.0) && !(v < -25.0) && !(u > 969.0) && !(v > 761.0))
			{
				g.PushOpacity(Math.Min(1.0, alpha));
				g.DrawImage(sprites[color, key], new Rect(u - size / 2.0, v - size / 2.0, size, size));
				g.Pop();
			}
		}

		protected override void OnRender(DrawingContext g)
		{
			if (!Enabled)
			{
				return;
			}
			double totalSeconds = timer.Elapsed.TotalSeconds;
			x += (MouseAt.X - x) * 0.18;
			y += (MouseAt.Y - y) * 0.18;
			for (int i = 0; i < 72; i++)
			{
				double num = (double)(i % 12) / 11.0;
				double num2 = Frac((double)i * 0.61803398875 + 0.032 * totalSeconds * (0.45 + num));
				double num3 = Frac((double)i * 0.374281 + 0.11 * Math.Sin((double)i * 9.81));
				double num4 = 472.0 + 944.0 * ((num3 - 0.5) * 1.13 + 0.105 * (num2 - 0.5) + Math.Sin(totalSeconds * 0.43 + (double)i * 1.81) * 0.012) * (1.0 + (num2 - 0.5) * 0.27) + (x - 472.0) * (0.014 + 0.043 * num);
				double num5 = (num2 * 1.15 - 0.075) * 455.0 + (y - 160.0) * (0.01 + 0.043 * num);
				double num6 = num4 - x;
				double num7 = num5 - y;
				double num8 = Math.Max(0.0, 1.0 - (num6 * num6 + num7 * num7) / 14400.0);
				num4 += num8 * 0.3 * num6;
				num5 += num8 * 0.3 * num7;
				double num9 = (0.22 + 0.59 * num) * (0.75 + 0.25 * Math.Sin((double)i * 14.1 + totalSeconds * 0.98)) * Math.Min(1.0, Math.Max(0.0, (Math.Abs(num4 - 472.0) / 944.0 - 0.175) * 10.0));
				int num10 = (i * 7 + (int)Math.Floor(totalSeconds * (0.25 + 0.25 * num) + num3 * 37.0)) % 12;
				int color = (i * 7 + i / 9) % 5;
				double num11 = 15.0 + 17.0 * num;
				if (i % 3 == 0)
				{
					Draw(g, num4 - num11 * 0.17, num5 - num11 * 0.54, num11 * 0.83, (num10 + 7) % 12, color, num9 * 0.29);
				}
				Draw(g, num4, num5, num11, num10, color, num9);
			}
			double num12 = (totalSeconds - boom) / 0.62;
			if (num12 < 1.0)
			{
				for (int j = 0; j < 14; j++)
				{
					double num13 = (double)j * 2.39996;
					double num14 = 14.0 + (1.0 - (1.0 - num12) * (1.0 - num12)) * (double)(40 + j % 5 * 13);
					Draw(g, bx + Math.Cos(num13) * num14, by + Math.Sin(num13) * num14, 27.0 * (1.0 - num12 * 0.45), j % 12, j % 5, 0.9 * (1.0 - num12));
				}
			}
		}
	}
}
