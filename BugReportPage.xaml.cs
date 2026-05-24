using Microsoft.Maui.Controls;
using Microsoft.Maui.Media;

namespace BugSnap;

public partial class BugReportPage : ContentPage
{
    // guarda la ruta de la imagen elegida por el usuario
    
    private string? _selectedImagePath;

    // Constructor, Se ejecuta cuando la página se crea
 
    public BugReportPage(string? rutaFoto = null, string? textoDictado = null)
    {
        InitializeComponent();

        // Si nos llegó una foto desde la cámara, la mostramos en pantalla
        if (!string.IsNullOrEmpty(rutaFoto))
        {
            _selectedImagePath = rutaFoto;                        
            SelectedImage.Source = ImageSource.FromFile(rutaFoto); 
            SelectedImage.IsVisible = true;                        
            ImagePlaceholder.IsVisible = false;                  
        }

        // Si nos llegó texto del micrófono, lo ponemos en la caja de descripción
        if (!string.IsNullOrEmpty(textoDictado))
        {
            DescriptionEditor.Text = textoDictado;
        }
    }

 
    // Selector de imagen, Se dispara al tocar el área de la foto

    private async void OnPickImageTapped(object sender, EventArgs e)
    {
        try
        {
            // Comprobamos que el dispositivo soporte selección de fotos
            if (!MediaPicker.Default.IsCaptureSupported &&
                !OperatingSystem.IsAndroid() &&
                !OperatingSystem.IsIOS())
            {
                await DisplayAlert("No disponible",
                                   "La selección de imágenes no está disponible en este dispositivo.",
                                   "OK");
                return;
            }

            // Abrimos la galería del dispositivo para que el usuario elija una foto
            var photo = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Selecciona la captura del bug"
            });

            // Si el usuario canceló sin elegir nada, salimos sin hacer nada
            if (photo is null) return;

            // El usuario eligió una foto la guardamos y mostramos
            _selectedImagePath = photo.FullPath;
            SelectedImage.Source = ImageSource.FromFile(photo.FullPath);
            SelectedImage.IsVisible = true;
            ImagePlaceholder.IsVisible = false;
        }
        catch (PermissionException)
        {
            // El usuario denegó el permiso de galería en el sistema operativo
            await DisplayAlert("Permiso denegado",
                               "BugSnap necesita acceso a tu galería para adjuntar capturas.",
                               "Entendido");
        }
        catch (Exception ex)
        {
            // Cualquier otro error inesperado
            await DisplayAlert("Error", $"No se pudo cargar la imagen: {ex.Message}", "OK");
        }
    }


    // Enviar reporte, Se dispara al pulsar el botón "Enviar Bug"

    private async void OnSendReportClicked(object sender, EventArgs e)
    {
        // Validamos que los campos obligatorios no estén vacíos
        if (string.IsNullOrWhiteSpace(TitleEntry.Text))
        {
            await DisplayAlert("Campo requerido", "Por favor escribe un título para el error.", "Entendido");
            return;
        }

        if (string.IsNullOrWhiteSpace(DescriptionEditor.Text))
        {
            await DisplayAlert("Campo requerido", "Por favor describe los pasos para reproducir el error.", "Entendido");
            return;
        }

        // Guardián
        string token = Preferences.Default.Get("JiraToken", string.Empty);
        string url = Preferences.Default.Get("JiraUrl", string.Empty);
        string email = Preferences.Default.Get("JiraEmail", string.Empty);
        string project = Preferences.Default.Get("JiraProject", string.Empty);

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(url) ||
            string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(project))
        {
            bool irAjustes = await DisplayAlert(
                "Falta configuración",
                "Faltan datos de tu cuenta de Jira. Configúralos en los Ajustes.",
                "Ir a Ajustes",
                "Cancelar");

            if (irAjustes)
            {
                await Navigation.PushAsync(new SettingsPage());
            }
            return;
        }

        // Envio real a la nube
        SetLoadingState(isLoading: true);

        try
        {
            // El motor real de Jira
            bool exito = await JiraService.SendBugReportAsync(
                title: TitleEntry.Text,
                description: DescriptionEditor.Text,
                imagePath: _selectedImagePath,
                jiraUrl: url,
                email: email,
                apiToken: token,
                projectKey: project
            );

            // Si Jira dice OK (exito = true)
            if (exito)
            {
                await DisplayAlert("✅ ¡Bug Cazado!", "Tu reporte ha sido enviado a Jira con éxito.", "OK");
                await Navigation.PopAsync(); 
            }
            else // Si Jira rechaza la conexión, mostramos el error
            {
                await DisplayAlert("❌ Error de envío", "Jira rechazó la conexión. Comprueba que el proyecto y el token existan de verdad.", "Entendido");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error crítico", $"Fallo en el envío: {ex.Message}", "OK");
        }
        finally
        {
            SetLoadingState(isLoading: false);
        }
    }

    
    // HELPER Activa o desactiva el estado de carga visual
    
    private void SetLoadingState(bool isLoading)
    {
        // Bloqueamos/desbloqueamos el botón (evita doble envío)
        SendButton.IsEnabled = !isLoading;
        // Lo ponemos semitransparente para que visualmente parezca desactivado
        SendButton.Opacity = isLoading ? 0.5 : 1.0;

        // Mostramos/ocultamos el spinner giratorio de carga
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
    }
}