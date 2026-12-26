using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Button = Microsoft.UI.Xaml.Controls.Button;

namespace TimePickerRepro;

// WinUI's TimePicker has no Opened or Closed event, so this follows the button that shows the clock and the clock's popup.
// Not covered: Alt+Up and Alt+Down, which open the clock without clicking that button.
static class TimePickerWorkaround
{
	public static void Apply()
	{
		TimePickerHandler.Mapper.AppendToMapping("FollowClockButton", static (handler, _) => FollowClockButton(handler));

		TimePickerHandler.Mapper.ModifyMapping(nameof(ITimePicker.IsOpen), static (handler, timePicker, openClock) =>
		{
			var clockPopup = FindOpenClockPopup(handler.PlatformView);

			if (!timePicker.IsOpen)
			{
				if (clockPopup is not null)
				{
					clockPopup.IsOpen = false;
				}
			}
			// .NET MAUI's own mapping opens the clock. It must not run again for a clock that is already open
			else if (clockPopup is null)
			{
				openClock?.Invoke(handler, timePicker);
			}
		});
	}

	static void FollowClockButton(ITimePickerHandler handler)
	{
		var platformView = handler.PlatformView;
		Button? clockButton = null;

		// The button is part of the template, so it exists only once the control is loaded
		platformView.Loaded += (_, _) =>
		{
			if (clockButton is null && FindDescendant(platformView, "FlyoutButton") is Button button)
			{
				clockButton = button;
				clockButton.Click += (_, _) => platformView.DispatcherQueue.TryEnqueue(() => ReportOpenClock(handler));
			}
		};
	}

	static void ReportOpenClock(ITimePickerHandler handler)
	{
		if (FindOpenClockPopup(handler.PlatformView) is not Popup clockPopup)
		{
			return;
		}

		var timePicker = handler.VirtualView;
		clockPopup.Closed += OnClockClosed;
		timePicker.IsOpen = true;

		void OnClockClosed(object? sender, object e)
		{
			clockPopup.Closed -= OnClockClosed;
			timePicker.IsOpen = false;
		}
	}

	static Popup? FindOpenClockPopup(Microsoft.UI.Xaml.Controls.TimePicker platformView) =>
		platformView.XamlRoot is XamlRoot xamlRoot
			? VisualTreeHelper.GetOpenPopupsForXamlRoot(xamlRoot).FirstOrDefault(static popup => popup.Child is TimePickerFlyoutPresenter)
			: null;

	static FrameworkElement? FindDescendant(DependencyObject parent, string name)
	{
		for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
		{
			var child = VisualTreeHelper.GetChild(parent, index);

			if (child is FrameworkElement element && element.Name == name)
			{
				return element;
			}

			if (FindDescendant(child, name) is FrameworkElement descendant)
			{
				return descendant;
			}
		}

		return null;
	}
}
