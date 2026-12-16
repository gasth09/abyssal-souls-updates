using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Souls
{
	internal partial class MainWin : Window
	{
		private Grid grid;

		private Runes runes;

		private System.Windows.Controls.ComboBox options;

		private System.Windows.Controls.TextBox dest;

		private string java;

		private string channel = Store.DefaultChannel;

		private Index latest = Store.Signed(Store.Asset("release.as"));

		private bool busy;

		private bool checking;

		private Install active;

		private readonly string prefs = Path.Combine(Store.Local, "AbyssalSouls\\canal-v2.txt");

		private Target Mode
		{
			get
			{
				return (Target)options.SelectedItem;
			}
		}

		private T Get<T>(string id) where T : class
		{
			return (T)grid.FindName(id);
		}

		private System.Windows.Controls.Button Btn(string id)
		{
			return Get<System.Windows.Controls.Button>(id);
		}

		private TextBlock Txt(string id)
		{
			return Get<TextBlock>(id);
		}

		private static BitmapImage Pic(string s)
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.StreamSource = new MemoryStream(Store.Asset(s));
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}

		public MainWin(bool preview)
		{
			base.Title = "Abyssal Souls | Instalação";
			base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
			base.ResizeMode = ResizeMode.CanMinimize;
			base.WindowStyle = WindowStyle.None;
			base.Background = new SolidColorBrush(Color.FromRgb(4, 12, 20));
			double num = Math.Min(1.0, Math.Min((SystemParameters.WorkArea.Height - 20.0) / 736.0, (SystemParameters.WorkArea.Width - 20.0) / 944.0));
			base.Width = 944.0 * num;
			base.Height = 736.0 * num;
			grid = (Grid)XamlReader.Parse(Store.Text("View.xaml"));
			base.Content = new Viewbox
			{
				Child = grid,
				Stretch = Stretch.Uniform
			};
			Get<Image>("Banner").Source = Pic("banner.png");
			Get<Image>("Veil").Source = Pic("veil.png");
			runes = new Runes(Pic("glyphs.png"));
			Get<Grid>("Backdrop").Children.Add(runes);
			DispatcherTimer frame = new DispatcherTimer(DispatcherPriority.Background)
			{
				Interval = TimeSpan.FromMilliseconds(34.0)
			};
			DispatcherTimer dispatcherTimer = frame;
			EventHandler value = delegate
			{
				if (base.IsActive && base.WindowState != WindowState.Minimized && runes.Enabled)
				{
					runes.InvalidateVisual();
				}
			};
			dispatcherTimer.Tick += value;
			if (!preview)
			{
				frame.Start();
			}
			base.Closed += delegate
			{
				frame.Stop();
			};
			grid.PreviewMouseMove += delegate(object a, System.Windows.Input.MouseEventArgs b)
			{
				runes.MouseAt = b.GetPosition(grid);
			};
			grid.PreviewMouseLeftButtonDown += delegate(object a, MouseButtonEventArgs b)
			{
				runes.Burst(b.GetPosition(grid));
			};
			Get<Border>("Grip").MouseLeftButtonDown += delegate(object a, MouseButtonEventArgs b)
			{
				if (b.LeftButton == MouseButtonState.Pressed)
				{
					DragMove();
				}
			};
			Btn("Motion").Click += delegate
			{
				runes.Enabled = !runes.Enabled;
				Btn("Motion").Opacity = (runes.Enabled ? 1.0 : 0.45);
				runes.InvalidateVisual();
			};
			Btn("Minimize").Click += delegate
			{
				base.WindowState = WindowState.Minimized;
			};
			Btn("Close").Click += delegate
			{
				Close();
			};
			base.Closing += delegate(object a, CancelEventArgs b)
			{
				if (busy)
				{
					b.Cancel = true;
					Abort();
				}
			};
			base.KeyDown += delegate(object a, System.Windows.Input.KeyEventArgs b)
			{
				if (b.Key == Key.Escape)
				{
					if (busy)
					{
						Abort();
					}
					else
					{
						Close();
					}
				}
			};
	        java = Store.FindJava();
        Txt("Java").Text = (java == "") ? "Java 21 · baixar junto" : "✓ Java 21";
        Txt("Java").ToolTip = (java == "") ? "O Java 21 de 64 bits será baixado e configurado durante a instalação." : java;
		options = Get<System.Windows.Controls.ComboBox>("Options");
			dest = Get<System.Windows.Controls.TextBox>("Dest");
			List<Target> list = Store.Detect();
			options.ItemsSource = list;
			options.SelectionChanged += delegate
			{
				if (Mode != null)
				{
					dest.Text = Mode.Path;
					RefreshPath();
				}
			};
			int num2 = list.FindIndex((Target t) => (t.Mode == "prism" || t.Mode=="tl") && t.Title.ToLowerInvariant().Contains("abyssal") && Install.IsPack(t.Path));
			if (num2 < 0)
			{
				num2 = list.FindIndex((Target t) => ((t.Mode == "prism" || t.Mode=="tl") && t.Path != "") || t.Mode == "official");
			}
			options.SelectedIndex = ((num2 >= 0) ? num2 : (list.Count - 1));
			Btn("Browse").Click += delegate
			{
				Choose();
			};
			Btn("Start").Click += delegate
			{
				if (busy)
				{
					Abort();
				}
				else
				{
					Start(false);
				}
			};
			Btn("Repair").Click += delegate
			{
				Start(true);
			};
			Btn("Folder").Click += delegate
			{
                if (Directory.Exists(dest.Text))
				{
					Process.Start("explorer.exe", "\"" + dest.Text + "\"");
				}
			};
			Btn("Update").Click += delegate
			{
				FeedDialog();
			};
			if (preview)
			{
				return;
			}
			base.Loaded += delegate
			{
				try
				{
					channel = Store.StartupChannel(Store.App, prefs);
					if (channel.Length > 0)
					{
						CheckFeed(channel, false);
					}
				}
				catch
				{
					Status(0, "Canal indisponível. A versão base pode ser instalada quando o download estiver disponível.");
				}
			};
		}

		private void Abort()
		{
			if (active != null)
			{
				active.Cancel = true;
				Btn("Start").IsEnabled = false;
				Status(0, "Cancelando e restaurando o estado anterior…");
			}
		}

		private void RefreshPath()
		{
			bool flag = dest.Text != "" && Install.IsPack(dest.Text);
			string mode = Mode.Mode;
			Btn("Browse").IsEnabled = !busy && mode != "official";
			Btn("Folder").IsEnabled = !busy && Directory.Exists(dest.Text);
			Btn("Repair").IsEnabled = !busy && !checking && flag;
			Btn("Start").IsEnabled = !checking;
			Btn("Start").Content = (flag ? "Baixar e atualizar →" : "Baixar e instalar →");
			Txt("Title").Text = (flag ? "Atualizar o modpack" : "Instalar o modpack");
			string text = ((latest == null) ? "0.7.0" : latest.version);
			Txt("Count").Text = ((latest == null) ? 157 : latest.files.Count((Item k) => k.path.StartsWith("mods/"))) + " mods   ·   v" + text;
			Txt("Hint").Text = ((mode == "manual") ? "O Java e o NeoForge serão preparados aqui. Use uma pasta exclusiva e selecione este perfil no launcher compatível." : ((mode == "official") ? "O instalador criará um perfil separado. Feche o launcher e mantenha a internet conectada." : (flag ? "Seus mundos, favoritos e controles serão mantidos. Feche o jogo e o Prism antes de continuar." : "Java e perfil NeoForge automáticos. O Prism conclui as bibliotecas ao clicar em Jogar. Feche o launcher antes de instalar.")));
			if(mode=="tl") Txt("Hint").Text="Feche o TLauncher. Use a pasta do jogo ou um perfil TL MODS vazio com NeoForge 21.1.268. Confira o diretório da versão antes de jogar.";
            dest.ToolTip = dest.Text;
			Status(0, (dest.Text == "") ? "Escolha o destino para continuar." : (flag ? "Instalação encontrada. Apenas arquivos diferentes serão copiados." : "Instalador leve · baixa os arquivos necessários · requer internet"));
		}

		private void Choose()
		{
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
			{
				folderBrowserDialog.Description = ((Mode.Mode == "prism") ? "Escolha a pasta instances do Prism para criar uma instância Abyssal-Souls, ou uma instância já configurada." : "Selecione a pasta do jogo, onde ficam mods e config. Use uma instância limpa com NeoForge 21.1.268.");
				if(Mode.Mode=="tl") folderBrowserDialog.Description="Escolha a pasta do jogo do TLauncher, versions ou o perfil TL MODS.";
                if (Directory.Exists(dest.Text))
				{
					folderBrowserDialog.SelectedPath = dest.Text;
				}
				if (folderBrowserDialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
				{
					return;
				}
				string text = folderBrowserDialog.SelectedPath;
                if(Mode.Mode=="tl"){
                    try { text=TL.Game(text); TL.Existing(text); }
                    catch(Exception ex){Status(0,ex.Message);return;}
                }
				if (Mode.Mode == "prism")
				{
					if (File.Exists(Path.Combine(text, "mmc-pack.json")))
					{
						text = Path.Combine(text, Directory.Exists(Path.Combine(text, "minecraft")) ? "minecraft" : ".minecraft");
					}
					else if (!new string[2] { "minecraft", ".minecraft" }.Contains(Path.GetFileName(text).ToLowerInvariant()))
					{
						if (Directory.Exists(Path.Combine(text, "instances")))
						{
							text = Path.Combine(text, "instances");
						}
						text = Path.Combine(text, "Abyssal-Souls\\.minecraft");
					}
				}
				dest.Text = text;
				RefreshPath();
			}
		}

		private void Status(int n, string text)
		{
			Txt("Status").Text = text;
			Txt("Status").ToolTip = text;
			Txt("Pct").Text = ((n == 0) ? "" : (n + "%"));
			Get<Border>("Bar").Width = 793.0 * (double)n / 100.0;
		}

		private async void Start(bool repair)
		{
			if (checking || busy)
			{
				return;
			}
			if (dest.Text == "")
			{
				Choose();
				if (dest.Text == "")
				{
					return;
				}
			}
			Target aim = new Target(Mode.Mode, Mode.Title, dest.Text);
			busy = true;
			options.IsEnabled = false;
			string[] array = new string[4] { "Repair", "Folder", "Browse", "Update" };
			string[] array2 = array;
			foreach (string id in array2)
			{
				Btn(id).IsEnabled = false;
			}
			Btn("Start").Content = "Cancelar";
			Txt("Title").Text = (repair ? "Reparando arquivos" : "Preparando o jogo");
			Status(1, "Conferindo os arquivos…");
			active = new Install
			{
				Java = java,
				Latest = latest,
				Channel = channel
			};
			active.Progress = delegate(int n, string t)
			{
				base.Dispatcher.InvokeAsync(delegate
				{
					Status(n, t);
				});
			};
			string result;
			int pct;
			try
			{
				await Task.Run(delegate
				{
					active.Run(aim, repair);
				});
				result = active.Copied + " arquivos gravados  ·  " + active.Unchanged + " verificados  ·  " + active.Preserved + " personalizados mantidos";
				pct = 100;
				if (active.Saved > 0)
				{
					object obj = result;
					result = string.Concat(obj, "  ·  ", active.Saved, " em backup");
				}
			}
			catch (Exception ex)
			{
				result = ex.Message;
				pct = 0;
				if (!(ex is OperationCanceledException))
				{
					System.Windows.MessageBox.Show(this, ex.Message, base.Title, MessageBoxButton.OK, MessageBoxImage.Exclamation);
				}
			}
			busy = false;
			options.IsEnabled = true;
			Btn("Update").IsEnabled = true;
			RefreshPath();
			Status(pct, result);
			if (pct == 100)
			{
				java = active.Java;
            Txt("Java").Text = "✓ Java 21";
            Txt("Title").Text = "Instalação concluída";
				Txt("Hint").Text = ((aim.Mode == "prism") ? "Clique em Jogar na tela final para abrir a instância no Prism." : ((aim.Mode == "official") ? "Abra o Minecraft Launcher e selecione o perfil Abyssal Souls." : "Inicie o perfil NeoForge 21.1.268 que usa a pasta acima."));
				if (active.Saved > 0)
				{
					Txt("Status").ToolTip = "Backup em " + active.Backup;
				}
                ShowCompleted(aim);
			}
		}

		private async void CheckFeed(string uri, bool save)
		{
			if (busy || checking)
			{
				return;
			}
			checking = true;
			Btn("Start").IsEnabled = false;
			Btn("Repair").IsEnabled = false;
			Btn("Update").IsEnabled = false;
			Status(0, "Conferindo assinatura e versão do canal…");
			string result;
			try
			{
				Index idx = await Task.Run(() => Store.Channel(uri));
				if (save)
				{
					Directory.CreateDirectory(Path.GetDirectoryName(prefs));
					File.WriteAllText(prefs, uri);
				}
				channel = uri;
				if (new Version(idx.version) < new Version("0.9.0")) throw new IOException("Este canal é anterior à versão 0.9.0 incluída neste instalador.");
            latest = idx;
				result = ((latest == null) ? ("Canal verificado   ·   Base 0.7.0   ·   Canal " + idx.version + ".") : ("Versão " + idx.version + " disponível. A instalação busca apenas as diferenças."));
			}
			catch (Exception ex)
			{
				result = "Falha ao consultar o canal. " + ((latest == null) ? "A versão base precisa de internet para baixar arquivos. " : "") + ex.Message;
			}
			checking = false;
			Btn("Update").IsEnabled = true;
			RefreshPath();
			Status(0, result);
		}

		private void FeedDialog()
		{
			Window dlg = new Window
			{
				Owner = this,
				Title = "Atualizações do Abyssal Souls",
				WindowStartupLocation = WindowStartupLocation.CenterOwner,
				Width = 585.0,
				Height = 248.0,
				ResizeMode = ResizeMode.NoResize,
				Background = base.Background,
				Foreground = Brushes.White
			};
			StackPanel stackPanel = new StackPanel();
			stackPanel.Margin = new Thickness(22.0);
			StackPanel stackPanel2 = stackPanel;
			stackPanel2.Children.Add(new TextBlock
			{
				Text = "Canal de atualizações",
				FontSize = 21.0,
				FontWeight = FontWeights.SemiBold
			});
			stackPanel2.Children.Add(new TextBlock
			{
				Text = "O instalador consulta o GitHub ao abrir. Use o canal oficial para receber atualizações ou escolha a versão base (ainda requer internet).",
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 7.0, 0.0, 12.0),
				FontSize = 13.0
			});
			System.Windows.Controls.TextBox box = new System.Windows.Controls.TextBox
			{
				Text = channel,
				Height = 33.0,
				Padding = new Thickness(4.0),
				VerticalContentAlignment = VerticalAlignment.Center
			};
			stackPanel2.Children.Add(box);
			StackPanel stackPanel3 = new StackPanel();
			stackPanel3.Orientation = System.Windows.Controls.Orientation.Horizontal;
			stackPanel3.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
			StackPanel stackPanel4 = stackPanel3;
			stackPanel2.Children.Add(stackPanel4);
			System.Windows.Controls.Button button = new System.Windows.Controls.Button();
			button.Content = "Escolher arquivo";
			button.Width = 133.0;
			button.Height = 33.0;
			System.Windows.Controls.Button button2 = button;
			System.Windows.Controls.Button button3 = new System.Windows.Controls.Button();
			button3.Content = "Usar versão base";
			button3.Width = 151.0;
			button3.Margin = new Thickness(10.0, 0.0, 10.0, 0.0);
			System.Windows.Controls.Button button4 = button3;
			System.Windows.Controls.Button button5 = new System.Windows.Controls.Button();
			button5.Content = "Conferir e salvar";
			button5.Width = 142.0;
			System.Windows.Controls.Button button6 = button5;
			System.Windows.Controls.Button button7 = new System.Windows.Controls.Button();
			button7.Content = "Canal oficial";
			button7.Width = 96.0;
			button7.Height = 33.0;
			button7.Margin = new Thickness(0.0, 0.0, 7.0, 0.0);
			System.Windows.Controls.Button button8 = button7;
			button8.Click += delegate
			{
				box.Text = "https://raw.githubusercontent.com/gasth09/abyssal-souls-updates/main/canal-v2/canal.as";
				dlg.DialogResult = true;
			};
			button2.Width = 119.0;
			button4.Width = 140.0;
			button6.Width = 130.0;
			stackPanel4.Children.Add(button8);
			stackPanel4.Children.Add(button2);
			stackPanel4.Children.Add(button4);
			stackPanel4.Children.Add(button6);
			button2.Click += delegate
			{
				Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
				{
					Filter = "Catálogo assinado|*.as"
				};
				if (openFileDialog.ShowDialog(dlg) == true)
				{
					box.Text = openFileDialog.FileName;
				}
			};
			button4.Click += delegate
			{
				box.Text = "";
				dlg.DialogResult = true;
			};
			button6.Click += delegate
			{
				dlg.DialogResult = true;
			};
			dlg.Content = stackPanel2;
			if (dlg.ShowDialog() != true)
			{
				return;
			}
			string text = box.Text.Trim();
			if (text == "")
			{
				try
				{
					Directory.CreateDirectory(Path.GetDirectoryName(prefs));
					File.WriteAllText(prefs, "");
					channel = "";
					latest = Store.Signed(Store.Asset("release.as"));
					RefreshPath();
					Status(0, "Versão base selecionada. Os arquivos serão baixados quando necessário.");
					return;
				}
				catch (Exception ex)
				{
					Status(0, "Erro ao salvar a preferência. " + ex.Message);
					return;
				}
			}
			CheckFeed(text, true);
		}

		public void Preview()
		{
			dest.Text = "C:\\Jogos\\PrismLauncher\\instances\\Abyssal-Souls\\.minecraft";
			grid.Measure(new Size(944.0, 736.0));
			grid.Arrange(new Rect(0.0, 0.0, 944.0, 736.0));
			grid.UpdateLayout();
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(944, 736, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(grid);
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
			pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
			using (FileStream stream = File.Create("preview.png"))
			{
				pngBitmapEncoder.Save(stream);
			}
		}

		[STAThread]
		public static int Main(string[] args)
		{
			bool flag = args.Contains("--preview") || args.Contains("--preview-complete");
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
			try
			{
				System.Windows.Application application = new System.Windows.Application();
				MainWin mainWin = new MainWin(flag);
				if (flag)
				{
					if (args.Contains("--preview-complete")) mainWin.PreviewCompleted(); else mainWin.Preview();
					return 0;
				}
				application.Run(mainWin);
				return 0;
			}
			catch (Exception ex)
			{
				if (flag)
				{
					File.WriteAllText("preview-error.txt", ex.ToString());
				}
				else
				{
					System.Windows.MessageBox.Show(ex.Message, "Abyssal Souls");
				}
				return 1;
			}
		}
	}
}
