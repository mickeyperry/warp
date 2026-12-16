using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: AssemblyFileVersion("1.0.1.0")]
[assembly: AssemblyTitle("Warp")]
[assembly: AssemblyCompany("Mickey Perry")]
[assembly: AssemblyProduct("Warp - Drive links to Explorer")]
[assembly: AssemblyVersion("1.0.1.0")]
internal static class Program
{
	public const string Name = "Warp";

	private const string MutexName = "Local\\WarpDriveLinks";

	private const string ExitEvent = "Local\\WarpDriveLinksExit";

	private const string ClipEvent = "Local\\WarpDriveLinksClip";

	public static string InstallDir
	{
		get
		{
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Warp");
		}
	}

	public static string InstalledExe
	{
		get
		{
			return Path.Combine(InstallDir, "Warp.exe");
		}
	}

	[STAThread]
	private static void Main(string[] args)
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		Func<string, bool> func = (string s) => args.Any((string a) => a.Equals(s, StringComparison.OrdinalIgnoreCase));
		bool flag = string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase);
		if (args.Length == 3 && args[0] == "/resolve")
		{
			try
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				Hit hit = DriveIndex.Resolve(args[1]);
				File.WriteAllText(args[2], ((hit.Error != null) ? ("ERROR: " + hit.Error) : ((hit.IsFolder ? "FOLDER " : "FILE ") + hit.Path + (hit.Approx ? " (approx)" : ""))) + "  [" + stopwatch.ElapsedMilliseconds + " ms]");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(args[2], "CRASH: " + ex);
				return;
			}
		}
		if (func("/uninstall"))
		{
			Setup.Uninstall(func("/quiet"));
			return;
		}
		if (func("/install") || !flag)
		{
			try
			{
				Setup.Install();
			}
			catch (Exception ex2)
			{
				if (!func("/quiet"))
				{
					MessageBox.Show("Warp could not be installed:\n\n" + ex2.Message, "Warp", MessageBoxButtons.OK, MessageBoxIcon.Hand);
				}
				Environment.ExitCode = 1;
				return;
			}
			ProcessStartInfo processStartInfo = new ProcessStartInfo(InstalledExe, func("/quiet") ? "" : "/welcome");
			processStartInfo.WorkingDirectory = InstallDir;
			Process.Start(processStartInfo);
			return;
		}
		bool createdNew;
		Mutex obj = new Mutex(true, "Local\\WarpDriveLinks", out createdNew);
		if (!createdNew)
		{
			if (func("/clip") || args.Length == 0)
			{
				try
				{
					EventWaitHandle.OpenExisting("Local\\WarpDriveLinksClip").Set();
				}
				catch
				{
				}
			}
		}
		else
		{
			WarpApp mainForm = new WarpApp(func("/welcome"), func("/clip"), "Local\\WarpDriveLinksExit", "Local\\WarpDriveLinksClip");
			Application.Run(mainForm);
			GC.KeepAlive(obj);
		}
	}

	public static void SignalExit()
	{
		try
		{
			EventWaitHandle.OpenExisting("Local\\WarpDriveLinksExit").Set();
		}
		catch
		{
		}
	}
}
internal static class Setup
{
	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string UninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Warp";

	private const string MenuKey = "Software\\Classes\\Directory\\Background\\shell\\WarpDriveLink";

	private static string StartLink
	{
		get
		{
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Warp.lnk");
		}
	}

	public static bool Autostart
	{
		get
		{
			using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
			{
				return registryKey != null && registryKey.GetValue("Warp") != null;
			}
		}
		set
		{
			using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
			{
				if (value)
				{
					registryKey.SetValue("Warp", "\"" + Program.InstalledExe + "\"");
				}
				else if (registryKey.GetValue("Warp") != null)
				{
					registryKey.DeleteValue("Warp");
				}
			}
		}
	}

