namespace Souls
{
	public class Target
	{
		public string Mode;

		public string Title;

		public string Path;

		public Target(string mode, string title, string path)
		{
			Mode = mode;
			Title = title;
			Path = path;
		}

		public override string ToString()
		{
			return Title;
		}
	}
}
