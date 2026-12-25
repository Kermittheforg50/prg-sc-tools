using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ScTools.Core;

public sealed class TelemetryClient : IDisposable
{
	private const string StreamPath = "/sc.game.telemetry.v1.GameTelemetryService/TelemetryStream";

	private static readonly byte[] EmptyGrpcRequest;

	private readonly object gate = new object();

	private CancellationTokenSource cts;

	private Task worker;

	private HttpClient http;

	private TelemetryConnectionState state;

	private string statusMessage = "Off";

	private TelemetryFrame latestFrame;

	private DateTime lastFrameUtc = DateTime.MinValue;

	public TelemetryConnectionState State
	{
		get
		{
			lock (gate)
			{
				return state;
			}
		}
	}

	public string StatusMessage
	{
		get
		{
			lock (gate)
			{
				return statusMessage;
			}
		}
	}

	public TelemetryFrame LatestFrame
	{
		get
		{
			lock (gate)
			{
				if (latestFrame == null)
				{
					return null;
				}
				if ((DateTime.UtcNow - lastFrameUtc).TotalSeconds > 4.0)
				{
					return null;
				}
				return latestFrame;
			}
		}
	}

	public event Action<TelemetryFrame> FrameReceived;

	public event Action<TelemetryConnectionState, string> StateChanged;

	static TelemetryClient()
	{
		EmptyGrpcRequest = new byte[5];
		AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", isEnabled: true);
	}

	public void Start(string host, int port, string passphrase)
	{
		Stop();
		string cleanHost = (string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim());
		int cleanPort = Math.Clamp(port, 1024, 65535);
		string cleanPass = (passphrase ?? "").Trim();
		CancellationTokenSource localCts = new CancellationTokenSource();
		SocketsHttpHandler handler = new SocketsHttpHandler
		{
			EnableMultipleHttp2Connections = true,
			KeepAlivePingDelay = TimeSpan.FromSeconds(15.0),
			KeepAlivePingTimeout = TimeSpan.FromSeconds(5.0),
			ConnectTimeout = TimeSpan.FromSeconds(3.0)
		};
		HttpClient localHttp = new HttpClient(handler)
		{
			Timeout = Timeout.InfiniteTimeSpan
		};
		lock (gate)
		{
			cts = localCts;
			http = localHttp;
			latestFrame = null;
			lastFrameUtc = DateTime.MinValue;
		}
		SetState(TelemetryConnectionState.Connecting, "Waiting for SC 5.0 on " + cleanHost + ":" + cleanPort);
		worker = Task.Run(() => RunLoopAsync(localHttp, cleanHost, cleanPort, cleanPass, localCts.Token));
	}

	public void Stop()
	{
		CancellationTokenSource cancellationTokenSource;
		HttpClient httpClient;
		lock (gate)
		{
			cancellationTokenSource = cts;
			cts = null;
			httpClient = http;
			http = null;
			latestFrame = null;
			lastFrameUtc = DateTime.MinValue;
		}
		try
		{
			cancellationTokenSource?.Cancel();
		}
		catch
		{
		}
		try
		{
			httpClient?.Dispose();
		}
		catch
		{
		}
		try
		{
			cancellationTokenSource?.Dispose();
		}
		catch
		{
		}
		SetState(TelemetryConnectionState.Stopped, "Off");
	}

	public void Dispose()
	{
		Stop();
	}

	private void SetState(TelemetryConnectionState next, string msg)
	{
		bool flag;
		lock (gate)
		{
			flag = state != next || !string.Equals(statusMessage, msg, StringComparison.Ordinal);
			state = next;
			statusMessage = msg ?? "";
		}
		if (flag)
		{
			try
			{
				this.StateChanged?.Invoke(next, msg ?? "");
			}
			catch
			{
			}
		}
	}

