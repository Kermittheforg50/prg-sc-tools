using System;
using System.ComponentModel;
using System.IO;
using System.Media;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class TelemetryHost : IDisposable
{
	private readonly string root;

	private readonly UiTheme ui;

	private readonly Action<string, string, string> log;

	private readonly TelemetryClient client = new TelemetryClient();

	private readonly TelemetryDemoGenerator demo = new TelemetryDemoGenerator();

	private readonly SessionProfitTracker profit = new SessionProfitTracker();

	private readonly TelemetryBarForm bar;

	private readonly Timer uiTimer;

	private TelemetrySettings settings;

	private bool barVisible;

	private bool hotkeyWasDown;

	private bool blink;

	private int blinkCounter;

	private float? prevOxygenPct;

	private TelemetryMode lastMode;

	private TelemetryFeatureSettings features;

	private readonly QuantumArrivalDetector qtDetector = new QuantumArrivalDetector();

	private readonly ShieldHitDetector shieldDetector = new ShieldHitDetector();

	private readonly ArmisticeTracker armistice = new ArmisticeTracker();

	private readonly DoorBreachDetector doorDetector = new DoorBreachDetector();

	private readonly ShieldFaceAlertDetector shieldFaceDetector = new ShieldFaceAlertDetector();

	private readonly VitalAlertCooldownDetector vitalCooldown = new VitalAlertCooldownDetector();

	private DateTime shieldFlashUntil = DateTime.MinValue;

	private DateTime armisticeCueUntil = DateTime.MinValue;

	private string armisticeCue = "";

	private TelemetryLiveState live = TelemetryLiveState.Offline();

	private bool antiAfkPaused;

	public Func<string> SoundChoice;

	public Func<bool> ProfanityFilter;

	private readonly CenterAlertForm centerAlert;

	private readonly CenterAlertController centerCtl = new CenterAlertController();

	private DateTime previewUntil = DateTime.MinValue;

	private CenterAlertKind previewKind;

	public string AntiAfkStatus { get; private set; } = "";


	public TelemetryLiveState Live => live;

	public TelemetryFeatureSettings Features => features;

	public CenterAlertState CenterAlert { get; private set; } = new CenterAlertState();


	public TelemetrySettings Settings => settings;

	public bool IsEnabled => settings.Enabled;

	public bool IsBarVisible => barVisible;

	public bool IsDemoMode => settings.DemoMode;

	public TelemetryMode CurrentMode => lastMode;

	public TelemetryConnectionState ConnectionState
	{
		get
		{
			if (!settings.DemoMode)
			{
				return client.State;
			}
			return TelemetryConnectionState.Demo;
		}
	}

	public string StatusSummary { get; private set; } = "Off";


	public SessionProfitSnapshot ProfitSnapshot => profit.Snapshot();

	public event Action LiveUpdated;

	public event Action StatusChanged;

	public TelemetryHost(string root, UiTheme ui, Action<string, string, string> log)
	{
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Expected O, but got Unknown
		TelemetryHost telemetryHost = this;
		this.root = root;
		this.ui = ui;
		this.log = log;
		settings = TelemetrySettings.Read(root);
		features = TelemetryFeatureSettings.Read(root);
		bar = new TelemetryBarForm(ui);
		centerAlert = new CenterAlertForm(ui);
		AntiAfkTelemetryGate.Apply(SettingsStore.SettingsDir(root), telemetryConnected: false, null);
		client.FrameReceived += OnLiveFrame;
		client.StateChanged += delegate(TelemetryConnectionState st, string msg)
		{
			if (st == TelemetryConnectionState.AuthError)
			{
				log?.Invoke("Telemetry", "warn", msg);
			}
		};
		uiTimer = new Timer
		{
			Interval = 200
		};
		uiTimer.Tick += delegate
		{
			telemetryHost.OnTick();
		};
		uiTimer.Start();
		if (settings.Enabled)
		{
			StartInternal(save: false);
		}
	}

	private void OnLiveFrame(TelemetryFrame f)
	{
		if (f?.Actor != null && f.Actor.HasUecBalance && f.GameState == ScGameState.InGame)
		{
			profit.Update(f.Actor.UecBalance);
		}
	}

	public void PreviewCenterAlert(CenterAlertKind kind)
	{
		previewKind = kind;
		previewUntil = DateTime.UtcNow.AddSeconds(5.0);
		bool profanityFilterOn = ProfanityFilter == null || ProfanityFilter();
		centerAlert.Apply(new CenterAlertState
		{
			Kind = kind,
			OxygenPct = 62
		}, settings.Monitor, blink, profanityFilterOn);
	}

	public void SetEnabled(bool enabled)
	{
		settings.Enabled = enabled;
		TelemetrySettings.Save(root, settings);
		if (enabled)
		{
			StartInternal(save: false);
		}
		else
		{
			StopInternal();
		}
		this.StatusChanged?.Invoke();
	}

	public void ToggleVisible()
	{
		if (!settings.Enabled)
		{
			SetEnabled(enabled: true);
			return;
		}
		barVisible = !barVisible;
		bar.ApplyWindowStyle(settings, barVisible);
		this.StatusChanged?.Invoke();
	}

	public void ToggleDockEdge()
	{
		settings.DockEdge = (string.Equals(settings.DockEdge, "bottom", StringComparison.OrdinalIgnoreCase) ? "top" : "bottom");
		TelemetrySettings.Save(root, settings);
		if (barVisible)
		{
			bar.ApplyWindowStyle(settings, visible: true);
		}
		this.StatusChanged?.Invoke();
	}

	public void SetDemoMode(bool on)
	{
		settings.DemoMode = on;
		TelemetrySettings.Save(root, settings);
		if (on)
		{
			demo.Reset();
			profit.Reset(1245000L);
			client.Stop();
			if (!settings.Enabled)
			{
				settings.Enabled = true;
				TelemetrySettings.Save(root, settings);
			}
			barVisible = true;
			bar.ApplyWindowStyle(settings, visible: true);
			log?.Invoke("Telemetry", "info", "Demo Mode enabled — cycling Cockpit, On-Foot, alert pills, and aUEC profit ticks.");
		}
		else
		{
			profit.Reset();
			if (settings.Enabled)
			{
				client.Start(settings.Host, settings.Port, settings.Passphrase);
			}
			log?.Invoke("Telemetry", "info", "Demo Mode disabled — switched back to live SC 5.0 gRPC telemetry.");
		}
		this.StatusChanged?.Invoke();
	}

	public void ResetSessionProfit()
	{
		long? newBaseline = null;
		TelemetryFrame telemetryFrame = (settings.DemoMode ? null : client.LatestFrame);
		if (telemetryFrame?.Actor != null && telemetryFrame.Actor.HasUecBalance && telemetryFrame.Actor.UecBalance > 0)
		{
			newBaseline = telemetryFrame.Actor.UecBalance;
		}
		profit.Reset(newBaseline);
		log?.Invoke("Telemetry", "info", "Session profit tracker reset.");
		this.StatusChanged?.Invoke();
	}

	public void ReloadFeatures()
	{
		features = TelemetryFeatureSettings.Read(root);
	}

	public void SaveFeatures(TelemetryFeatureSettings f)
	{
		if (f != null)
		{
			features = f;
			TelemetryFeatureSettings.Save(root, features);
			this.StatusChanged?.Invoke();
		}
	}

	private void PlayCue(string file)
	{
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			string text = ((SoundChoice != null) ? (SoundChoice() ?? "") : "sounds\\chime.wav");
			if (text == "")
			{
				return;
			}
			if (text == "system")
			{
				SystemSounds.Asterisk.Play();
				return;
			}
			string text2 = Path.Combine(root, "tools", "refinery-timer", "sounds", file);
			if (File.Exists(text2))
			{
				new SoundPlayer(text2).Play();
			}
			else
			{
				SystemSounds.Asterisk.Play();
			}
		}
		catch
		{
		}
	}

	private void PlaySoundChoice(string soundChoice)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			string text = TelemetryAlertSounds.ResolvePath(root, soundChoice);
			if (!string.IsNullOrEmpty(text))
			{
				if (string.Equals(text, "system", StringComparison.OrdinalIgnoreCase))
				{
					SystemSounds.Asterisk.Play();
				}
				else if (File.Exists(text))
				{
					new SoundPlayer(text).Play();
				}
				else
				{
					SystemSounds.Asterisk.Play();
				}
			}
		}
		catch
		{
		}
	}

	private TelemetryBarCues EvaluateFeatures(TelemetryFrame frame, bool connected, TelemetryMode mode, TelemetryAlerts alerts)
	{
		TelemetryBarCues telemetryBarCues = new TelemetryBarCues
		{
			ShowAtmoInstruments = features.ShowAtmoInstruments,
			ShowCruiseAndLights = features.ShowCruiseAndLights,
			MajorFaultsEnabled = features.MajorFaultsAlert,
			ArmisticeEnabled = features.ArmisticeIndicator
		};
		DateTime utcNow = DateTime.UtcNow;
		TelemetryVehicle telemetryVehicle = ((!connected || mode != TelemetryMode.Cockpit) ? null : frame?.Vehicle);
		TelemetryActor telemetryActor = ((!connected) ? null : frame?.Actor);
		if (qtDetector.Update(telemetryVehicle, features.QtArrivalLeadSeconds, features.QuantumArrivalMinJumpSeconds) && features.QtArrivalDing)
		{
			PlaySoundChoice(features.QtArrivalSound);
			log?.Invoke("Telemetry", "info", "Quantum arrival in " + features.QtArrivalLeadSeconds + "s or less — arrival alert.");
		}
		if (features.DoorOpenAlert)
		{
			DoorBreachState doorBreachState = doorDetector.Update(telemetryVehicle, features.DoorBreachAlertWhileLanded, utcNow);
			telemetryBarCues.DoorsOpen = doorBreachState.DoorsOpen;
			telemetryBarCues.DoorBreachFlash = doorBreachState.BreachFlashActive;
			if (doorBreachState.BreachJustTriggered)
			{
				PlaySoundChoice(features.DoorBreachSound);
				log?.Invoke("Telemetry", "warn", "EXTERIOR DOOR OPENED — anti-boarding breach alert fired!");
			}
		}
		else
		{
			doorDetector.Reset();
		}
		if (features.MajorFaultsAlert && telemetryVehicle != null)
		{
			telemetryBarCues.MajorFaults = MajorFaultEvaluator.GetMajorFaults(telemetryVehicle);
		}
		if (features.ShieldFaceAlert)
		{
			ShieldFaceAlertState shieldFaceAlertState = shieldFaceDetector.Update(telemetryVehicle, utcNow);
			telemetryBarCues.ShieldFaceAlertActive = shieldFaceAlertState.Active;
			telemetryBarCues.ShieldFaceAlertLabel = shieldFaceAlertState.Label;
			telemetryBarCues.ShieldFaceAlertDown = shieldFaceAlertState.IsDown;
		}
		else
		{
			shieldFaceDetector.Reset();
		}
		if (connected && telemetryActor != null && alerts != null)
		{
			telemetryBarCues.LowFoodAlert = alerts.LowFood;
			telemetryBarCues.FoodPct = (telemetryActor.Hunger.HasValue ? ((int)Math.Round(telemetryActor.Hunger.Percent)) : 0);
			telemetryBarCues.LowHydrationAlert = alerts.LowHydration;
			telemetryBarCues.HydrationPct = (telemetryActor.Thirst.HasValue ? ((int)Math.Round(telemetryActor.Thirst.Percent)) : 0);
			(bool PlayFood, bool PlayWater) tuple = vitalCooldown.Update(alerts.LowFood, alerts.LowHydration, utcNow);
			var (flag, _) = tuple;
			if (tuple.PlayWater && features.LowHydrationSoundAlert)
			{
				PlaySoundChoice(features.LowHydrationSound);
				log?.Invoke("Telemetry", "info", "Low hydration (" + telemetryBarCues.HydrationPct + "%) — hydration alert.");
			}
			if (flag && features.LowFoodSoundAlert)
			{
				PlaySoundChoice(features.LowFoodSound);
				log?.Invoke("Telemetry", "info", "Low hunger (" + telemetryBarCues.FoodPct + "%) — hunger alert.");
			}
		}
		else
		{
			vitalCooldown.Reset();
		}
		telemetryBarCues.QtCountdown = features.QtArrivalDing && qtDetector.InCountdown;
		telemetryBarCues.QtEtaSeconds = qtDetector.EtaSeconds;
		if (shieldDetector.Update(telemetryVehicle, (double)features.ShieldDropPercent / 100.0, utcNow) && features.ShieldHitAlert)
		{
			shieldFlashUntil = utcNow.AddSeconds(2.5);
			PlayCue("comm-beep.wav");
		}
		telemetryBarCues.ShieldHitFlash = features.ShieldHitAlert && utcNow < shieldFlashUntil;
		if (features.ExtremeTempWarning && telemetryActor != null && mode == TelemetryMode.OnFoot)
		{
			telemetryBarCues.Temp = ExtremeTempEvaluator.Evaluate(telemetryActor, features.ExtremeColdC, features.ExtremeHeatC);
			telemetryBarCues.TempC = telemetryActor.ExternalTemp;
		}
		if (connected)
		{
			ArmisticeTransition armisticeTransition = armistice.Update(telemetryActor);
			if (armisticeTransition != 0)
			{
				armisticeCue = ((armisticeTransition == ArmisticeTransition.Entered) ? "ARMISTICE" : "LEFT ARMISTICE");
				armisticeCueUntil = utcNow.AddSeconds(4.0);
			}
		}
		else
		{
			armistice.Reset();
		}
		if (features.ArmisticeIndicator)
		{
			telemetryBarCues.InArmistice = armistice.InArmistice.GetValueOrDefault() && telemetryActor != null && telemetryActor.HasLocation;
			telemetryBarCues.ArmisticeCue = ((utcNow < armisticeCueUntil) ? armisticeCue : "");
			if (telemetryBarCues.ArmisticeCue == "ARMISTICE")
			{
				telemetryBarCues.InArmistice = false;
			}
		}
		bool telemetryConnected = features.AntiAfkPauseInMenus && connected && !settings.DemoMode;
		antiAfkPaused = AntiAfkTelemetryGate.Apply(SettingsStore.SettingsDir(root), telemetryConnected, frame);
		AntiAfkStatus = (antiAfkPaused ? "Paused (in menu / loading)" : "");
		live = TelemetryLiveState.From(frame, connected, settings.DemoMode, mode);
		return telemetryBarCues;
	}

	public void ApplySettings(TelemetrySettings updated)
	{
		if (updated != null)
		{
			bool enabled = settings.Enabled;
			bool flag = !string.Equals(settings.Host, updated.Host, StringComparison.OrdinalIgnoreCase) || settings.Port != updated.Port || !string.Equals(settings.Passphrase, updated.Passphrase, StringComparison.Ordinal);
			settings = updated;
			TelemetrySettings.Save(root, settings);
			if (enabled && settings.Enabled && !settings.DemoMode && flag)
			{
				client.Start(settings.Host, settings.Port, settings.Passphrase);
			}
			if (barVisible)
			{
				bar.ApplyWindowStyle(settings, visible: true);
			}
			this.StatusChanged?.Invoke();
		}
	}

	public void ReloadHotkey()
	{
		TelemetrySettings telemetrySettings = TelemetrySettings.Read(root);
		settings.Hotkey = telemetrySettings.Hotkey;
	}

	private void StartInternal(bool save)
	{
		barVisible = true;
		if (settings.DemoMode)
		{
			demo.Reset();
			profit.Reset(1245000L);
		}
		else
		{
			client.Start(settings.Host, settings.Port, settings.Passphrase);
		}
		bar.ApplyWindowStyle(settings, visible: true);
		log?.Invoke("Telemetry", "info", settings.DemoMode ? "Telemetry Bar started in Demo Mode." : ("Telemetry Bar started (SC 5.0 gRPC " + settings.Host + ":" + settings.Port + ")."));
		if (save)
		{
			TelemetrySettings.Save(root, settings);
		}
	}

	private void StopInternal()
	{
		barVisible = false;
		client.Stop();
		bar.ApplyWindowStyle(settings, visible: false);
		lastMode = TelemetryMode.Offline;
		StatusSummary = "Off";
		doorDetector.Reset();
		shieldFaceDetector.Reset();
		vitalCooldown.Reset();
		centerCtl.Reset();
		CenterAlert = new CenterAlertState();
		centerAlert.Apply(null, settings.Monitor, blinkPhase: false);
		log?.Invoke("Telemetry", "info", "Telemetry Bar stopped.");
	}

	private void OnTick()
	{
		PollHotkey();
		blinkCounter++;
		if (blinkCounter >= 2)
		{
			blink = !blink;
			blinkCounter = 0;
		}
		if (!settings.Enabled)
		{
			StatusSummary = "Off";
			if (antiAfkPaused || File.Exists(AntiAfkTelemetryGate.PauseFilePath(SettingsStore.SettingsDir(root))))
			{
				AntiAfkTelemetryGate.Apply(SettingsStore.SettingsDir(root), telemetryConnected: false, null);
			}
			antiAfkPaused = false;
			AntiAfkStatus = "";
			if (live.Connected)
			{
				live = TelemetryLiveState.Offline();
				this.LiveUpdated?.Invoke();
			}
			centerCtl.Reset();
			CenterAlert = new CenterAlertState();
			centerAlert.Apply(null, settings.Monitor, blinkPhase: false);
			return;
		}
		TelemetryFrame telemetryFrame;
		TelemetryConnectionState telemetryConnectionState;
		string text;
		if (settings.DemoMode)
		{
			telemetryFrame = demo.NextFrame();
			if (telemetryFrame?.Actor != null && telemetryFrame.Actor.HasUecBalance)
			{
				profit.Update(telemetryFrame.Actor.UecBalance);
			}
			telemetryConnectionState = TelemetryConnectionState.Demo;
			text = "Demo Mode";
		}
		else
		{
			telemetryFrame = client.LatestFrame;
			telemetryConnectionState = client.State;
			text = client.StatusMessage;
		}
		bool connected = settings.DemoMode || (telemetryConnectionState == TelemetryConnectionState.Connected && telemetryFrame != null);
		TelemetryMode telemetryMode = TelemetryEvaluator.DetectMode(telemetryFrame, connected);
		TelemetryAlerts telemetryAlerts = TelemetryEvaluator.EvaluateAlerts(telemetryFrame, settings, prevOxygenPct);
		if (telemetryFrame?.Actor != null && telemetryFrame.Actor.Oxygen.HasValue)
		{
			prevOxygenPct = telemetryFrame.Actor.Oxygen.Percent;
		}
		else
		{
			prevOxygenPct = null;
		}
		lastMode = telemetryMode;
		StatusSummary = (settings.DemoMode ? ("Demo — " + ((telemetryMode == TelemetryMode.Cockpit) ? "Cockpit" : "On-Foot")) : ((telemetryConnectionState == TelemetryConnectionState.Connected) ? ("Live — " + telemetryMode switch
		{
			TelemetryMode.OnFoot => "On-Foot", 
			TelemetryMode.Cockpit => "Cockpit", 
			_ => "Menu", 
		}) : text));
		TelemetryBarCues c = EvaluateFeatures(telemetryFrame, connected, telemetryMode, telemetryAlerts);
		bool profanityFilterOn = ProfanityFilter == null || ProfanityFilter();
		CenterAlert = centerCtl.Update(telemetryFrame, telemetryAlerts, telemetryMode, connected, settings.LowOxygenPercent, DateTime.UtcNow);
		if (DateTime.UtcNow < previewUntil && previewKind != CenterAlertKind.None)
		{
			CenterAlert = new CenterAlertState
			{
				Kind = previewKind,
				OxygenPct = 62
			};
			centerAlert.Apply(CenterAlert, settings.Monitor, blink, profanityFilterOn);
		}
		else
		{
			centerAlert.Apply((features.CenterScreenAlerts && settings.Enabled) ? CenterAlert : null, settings.Monitor, blink, profanityFilterOn);
		}
		if (barVisible)
		{
			bar.UpdateData(telemetryMode, telemetryConnectionState, text, telemetryFrame, telemetryAlerts, profit.Snapshot(), settings.DemoMode, blink, c);
			NativeUtil.KeepOnTop(((Control)bar).Handle);
		}
		this.StatusChanged?.Invoke();
		this.LiveUpdated?.Invoke();
	}

	private static bool ComboDown(string combo)
	{
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		string[] array = (combo ?? "").Split(new char[1] { '+' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return false;
		}
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text = array2[i].Trim();
			Keys result;
			int num = (text.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ? 17 : (text.Equals("Shift", StringComparison.OrdinalIgnoreCase) ? 16 : (text.Equals("Alt", StringComparison.OrdinalIgnoreCase) ? 18 : (Enum.TryParse<Keys>(text, ignoreCase: true, out result) ? ((int)result) : 0))));
			if (num == 0 || !NativeUtil.IsKeyDown(num))
			{
				return false;
			}
		}
		return true;
	}

	private void PollHotkey()
	{
		if (!string.IsNullOrWhiteSpace(settings.Hotkey))
		{
			bool flag = ComboDown(settings.Hotkey);
			if (flag && !hotkeyWasDown)
			{
				ToggleVisible();
			}
			hotkeyWasDown = flag;
		}
	}

	public void Dispose()
	{
		try
		{
			AntiAfkTelemetryGate.Apply(SettingsStore.SettingsDir(root), telemetryConnected: false, null);
		}
		catch
		{
		}
		Timer obj2 = uiTimer;
		if (obj2 != null)
		{
			obj2.Stop();
		}
		((Component)(object)uiTimer)?.Dispose();
		client.Dispose();
		((Component)(object)bar)?.Dispose();
		((Component)(object)centerAlert)?.Dispose();
	}
}
