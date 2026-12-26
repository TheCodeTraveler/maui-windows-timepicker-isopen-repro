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
		Content = new VerticalStackLayout { Padding = 40, Children = { picker.View } };
		Loaded += OnPageLoaded;

		async void OnPageLoaded(object? sender, EventArgs e)
		{
			Loaded -= OnPageLoaded;
			await Task.Delay(settleTime);
			await RunScenario(scenario, picker);
			ReproLog.Write("DONE");
			Environment.Exit(0);
		}
	}

	async Task RunScenario(string scenario, TrackedPicker picker)
	{
		if (scenario is "click")
		{
			ReproLog.Write($"CLICK {NativeWindow.FindCenterOnScreen(this, picker.View)}");
			await Record(picker, "after-click");
			ReproLog.Write("KEY ESC");
			await Record(picker, "after-dismiss");
			return;
		}

		picker.IsOpen = true;
		await Record(picker, "opened-from-code");

		if (scenario is "close")
		{
			picker.IsOpen = false;
			await Record(picker, "after-close");
			return;
		}

		ReproLog.Write(scenario is "escape" ? "KEY ESC" : $"CLICK {NativeWindow.FindPointOutsidePopup(this, picker.View)}");
		await Record(picker, "after-dismiss");

		picker.IsOpen = true;
		await Record(picker, "opened-again");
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
