using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace VoltagePractice2026.Telegram
{
    internal class TelegramBotService
    {
        private readonly TelegramBotClient bot;

        private readonly Func<string, Task<string>> getData;

        // Конструктор
        public TelegramBotService(string token, Func<string, Task<string>> getData, CancellationToken cancellationToken)
        {
            bot = new TelegramBotClient(token, cancellationToken: cancellationToken);

            this.getData = getData;
        }

        // Запуск бота
        public void Start()
        {
            bot.OnError += HandleError;
            bot.OnMessage += HandleMessage;
        }

        // Обробка повідомлень
        private async Task HandleMessage(Message message, UpdateType type)
        {
            if (type != UpdateType.Message || message.Text == null || message.From == null || message.Chat.Type != ChatType.Private)
            {
                return;
            }

            string text = message.Text;

            // Отримання власного Telegram ID
            if (text == "/id")
            {
                await bot.SendMessage(message.Chat.Id, $"Ваш ID: {message.From.Id}");

                return;
            }

            // Перевірка доступу
            if (!TelegramAccessStore.IsAllowed(message.From.Id))
            {
                await bot.SendMessage(message.Chat.Id, "⛔ Доступ заборонено.\n\n" + "Зверніться до адміністратора.\n" + $"Ваш Telegram ID: {message.From.Id}");

                return;
            }

            // Відображення меню
            if (text == "/start")
            {
                var keyboard = new ReplyKeyboardMarkup(
                    new KeyboardButton[][]
                    {
                        new KeyboardButton[]
                        {
                            new("☀️ СЕС"),
                            new("☀️ СЕС 2")
                        },

                        new KeyboardButton[]
                        {
                            new("🔋 УЗЕ"),
                            new("⚡ Мережа")
                        },

                        new KeyboardButton[]
                        {
                            new("🏠 Споживання"),
                            new("⚙️ Конденсаторна установка")
                        },

                        new KeyboardButton[]
                        {
                            new("📊 Усі пристрої")
                        }
                    })
                {
                    ResizeKeyboard = true
                };

                await bot.SendMessage(message.Chat.Id, "Виберіть пристрій:", replyMarkup: keyboard);

                return;
            }

            // Відображення всіх пристроїв
            if (text == "📊 Усі пристрої")
            {
                string[] devices =
                {
                    "СЕС",
                    "СЕС 2",
                    "Узе",
                    "Мережа",
                    "Споживання",
                    "Конденсаторна установка"
                };

                foreach (string device in devices)
                {
                    string data = await getData(device);

                    await bot.SendMessage(message.Chat.Id, data);
                }

                return;
            }

            // Визначення вибраного пристрою
            string? deviceName = text switch
            {
                "☀️ СЕС" => "СЕС",

                "☀️ СЕС 2" => "СЕС 2",

                "🔋 УЗЕ" => "Узе",

                "⚡ Мережа" => "Мережа",

                "🏠 Споживання" => "Споживання",

                "⚙️ Конденсаторна установка" =>"Конденсаторна установка",  _ => null
            };

            // Перевірка команди
            if (deviceName == null)
            {
                await bot.SendMessage(message.Chat.Id, "Виберіть пристрій або введіть /start");

                return;
            }

            // Отримання показників
            string result = await getData(deviceName);

            // Надсилання показників у Telegram
            await bot.SendMessage(message.Chat.Id, result);
        }

        // Обробка помилок
        private Task HandleError(Exception exception, HandleErrorSource source)
        {
            Debug.WriteLine($"Telegram: {exception.GetType().Name}");

            return Task.CompletedTask;
        }
    }
}
