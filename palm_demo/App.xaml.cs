using PalmDemo.Pages;

namespace PalmDemo;

public partial class App : Application
{
    public App() => InitializeComponent();

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new NavigationPage(new HomePage()));
}