	public static void Install()
	{
		string installedExe = Program.InstalledExe;
		Directory.CreateDirectory(Program.InstallDir);
		if (!string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(installedExe), StringComparison.OrdinalIgnoreCase))
		{
			StopRunning();
			Replace(Application.ExecutablePath, installedExe);
		}
		using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
		{
			registryKey.SetValue("Warp", "\"" + installedExe + "\"");
		}
		using (RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\Classes\\Directory\\Background\\shell\\WarpDriveLink"))
		{
			registryKey2.SetValue("", "Open Drive link from clipboard");
			registryKey2.SetValue("Icon", installedExe + ",0");
			using (RegistryKey registryKey3 = registryKey2.CreateSubKey("command"))
			{
				registryKey3.SetValue("", "\"" + installedExe + "\" /clip");
			}
		}
		using (RegistryKey registryKey4 = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Warp"))
		{
			registryKey4.SetValue("DisplayName", "Warp");
			registryKey4.SetValue("DisplayVersion", FileVersionInfo.GetVersionInfo(installedExe).FileVersion);
			registryKey4.SetValue("Publisher", "Mickey Perry");
			registryKey4.SetValue("DisplayIcon", installedExe);
			registryKey4.SetValue("InstallLocation", Program.InstallDir);
			registryKey4.SetValue("UninstallString", "\"" + installedExe + "\" /uninstall");
			registryKey4.SetValue("NoModify", 1, RegistryValueKind.DWord);
			registryKey4.SetValue("NoRepair", 1, RegistryValueKind.DWord);
		}
		try
		{
			Shortcut(StartLink, installedExe);
		}
		catch
		{
		}
	}

	public static void Uninstall(bool quiet)
	{
		if (!quiet && MessageBox.Show("Remove Warp from this PC?", "Warp", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
		{
			return;
		}
		StopRunning();
		using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
		{
			if (registryKey.GetValue("Warp") != null)
			{
				registryKey.DeleteValue("Warp");
			}
		}
		try
		{
			Registry.CurrentUser.DeleteSubKeyTree("Software\\Classes\\Directory\\Background\\shell\\WarpDriveLink", false);
		}
		catch
		{
		}
		try
		{
			Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Warp", false);
		}
		catch
		{
		}
		try
		{
			Registry.CurrentUser.DeleteSubKeyTree("Software\\Warp", false);
		}
		catch
		{
		}
		try
		{
			File.Delete(StartLink);
		}
		catch
		{
		}
		ProcessStartInfo processStartInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + Program.InstallDir + "\"");
		processStartInfo.CreateNoWindow = true;
		processStartInfo.UseShellExecute = false;
		processStartInfo.WorkingDirectory = Path.GetTempPath();
		Process.Start(processStartInfo);
		if (!quiet)
		{
			MessageBox.Show("Warp was removed.", "Warp");
		}
	}

	private static void StopRunning()
	{
		Program.SignalExit();
		int me = Process.GetCurrentProcess().Id;
		for (int i = 0; i < 40; i++)
		{
			List<Process> list = (from p in Process.GetProcessesByName("Warp")
				where p.Id != me
				select p).ToList();
			if (list.Count == 0)
			{
				return;
			}
			Thread.Sleep(100);
		}
		Process[] processesByName = Process.GetProcessesByName("Warp");
		foreach (Process process in processesByName)
		{
			try
			{
				if (process.Id != me)
				{
					process.Kill();
					process.WaitForExit(3000);
				}
			}
			catch
			{
			}
		}
	}

	private static void Replace(string src, string dst)
	{
		try
		{
			File.Copy(src, dst, true);
			return;
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		string destFileName = dst + "." + DateTime.Now.Ticks + ".old";
		File.Move(dst, destFileName);
		File.Copy(src, dst, true);
	}

	private static void Shortcut(string lnk, string target)
	{
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		object target2 = Activator.CreateInstance(typeFromProgID);
		object obj = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, target2, new object[1] { lnk });
		Type type = obj.GetType();
		type.InvokeMember("TargetPath", BindingFlags.SetProperty, null, obj, new object[1] { target });
		type.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, obj, new object[1] { Path.GetDirectoryName(target) });
		type.InvokeMember("Description", BindingFlags.SetProperty, null, obj, new object[1] { "Warp - open Google Drive links in Explorer" });
		type.InvokeMember("Save", BindingFlags.InvokeMethod, null, obj, null);
	}
}
internal class Hit
{
	public string Path;

	public string Name;

	public string Error;

	public string Url;

	public bool IsFolder;

	public bool Approx;
}
internal static class DriveIndex
{
	private static readonly Regex[] IdPatterns = new Regex[2]
	{
		new Regex("/(?:folders|d)/([A-Za-z0-9_-]{10,})"),
		new Regex("[?&]id=([A-Za-z0-9_-]{10,})")
	};

