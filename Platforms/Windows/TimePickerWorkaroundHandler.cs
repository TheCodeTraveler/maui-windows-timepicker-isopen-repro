using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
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
		platformView.LosingFocus += OnLosingFocus;
		platformView.LostFocus += OnLostFocus;
	}

	protected override void DisconnectHandler(PlatformTimePicker platformView)
	{
		platformView.LosingFocus -= OnLosingFocus;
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

	// WinUI's TimePicker has no Opened event, but the focus moves from it to the popup of its clock when the clock opens
	void OnLosingFocus(UIElement sender, LosingFocusEventArgs e)
	{
		if (e.NewFocusedElement is Popup { Child: TimePickerFlyoutPresenter } openClock)
		{
			StopFollowingClock();
			clockPopup = openClock;
			clockPopup.Closed += OnClockClosed;
		}
	}

	// Raised after the focus has moved, so that the app's Opened handler can move it again
	void OnLostFocus(object sender, RoutedEventArgs e)
	{
		if (clockPopup is not null)
		{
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
}
