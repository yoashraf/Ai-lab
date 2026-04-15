using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using TextCopy;

namespace Ai_Lab
{
    class Program
    {

        private static readonly string ApiKey = "Keyyyyyyy";

        private static readonly HttpClient client = new HttpClient
        {
            BaseAddress = new Uri("https://api.openai.com/")
        };

        static async Task Main(string[] args)
        {
            if (string.IsNullOrEmpty(ApiKey))
            {
                Console.WriteLine("API Key not found! Set OPENAI_API_KEY first.");
                return;
            }

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", ApiKey);

            while (true)
            {
                Console.WriteLine("\n===== MENU =====");
                Console.WriteLine("1. Generate Text");
                Console.WriteLine("2. Chat");
                Console.WriteLine("3. Generate Image");
                Console.WriteLine("0. Exit");
                Console.Write("Choose: ");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        Console.Write("Enter prompt: ");
                        string prompt = Console.ReadLine();
                        await GenerateTextAsync(prompt);
                        break;

                    case "2":
                        await RunConversationAsync();
                        break;

                    case "3":
                        Console.Write("Enter image description: ");
                        string imgPrompt = Console.ReadLine();
                        await HandleImageAsync(imgPrompt);
                        break;

                    case "0":
                        return;

                    default:
                        Console.WriteLine("Invalid choice");
                        break;
                }
            }
        }

        static async Task GenerateTextAsync(string prompt)
        {
            var requestBody = new
            {
                model = "gpt-5-mini",
                messages = new[] {
                    new { role = "user", content = prompt }
                },
                temperature = 0.7,
                max_tokens = 200
            };

            string response = await SendApiRequestAsync("v1/chat/completions", requestBody);

            if (response != null)
            {
                using JsonDocument doc = JsonDocument.Parse(response);

                if (doc.RootElement.TryGetProperty("choices", out var choices))
                {
                    string text = choices[0]
                        .GetProperty("message")
                        .GetProperty("content")
                        .GetString();

                    Console.WriteLine($"\nAI:\n{text}\n");
                }
            }
        }

        static async Task RunConversationAsync()
        {
            var messages = new List<object>
            {
                new { role = "system", content = "You are a helpful assistant." }
            };

            Console.WriteLine("\nStart chatting (empty message to exit)");

            while (true)
            {
                Console.Write("You: ");
                string input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    break;

                messages.Add(new { role = "user", content = input });

                var requestBody = new
                {
                    model = "gpt-5-mini",
                    messages = messages
                };

                string response = await SendApiRequestAsync("v1/chat/completions", requestBody);

                if (response != null)
                {
                    using JsonDocument doc = JsonDocument.Parse(response);

                    string reply = doc.RootElement
                        .GetProperty("choices")[0]
                        .GetProperty("message")
                        .GetProperty("content")
                        .GetString();

                    Console.WriteLine($"AI: {reply}");

                    messages.Add(new { role = "assistant", content = reply });
                }
            }
        }

        static async Task HandleImageAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                Console.WriteLine("Invalid prompt");
                return;
            }

            string base64 = await GenerateImageAsync(prompt);

            if (base64 != null)
            {
                ClipboardService.SetText(base64);

                string path = SaveBase64ToFile(base64);

                Console.WriteLine($"Saved at: {path}");

                OpenBrowser("https://base64.guru/converter/decode/image");
            }
        }

        static async Task<string> GenerateImageAsync(string prompt)
        {
            try
            {
                string encoded = Uri.EscapeDataString(prompt);
                string url = $"https://image.pollinations.ai/prompt/{encoded}?width=512&height=512";

                byte[] bytes = await client.GetByteArrayAsync(url);

                return Convert.ToBase64String(bytes);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        static string SaveBase64ToFile(string base64)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "image.txt");
            File.WriteAllText(path, base64);
            return path;
        }

        static void OpenBrowser(string url)
        {
            Process.Start(new ProcessStartInfo(url)
            {
                UseShellExecute = true
            });
        }

        static async Task<string> SendApiRequestAsync(string url, object body)
        {
            try
            {
                string json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(url, content);
                string result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Error: {response.StatusCode}");
                    Console.WriteLine(result);
                    return null;
                }

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }
    }
}