	public static string IdFrom(string text)
	{
		if (string.IsNullOrEmpty(text) || text.Length > 2000)
		{
			return null;
		}
		text = text.Trim();
		if (text.IndexOf('\n') >= 0)
		{
			return null;
		}
		if (!Regex.IsMatch(text, "^https?://(drive|docs)\\.google\\.com/", RegexOptions.IgnoreCase))
		{
			return null;
		}
		Regex[] idPatterns = IdPatterns;
		foreach (Regex regex in idPatterns)
		{
			Match match = regex.Match(text);
			if (match.Success)
			{
				return match.Groups[1].Value;
			}
		}
		return null;
	}

	private static IEnumerable<string> AccountDbs()
	{
		string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "DriveFS");
		if (!Directory.Exists(root))
		{
			yield break;
		}
		try
		{
			string[] directories = Directory.GetDirectories(root);
			foreach (string d in directories)
			{
				string db = Path.Combine(d, "metadata_sqlite_db");
				if (File.Exists(db))
				{
					yield return db;
				}
			}
		}
		finally
		{
		}
	}

	private static List<string> Mounts()
	{
		List<string> list = new List<string>();
		DriveInfo[] drives = DriveInfo.GetDrives();
		foreach (DriveInfo driveInfo in drives)
		{
			try
			{
				string fullName = driveInfo.RootDirectory.FullName;
				if (Directory.Exists(Path.Combine(fullName, "My Drive")) || Directory.Exists(Path.Combine(fullName, "Shared drives")))
				{
					list.Add(fullName);
				}
			}
			catch
			{
			}
		}
		return list;
	}

	public static Hit Resolve(string url)
	{
		Hit hit = new Hit();
		hit.Url = url;
		Hit hit2 = hit;
		string text = IdFrom(url);
		if (text == null)
		{
			hit2.Error = "That isn't a Google Drive link.";
			return hit2;
		}
		List<string> list = AccountDbs().ToList();
		if (list.Count == 0)
		{
			hit2.Error = "Google Drive for desktop isn't set up on this PC.";
			return hit2;
		}
		List<string> list2 = Mounts();
		if (list2.Count == 0)
		{
			hit2.Error = "Google Drive for desktop isn't running (no Google Drive drive in Explorer).";
			return hit2;
		}
		foreach (string item in list)
		{
			try
			{
				using (Sqlite q = new Sqlite(item))
				{
					string rel;
					bool folder;
					string name;
					bool trashed;
					string text2 = Relative(q, text, out rel, out folder, out name, out trashed);
					if (text2 == "missing")
					{
						continue;
					}
					hit2.Name = name;
					hit2.IsFolder = folder;
					if (trashed)
					{
						hit2.Error = "'" + name + "' is in the Drive trash.";
						return hit2;
					}
					if (text2 != null)
					{
						hit2.Error = text2;
						return hit2;
					}
					foreach (string item2 in list2)
					{
						string path = Path.Combine(item2, rel);
						if (folder ? Directory.Exists(path) : File.Exists(path))
						{
							hit2.Path = path;
							return hit2;
						}
					}
					foreach (string item3 in list2)
					{
						string text3 = Path.Combine(item3, rel);
						while (text3.Length > item3.Length && !Directory.Exists(text3))
						{
							text3 = Path.GetDirectoryName(text3);
						}
						if (text3.Length > item3.Length + 3)
						{
							hit2.Path = text3;
							hit2.IsFolder = true;
							hit2.Approx = true;
							return hit2;
						}
					}
					hit2.Error = "Found '" + name + "' in Drive, but not on the Google Drive drive yet. Give it a moment to sync.";
					return hit2;
				}
			}
			catch (Exception ex)
			{
				hit2.Error = "Couldn't read Google Drive's index: " + ex.Message;
			}
		}
		if (hit2.Error == null)
		{
			hit2.Error = "This link isn't in your Google Drive. It may be shared with you only: add a shortcut to it in Drive, or open it in the browser.";
		}
		return hit2;
	}

	private static string Relative(Sqlite q, string cloudId, out string rel, out bool folder, out string name, out bool trashed)
	{
		rel = null;
		folder = false;
		name = null;
		trashed = false;
		object[] array = q.Row("select stable_id, local_title, is_folder, trashed from items where id=?", cloudId);
		if (array == null)
		{
			return "missing";
		}
		long sid = Convert.ToInt64(array[0]);
		name = (string)array[1];
		folder = Convert.ToInt64(array[2]) != 0;
		trashed = Convert.ToInt64(array[3]) != 0;
		string rootId = q.Scalar("select value from properties where property='root_id'");
		return Walk(q, sid, rootId, 0, out rel);
	}

