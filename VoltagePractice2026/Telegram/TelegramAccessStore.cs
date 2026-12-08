using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VoltagePractice2026.Telegram
{
    internal static class TelegramAccessStore
    {
        // Папка для збереження налаштувань
        private static readonly string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VoltagePractice2026");

        // Файл із дозволеними Telegram ID
        private static readonly string filePath = Path.Combine(folderPath, "telegram_users.txt");

        // Захист від одночасного доступу до файлу
        private static readonly object sync = new();

        // Отримання всіх дозволених користувачів
        public static long[] GetUsers()
        {
            lock (sync)
            {
                return ReadUsers().OrderBy(id => id).ToArray();
            }
        }

        // Додавання користувача
        public static bool AddUser(long userId)
        {
            if (userId <= 0)
                return false;

            lock (sync)
            {
                var users = ReadUsers();

                if (!users.Add(userId))
                    return false;

                SaveUsers(users);

                return true;
            }
        }

        // Видалення користувача
        public static bool RemoveUser(long userId)
        {
            lock (sync)
            {
                var users = ReadUsers();

                if (!users.Remove(userId))
                    return false;

                SaveUsers(users);

                return true;
            }
        }

        // Перевірка доступу
        public static bool IsAllowed(long userId)
        {
            lock (sync)
            {
                try
                {
                    return ReadUsers().Contains(userId);
                }
                catch (IOException)
                {
                    return false;
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
            }
        }

        // Читання ID із файлу
        private static HashSet<long> ReadUsers()
        {
            var users = new HashSet<long>();

            string[] lines;

            try
            {
                lines = File.ReadAllLines(filePath);
            }
            catch (FileNotFoundException)
            {
                return users;
            }
            catch (DirectoryNotFoundException)
            {
                return users;
            }

            foreach (string line in lines)
            {
                if (long.TryParse(line, out long id) && id > 0)
                {
                    users.Add(id);
                }
            }

            return users;
        }

        // Збереження ID у файл
        private static void SaveUsers(HashSet<long> users)
        {
            Directory.CreateDirectory(folderPath);

            string tempPath = filePath + ".tmp";

            File.WriteAllLines(tempPath, users.OrderBy(id => id).Select(id => id.ToString()));

            File.Move(tempPath, filePath, true);
        }
    }
}
