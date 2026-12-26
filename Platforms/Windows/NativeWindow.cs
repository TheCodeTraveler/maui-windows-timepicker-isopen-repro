using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Page = Microsoft.Maui.Controls.Page;

namespace TimePickerRepro;

// Only reads: nothing here changes what a picker does
static class NativeWindow
{
	public static bool IsPickerPopupOpen(View picker)
	{
		var xamlRoot = GetPlatformView(picker).XamlRoot;

		// TimePicker's clock is a TimePickerFlyoutPresenter, DatePicker's calendar is in a FlyoutPresenter
		return xamlRoot is not null && VisualTreeHelper.GetOpenPopupsForXamlRoot(xamlRoot)
			.Any(static popup => popup.Child is TimePickerFlyoutPresenter or FlyoutPresenter);
	}

	public static string FindCenterOnScreen(Page page, View view)
	{
		var platformView = GetPlatformView(view);
		var center = platformView.TransformToVisual(null).TransformPoint(new(platformView.ActualWidth / 2, platformView.ActualHeight / 2));
		return ToScreenPixels(page, platformView.XamlRoot, center.X, center.Y);
	}

	// Near the bottom right corner of the window, away from the picker and its popup
	public static string FindPointOutsidePopup(Page page, View view)
	{
		var xamlRoot = GetPlatformView(view).XamlRoot;
		return ToScreenPixels(page, xamlRoot, xamlRoot.Size.Width - 60, xamlRoot.Size.Height - 60);
	}

	public static string DescribeWindowsAppSdk()
	{
		var winUiPath = Path.Combine(AppContext.BaseDirectory, "Microsoft.UI.Xaml.dll");
		return File.Exists(winUiPath) ? $"Microsoft.UI.Xaml.dll={FileVersionInfo.GetVersionInfo(winUiPath).ProductVersion}" : "Microsoft.UI.Xaml.dll is not beside the app";
	}

	static FrameworkElement GetPlatformView(View view) =>
		view.Handler?.PlatformView as FrameworkElement ?? throw new InvalidOperationException("The view has no native control yet");

	static string ToScreenPixels(Page page, XamlRoot xamlRoot, double x, double y)
	{
		var window = page.Window?.Handler?.PlatformView as Microsoft.UI.Xaml.Window ?? throw new InvalidOperationException("The page has no native window yet");
		var scale = xamlRoot.RasterizationScale;
		var origin = new ScreenPoint();
		ClientToScreen(WinRT.Interop.WindowNative.GetWindowHandle(window), ref origin);
		return string.Create(CultureInfo.InvariantCulture, $"{origin.X + (int)(x * scale)} {origin.Y + (int)(y * scale)}");
	}

	[StructLayout(LayoutKind.Sequential)]
	struct ScreenPoint
	{
		public int X;
		public int Y;
	}

	[DllImport("user32.dll")]
	static extern bool ClientToScreen(IntPtr window, ref ScreenPoint point);
}