	private static string Walk(Sqlite q, long sid, string rootId, int depth, out string rel)
	{
		rel = null;
		List<string> list = new List<string>();
		List<long> list2 = new List<long>();
		long num = sid;
		for (int i = 0; i < 200; i++)
		{
			object[] array = q.Row("select id, local_title, team_drive_stable_id from items where stable_id=?", num);
			if (array == null)
			{
				break;
			}
			string text = (string)array[0];
			string item = (string)array[1];
			object obj = array[2];
			list2.Add(num);
			if (text == rootId)
			{
				list.Add("My Drive");
				list.Reverse();
				rel = string.Join("\\", list);
				return null;
			}
			if (obj != null && Convert.ToInt64(obj) == num)
			{
				list.Add(item);
				list.Add("Shared drives");
				list.Reverse();
				rel = string.Join("\\", list);
				return null;
			}
			list.Add(item);
			object[] array2 = q.Row("select parent_stable_id from stable_parents where item_stable_id=?", num);
			if (array2 == null)
			{
				break;
			}
			num = Convert.ToInt64(array2[0]);
		}
		if (depth < 3)
		{
			for (int j = 0; j < list2.Count; j++)
			{
				object[] array3 = q.Row("select shortcut_stable_id from shortcut_details where target_stable_id=?", list2[j]);
				string rel2;
				if (array3 != null && Walk(q, Convert.ToInt64(array3[0]), rootId, depth + 1, out rel2) == null)
				{
					IEnumerable<string> values = list.Take(j).Reverse();
					rel = rel2 + ((j > 0) ? ("\\" + string.Join("\\", values)) : "");
					return null;
				}
			}
		}
		return "This item is shared with you, but it isn't in My Drive or a shared drive, so it has no folder on this PC. In Drive, use Organize > Add shortcut, then try again.";
	}
}
internal class Sqlite : IDisposable
{
	private IntPtr db;

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_open_v2(byte[] file, out IntPtr db, int flags, IntPtr vfs);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_close_v2(IntPtr db);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_busy_timeout(IntPtr db, int ms);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int n, out IntPtr stmt, IntPtr tail);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_bind_text(IntPtr st, int i, byte[] v, int n, IntPtr destructor);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_bind_int64(IntPtr st, int i, long v);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_step(IntPtr st);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_column_count(IntPtr st);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_column_type(IntPtr st, int i);

	[DllImport("winsqlite3.dll")]
	private static extern long sqlite3_column_int64(IntPtr st, int i);

	[DllImport("winsqlite3.dll")]
	private static extern IntPtr sqlite3_column_blob(IntPtr st, int i);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_column_bytes(IntPtr st, int i);

	[DllImport("winsqlite3.dll")]
	private static extern int sqlite3_finalize(IntPtr st);

	[DllImport("winsqlite3.dll")]
	private static extern IntPtr sqlite3_errmsg(IntPtr db);

	private static byte[] Z(string s)
	{
		return Encoding.UTF8.GetBytes(s + "\0");
	}

	public Sqlite(string path)
	{
		string s = "file:" + path.Replace('\\', '/').Replace("%", "%25").Replace("?", "%3f")
			.Replace("#", "%23") + "?mode=ro";
		if (sqlite3_open_v2(Z(s), out db, 65, IntPtr.Zero) != 0)
		{
			string message = Err();
			Dispose();
			throw new Exception(message);
		}
		sqlite3_busy_timeout(db, 3000);
	}

	private string Err()
	{
		if (!(db == IntPtr.Zero))
		{
			return Marshal.PtrToStringAnsi(sqlite3_errmsg(db));
		}
		return "open failed";
	}

	public object[] Row(string sql, object arg)
	{
		IntPtr stmt;
		if (sqlite3_prepare_v2(db, Z(sql), -1, out stmt, IntPtr.Zero) != 0)
		{
			throw new Exception(Err());
		}
		try
		{
			if (arg is string)
			{
				byte[] bytes = Encoding.UTF8.GetBytes((string)arg);
				sqlite3_bind_text(stmt, 1, bytes, bytes.Length, new IntPtr(-1));
			}
			else if (arg != null)
			{
				sqlite3_bind_int64(stmt, 1, Convert.ToInt64(arg));
			}
			switch (sqlite3_step(stmt))
			{
			case 101:
				return null;
			default:
				throw new Exception(Err());
			case 100:
			{
				int num = sqlite3_column_count(stmt);
				object[] array = new object[num];
				for (int i = 0; i < num; i++)
				{
					switch (sqlite3_column_type(stmt, i))
					{
					case 5:
						array[i] = null;
						continue;
					case 1:
						array[i] = sqlite3_column_int64(stmt, i);
						continue;
					}
					int num2 = sqlite3_column_bytes(stmt, i);
					IntPtr source = sqlite3_column_blob(stmt, i);
					byte[] array2 = new byte[num2];
					if (num2 > 0)
					{
						Marshal.Copy(source, array2, 0, num2);
					}
					array[i] = Encoding.UTF8.GetString(array2);
				}
				return array;
			}
			}
		}
		finally
		{
			sqlite3_finalize(stmt);
		}
	}

	public string Scalar(string sql)
	{
		object[] array = Row(sql, null);
		if (array != null && array[0] != null)
		{
			return Convert.ToString(array[0]);
		}
		return null;
	}

	public void Dispose()
	{
		if (db != IntPtr.Zero)
		{
			sqlite3_close_v2(db);
			db = IntPtr.Zero;
		}
	}
}
internal class WarpApp : Form
{
	private const int HOTKEY = 22354;

