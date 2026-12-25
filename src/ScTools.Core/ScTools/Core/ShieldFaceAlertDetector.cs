using System;
using System.Collections.Generic;
using System.Globalization;

namespace ScTools.Core;

public sealed class ShieldFaceAlertDetector
{
	public const float LowThreshold = 0.2f;

	public const double SuppressAfterChangeSeconds = 1.5;

	public const double HoldSeconds = 3.5;

	private ScMasterMode prevMode;

	private bool? prevShieldPower;

	private bool havePrev;

	private DateTime lastChange = DateTime.MinValue;

	private DateTime holdUntil = DateTime.MinValue;

	private string heldLabel = "";

	private bool heldDown;

	public void Reset()
	{
		havePrev = false;
		prevShieldPower = null;
		lastChange = DateTime.MinValue;
		holdUntil = DateTime.MinValue;
		heldLabel = "";
		heldDown = false;
	}

	public static string FaceName(int index, int count)
	{
		switch (count)
		{
		case 2:
			if (index != 0)
			{
				return "REAR";
			}
			return "FRONT";
		case 4:
			switch (index)
			{
			case 0:
				return "FRONT";
			case 1:
				return "REAR";
			case 2:
				return "LEFT";
			case 3:
				return "RIGHT";
			}
			break;
		}
		return "SHD";
	}

	public ShieldFaceAlertState Update(TelemetryVehicle v, DateTime now)
	{
		ShieldFaceAlertState shieldFaceAlertState = new ShieldFaceAlertState();
		if (v == null)
		{
			Reset();
			return shieldFaceAlertState;
		}
		if (havePrev && v.MasterMode != prevMode)
		{
			lastChange = now;
		}
		prevMode = v.MasterMode;
		havePrev = true;
		if (v.ShieldGeneratorsOn.HasValue)
		{
			if (prevShieldPower.HasValue && prevShieldPower.Value != v.ShieldGeneratorsOn.Value)
			{
				lastChange = now;
			}
			prevShieldPower = v.ShieldGeneratorsOn;
		}
		bool num = v.ShieldGeneratorsOn.HasValue && !v.ShieldGeneratorsOn.Value;
		bool flag = (now - lastChange).TotalSeconds < 1.5;
		if (num || flag)
		{
			holdUntil = DateTime.MinValue;
			heldLabel = "";
			return shieldFaceAlertState;
		}
		List<float> shieldFaces = v.ShieldFaces;
		if (shieldFaces != null && (shieldFaces.Count == 2 || shieldFaces.Count == 4))
		{
			int num2 = -1;
			float num3 = float.MaxValue;
			for (int i = 0; i < shieldFaces.Count; i++)
			{
				float num4 = Math.Clamp(shieldFaces[i], 0f, 1f);
				if (num4 <= 0.2f && num4 < num3)
				{
					num3 = num4;
					num2 = i;
				}
			}
			if (num2 >= 0)
			{
				string text = FaceName(num2, shieldFaces.Count);
				int num5 = (int)Math.Round(num3 * 100f);
				bool flag2 = num5 <= 0;
				heldLabel = (flag2 ? (text + " SHD DOWN") : (text + " SHD " + num5.ToString(CultureInfo.InvariantCulture) + "%"));
				heldDown = flag2;
				holdUntil = now.AddSeconds(3.5);
			}
		}
		if (now < holdUntil && heldLabel != "")
		{
			shieldFaceAlertState.Active = true;
			shieldFaceAlertState.Label = heldLabel;
			shieldFaceAlertState.IsDown = heldDown;
		}
		return shieldFaceAlertState;
	}
}
