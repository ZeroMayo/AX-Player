using System;
using AXPlayer.App.Audio;
using AXPlayer.App.Graphics.UserInterfaceV2;
using osuTK;

int failures = 0;

void check(bool condition, string name)
{
    Console.WriteLine((condition ? "PASS " : "FAIL ") + name);
    if (!condition) failures++;
}

bool close(float a, float b, float eps = 1e-4f) => Math.Abs(a - b) <= eps;

var size = new Vector2(380, 140);

check(close(SmartMixGraphInteraction.ValueAt(SmartMixCurveComponent.Volume, SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Volume, 1, size), size), 1), "volume roundtrip top");
check(close(SmartMixGraphInteraction.ValueAt(SmartMixCurveComponent.Volume, SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Volume, -1, size), size), -1), "volume roundtrip bottom");
check(close(SmartMixGraphInteraction.ValueAt(SmartMixCurveComponent.Equalizer, SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Equalizer, 0.5f, size), size), 0.5f), "equalizer roundtrip middle");
check(close(SmartMixGraphInteraction.ValueAt(SmartMixCurveComponent.Filter, SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Filter, -0.75f, size), size), -0.75f), "filter roundtrip");
check(close(SmartMixGraphInteraction.ValueAt(SmartMixCurveComponent.Volume, new Vector2(0, size.Y / 2), size), 0), "vertical centre is neutral");
check(close(SmartMixGraphInteraction.ValueAt(SmartMixCurveComponent.Filter, new Vector2(size.X / 2, 0), size), 0), "horizontal centre is neutral");

check(SmartMixGraphInteraction.AxisAt(new Vector2(4, 70), size) == SmartMixCurveComponent.Volume, "left rail is volume");
check(SmartMixGraphInteraction.AxisAt(new Vector2(size.X - 4, 70), size) == SmartMixCurveComponent.Equalizer, "right rail is equalizer");
check(SmartMixGraphInteraction.AxisAt(new Vector2(190, size.Y - 4), size) == SmartMixCurveComponent.Filter, "bottom rail is filter");

check(SmartMixGraphInteraction.AxisAt(SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Volume, 1, size), size, 1, 0, 0) == SmartMixCurveComponent.Volume, "volume handle wins near the top-left");
check(SmartMixGraphInteraction.AxisAt(SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Filter, 0.5f, size), size, 1, 0, 0.5f) == SmartMixCurveComponent.Filter, "filter handle wins on the bottom rail");
check(SmartMixGraphInteraction.AxisAt(new Vector2(190, 70), size, 1, 0, 0.5f) == SmartMixCurveComponent.Filter, "a click in the middle falls back to the bottom rail");

check(SmartMixPresets.ProfileOf(SmartMixPreset.Auto) == SmartMixProfile.Neutral, "auto is neutral");
check(SmartMixPresets.ProfileOf(SmartMixPreset.Custom) == SmartMixProfile.Neutral, "custom only defines a selection");
check(SmartMixPresets.Find(SmartMixProfile.Neutral) == SmartMixPreset.Auto, "a neutral profile selects auto");
check(SmartMixPresets.Find(new SmartMixProfile(0.11f, 0.22f, 0.33f)) == SmartMixPreset.Custom, "a hand-edited profile is custom");

foreach (SmartMixPreset preset in Enum.GetValues<SmartMixPreset>())
{
    if (preset == SmartMixPreset.Custom)
        continue;

    check(SmartMixPresets.Find(SmartMixPresets.ProfileOf(preset)) == preset, preset.ToString() + " profile roundtrips to itself");
}

check(SmartMixPresets.ProfileOf(SmartMixPreset.Fade) != SmartMixPresets.ProfileOf(SmartMixPreset.Rise), "fade and rise are distinct");

Environment.Exit(failures == 0 ? 0 : 1);