	private async Task RunLoopAsync(HttpClient client, string host, int port, string passphrase, CancellationToken ct)
	{
		string url = "http://" + host + ":" + port.ToString(CultureInfo.InvariantCulture) + "/sc.game.telemetry.v1.GameTelemetryService/TelemetryStream";
		int backoffMs = 1500;
		while (!ct.IsCancellationRequested)
		{
			try
			{
				using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, url)
				{
					Version = HttpVersion.Version20,
					VersionPolicy = HttpVersionPolicy.RequestVersionExact,
					Content = new ByteArrayContent(EmptyGrpcRequest)
				})
				{
					req.Content.Headers.TryAddWithoutValidation("Content-Type", "application/grpc");
					req.Headers.TryAddWithoutValidation("TE", "trailers");
					if (!string.IsNullOrEmpty(passphrase))
					{
						req.Headers.TryAddWithoutValidation("authorization", "Bearer " + passphrase);
					}
					using HttpResponseMessage resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (TryGetGrpcStatus(resp, out var status, out var message) && status != 0)
					{
						HandleGrpcError(status, message, host, port);
						await Task.Delay((status == 16) ? 5000 : 2500, ct).ConfigureAwait(continueOnCapturedContext: false);
						continue;
					}
					using Stream stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					byte[] headerBuf = new byte[5];
					bool gotAnyFrame = false;
					while (!ct.IsCancellationRequested && await ReadExactAsync(stream, headerBuf, 5, ct).ConfigureAwait(continueOnCapturedContext: false))
					{
						byte compressed = headerBuf[0];
						uint num = BinaryPrimitives.ReadUInt32BigEndian(headerBuf.AsSpan(1, 4));
						if (num > 4194304)
						{
							break;
						}
						byte[] msgBuf = ((num != 0) ? new byte[num] : Array.Empty<byte>());
						bool flag = num != 0;
						if (flag)
						{
							flag = !(await ReadExactAsync(stream, msgBuf, (int)num, ct).ConfigureAwait(continueOnCapturedContext: false));
						}
						if (flag)
						{
							break;
						}
						if (compressed != 0)
						{
							continue;
						}
						TelemetryFrame telemetryFrame = TelemetryProtoDecoder.DecodeResponse(msgBuf);
						if (telemetryFrame != null)
						{
							backoffMs = 1500;
							lock (gate)
							{
								latestFrame = telemetryFrame;
								lastFrameUtc = DateTime.UtcNow;
							}
							if (!gotAnyFrame)
							{
								gotAnyFrame = true;
								SetState(TelemetryConnectionState.Connected, "Live (" + host + ":" + port + ")");
							}
							try
							{
								this.FrameReceived?.Invoke(telemetryFrame);
							}
							catch
							{
							}
						}
					}
					if (TryGetGrpcStatus(resp, out var status2, out var message2) && status2 != 0)
					{
						HandleGrpcError(status2, message2, host, port);
						await Task.Delay((status2 == 16) ? 5000 : 2500, ct).ConfigureAwait(continueOnCapturedContext: false);
						continue;
					}
					if (!ct.IsCancellationRequested)
					{
						SetState(TelemetryConnectionState.Connecting, "Stream closed — waiting for SC 5.0 on " + host + ":" + port);
					}
				}
				goto IL_072e;
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (HttpRequestException)
			{
				if (!ct.IsCancellationRequested)
				{
					SetState(TelemetryConnectionState.Connecting, "Waiting for SC 5.0 on " + host + ":" + port);
				}
				goto IL_072e;
			}
			catch (Exception ex3)
			{
				if (!ct.IsCancellationRequested)
				{
					SetState(TelemetryConnectionState.Error, "Telemetry error: " + ex3.Message);
				}
				goto IL_072e;
			}
			IL_072e:
			try
			{
				await Task.Delay(backoffMs, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
				break;
			}
			backoffMs = Math.Min(5000, backoffMs + 1000);
		}
	}

	private void HandleGrpcError(int code, string msg, string host, int port)
	{
		switch (code)
		{
		case 16:
			SetState(TelemetryConnectionState.AuthError, "Passphrase rejected (UNAUTHENTICATED) — copy it from SC Options > Comms");
			return;
		case 14:
			SetState(TelemetryConnectionState.AuthError, "Game telemetry has no passphrase set yet (UNAVAILABLE)");
			return;
		case 8:
			SetState(TelemetryConnectionState.AuthError, "Rate-limited after wrong passphrase — retrying...");
			return;
		}
		SetState(TelemetryConnectionState.Error, "gRPC status " + code + (string.IsNullOrEmpty(msg) ? "" : (": " + msg)) + " (" + host + ":" + port + ")");
	}

	private static bool TryGetGrpcStatus(HttpResponseMessage resp, out int status, out string message)
	{
		status = 0;
		message = "";
		if (resp.Headers.TryGetValues("grpc-status", out IEnumerable<string> values))
		{
			using (IEnumerator<string> enumerator = values.GetEnumerator())
			{
				while (enumerator.MoveNext() && !int.TryParse(enumerator.Current, out status))
				{
				}
			}
			if (resp.Headers.TryGetValues("grpc-message", out IEnumerable<string> values2))
			{
				using IEnumerator<string> enumerator = values2.GetEnumerator();
				if (enumerator.MoveNext())
				{
					string current = enumerator.Current;
					message = Uri.UnescapeDataString(current);
				}
			}
			return true;
		}
		try
		{
			if (resp.TrailingHeaders.TryGetValues("grpc-status", out IEnumerable<string> values3))
			{
				using (IEnumerator<string> enumerator = values3.GetEnumerator())
				{
					while (enumerator.MoveNext() && !int.TryParse(enumerator.Current, out status))
					{
					}
				}
				if (resp.TrailingHeaders.TryGetValues("grpc-message", out IEnumerable<string> values4))
				{
					using IEnumerator<string> enumerator = values4.GetEnumerator();
					if (enumerator.MoveNext())
					{
						string current2 = enumerator.Current;
						message = Uri.UnescapeDataString(current2);
					}
				}
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static async Task<bool> ReadExactAsync(Stream s, byte[] buffer, int count, CancellationToken ct)
	{
		int num;
		for (int offset = 0; offset < count; offset += num)
		{
			num = await s.ReadAsync(buffer.AsMemory(offset, count - offset), ct).ConfigureAwait(continueOnCapturedContext: false);
			if (num <= 0)
			{
				return false;
			}
		}
		return true;
	}
}
