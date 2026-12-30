using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ScTools.Core;

public static class Updater
{
	public const string RepoOwner = "Kermittheforg50";

	public const string RepoName = "prg-sc-tools";

	public const string RepoUrl = "https://github.com/Kermittheforg50/prg-sc-tools";

	public const string LatestReleaseApiUrl = "https://api.github.com/repos/Kermittheforg50/prg-sc-tools/releases/latest";

	public const string DataManifestRawUrl = "https://raw.githubusercontent.com/Kermittheforg50/prg-sc-tools/main/data/data-manifest.json";

	private static readonly HttpClient SharedHttp = CreateClient();

	public static string UserAgent => "SC-Tools/3.1.2";

	public static string DataFileRawUrl(string fileName)
	{
		return "https://raw.githubusercontent.com/Kermittheforg50/prg-sc-tools/main/data/" + Uri.EscapeDataString(fileName);
	}

	private static HttpClient CreateClient()
	{
		HttpClient httpClient = new HttpClient();
		httpClient.Timeout = TimeSpan.FromSeconds(25.0);
		httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
		httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/vnd.github+json");
		return httpClient;
	}

	public static Version ParseSemVer(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return new Version(0, 0, 0);
		}
		string text = raw.Trim();
		if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(1);
		}
		int num = text.IndexOfAny(new char[2] { '-', '+' });
		if (num >= 0)
		{
			text = text.Substring(0, num);
		}
		string[] array = text.Split('.');
		int result;
		int major = ((array.Length != 0 && int.TryParse(array[0], out result)) ? Math.Max(0, result) : 0);
		int result2;
		int minor = ((array.Length > 1 && int.TryParse(array[1], out result2)) ? Math.Max(0, result2) : 0);
		int result3;
		int build = ((array.Length > 2 && int.TryParse(array[2], out result3)) ? Math.Max(0, result3) : 0);
		return new Version(major, minor, build);
	}

	public static int CompareVersions(string a, string b)
	{
		return ParseSemVer(a).CompareTo(ParseSemVer(b));
	}

	public static bool IsNewerVersion(string candidate, string current)
	{
		return CompareVersions(candidate, current) > 0;
	}

	public static AppUpdateInfo ParseReleaseJson(string json, string currentVersion)
	{
		AppUpdateInfo appUpdateInfo = new AppUpdateInfo
		{
			CurrentVersion = (currentVersion ?? "3.1.2")
		};
		if (string.IsNullOrWhiteSpace(json))
		{
			return appUpdateInfo;
		}
		using JsonDocument jsonDocument = J.ParseText(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (!J.IsObj(rootElement))
		{
			return appUpdateInfo;
		}
		string text = J.Str(rootElement, "tag_name").Trim();
		if (text == "")
		{
			text = J.Str(rootElement, "name").Trim();
		}
		appUpdateInfo.LatestVersion = (text.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? text.Substring(1) : text);
		appUpdateInfo.ReleaseNotes = J.Str(rootElement, "body");
		appUpdateInfo.HtmlUrl = J.Str(rootElement, "html_url");
		string text2 = "";
		string assetName = "";
		foreach (JsonElement item in J.Arr(rootElement, "assets"))
		{
			if (!J.IsObj(item))
			{
				continue;
			}
			string text3 = J.Str(item, "name");
			string text4 = J.Str(item, "browser_download_url");
			if (!(text4 == "") && text3.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
			{
				if (text3.IndexOf("SC-Tools", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					appUpdateInfo.ZipDownloadUrl = text4;
					appUpdateInfo.AssetName = text3;
					break;
				}
				if (text2 == "")
				{
					text2 = text4;
					assetName = text3;
				}
			}
		}
		if (appUpdateInfo.ZipDownloadUrl == "" && text2 != "")
		{
			appUpdateInfo.ZipDownloadUrl = text2;
			appUpdateInfo.AssetName = assetName;
		}
		appUpdateInfo.HasUpdate = appUpdateInfo.LatestVersion != "" && appUpdateInfo.ZipDownloadUrl != "" && IsNewerVersion(appUpdateInfo.LatestVersion, appUpdateInfo.CurrentVersion);
		return appUpdateInfo;
	}

	public static bool IsSafeDataFileName(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return false;
		}
		if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (name.Contains('/') || name.Contains('\\') || name.Contains(".."))
		{
			return false;
		}
		return Path.GetFileName(name) == name;
	}

	public static DataManifest ParseDataManifest(string json)
	{
		DataManifest dataManifest = new DataManifest();
		if (string.IsNullOrWhiteSpace(json))
		{
			return dataManifest;
		}
		using JsonDocument jsonDocument = J.ParseText(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (!J.IsObj(rootElement))
		{
			return dataManifest;
		}
		dataManifest.Updated = J.Str(rootElement, "updated");
		dataManifest.GameVersion = ReadGameVersion(rootElement);
		JsonElement jsonElement = J.Get(rootElement, "files");
		if (jsonElement.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty item in jsonElement.EnumerateObject())
			{
				if (IsSafeDataFileName(item.Name))
				{
					string text = (J.IsObj(item.Value) ? J.Str(item.Value, "sha256") : J.Text(item.Value));
					string updated = (J.IsObj(item.Value) ? J.Str(item.Value, "updated") : "");
					string gv = (J.IsObj(item.Value) ? ReadGameVersion(item.Value) : "");
					if (!string.IsNullOrWhiteSpace(text))
					{
						dataManifest.Files.Add(new DataManifestEntry
						{
							File = item.Name,
							Sha256 = text.Trim().ToLowerInvariant(),
							Updated = ((updated != "") ? updated : dataManifest.Updated),
							GameVersion = ((gv != "") ? gv : dataManifest.GameVersion)
						});
					}
				}
			}
		}
		else if (jsonElement.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item2 in jsonElement.EnumerateArray())
			{
				if (J.IsObj(item2))
				{
					string text2 = J.Str(item2, "file");
					if (text2 == "")
					{
						text2 = J.Str(item2, "name");
					}
					string text3 = J.Str(item2, "sha256").Trim().ToLowerInvariant();
					string text4 = J.Str(item2, "updated");
					string gv2 = ReadGameVersion(item2);
					if (IsSafeDataFileName(text2) && text3 != "")
					{
						dataManifest.Files.Add(new DataManifestEntry
						{
							File = text2,
							Sha256 = text3,
							Updated = ((text4 != "") ? text4 : dataManifest.Updated),
							GameVersion = ((gv2 != "") ? gv2 : dataManifest.GameVersion)
						});
					}
				}
			}
		}
		return dataManifest;
	}

	private static string ReadGameVersion(JsonElement el)
	{
		string v = J.Str(el, "gameVersion");
		if (v == "") v = J.Str(el, "game_version");
		return v.Trim();
	}

	public static int CompareGameVersions(string a, string b)
	{
		Version va = ParseSemVer(a);
		Version vb = ParseSemVer(b);
		int cmp = va.CompareTo(vb);
		if (cmp != 0)
		{
			return cmp;
		}
		long ba = ParseBuildNumber(a);
		long bb = ParseBuildNumber(b);
		if (ba > 0 && bb > 0)
		{
			return ba.CompareTo(bb);
		}
		return 0;
	}

	private static long ParseBuildNumber(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw)) return 0;
		int dot = raw.LastIndexOf('.');
		if (dot >= 0 && dot + 1 < raw.Length && long.TryParse(raw.Substring(dot + 1).Trim(), out long n))
		{
			return n;
		}
		return 0;
	}

	private static bool TryParseManifestDate(string raw, out DateTime dt)
	{
		dt = DateTime.MinValue;
		if (string.IsNullOrWhiteSpace(raw)) return false;
		string s = raw.Trim();
		if (s.Length >= 10 && DateTime.TryParseExact(s.Substring(0, 10), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out dt))
		{
			return true;
		}
		return DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out dt);
	}

	/// <summary>
	/// Returns true only when remote metadata is strictly newer than local metadata by game version or date.
	/// Never downgrades newer local data (for example 5.0 local vs 4.10.3 remote).
	/// </summary>
	public static bool IsRemoteEntryNewer(string remoteGameVersion, string remoteUpdated, string localGameVersion, string localUpdated)
	{
		bool hasRemoteGv = !string.IsNullOrWhiteSpace(remoteGameVersion) && ParseSemVer(remoteGameVersion) > new Version(0, 0, 0);
		bool hasLocalGv = !string.IsNullOrWhiteSpace(localGameVersion) && ParseSemVer(localGameVersion) > new Version(0, 0, 0);
		if (hasRemoteGv && hasLocalGv)
		{
			int gvCmp = CompareGameVersions(remoteGameVersion, localGameVersion);
			if (gvCmp < 0) return false;
			if (gvCmp > 0) return true;
		}

		bool hasRemoteDate = TryParseManifestDate(remoteUpdated, out DateTime rDate);
		bool hasLocalDate = TryParseManifestDate(localUpdated, out DateTime lDate);
		if (hasRemoteDate && hasLocalDate)
		{
			return rDate > lDate;
		}

		// If local has a game version or date and remote cannot prove it is newer, refuse to overwrite.
		if (hasLocalGv || hasLocalDate)
		{
			return false;
		}
		// Local has no version or date metadata at all: accept if remote has any version/date metadata.
		return hasRemoteGv || hasRemoteDate;
	}

	private static void ReadLocalFileMeta(string dataDir, DataManifest localManifest, string fileName, out string gameVersion, out string updated)
	{
		gameVersion = "";
		updated = "";
		if (localManifest != null)
		{
			DataManifestEntry entry = localManifest.Files.FirstOrDefault((DataManifestEntry f) => string.Equals(f.File, fileName, StringComparison.OrdinalIgnoreCase));
			if (entry != null)
			{
				gameVersion = entry.GameVersion ?? "";
				updated = entry.Updated ?? "";
			}
			if (gameVersion == "") gameVersion = localManifest.GameVersion ?? "";
			if (updated == "") updated = localManifest.Updated ?? "";
		}
		string path = Path.Combine(dataDir, fileName);
		if (File.Exists(path) && (gameVersion == "" || updated == ""))
		{
			try
			{
				using JsonDocument doc = J.ParseFile(path);
				if (doc != null && J.IsObj(doc.RootElement))
				{
					string fgv = ReadGameVersion(doc.RootElement);
					if (fgv != "" && (gameVersion == "" || CompareGameVersions(fgv, gameVersion) > 0))
						gameVersion = fgv;
					string fu = J.Str(doc.RootElement, "updated");
					if (fu == "") fu = J.Str(doc.RootElement, "fetched_at");
					if (fu == "") fu = J.Str(doc.RootElement, "fetchedAt");
					if (fu != "" && updated == "")
						updated = fu;
				}
			}
			catch
			{
			}
		}
	}

	private static DataManifest LoadLocalDataManifest(string dataDir)
	{
		string path = Path.Combine(dataDir, "data-manifest.json");
		if (!File.Exists(path)) return null;
		try
		{
			return ParseDataManifest(File.ReadAllText(path, Encoding.UTF8));
		}
		catch
		{
			return null;
		}
	}

	public static string ComputeSha256Hex(byte[] bytes)
	{
		using SHA256 sHA = SHA256.Create();
		byte[] array = sHA.ComputeHash(bytes ?? Array.Empty<byte>());
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	public static string ComputeSha256Hex(string filePath)
	{
		if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
		{
			return "";
		}
		using FileStream inputStream = File.OpenRead(filePath);
		using SHA256 sHA = SHA256.Create();
		byte[] array = sHA.ComputeHash(inputStream);
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	public static List<DataManifestEntry> DiffDataManifest(string dataDir, DataManifest manifest)
	{
		List<DataManifestEntry> list = new List<DataManifestEntry>();
		if (manifest == null || manifest.Files == null)
		{
			return list;
		}
		DataManifest localManifest = LoadLocalDataManifest(dataDir);
		foreach (DataManifestEntry file in manifest.Files)
		{
			if (!IsSafeDataFileName(file.File) || string.IsNullOrWhiteSpace(file.Sha256))
			{
				continue;
			}
			string localPath = Path.Combine(dataDir, file.File);
			if (!File.Exists(localPath))
			{
				list.Add(file);
				continue;
			}
			if (string.Equals(ComputeSha256Hex(localPath), file.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			ReadLocalFileMeta(dataDir, localManifest, file.File, out string localGv, out string localUpdated);
			string remoteGv = !string.IsNullOrWhiteSpace(file.GameVersion) ? file.GameVersion : (manifest.GameVersion ?? "");
			string remoteUpdated = !string.IsNullOrWhiteSpace(file.Updated) ? file.Updated : (manifest.Updated ?? "");
			if (IsRemoteEntryNewer(remoteGv, remoteUpdated, localGv, localUpdated))
			{
				list.Add(file);
			}
		}
		return list;
	}

	public static bool ValidateDataJson(string fileName, string jsonText)
	{
		if (!IsSafeDataFileName(fileName) || string.IsNullOrWhiteSpace(jsonText))
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(jsonText);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return false;
			}
			if (!rootElement.EnumerateObject().Any())
			{
				return false;
			}
			if (string.Equals(fileName, "uex-ship-prices.json", StringComparison.OrdinalIgnoreCase))
			{
				return J.Arr(rootElement, "ships").Any();
			}
			if (string.Equals(fileName, "uex-trade-prices.json", StringComparison.OrdinalIgnoreCase))
			{
				return J.Arr(rootElement, "commodities").Any();
			}
			if (string.Equals(fileName, "rep-contracts.json", StringComparison.OrdinalIgnoreCase))
			{
				return J.Arr(rootElement, "factions").Any();
			}
			if (string.Equals(fileName, "ships-snapshot.json", StringComparison.OrdinalIgnoreCase))
			{
				return J.Arr(rootElement, "ships").Any();
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static string BuildUpdateScript(int pid, string stagingDir, string installDir, string exePath)
	{
		string text = "\r\n";
		return "@echo off" + text + "setlocal" + text + "set \"TARGET_PID=" + pid + "\"" + text + "set \"STAGING=" + stagingDir + "\"" + text + "set \"INSTALL=" + installDir + "\"" + text + "set \"EXE=" + exePath + "\"" + text + "set /a TRIES=0" + text + ":waitloop" + text + "tasklist /FI \"PID eq %TARGET_PID%\" 2>NUL | find /I \"%TARGET_PID%\" >NUL" + text + "if not errorlevel 1 (" + text + "  set /a TRIES+=1" + text + "  if %TRIES% LSS 60 (" + text + "    ping -n 2 127.0.0.1 >NUL" + text + "    goto waitloop" + text + "  )" + text + ")" + text + "robocopy \"%STAGING%\" \"%INSTALL%\" /E /XD \"my-settings\" \"_update\" /R:3 /W:1 /NFL /NDL /NJH /NJS /NC /NS >NUL" + text + "start \"\" \"%EXE%\"" + text + "rmdir /S /Q \"%INSTALL%\\_update\" >NUL 2>&1" + text;
	}

	public static async Task<AppUpdateCheckResult> CheckAppUpdateAsync(string currentVersion = null, CancellationToken ct = default(CancellationToken))
	{
		string cur = (string.IsNullOrWhiteSpace(currentVersion) ? "3.1.2" : currentVersion);
		try
		{
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/Kermittheforg50/prg-sc-tools/releases/latest");
			using HttpResponseMessage resp = await SharedHttp.SendAsync(req, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (resp.StatusCode == HttpStatusCode.NotFound)
			{
				return new AppUpdateCheckResult
				{
					Status = UpdateCheckStatus.NotFound,
					Message = "No releases published yet on GitHub."
				};
			}
			if (!resp.IsSuccessStatusCode)
			{
				return new AppUpdateCheckResult
				{
					Status = UpdateCheckStatus.OfflineOrError,
					Message = "GitHub returned HTTP " + (int)resp.StatusCode + "."
				};
			}
			AppUpdateInfo appUpdateInfo = ParseReleaseJson(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(continueOnCapturedContext: false), cur);
			if (appUpdateInfo.HasUpdate)
			{
				return new AppUpdateCheckResult
				{
					Status = UpdateCheckStatus.UpdateAvailable,
					Info = appUpdateInfo,
					Message = "Update available: SC Tools " + appUpdateInfo.LatestVersion
				};
			}
			return new AppUpdateCheckResult
			{
				Status = UpdateCheckStatus.UpToDate,
				Info = appUpdateInfo,
				Message = "SC Tools " + cur + " is up to date."
			};
		}
		catch (Exception ex)
		{
			return new AppUpdateCheckResult
			{
				Status = UpdateCheckStatus.OfflineOrError,
				Message = "Could not reach GitHub (" + ex.Message + ")."
			};
		}
	}

	public static async Task<DataUpdateResult> CheckAndApplyDataUpdatesAsync(string root, CancellationToken ct = default(CancellationToken))
	{
		DataUpdateResult res = new DataUpdateResult();
		try
		{
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://raw.githubusercontent.com/Kermittheforg50/prg-sc-tools/main/data/data-manifest.json");
			using HttpResponseMessage resp = await SharedHttp.SendAsync(req, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (resp.StatusCode == HttpStatusCode.NotFound)
			{
				res.Status = UpdateCheckStatus.NotFound;
				res.Message = "No remote data manifest published yet.";
				return res;
			}
			if (!resp.IsSuccessStatusCode)
			{
				res.Status = UpdateCheckStatus.OfflineOrError;
				res.Message = "Data manifest check returned HTTP " + (int)resp.StatusCode + ".";
				return res;
			}
			DataManifest manifest = ParseDataManifest(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
			string dataDir = SettingsStore.DataDir(root);
			Directory.CreateDirectory(dataDir);
			List<DataManifestEntry> list = DiffDataManifest(dataDir, manifest);
			if (list.Count == 0)
			{
				res.Status = UpdateCheckStatus.UpToDate;
				res.Message = "UEX & Wiki data is up to date.";
				return res;
			}
			foreach (DataManifestEntry entry in list)
			{
				ct.ThrowIfCancellationRequested();
				using HttpResponseMessage fResp = await SharedHttp.GetAsync(DataFileRawUrl(entry.File), ct).ConfigureAwait(continueOnCapturedContext: false);
				if (!fResp.IsSuccessStatusCode)
				{
					continue;
				}
				byte[] bytes = await fResp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				if (!string.Equals(ComputeSha256Hex(bytes), entry.Sha256, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				string @string = Encoding.UTF8.GetString(bytes);
				if (ValidateDataJson(entry.File, @string))
				{
					string text = Path.Combine(dataDir, entry.File);
					string text2 = text + ".tmp";
					File.WriteAllBytes(text2, bytes);
					if (File.Exists(text))
					{
						File.Replace(text2, text, null);
					}
					else
					{
						File.Move(text2, text);
					}
					res.UpdatedFiles.Add(entry.File);
				}
			}
			if (res.UpdatedFiles.Count > 0)
			{
				res.Status = UpdateCheckStatus.UpdateAvailable;
				res.Message = "Data updated (" + res.UpdatedFiles.Count + " file" + ((res.UpdatedFiles.Count == 1) ? "" : "s") + ": " + string.Join(", ", res.UpdatedFiles) + ").";
			}
			else
			{
				res.Status = UpdateCheckStatus.UpToDate;
				res.Message = "UEX & Wiki data is up to date.";
			}
			return res;
		}
		catch (Exception ex)
		{
			res.Status = UpdateCheckStatus.OfflineOrError;
			res.Message = "Could not check data updates (" + ex.Message + ").";
			return res;
		}
	}

	public static async Task<string> DownloadAndLaunchAppUpdateAsync(string root, AppUpdateInfo info, IProgress<string> progress = null, CancellationToken ct = default(CancellationToken))
	{
		if (info == null || string.IsNullOrWhiteSpace(info.ZipDownloadUrl))
		{
			throw new InvalidOperationException("No release zip URL available.");
		}
		string path = Path.Combine(root, "_update");
		try
		{
			if (Directory.Exists(path))
			{
				Directory.Delete(path, recursive: true);
			}
		}
		catch
		{
		}
		string zipPath = Path.Combine(path, "update.zip");
		string stagingDir = Path.Combine(path, "staging");
		Directory.CreateDirectory(stagingDir);
		progress?.Report("Downloading SC Tools " + info.LatestVersion + "...");
		using (HttpResponseMessage resp = await SharedHttp.GetAsync(info.ZipDownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(continueOnCapturedContext: false))
		{
			resp.EnsureSuccessStatusCode();
			using Stream src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			using FileStream dst = File.Create(zipPath);
			await src.CopyToAsync(dst, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		progress?.Report("Extracting update...");
		ZipFile.ExtractToDirectory(zipPath, stagingDir, overwriteFiles: true);
		try
		{
			File.Delete(zipPath);
		}
		catch
		{
		}
		string text = stagingDir;
		string[] files = Directory.GetFiles(stagingDir);
		string[] directories = Directory.GetDirectories(stagingDir);
		if (files.Length == 0 && directories.Length == 1)
		{
			text = directories[0];
		}
		string path2 = Path.Combine(text, "my-settings");
		if (Directory.Exists(path2))
		{
			Directory.Delete(path2, recursive: true);
		}
		string text2 = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		string text3 = Environment.ProcessPath;
		if (string.IsNullOrWhiteSpace(text3) || !File.Exists(text3))
		{
			text3 = Path.Combine(text2, "SC-Tools.exe");
		}
		string text4 = Path.Combine(path, "sc-tools-apply.cmd");
		int id = Process.GetCurrentProcess().Id;
		File.WriteAllText(text4, BuildUpdateScript(id, text, text2, text3), Encoding.ASCII);
		progress?.Report("Restarting SC Tools...");
		Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + text4 + "\"")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WindowStyle = ProcessWindowStyle.Hidden
		});
		return text4;
	}
}
