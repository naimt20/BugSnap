using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace BugSnap;

public static class JiraService
{
    public static async Task<bool> SendBugReportAsync(string title, string description, string? imagePath, string jiraUrl, string email, string apiToken, string projectKey)
    {
        try
        {
            // Preparamos el cliente de internet y la seguridad
            using var client = new HttpClient();
            client.BaseAddress = new Uri(jiraUrl.TrimEnd('/'));

            var authBytes = Encoding.ASCII.GetBytes($"{email}:{apiToken}");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            // Creaamos el ticket en Jira
            var issueData = new
            {
                fields = new
                {
                    project = new { key = projectKey },
                    summary = title,
                    description = description,
                    issuetype = new { name = "Bug" }
                }
            };

            string jsonContent = JsonSerializer.Serialize(issueData);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            // Enviamos la petición para crear el ticket
            var createResponse = await client.PostAsync("/rest/api/2/issue", content);

            if (!createResponse.IsSuccessStatusCode)
            {
                var error = await createResponse.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Error al crear ticket en Jira: {error}");
                return false;
            }

            // Extraemos el ID del ticket recién creado 
            var responseJson = await createResponse.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(responseJson);
            string issueKey = document.RootElement.GetProperty("key").GetString() ?? "";

            // Se sube la foto (Si el usuario adjuntó una)
            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                using var formContent = new MultipartFormDataContent();

                // cabecera para aceptar archivos
                formContent.Headers.Add("X-Atlassian-Token", "no-check");

                var imageContent = new ByteArrayContent(File.ReadAllBytes(imagePath));
                imageContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/jpeg");
                formContent.Add(imageContent, "file", Path.GetFileName(imagePath));

                var uploadResponse = await client.PostAsync($"/rest/api/2/issue/{issueKey}/attachments", formContent);

                if (!uploadResponse.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine("El ticket se creó, pero la imagen falló al subir.");
                    // Devolvemos true porque el bug al menos sí se reportó
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Fallo crítico en JiraService: {ex.Message}");
            return false;
        }
    }

    // Comprobamos si las credenciales son reales
    public static async Task<bool> TestConnectionAsync(string jiraUrl, string email, string apiToken)
    {
        try
        {
            using var client = new HttpClient();
            client.BaseAddress = new Uri(jiraUrl.TrimEnd('/'));
            client.Timeout = TimeSpan.FromSeconds(10); 

            var authBytes = Encoding.ASCII.GetBytes($"{email}:{apiToken}");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            // Le preguntamos a Jira: ¿Quién soy?
            var response = await client.GetAsync("/rest/api/2/myself");

            // Si devuelve un OK las credenciales son válidas
            return response.IsSuccessStatusCode;
        }
        catch
        {
            // Si la URL está mal escrita y ni siquiera conecta, fallará aquí
            return false;
        }
    }
}