	private NotifyIcon tray;

	private ToolStripMenuItem watchItem;

	private ToolStripMenuItem startItem;

	private Card card;

	private string lastText;

	private DateTime lastAt;

	private static bool Watch
	{
		get
		{
			using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Warp"))
			{
				return registryKey == null || Convert.ToInt32(registryKey.GetValue("Watch", 1)) != 0;
			}
		}
		set
		{
			using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Warp"))
			{
				registryKey.SetValue("Watch", value ? 1 : 0, RegistryValueKind.DWord);
			}
		}
	}

	public WarpApp(bool welcome, bool clipNow, string exitEvent, string clipEvent)
	{
		WarpApp warpApp = this;
		base.ShowInTaskbar = false;
		base.FormBorderStyle = FormBorderStyle.None;
		base.Opacity = 0.0;
		base.Size = new Size(1, 1);
		base.StartPosition = FormStartPosition.Manual;
		base.Location = new Point(-2000, -2000);
		Icon icon = null;
		try
		{
			icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		contextMenuStrip.Items.Add("Open Drive link from clipboard  (Ctrl+Alt+G)", null, delegate
		{
			FromClipboard(true);
		}).Font = new Font(contextMenuStrip.Font, FontStyle.Bold);
		contextMenuStrip.Items.Add("Paste a link...", null, delegate
		{
			AskForLink();
		});
		contextMenuStrip.Items.Add(new ToolStripSeparator());
		watchItem = new ToolStripMenuItem("Pop up when I copy a Drive link", null, delegate
		{
			Watch = !Watch;
			watchItem.Checked = Watch;
		});
		watchItem.Checked = Watch;
		startItem = new ToolStripMenuItem("Start with Windows", null, delegate
		{
			Setup.Autostart = !Setup.Autostart;
			startItem.Checked = Setup.Autostart;
		});
		startItem.Checked = Setup.Autostart;
		contextMenuStrip.Items.Add(watchItem);
		contextMenuStrip.Items.Add(startItem);
		contextMenuStrip.Items.Add(new ToolStripSeparator());
		contextMenuStrip.Items.Add("Uninstall Warp...", null, delegate
		{
			Process.Start(new ProcessStartInfo(Program.InstalledExe, "/uninstall")
			{
				UseShellExecute = false,
				WorkingDirectory = Path.GetTempPath()
			});
		});
		contextMenuStrip.Items.Add("Exit", null, delegate
		{
			Quit();
		});
		tray = new NotifyIcon
		{
			Icon = (icon ?? SystemIcons.Application),
			Text = "Warp - copy a Drive link, land in the folder",
			ContextMenuStrip = contextMenuStrip,
			Visible = true
		};
		tray.MouseClick += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				FromClipboard(true);
			}
		};
		EventWaitHandle ex = new EventWaitHandle(false, EventResetMode.AutoReset, exitEvent);
		Thread thread = new Thread((ThreadStart)delegate
		{
			ex.WaitOne();
			try
			{
				warpApp.BeginInvoke(new Action(warpApp.Quit));
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
		EventWaitHandle cl = new EventWaitHandle(false, EventResetMode.AutoReset, clipEvent);
		Thread thread2 = new Thread((ThreadStart)delegate
		{
			while (true)
			{
				cl.WaitOne();
				try
				{
					warpApp.BeginInvoke((Action)delegate
					{
						warpApp.FromClipboard(true);
					});
				}
				catch
				{
					break;
				}
			}
		});
		thread2.IsBackground = true;
		thread2.Start();
		base.Load += delegate
		{
			Native.AddClipboardFormatListener(warpApp.Handle);
			Native.RegisterHotKey(warpApp.Handle, 22354, 16387, 71);
			if (welcome)
			{
				warpApp.ShowCard(new Hit
				{
					Name = "Warp is ready"
				}, "Copy any Google Drive link and click the card that pops up. Or press Ctrl+Alt+G.", false);
			}
			if (clipNow)
			{
				warpApp.FromClipboard(true);
			}
		};
	}

	protected override void SetVisibleCore(bool value)
	{
		if (!base.IsHandleCreated)
		{
			CreateHandle();
			OnLoad(EventArgs.Empty);
		}
		base.SetVisibleCore(false);
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 797 && Watch)
		{
			BeginInvoke((Action)delegate
			{
				FromClipboard(false);
			});
		}
		else if (m.Msg == 786 && m.WParam.ToInt32() == 22354)
		{
			FromClipboard(true);
		}
		base.WndProc(ref m);
	}

	private string ClipText()
	{
		for (int i = 0; i < 4; i++)
		{
			try
			{
				return Clipboard.ContainsText() ? Clipboard.GetText() : null;
			}
			catch
			{
				Thread.Sleep(60);
			}
		}
		return null;
	}

	private void FromClipboard(bool manual)
	{
		string text = ClipText();
		string text2 = DriveIndex.IdFrom(text);
		if (text2 == null)
		{
			if (manual)
			{
				ShowCard(new Hit
				{
					Name = "No Drive link on the clipboard"
				}, "Copy a drive.google.com or docs.google.com link first.", true);
			}
		}
		else if (manual || !(text == lastText) || !((DateTime.Now - lastAt).TotalSeconds < 3.0))
		{
			lastText = text;
			lastAt = DateTime.Now;
			Hit hit = DriveIndex.Resolve(text.Trim());
			if (manual && hit.Error == null)
			{
				Open(hit);
			}
			else if (hit.Error != null)
			{
				ShowCard(hit, hit.Error, true);
			}
			else
			{
				ShowCard(hit, hit.Path, false);
			}
		}
	}

	private void AskForLink()
	{
		Form form = new Form();
		form.Text = "Warp - paste a Drive link";
		form.Size = new Size(560, 140);
		form.StartPosition = FormStartPosition.CenterScreen;
		form.FormBorderStyle = FormBorderStyle.FixedDialog;
		form.MaximizeBox = false;
		form.MinimizeBox = false;
		form.TopMost = true;
		form.Icon = tray.Icon;
		Form form2 = form;
		TextBox textBox = new TextBox();
		textBox.Left = 14;
		textBox.Top = 16;
		textBox.Width = 516;
		textBox.Font = new Font("Segoe UI", 10f);
		TextBox textBox2 = textBox;
		Button button = new Button();
		button.Text = "Open in Explorer";
		button.Left = 370;
		button.Top = 54;
		button.Width = 160;
		button.Height = 30;
		button.DialogResult = DialogResult.OK;
		Button button2 = button;
		form2.Controls.Add(textBox2);
		form2.Controls.Add(button2);
		form2.AcceptButton = button2;
		string text = ClipText();
		if (DriveIndex.IdFrom(text) != null)
		{
			textBox2.Text = text.Trim();
		}
		if (form2.ShowDialog() == DialogResult.OK)
		{
			Hit hit = DriveIndex.Resolve(textBox2.Text.Trim());
			if (hit.Error == null)
			{
				Open(hit);
			}
			else
			{
				ShowCard(hit, hit.Error, true);
			}
		}
	}

	private void Open(Hit hit)
	{
		if (card != null)
		{
			card.Close();
		}
		try
		{
			if (hit.IsFolder)
			{
				Process.Start("explorer.exe", "\"" + hit.Path + "\"");
			}
			else
			{
				Process.Start("explorer.exe", "/select,\"" + hit.Path + "\"");
			}
		}
		catch (Exception ex)
		{
			ShowCard(hit, "Explorer couldn't open it: " + ex.Message, true);
		}
	}

	private void ShowCard(Hit hit, string text, bool problem)
	{
		if (card != null)
		{
			try
			{
				card.Close();
			}
			catch
			{
			}
		}
		card = new Card(hit, text, problem, tray.Icon);
		card.OpenClicked += delegate
		{
			Open(hit);
		};
		card.BrowserClicked += delegate
		{
			try
			{
				Process.Start(hit.Url);
			}
			catch
			{
			}
		};
		card.Show();
	}

	private void Quit()
	{
		try
		{
			Native.RemoveClipboardFormatListener(base.Handle);
			Native.UnregisterHotKey(base.Handle, 22354);
		}
		catch
		{
		}
		tray.Visible = false;
		Application.Exit();
	}
}
internal class Card : Form
{
	private readonly Hit hit;

