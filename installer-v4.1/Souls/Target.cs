namespace Souls
{
	public class Target
	{
		public string Mode;

		public string Title;

		public string Path;
		public string Kind;
		public string LauncherRoot = "";
		public string Versions = "";
		public string Executable = "";
		public bool PickedExecutable;
		public string Profile = "";
		public string Mods { get { return string.IsNullOrWhiteSpace(Path) ? "" : System.IO.Path.Combine(Path, "mods"); } }

		public Target(string mode, string title, string path)
		{
			Mode = mode;
			Kind = mode;
			Title = title;
			Path = path;
		}

		public override string ToString()
		{
			return Title;
		}
	}
}
