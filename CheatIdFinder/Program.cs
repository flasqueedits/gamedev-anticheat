using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace CheatIdFinder
{
	/// <summary>
	/// CHEAT ID FINDER — bir dosyanın/klasörün İÇİNDEN BepInEx plugin ID'si (GUID) bulan CLI.
	///
	/// KULLANIM:
	///   CheatIdFinder.exe &lt;dosya-veya-klasor&gt; [seçenekler]
	///
	/// ÖRNEKLER:
	///   CheatIdFinder.exe InfiniteBsoda.dll
	///   CheatIdFinder.exe "C:\Oyun\BepInEx\plugins"
	///   CheatIdFinder.exe paket.zip --all
	///   CheatIdFinder.exe . --json
	///
	/// SEÇENEKLER:
	///   --all     Bilinen hile ID'leriyle eşleşmese de TÜM GUID'leri göster
	///   --json    JSON formatında çıktı
	///   --known   Sadece bilinen hile ID'lerini göster (varsayılan)
	///   --scan    Dosya adı/klasör adı/ASCII/UTF-16 meta verisini de tara (DLL değilse)
	///   -h        Yardım
	///
	/// NASIL BULUR:
	///   1. .DLL ise: Assembly içindeki BepInPlugin attribute'undan GUID okur (Reflection)
	///   2. Her dosyada ASCII + UTF-16LE stringleri tarar; "com.xxx.yyy" desenli GUID'leri çeker
	///   3. Bulunan ID'leri bilinen hile listesiyle karşılaştırır
	/// </summary>
	internal static class Program
	{
		private static readonly string[] KnownCheatIds =
		{
			"com.cheat.baldi",
			"com.cheat.baldi.infinitebsoda",
			"com.cheat.baldi.godmode",
			"com.mod.baldi.infinitebsoda",
			"com.mod.baldi.bsoda",
			"com.baldi.cheat",
			"com.baldicheat",
			"com.gamedev.anticheat",
		};

		// BepInEx GUID formatı: com.<yazar>.<ad> (1-3+ parça, nokta ile ayrılmış)
		private static readonly Regex GuidPattern = new Regex(
			@"\b(com\.[a-z0-9_]+(?:\.[a-z0-9_-]+){1,6})\b",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

		private sealed class Finding
		{
			public string Id;
			public string Source;
			public string Method;
			public bool IsKnown;
			public override string ToString() =>
				(IsKnown ? "[HİLE] " : "       ") + Id + "   <- " + Source + " (" + Method + ")";
		}

		private static int Main(string[] args)
		{
			if (args.Length == 0 || args.Any(a => a == "-h" || a == "--help"))
			{
				PrintHelp();
				return 0;
			}

			bool showAll = args.Contains("--all");
			bool json = args.Contains("--json");
			bool deepScan = args.Contains("--scan");
			string target = args.First(a => !a.StartsWith("--"));

			var findings = new List<Finding>();
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			if (File.Exists(target))
			{
				ScanFile(target, findings, seen, deepScan);
			}
			else if (Directory.Exists(target))
			{
				foreach (string file in Directory.GetFiles(target, "*", SearchOption.AllDirectories))
					ScanFile(file, findings, seen, deepScan);
			}
			else
			{
				Console.Error.WriteLine("HATA: dosya veya klasör bulunamadı: " + target);
				return 1;
			}

			if (!showAll && !json)
				findings = findings.Where(f => f.IsKnown).ToList();

			if (json)
				PrintJson(findings);
			else
				PrintText(findings, showAll);

			return findings.Any(f => f.IsKnown) ? 2 : 0; // 2 = hile bulundu (CI için)
		}

		private static void ScanFile(string path, List<Finding> findings,
			HashSet<string> seen, bool deepScan)
		{
			string ext = Path.GetExtension(path).ToLowerInvariant();

			// 1) DLL -> Reflection ile BepInPlugin attribute GUID'si
			if (ext == ".dll")
			{
				try
				{
					var asm = Assembly.LoadFile(Path.GetFullPath(path));
					foreach (var t in asm.GetTypes())
					{
						foreach (var a in t.GetCustomAttributesData())
						{
							if (!a.AttributeType.FullName.Contains("BepInPlugin")) continue;
							if (a.ConstructorArguments.Count == 0) continue;
							string guid = a.ConstructorArguments[0].Value?.ToString();
							if (string.IsNullOrEmpty(guid)) continue;
							Add(guid, Path.GetFileName(path), "BepInPlugin attribute", findings, seen);
						}
					}
				}
				catch { /* DLL yüklenemezse string taramasına düş */ }
			}

			// 2) Ham string taraması (ASCII + UTF-16LE) — DLL, EXE, JSON, TXT, zip içeriği...
			try
			{
				byte[] bytes = File.ReadAllBytes(path);
				if (bytes.Length == 0) return;

				string ascii = Encoding.Latin1.GetString(bytes);
				string utf16 = Encoding.Unicode.GetString(bytes);
				ScanText(ascii, path, "ASCII", findings, seen);
				ScanText(utf16, path, "UTF-16", findings, seen);
			}
			catch { }
		}

		private static void ScanText(string text, string path, string method,
			List<Finding> findings, HashSet<string> seen)
		{
			foreach (Match m in GuidPattern.Matches(text))
				Add(m.Value, Path.GetFileName(path), method, findings, seen);
		}

		private static void Add(string id, string source, string method,
			List<Finding> findings, HashSet<string> seen)
		{
			id = id.Trim().ToLowerInvariant();
			if (!seen.Add(id + "|" + source)) return;
			findings.Add(new Finding
			{
				Id = id,
				Source = source,
				Method = method,
				IsKnown = KnownCheatIds.Any(k => id.Contains(k.ToLowerInvariant()))
			});
		}

		private static void PrintText(List<Finding> findings, bool showAll)
		{
			Console.WriteLine("=== CHEAT ID FINDER ===");
			if (findings.Count == 0)
			{
				Console.WriteLine(showAll ? "GUID bulunamadı." : "Bilinen hile ID'si bulunamadı. (Tümünü görmek için --all)");
				return;
			}
			int n = 0;
			foreach (var f in findings.OrderByDescending(f => f.IsKnown).ThenBy(f => f.Id))
				Console.WriteLine((++n) + ". " + f);
			int known = findings.Count(f => f.IsKnown);
			Console.WriteLine();
			Console.WriteLine("Toplam " + findings.Count + " ID, " + known + " bilinen hile ID'si.");
		}

		private static void PrintJson(List<Finding> findings)
		{
			var sb = new StringBuilder();
			sb.Append("[\n");
			for (int i = 0; i < findings.Count; i++)
			{
				var f = findings[i];
				sb.Append("  {\"id\":\"").Append(f.Id)
				  .Append("\",\"source\":\"").Append(f.Source.Replace("\\", "\\\\"))
				  .Append("\",\"method\":\"").Append(f.Method)
				  .Append("\",\"known\":").Append(f.IsKnown ? "true" : "false")
				  .Append("}").Append(i < findings.Count - 1 ? "," : "").Append("\n");
			}
			sb.Append("]\n");
			Console.Write(sb.ToString());
		}

		private static void PrintHelp()
		{
			Console.WriteLine(@"CHEAT ID FINDER — dosya içinden BepInEx plugin ID'si (GUID) bulur

KULLANIM:
  CheatIdFinder.exe <dosya-veya-klasor> [seçenekler]

SEÇENEKLER:
  --all     Tüm GUID'leri göster (varsayılan: sadece bilinen hileler)
  --json    JSON çıktı
  --scan    Ham dosya string taraması (DLL değilse de)
  -h        Bu yardım

ÖRNEKLER:
  CheatIdFinder.exe InfiniteBsoda.dll
  CheatIdFinder.exe C:\Oyun\BepInEx\plugins
  CheatIdFinder.exe paket.zip --all --json

ÇIKIŞ KODLARI:
  0 = hile yok, 1 = hata, 2 = bilinen hile ID'si bulundu");
		}
	}
}
