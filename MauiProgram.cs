namespace TimePickerRepro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		if (ReproCase.Current.AppliesWorkaround)
		{
			TimePickerWorkaround.Apply();
		}

		return MauiApp.CreateBuilder().UseMauiApp<App>().Build();
	}
}

public class App : Application
{
	protected override Window CreateWindow(IActivationState? activationState) => new(new MainPage()) { Width = 700, Height = 700 };
}
