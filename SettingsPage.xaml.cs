using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System;

namespace BugSnap;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        CargarDatosGuardados();
    }
    // cargamos los datos 
    private void CargarDatosGuardados()
    {
        UrlEntry.Text = Preferences.Default.Get("JiraUrl", string.Empty);
        TokenEntry.Text = Preferences.Default.Get("JiraToken", string.Empty);
        EmailEntry.Text = Preferences.Default.Get("JiraEmail", string.Empty);
        ProjectEntry.Text = Preferences.Default.Get("JiraProject", string.Empty);
    }

    private void OnToggleTokenVisibilityClicked(object sender, EventArgs e)
    {
        // Cambiamos el estado de la contraseña
        TokenEntry.IsPassword = !TokenEntry.IsPassword;

        // Cambiamos el icono del botón dependiendo de si se ve o no
        if (TokenEntry.IsPassword)
        {
            BotonOjo.ImageSource = "ojoabierto.png"; // Contraseña oculta
        }
        else
        {
            BotonOjo.ImageSource = "ojocerrado.png"; // Contraseña visible
        }
    }
    private async void OnSaveSettingsClicked(object sender, EventArgs e)
    {
        string url = UrlEntry.Text?.Trim() ?? string.Empty;
        string token = TokenEntry.Text?.Trim() ?? string.Empty;
        string email = EmailEntry.Text?.Trim() ?? string.Empty;
        string project = ProjectEntry.Text?.Trim() ?? string.Empty;

        // Validación Básica Local
        if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(token) ||
            string.IsNullOrEmpty(email) || string.IsNullOrEmpty(project))
        {
            await DisplayAlert("Error", "Todos los campos son obligatorios.", "OK");
            return;
        }

        if (!email.Contains("@") || !email.Contains("."))
        {
            await DisplayAlert("Error", "Por favor, introduce un email válido.", "OK");
            return;
        }

        if (!url.StartsWith("http://") && !url.StartsWith("https://"))
        {
            await DisplayAlert("Error", "La URL de Jira debe empezar por http:// o https://", "OK");
            return;
        }

        // Validacion real con Jira
        // Le avisamos al usuario que estamos comprobando
        await DisplayAlert("Comprobando...", "Vamos a verificar tus credenciales con Jira. Pulsa OK.", "OK");

        bool credencialesValidas = await JiraService.TestConnectionAsync(url, email, token);

        if (!credencialesValidas)
        {
            // Si Jira nos cierra la puerta, no le dejamos guardar
            await DisplayAlert("❌ Error de Conexión", "No hemos podido conectar con Jira. Revisa que tu URL, Email y Token sean correctos y reales.", "Entendido");
            return; 
        }

        // Si todo es correcto, guardamos en memoria
        Preferences.Default.Set("JiraUrl", url);
        Preferences.Default.Set("JiraToken", token);
        Preferences.Default.Set("JiraEmail", email);
        Preferences.Default.Set("JiraProject", project);

        await DisplayAlert("✅ Éxito", "Conexión establecida. Tus credenciales han sido guardadas.", "OK");
        await Navigation.PopAsync();
    }

    private async void OnClearConfigClicked(object sender, EventArgs e)
    {
        bool confirmar = await DisplayAlert("¿Estás seguro?", "Se borrarán tus credenciales de Jira.", "Sí, borrar", "Cancelar");

        if (confirmar)
        {
            Preferences.Default.Remove("JiraUrl");
            Preferences.Default.Remove("JiraToken");
            Preferences.Default.Remove("JiraEmail");
            Preferences.Default.Remove("JiraProject");

            UrlEntry.Text = string.Empty;
            TokenEntry.Text = string.Empty;
            EmailEntry.Text = string.Empty;
            ProjectEntry.Text = string.Empty;

            await DisplayAlert("Configuración limpia", "Se han eliminado tus datos correctamente.", "OK");
        }
    }
}