namespace BugSnap;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();

        // Ocultamos la barra de navegación en la pantalla de login
        NavigationPage.SetHasNavigationBar(this, false);
    }

    private void OnStartClicked(object sender, EventArgs e)
    {
        // Al iniciar sesión, cargamos el Shell 
        Application.Current.MainPage = new AppShell();
    }
}