	private readonly string text;

	private readonly bool problem;

	private readonly Icon icon;

	private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer
	{
		Interval = 15
	};

	private Rectangle btnOpen;

	private Rectangle btnClose;

	private Rectangle btnWeb;

	private int hover = -1;

	private int life;

	private int targetY;

	private static readonly Color Bg = Color.FromArgb(24, 24, 30);

	private static readonly Color Edge = Color.FromArgb(60, 60, 72);

	private static readonly Color Ink = Color.FromArgb(240, 240, 245);

	private static readonly Color Dim = Color.FromArgb(150, 152, 165);

	private static readonly Color Acc = Color.FromArgb(120, 110, 255);

	private static readonly Color Acc2 = Color.FromArgb(60, 200, 255);

	private static readonly Color Bad = Color.FromArgb(255, 150, 120);

	protected override bool ShowWithoutActivation
	{
		get
		{
			return true;
		}
	}

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134217856;
			createParams.ClassStyle |= 131072;
			return createParams;
		}
	}

	public event Action OpenClicked;

	public event Action BrowserClicked;

	public Card(Hit hit, string text, bool problem, Icon icon)
	{
		this.hit = hit;
		this.text = text;
		this.problem = problem;
		this.icon = icon;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ShowInTaskbar = false;
		base.TopMost = true;
		base.StartPosition = FormStartPosition.Manual;
		DoubleBuffered = true;
		BackColor = Bg;
		base.Size = new Size(400, 118);
		base.Opacity = 0.0;
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		targetY = workingArea.Bottom - base.Height - 16;
		base.Location = new Point(workingArea.Right - base.Width - 16, targetY + 24);
		btnClose = new Rectangle(base.Width - 34, 10, 22, 22);
		bool canOpen = !problem && hit.Path != null;
		bool flag = problem && hit.Url != null;
		btnOpen = (canOpen ? new Rectangle(16, base.Height - 42, 156, 30) : Rectangle.Empty);
		btnWeb = (flag ? new Rectangle(16, base.Height - 42, 156, 30) : Rectangle.Empty);
		timer.Tick += delegate
		{
			Step();
		};
		base.MouseMove += delegate(object s, MouseEventArgs e)
		{
			int num3 = Hit(e.Location);
			if (num3 != hover)
			{
				hover = num3;
				Cursor = ((num3 >= 0) ? Cursors.Hand : Cursors.Default);
				Invalidate();
			}
		};
		base.MouseLeave += delegate
		{
			hover = -1;
			Invalidate();
		};
		base.MouseClick += delegate(object s, MouseEventArgs e)
		{
			int num2 = Hit(e.Location);
			if (num2 == 1)
			{
				Close();
			}
			else if (num2 == 0 || (num2 == -1 && canOpen))
			{
				if (this.OpenClicked != null)
				{
					this.OpenClicked();
				}
				Close();
			}
			else if (num2 == 2)
			{
				if (this.BrowserClicked != null)
				{
					this.BrowserClicked();
				}
				Close();
			}
		};
		try
		{
			GraphicsPath graphicsPath = new GraphicsPath();
			int num = 14;
			Rectangle rectangle = new Rectangle(0, 0, base.Width, base.Height);
			graphicsPath.AddArc(rectangle.X, rectangle.Y, num, num, 180f, 90f);
			graphicsPath.AddArc(rectangle.Right - num, rectangle.Y, num, num, 270f, 90f);
			graphicsPath.AddArc(rectangle.Right - num, rectangle.Bottom - num, num, num, 0f, 90f);
			graphicsPath.AddArc(rectangle.X, rectangle.Bottom - num, num, num, 90f, 90f);
			graphicsPath.CloseFigure();
			base.Region = new Region(graphicsPath);
		}
		catch
		{
		}
		timer.Start();
	}

	private int Hit(Point p)
	{
		if (btnOpen.Contains(p))
		{
			return 0;
		}
		if (btnClose.Contains(p))
		{
			return 1;
		}
		if (btnWeb.Contains(p))
		{
			return 2;
		}
		return -1;
	}

	private void Step()
	{
		life += 15;
		if (life < 260)
		{
			double num = (double)life / 260.0;
			double num3 = (base.Opacity = 1.0 - Math.Pow(1.0 - num, 3.0));
			base.Top = (int)((double)targetY + 24.0 * (1.0 - num3));
		}
		else if (base.Bounds.Contains(Cursor.Position))
		{
			life = Math.Min(life, 9000);
		}
		else if (life > 9000)
		{
			base.Opacity = Math.Max(0.0, 1.0 - (double)(life - 9000) / 300.0);
			if (life > 9300)
			{
				Close();
			}
		}
		Invalidate(new Rectangle(0, 0, 4, base.Height));
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		using (Pen pen = new Pen(Edge))
		{
			graphics.DrawRectangle(pen, 0, 0, base.Width - 1, base.Height - 1);
		}
		using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, 4, base.Height), problem ? Bad : Acc, problem ? Bad : Acc2, 90f))
		{
			graphics.FillRectangle(brush, 0, 0, 4, base.Height);
		}
		if (icon != null)
		{
			graphics.DrawIcon(new Icon(icon, 24, 24), 16, 14);
		}
		using (Font font = new Font("Segoe UI Semibold", 10.5f))
		{
			using (Font font2 = new Font("Segoe UI", 9f))
			{
				using (Font font3 = new Font("Segoe UI Semibold", 9f))
				{
					string text = (problem ? (hit.Name ?? "Can't warp there") : ((hit.Path == null) ? hit.Name : ((hit.IsFolder ? "Open folder: " : "Show file: ") + hit.Name + (hit.Approx ? "  (closest folder)" : ""))));
					TextRenderer.DrawText(graphics, text, font, new Rectangle(48, 12, base.Width - 92, 22), Ink, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
					Rectangle bounds = new Rectangle(48, 34, base.Width - 64, (btnOpen.IsEmpty && btnWeb.IsEmpty) ? (base.Height - 44) : 36);
					TextRenderer.DrawText(graphics, this.text ?? "", font2, bounds, Dim, TextFormatFlags.NoPrefix | TextFormatFlags.PathEllipsis | TextFormatFlags.WordBreak);
					Rectangle rectangle = ((!btnOpen.IsEmpty) ? btnOpen : btnWeb);
					if (!rectangle.IsEmpty)
					{
						rectangle.X = 48;
						if (!btnOpen.IsEmpty)
						{
							btnOpen = rectangle;
						}
						else
						{
							btnWeb = rectangle;
						}
						bool flag = hover == 0 || hover == 2;
						using (LinearGradientBrush b = new LinearGradientBrush(rectangle, flag ? Acc2 : Acc, flag ? Acc : Acc2, 0f))
						{
							FillRound(graphics, b, rectangle, 8);
						}
						TextRenderer.DrawText(graphics, (!btnOpen.IsEmpty) ? "Open in Explorer" : "Open in browser", font3, rectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
					}
					TextRenderer.DrawText(graphics, "✕", font2, btnClose, (hover == 1) ? Ink : Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
				}
			}
		}
	}

	private static void FillRound(Graphics g, Brush b, Rectangle r, int rad)
	{
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddArc(r.X, r.Y, rad, rad, 180f, 90f);
			graphicsPath.AddArc(r.Right - rad, r.Y, rad, rad, 270f, 90f);
			graphicsPath.AddArc(r.Right - rad, r.Bottom - rad, rad, rad, 0f, 90f);
			graphicsPath.AddArc(r.X, r.Bottom - rad, rad, rad, 90f, 90f);
			graphicsPath.CloseFigure();
			g.FillPath(b, graphicsPath);
		}
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		timer.Stop();
		base.OnFormClosed(e);
	}
}
internal static class Native
{
	[DllImport("user32.dll")]
	public static extern bool AddClipboardFormatListener(IntPtr h);

	[DllImport("user32.dll")]
	public static extern bool RemoveClipboardFormatListener(IntPtr h);

	[DllImport("user32.dll")]
	public static extern bool RegisterHotKey(IntPtr h, int id, int mods, int vk);

	[DllImport("user32.dll")]
	public static extern bool UnregisterHotKey(IntPtr h, int id);
}
