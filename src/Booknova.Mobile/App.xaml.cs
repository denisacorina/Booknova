using MauiApplication = Microsoft.Maui.Controls.Application;

namespace Booknova.Mobile;

public partial class App : MauiApplication
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new MainPage()) { Title = "Booknova.Mobile" };
	}
}
