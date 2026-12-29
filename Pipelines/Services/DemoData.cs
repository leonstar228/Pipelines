using Pipelines.Models;

namespace Pipelines.Services;

internal static class DemoData
{
    public static IncidentData Create()
    {
        string[] team = ["Олена Коваль", "Андрій Мельник", "Марія Бондар", "Дмитро Шевченко"];
        string[] reporters = ["Анна Кравець", "Ігор Левченко", "Софія Бойко"];
        var now = DateTimeOffset.Now;
        Incident Sample(int id, string title, string description, string category, string priority,
            int minutesAgo, int? employee = null, string? solution = null)
        {
            var created = now.AddMinutes(-minutesAgo);
            return new Incident
            {
                Id = id, Title = title, Description = description, Category = category, Priority = priority,
                ReporterName = reporters[id % 3], ReporterEmail = $"user{id % 3 + 1}@example.com",
                CreatedAt = created, AssignedTo = employee is int index ? team[index] : null,
                Status = solution != null ? "Closed" : employee != null ? "InProgress" : "New",
                Comment = solution, ClosedAt = solution != null ? created.AddMinutes(45) : null
            };
        }

        return new(team, [
            Sample(12, "Немає доступу до VPN", "Під час підключення до корпоративної мережі з’являється помилка авторизації.", "Мережа", "High", 12),
            Sample(11, "Не працює принтер у бухгалтерії", "Документи залишаються в черзі на друк у кабінеті 214.", "Обладнання", "Medium", 48, 0),
            Sample(10, "Помилка входу в CRM", "Після введення пароля знову відкривається форма входу.", "Доступ", "High", 96, 1),
            Sample(9, "Оновлення Microsoft Office", "Потрібно встановити оновлення на ноутбуці для презентацій.", "Програмне забезпечення", "Low", 163),
            Sample(8, "Не надходять листи в Outlook", "Пошта не синхронізується з учорашнього вечора.", "Електронна пошта", "Medium", 245, 2, "Відновлено синхронізацію поштової скриньки."),
            Sample(7, "Повільне з’єднання Wi-Fi", "Слабкий сигнал у переговорній кімнаті на другому поверсі.", "Мережа", "Medium", 361, 3),
            Sample(6, "Доступ до спільної папки", "Потрібен доступ на читання до файлів відділу.", "Доступ", "Low", 485),
            Sample(5, "Не вмикається монітор", "Екран гасне через кілька секунд після запуску.", "Обладнання", "High", 810, 1, "Замінено кабель живлення монітора."),
            Sample(4, "Збій під час експорту звіту", "Під час збереження звіту у PDF застосунок зависає.", "Програмне забезпечення", "Medium", 1480, 2),
            Sample(3, "Заміна клавіатури", "Не працює клавіша пробілу на робочому місці 18.", "Обладнання", "Low", 1720, 0, "Видано нову клавіатуру."),
            Sample(2, "Відновлення пароля", "Після зміни пароля не вдається ввійти в портал.", "Доступ", "Medium", 2300, 3, "Відновлено доступ до порталу."),
            Sample(1, "Відеозв’язок у конференц-залі", "Учасники зустрічі не бачать зображення з камери.", "Обладнання", "Medium", 2940, 0, "Встановлено драйвер камери та перевірено відеозв’язок.")
        ]);
    }
}
