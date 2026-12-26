using System.Reflection;

namespace TimePickerRepro;

public class MainPage : ContentPage
{
	// Long enough for the popup to finish opening or closing
	static readonly TimeSpan settleTime = TimeSpan.FromSeconds(3);

	public MainPage()
	{
		ReproLog.Write($"START maui={typeof(TimePicker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion} os={Environment.OSVersion.Version} timeZone={TimeZoneInfo.Local.Id} culture={System.Globalization.CultureInfo.CurrentCulture.Name} {NativeWindow.DescribeWindowsAppSdk()}");

		if (ReproCase.Current.Scenario is string scenario)
		{
			ShowAutomatedRun(scenario);
		}
		else
		{
			ShowManualRun();
		}
	}

	void ShowManualRun()
	{
		var layout = new VerticalStackLayout
		{
			Padding = 30,
			Spacing = 8,
			Children =
			{
				new Label
				{
					Text = """
						Open each picker with a click or a button. Close it with Escape or a click outside.
						Expected: IsOpen, Opened and Closed follow what is on screen, as DatePicker does.
						Observed: TimePicker's don't.
						"""
				}
			}
		};

		AddPicker(layout, TrackedPicker.Create(PickerKind.TimePicker), ReproCase.Current.AppliesWorkaround ? "TimePicker, with the workaround" : "TimePicker");
		AddPicker(layout, TrackedPicker.Create(PickerKind.DatePicker), "DatePicker (control)");
		Content = new ScrollView { Content = layout };
	}

	void AddPicker(Layout layout, TrackedPicker picker, string title)
	{
		var stateLabel = new Label();
		var openButton = new Button { Text = "IsOpen = true", HorizontalOptions = LayoutOptions.Start };
		var openThenCloseButton = new Button { Text = "IsOpen = true, then false after 3 seconds", HorizontalOptions = LayoutOptions.Start };
		openButton.Clicked += (_, _) => picker.IsOpen = true;
		openThenCloseButton.Clicked += async (_, _) =>
		{
			picker.IsOpen = true;
			await Task.Delay(settleTime);
			picker.IsOpen = false;
		};

		layout.Add(new Label { Text = title, FontAttributes = FontAttributes.Bold });
		layout.Add(picker.View);
		layout.Add(openButton);
		layout.Add(openThenCloseButton);
		layout.Add(stateLabel);

		var timer = Dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(250);
		timer.Tick += (_, _) =>
		{
			if (picker.View.Handler is not null)
			{
				stateLabel.Text = picker.DescribeState();
			}
		};
		timer.Start();
	}

	void ShowAutomatedRun(string scenario)
	{
		var picker = TrackedPicker.Create(ReproCase.Current.Picker);
		var layout = new VerticalStackLayout { Padding = 40, Spacing = 20, Children = { picker.View } };
		Content = layout;
		Loaded += OnPageLoaded;

		if (scenario is "open-at-start")
		{
			picker.IsOpen = true;
		}

		async void OnPageLoaded(object? sender, EventArgs e)
		{
			Loaded -= OnPageLoaded;
			ReproLog.Write("WINDOW");
			await Task.Delay(settleTime);
			await RunScenario(scenario, picker, layout);
			ReproLog.Write("DONE");
			Environment.Exit(0);
		}
	}

	Task RunScenario(string scenario, TrackedPicker picker, Layout layout) => scenario switch
	{
		"escape" => OpenAndDismiss(picker, "KEYS ESC"),
		"outside-click" => OpenAndDismiss(picker, $"CLICK {NativeWindow.FindPointOutsidePopup(this, picker.View)}"),
		"click" => OpenWithInput(picker, $"CLICK {NativeWindow.FindCenterOnScreen(this, picker.View)}", "after-click"),
		"alt-down" => OpenWithAltDown(picker),
		"close" => OpenAndClose(picker),
		"choose" => OpenAndChooseTime(picker),
		"open-at-start" => DismissClockOpenedAtStart(picker),
		"next-on-selected" => ChooseTimeAndOpenNextPicker(picker, layout, static (timePicker, openNextPicker) => timePicker.TimeSelected += (_, _) => openNextPicker()),
		"next-on-closed" => ChooseTimeAndOpenNextPicker(picker, layout, static (timePicker, openNextPicker) => timePicker.Closed += (_, _) => openNextPicker()),
		_ => throw new InvalidOperationException($"Unknown scenario: {scenario}")
	};

	static async Task OpenAndDismiss(TrackedPicker picker, string dismissInput)
	{
		picker.IsOpen = true;
		await Record(picker, "opened-from-code");

		ReproLog.Write(dismissInput);
		await Record(picker, "after-dismiss");

		picker.IsOpen = true;
		await Record(picker, "opened-again");
	}

	static async Task OpenWithInput(TrackedPicker picker, string openInput, string openedStage)
	{
		ReproLog.Write(openInput);
		await Record(picker, openedStage);

		ReproLog.Write("KEYS ESC");
		await Record(picker, "after-dismiss");
	}

	static Task OpenWithAltDown(TrackedPicker picker)
	{
		picker.View.Focus();
		return OpenWithInput(picker, "KEYS ALT+DOWN", "after-alt-down");
	}

	static async Task OpenAndClose(TrackedPicker picker)
	{
		picker.IsOpen = true;
		await Record(picker, "opened-from-code");

		picker.IsOpen = false;
		await Record(picker, "after-close");

		picker.IsOpen = true;
		await Record(picker, "opened-again");
	}

	static async Task OpenAndChooseTime(TrackedPicker picker)
	{
		picker.IsOpen = true;
		await Record(picker, "opened-from-code");

		ReproLog.Write("KEYS DOWN,ENTER");
		await Record(picker, "after-choose");
	}

	static async Task DismissClockOpenedAtStart(TrackedPicker picker)
	{
		await Record(picker, "opened-at-start");

		ReproLog.Write("KEYS ESC");
		await Record(picker, "after-dismiss");
	}

	// For example a start and an end time: choosing the first one opens the second one
	static async Task ChooseTimeAndOpenNextPicker(TrackedPicker picker, Layout layout, Action<TimePicker, Action> subscribe)
	{
		var nextPicker = TrackedPicker.Create(PickerKind.TimePicker);
		layout.Add(nextPicker.View);
		subscribe((TimePicker)picker.View, () => nextPicker.IsOpen = true);

		await OpenAndChooseTime(picker);
		await Record(nextPicker, "next-picker-opened");

		ReproLog.Write("KEYS ESC");
		await Record(nextPicker, "next-picker-after-dismiss");
	}

	static async Task Record(TrackedPicker picker, string stage)
	{
		await Task.Delay(settleTime);
		ReproLog.Write($"stage={stage} {picker.DescribeState()}");
		ReproLog.Write($"PICTURE {stage}");

		// The script takes its picture during this delay
		await Task.Delay(TimeSpan.FromSeconds(2));
	}
}
