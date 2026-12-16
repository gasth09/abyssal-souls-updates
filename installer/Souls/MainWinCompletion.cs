using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Souls
{
    internal partial class MainWin
    {
        private Grid CompletionPanel(Target target, Action done, Action play)
        {
            var panel = new Grid { Width = 680, Height = 390, Background = new SolidColorBrush(Color.FromRgb(4,12,20)) };
            panel.Children.Add(new Image { Source = Pic("banner.png"), Height = 145, VerticalAlignment = VerticalAlignment.Top, Stretch = Stretch.Uniform });
            var stack = new StackPanel { Margin = new Thickness(30,160,30,20) };
            panel.Children.Add(stack);
            stack.Children.Add(new TextBlock { Text = "Modpack instalado com êxito", FontSize = 27, FontWeight = FontWeights.SemiBold, Foreground = Brushes.LightCyan });
            stack.Children.Add(new TextBlock { Text = "Abyssal Souls " + latest.version + "  ·  Java 21  ·  NeoForge 21.1.268", FontSize = 14, Foreground = Brushes.LightBlue, Margin = new Thickness(0,9,0,12) });
            stack.Children.Add(new TextBlock { Text = target.Mode=="tl" ? "Abra o TLauncher, atualize a lista e escolha "+Path.GetFileName(target.Path)+". Confira se o diretório do jogo é o da versão." : target.Mode == "prism"
                ? "Clique em Jogar para abrir esta instância no Prism. No primeiro início, o launcher pode concluir downloads e pedir sua conta."
                : "Java, NeoForge e modpack preparados. Jogar abre seu launcher; selecione o perfil Abyssal Souls / NeoForge 21.1.268.",
                TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightSteelBlue, FontSize = 14 });
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,22,0,0) };
            stack.Children.Add(row);
            var finish = new Button { Content = "Concluído", Width = 135, Height = 43, Margin = new Thickness(0,0,12,0), FontSize = 15 };
            var launch = new Button { Content = target.Mode=="tl" ? "Abrir TLauncher" : "Jogar  →", Width = 155, Height = 43, FontSize = 16, Background = Brushes.PaleTurquoise, Foreground = Brushes.Black };
            finish.Style = (Style)grid.Resources[typeof(Button)];
            launch.Style = (Style)grid.Resources[typeof(Button)];
            finish.Click += delegate { done(); };
            launch.Click += delegate { play(); };
            var low = new Button { Content = "Ativar modo leve", Width = 190, Height = 43, Margin = new Thickness(0,0,12,0), FontSize = 15,
                ToolTip = "6 chunks, 60 FPS, menos partículas e sombras. Mantém teclas e salva cópia das opções." };
            low.Style = finish.Style;
            low.Click += delegate {
                try { LowSpec.Apply(target.Path); low.Content = "Modo leve ativo"; low.IsEnabled = false; }
                catch(Exception ex) { MessageBox.Show(ex.Message, "Modo leve"); }
            };
            row.Children.Add(low);
            row.Children.Add(finish); row.Children.Add(launch);
            return panel;
        }

        private void ShowCompleted(Target target)
        {
            var dialog = new Window { Owner = this, Title = "Abyssal Souls · Concluído", SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            dialog.Content = CompletionPanel(target, delegate { dialog.Close(); Close(); }, delegate {
                try { if (OpenGame(target)) { dialog.Close(); Close(); } }
                catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "Abrir o jogo", MessageBoxButton.OK, MessageBoxImage.Information); }
            });
            dialog.ShowDialog();
        }

        private bool OpenGame(Target target)
        {
            string pref = Path.Combine(Store.Local, "AbyssalSouls", "launcher-" + target.Mode + ".txt");
            string executable = File.Exists(pref) ? File.ReadAllText(pref).Trim() : "";
            string instanceRoot = Path.GetDirectoryName(target.Path);
            string data = target.Mode == "prism" ? Path.GetDirectoryName(Path.GetDirectoryName(instanceRoot)) : "";
            if (!File.Exists(executable))
            {
                string[] candidates = target.Mode=="tl" ? new[]{ TL.Exe(TL.Root(target.Path)) } : target.Mode == "prism" ? new[] {
                    Path.Combine(Store.Local,"Programs","PrismLauncher","prismlauncher.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"PrismLauncher","prismlauncher.exe"),
                    Path.Combine(data,"prismlauncher.exe")
                } : new[] {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Minecraft Launcher","MinecraftLauncher.exe"),
                    Path.Combine(Store.Local,"Programs","Minecraft Launcher","MinecraftLauncher.exe")
                };
                executable = candidates.FirstOrDefault(File.Exists) ?? "";
            }
            if (!File.Exists(executable) && target.Mode == "official") { Process.Start("minecraft://"); return true; }
            if (!File.Exists(executable))
            {
                var chooser = new Microsoft.Win32.OpenFileDialog { Title = target.Mode=="tl" ? "Selecione TLauncher.exe" : target.Mode == "prism" ? "Selecione prismlauncher.exe" : "Selecione o executável do seu launcher", Filter = "Launcher|*.exe" };
                if (chooser.ShowDialog(this) != true) return false;
                executable = chooser.FileName;
            }
            if (target.Mode == "prism")
            {
                string[] possibleData = { Path.Combine(Store.Roam,"PrismLauncher"), data, Path.GetDirectoryName(executable) };
                foreach (string candidate in possibleData)
                {
                    string cfg = Path.Combine(candidate,"prismlauncher.cfg");
                    if (!File.Exists(cfg)) continue;
                    string entry = File.ReadAllLines(cfg).FirstOrDefault(x => x.StartsWith("InstanceDir="));
                    string instances = Path.GetFullPath(Path.Combine(candidate, entry == null ? "instances" : entry.Substring(12).Replace('/', '\\')));
                    if (String.Equals(instances, Path.GetDirectoryName(instanceRoot), StringComparison.OrdinalIgnoreCase)) { data = candidate; break; }
                }
            }
            Process.Start(Bootstrap.LaunchInfo(target, executable, data));
            Directory.CreateDirectory(Path.GetDirectoryName(pref));
            File.WriteAllText(pref, executable);
            return true;
        }

        public void PreviewCompleted()
        {
            var panel = CompletionPanel(new Target("prism","Preview","C:\\Jogos\\Prism\\instances\\Abyssal-Souls\\.minecraft"), delegate {}, delegate {});
            panel.Measure(new Size(680,390)); panel.Arrange(new Rect(0,0,680,390)); panel.UpdateLayout();
            var image = new RenderTargetBitmap(680,390,96,96,PixelFormats.Pbgra32); image.Render(panel);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(image));
            using (var output = File.Create("preview-complete.png")) encoder.Save(output);
        }
    }
}
