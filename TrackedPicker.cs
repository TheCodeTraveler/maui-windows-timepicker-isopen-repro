namespace TimePickerRepro;

// A TimePicker or a DatePicker, with a count of its Opened and Closed events
public sealed class TrackedPicker
{
	readonly BindableProperty isOpenProperty;
	int openedCount;
	int closedCount;

	TrackedPicker(View view, BindableProperty isOpenProperty)
	{
		View = view;
		View.HorizontalOptions = LayoutOptions.Start;
		this.isOpenProperty = isOpenProperty;
	}

	public View View { get; }

	public bool IsOpen
	{
		get => (bool)View.GetValue(isOpenProperty);
		set => View.SetValue(isOpenProperty, value);
	}

	public static TrackedPicker Create(PickerKind kind)
	{
		if (kind is PickerKind.DatePicker)
		{
			var datePicker = new DatePicker { Date = new DateTime(2026, 6, 15) };
			var trackedDatePicker = new TrackedPicker(datePicker, DatePicker.IsOpenProperty);
			datePicker.Opened += (_, _) => trackedDatePicker.openedCount++;
			datePicker.Closed += (_, _) => trackedDatePicker.closedCount++;
			return trackedDatePicker;
		}

		var timePicker = new TimePicker { Time = new TimeSpan(19, 5, 0) };
		var trackedTimePicker = new TrackedPicker(timePicker, TimePicker.IsOpenProperty);
		timePicker.Opened += (_, _) => trackedTimePicker.openedCount++;
		timePicker.Closed += (_, _) => trackedTimePicker.closedCount++;
		return trackedTimePicker;
	}

	public string DescribeState() => $"popupOnScreen={NativeWindow.IsPickerPopupOpen(View)} IsOpen={IsOpen} Opened={openedCount} Closed={closedCount}";
}
