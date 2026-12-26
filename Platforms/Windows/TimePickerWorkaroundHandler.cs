using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using PlatformTimePicker = Microsoft.UI.Xaml.Controls.TimePicker;

namespace TimePickerRepro;

// Register it in CreateMauiApp: builder.ConfigureMauiHandlers(static handlers => handlers.AddHandler<TimePicker, TimePickerWorkaroundHandler>());
sealed class TimePickerWorkaroundHandler : TimePickerHandler
{
	static readonly PropertyMapper<ITimePicker, TimePickerWorkaroundHandler> workaroundMapper = new(Mapper)
	{
		[nameof(ITimePicker.IsOpen)] = MapIsOpenToClock
	};

	Popup? clockPopup;

	public TimePickerWorkaroundHandler() : base(workaroundMapper)
	{
	}

	protected override void ConnectHandler(PlatformTimePicker platformView)
	{
		base.ConnectHandler(platformView);
		platformView.LostFocus += OnLostFocus;
	}

	protected override void DisconnectHandler(PlatformTimePicker platformView)
	{
		platformView.LostFocus -= OnLostFocus;
		StopFollowingClock();
		base.DisconnectHandler(platformView);
	}

	static void MapIsOpenToClock(TimePickerWorkaroundHandler handler, ITimePicker timePicker)
	{
		if (handler.clockPopup is Popup openClock)
		{
			openClock.IsOpen = timePicker.IsOpen;
		}
		// For false, .NET MAUI's own mapping would move the focus to the first control of the parent layout
		else if (timePicker.IsOpen)
		{
			Mapper.UpdateProperty(handler, timePicker, nameof(ITimePicker.IsOpen));
		}
	}

	// WinUI's TimePicker has no Opened event, but the focus moves from it to its clock when the clock opens
	void OnLostFocus(object sender, RoutedEventArgs e)
	{
		if (clockPopup is null && FindOpenClock((UIElement)sender) is Popup openClock)
		{
			clockPopup = openClock;
			clockPopup.Closed += OnClockClosed;
			VirtualView.IsOpen = true;
		}
	}

	void OnClockClosed(object? sender, object e)
	{
		StopFollowingClock();
		VirtualView.IsOpen = false;
	}

	void StopFollowingClock()
	{
		if (clockPopup is not null)
		{
			clockPopup.Closed -= OnClockClosed;
			clockPopup = null;
		}
	}

	// A page that closes can take the focus away after the control has lost its XamlRoot
	static Popup? FindOpenClock(UIElement platformView) =>
		platformView.XamlRoot is XamlRoot xamlRoot
			? VisualTreeHelper.GetOpenPopupsForXamlRoot(xamlRoot).FirstOrDefault(static popup => popup.Child is TimePickerFlyoutPresenter)
			: null;
}
