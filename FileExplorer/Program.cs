using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime;
using CommandLine;
using FileExplorer.Core;
using FileExplorer.Properties;
using FileExplorer.Resources;
using Microsoft.VisualBasic.ApplicationServices;
using static Vanara.PInvoke.User32;

namespace FileExplorer
{
	public class Program
	{
		[STAThread]
		public static void Main(string[] args)
		{
			if (Settings.Default.UpgradeRequired)
			{
				Settings.Default.Upgrade();
				Settings.Default.UpgradeRequired = false;

				if (Settings.Default.Layout != 0)
				{
					Settings.Default.LayoutType = (Layout)Settings.Default.Layout;
					Settings.Default.Layout = 0;
				}

				Settings.Default.Save();
			}

			Process currentProcess = Process.GetCurrentProcess();
			Process existingProcess = Process.GetProcessesByName(currentProcess.ProcessName).FirstOrDefault(p => p.Id != currentProcess.Id);

			if (existingProcess != null)
				AllowSetForegroundWindow((uint)existingProcess.Id);

			SingleInstanceApp singleInstanceApp = new SingleInstanceApp();
			singleInstanceApp.Run(args);
		}
	}

	public class Options
	{
		public Options(IEnumerable<string> folders, bool background, bool shutdown)
		{
			Folders = folders;
			Shutdown = shutdown;
			Background = background;
		}

		[Value(0)]
		public IEnumerable<string> Folders { get; }

		[Option]
		public bool Background { get; }

		[Option]
		public bool Shutdown { get; }
	}

	public class SingleInstanceApp : WindowsFormsApplicationBase
	{
		public SingleInstanceApp()
		{
			IsSingleInstance = true;
		}

		protected override bool OnStartup(StartupEventArgs e)
		{
			CultureInfo currentCulture = new CultureInfo(Settings.Default.Language);
			CultureResources.ChangeCulture(currentCulture);

			Settings.Default.SettingsSaving += (s, e) =>
			{
				if (Properties.Resources.Culture.Name != Settings.Default.Language)
					CultureResources.ChangeCulture(Settings.Default.Language);
			};

			App app = new App();
			app.InitializeComponent();
			app.Run();

			return false;
		}

		protected override void OnStartupNextInstance(StartupNextInstanceEventArgs e)
		{
			base.OnStartupNextInstance(e);
			App.ParseArgumentsAndRun(e.CommandLine);
		}

		static SingleInstanceApp()
		{
			ProfileOptimization.SetProfileRoot(AppContext.BaseDirectory);
			ProfileOptimization.StartProfile("Startup.Profile");
		}
	}
}
