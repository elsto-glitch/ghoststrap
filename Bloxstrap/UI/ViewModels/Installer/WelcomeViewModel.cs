namespace Bloxstrap.UI.ViewModels.Installer
{
    public class WelcomeViewModel : NotifyPropertyChangedViewModel
    {
        // formatting is done here instead of in xaml, it's just a bit easier
        public string MainText => String.Format(
            Strings.Installer_Welcome_MainText,
            "[github.com/elsto-glitch/ghoststrap](https://github.com/elsto-glitch/ghoststrap)",
            "[github.com/elsto-glitch/ghoststrap/releases](https://github.com/elsto-glitch/ghoststrap/releases)"
        );

        public bool CanContinue { get; set; } = false;
    }
}
