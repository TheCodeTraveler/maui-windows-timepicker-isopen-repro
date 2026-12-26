namespace TimePickerRepro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder().UseMauiApp<App>();

		if (ReproCase.Current.AppliesWorkaround)
		{
			builder.ConfigureMauiHandlers(static handlers => handlers.AddHandler<TimePicker, TimePickerWorkaroundHandler>());
		}

		return builder.Build();
	}
}

public class App : Application
{
	protected override Window CreateWindow(IActivationState? activationState) => new(new MainPage()) { Width = 700, Height = 700 };
}
