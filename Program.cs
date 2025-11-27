using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using System.Text.Json;
using System.Text;
using DotNetEnv;

class Program
{
    static async Task Main(string[] args)
    {
        Env.Load();

        string token = Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN");
        string apiKey = Environment.GetEnvironmentVariable("API_KEY3");

        if (string.IsNullOrEmpty(token))
        {
            Console.WriteLine("Нет токена");
            return;
        }

        var bot = new TelegramBotClient(token);
        var client = new HttpClient();

        Console.WriteLine("Бот запущен!");

        bot.StartReceiving(async (botClient, update, cancel) =>
        {
            if (update.Message == null || update.Message.Text == null) return;

            long chatId = update.Message.Chat.Id;
            string text = update.Message.Text;

            if (text == "/start")
            {
                var keyboard = new ReplyKeyboardMarkup(new[]
                {
                    new KeyboardButton[] { "Бюджет", "Накопления" },
                    new KeyboardButton[] { "Быстрые советы" }
                })
                { ResizeKeyboard = true };

                await bot.SendTextMessageAsync(chatId, "Меню. Выберите команду:", replyMarkup: keyboard);
                return;
            }

            string prompt = "";

            if (text == "Бюджет")
            {
                await bot.SendTextMessageAsync(chatId, "Введите ваш доход:");
                return;
            }

            if (decimal.TryParse(text, out decimal income))
            {
                prompt = $"У меня доход {income}. Как распределить бюджет?";
            }
            else if (text == "Накопления")
            {
                await bot.SendTextMessageAsync(chatId, "Введите цель накоплений (например 50000 за 10 месяцев):");
                return;
            }
            else if (text.Contains("меся"))
            {
                prompt = $"Я хочу накопить {text}. Составь план.";
            }
            else if (text == "Быстрые советы")
            {
                prompt = "Дай 3 простых совета по финансам.";
            }
            else
            {
                prompt = $"Ответь на вопрос: {text}";
            }

            // === Запрос к ИИ ===
            var data = new
            {
                model = "deepseek/deepseek-chat-v3-0324",
                messages = new[]
                {
                    new { role = "system", content = "Ты — финансовый консультант. Отвечай на русском." },
                    new { role = "user", content = prompt }
                }
            };

            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            client.DefaultRequestHeaders.Clear();
            client.DefaultRequestHeaders.Add("Authorization", "Bearer " + apiKey);

            var resp = await client.PostAsync("https://openrouter.ai/api/v1/chat/completions", content);
            var result = await resp.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(result);
            string answer = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (answer.Contains("</think>"))
            {
                answer = answer.Split("</think>\n\n").Last();
            }

            await bot.SendTextMessageAsync(chatId, answer);

        },
        async (bot, err, token) =>
        {
            Console.WriteLine("Ошибка: " + err.Message);
        });

        Console.ReadKey();
    }
}
