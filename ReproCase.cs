namespace TimePickerRepro;

public enum PickerKind { TimePicker, DatePicker }

// Scenario is null for a run by hand
public sealed record ReproCase(string Name, PickerKind Picker, bool AppliesWorkaround, string? Scenario)
{
	public static ReproCase Current { get; } = Parse(Environment.GetEnvironmentVariable("REPRO_CASE") ?? "manual");

	static ReproCase Parse(string name)
	{
		var parts = name.Split('-', 2);
		var picker = parts[0] is "date" ? PickerKind.DatePicker : PickerKind.TimePicker;

		return parts switch
		{
			["manual"] => new(name, picker, AppliesWorkaround: false, Scenario: null),
			["workaround"] => new(name, picker, AppliesWorkaround: true, Scenario: null),
			["time" or "date" or "workaround", "escape" or "outside-click" or "click" or "close"] or
			["time" or "workaround", "choose" or "open-at-start"] or
			["workaround", "alt-down" or "next-on-selected" or "next-on-closed"] => new(name, picker, AppliesWorkaround: parts[0] is "workaround", Scenario: parts[1]),
			_ => throw new InvalidOperationException($"Unknown REPRO_CASE: {name}")
		};
	}
}

public static class ReproLog
{
	// An unpackaged Windows app has no console, so the automated run passes a file
	static readonly string? filePath = Environment.GetEnvironmentVariable("REPRO_LOG");

	public static void Write(string message)
	{
		if (filePath is not null)
		{
			File.AppendAllText(filePath, $"REPRO {ReproCase.Current.Name} {message}{Environment.NewLine}");
		}
	}
}
