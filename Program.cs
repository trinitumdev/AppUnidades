using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Serilog;
using System.Configuration;
using System.ServiceModel;
using System;

class Program 
{
    static async Task Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("No se recibió ningún parámetro.");
            return;
        }
        else
        {
            for (int i = 0; i < args.Length; i++)
            {
                Console.WriteLine($"Parámetro {i}: {args[i]}");
            }
        }

        string? urlApi = args[0];

        var logDir = @"C:\Logs\AppUnidades";
        System.IO.Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .WriteTo.File(System.IO.Path.Combine(logDir, "app-.log"), rollingInterval: RollingInterval.Day)
            .CreateLogger();

        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddSerilog();
        });

        var logger = loggerFactory.CreateLogger<Program>();

        logger.LogInformation("Aplicación iniciada");

        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        try
        {
            logger.LogInformation(urlApi);
            //llamada a la función de consulta de valores
            string respuesta = await consultarApi(urlApi, configuration);
            logger.LogInformation(respuesta);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error crítico");
        }

        logger.LogInformation("Aplicación finalizada");

        static async Task<string> consultarApi(string urlApi, IConfiguration config)
        {
            Console.WriteLine(urlApi);

            using (HttpClient client = new HttpClient())
            {
                try
                {
                    urlApi += "?fecha=" + DateTime.Now.ToString("dd/MM/yyyy");
                    urlApi += "&usuario=ADMIN";

                    HttpResponseMessage response = await client.GetAsync(urlApi);

                    if (response.IsSuccessStatusCode)
                    {
                        string jsonResponse = await response.Content.ReadAsStringAsync();
                        Console.WriteLine("Respuesta de la API:");
                        Console.WriteLine(jsonResponse);
                        return jsonResponse;
                    }
                    else
                    {
                        Console.WriteLine($"Error: {response.StatusCode}");
                        string? servMail = config["servicioMail"];
                        string? receptorMail = config["receptorMail"];
                        var binding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
                        var endpoint = new EndpointAddress(servMail);
                        var serv = new servicioMail.ServiceSoapClient(binding, endpoint);
                        var resultado = await serv.setEnviaEmailAsync("", receptorMail, "Notificación del sistema", "No fue posible registrar el valor de la unidad utilizando el endpoint: " + urlApi + "<br>Se obtuvo la siguiente respuesta: " + response.StatusCode.ToString());
                        return response.ToString();
                    }
                    
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ocurrió un error: {ex.Message}");
                    return $"Ocurrió un error: {ex.Message}";
                }
            }
        }
    }
}
