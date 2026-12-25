namespace ScTools.Core;

public sealed class DrawerRect
{
	public int X;

	public int Y;

	public int Width;

	public int Height;

	public int Right => X + Width;

	public int Bottom => Y + Height;

	public DrawerRect()
	{
	}

	public DrawerRect(int x, int y, int w, int h)
	{
		X = x;
		Y = y;
		Width = w;
		Height = h;
	}

	public bool Contains(double x, double y)
	{
		if (x >= (double)X && x < (double)(X + Width) && y >= (double)Y)
		{
			return y < (double)(Y + Height);
		}
		return false;
	}

	public bool Overlaps(DrawerRect b)
	{
		if (b != null && X < b.Right && b.X < Right && Y < b.Bottom)
		{
			return b.Y < Bottom;
		}
		return false;
	}
}
