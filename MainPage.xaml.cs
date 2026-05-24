using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;
using CommunityToolkit.Maui.Media;

namespace BugSnap;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    // LÓGICA DE VIAJE 

    private async Task HandleTakePhotoAsync()
    {
        try
        {
            // Solo pedimos permisos en moviles (Ignoramos Windows para evitar el cuelgue)
#if !WINDOWS
            var estadoCamara = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (estadoCamara != PermissionStatus.Granted)
            {
                estadoCamara = await Permissions.RequestAsync<Permissions.Camera>();
            }
            if (estadoCamara != PermissionStatus.Granted)
            {
                await DisplayAlert("Permiso denegado", "BugSnap necesita la cámara.", "OK");
                return;
            }
#endif

            // Abrimos la camara normalmente 
            if (MediaPicker.Default.IsCaptureSupported)
            {
                FileResult foto = await MediaPicker.Default.CapturePhotoAsync();

                if (foto != null)
                {
                    // Viajamos al formulario usando la navegación del Shell
                    await Shell.Current.Navigation.PushAsync(new BugReportPage(foto.FullPath));
                }
            }
            else
            {
                await DisplayAlert("Error", "Tu dispositivo no soporta la cámara.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ups", $"No se pudo abrir la cámara: {ex.Message}", "OK");
        }
    }

    private async Task HandleDictateErrorAsync()
    {
        try
        {
            // Viajamos directamente a la pantalla del formulario en blanco
            await Shell.Current.Navigation.PushAsync(new BugReportPage());

            // Mostramos el "truco" al usuario dependiendo de si está en PC o Móvil
#if WINDOWS
            await DisplayAlert("🎤 Dictado Nativo", "Haz clic en la caja de descripción y pulsa las teclas [ Windows + H ] de tu teclado para que el ordenador transcriba tu voz.", "¡Entendido!");
#else
            await DisplayAlert("🎤 Dictado Nativo", "Toca la caja de descripción y pulsa el icono del micrófono en el teclado de tu móvil para empezar a hablar.", "¡Entendido!");
#endif
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo abrir el formulario: {ex.Message}", "OK");
        }
    }
    // --- Eventos de los botones ---

    private async void OnTakePhotoClicked(object? sender, EventArgs e) =>
        await HandleTakePhotoAsync();

    private async void OnDictateErrorClicked(object? sender, EventArgs e) =>
        await HandleDictateErrorAsync();

    private async void OnTakePhotoTapped(object? sender, TappedEventArgs e) =>
        await HandleTakePhotoAsync();

    private async void OnDictateErrorTapped(object? sender, TappedEventArgs e) =>
        await HandleDictateErrorAsync();

    // Evento para el botón de la tuerca/ajustes de arriba a la derecha
    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new SettingsPage());
    }
}