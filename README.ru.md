<h1 align="center">Lizerium Restarter Server</h1>

<p align="center">
  <img src="https://shields.dvurechensky.pro/badge/.NET-8-blue?style=for-the-badge" />
  <img src="https://shields.dvurechensky.pro/badge/Platform-Windows_Server-green?style=for-the-badge" />
  <img src="https://shields.dvurechensky.pro/badge/API-REST-orange?style=for-the-badge" />
  <img src="https://shields.dvurechensky.pro/badge/Languages-EN%20%7C%20RU-red?style=for-the-badge" />
</p>

<p align="center">
  <b>Автоматический мониторинг</b>, перезапуск и удалённое API-управление игровыми серверами Freelancer.
</p>

<div align="center" style="margin: 20px 0; padding: 10px; background: #1c1917; border-radius: 10px;">
  <strong>🌐 Язык: </strong>
  
  <span style="color: #F5F752; margin: 0 10px;">
    ✅ 🇷🇺 Русский (текущий)
  </span>
  | 
  <a href="README.md" style="color: #0891b2; margin: 0 10px;">
    🇺🇸 English
  </a>
</div>

---

> [!NOTE]
> Этот проект является частью экосистемы **Lizerium** и относится к направлению:
>
> - [`Lizerium.Software.Structs`](https://github.com/Lizerium/Lizerium.Software.Structs)
>
> Если вы ищете связанные инженерные и вспомогательные инструменты, начните оттуда.

## Возможности

- Автоматический перезапуск при остановке процесса сервера
- Перезапуск при отсутствии игроков заданное время
- Запись событий и изменений числа игроков в ежедневные файлы
- Мини HTTP API для ботов / сайтов / мониторинга
- Мультиязычный интерфейс (Русский / English)
- JSON конфигурация
- Лёгкая standalone утилита на .NET 8

## Журналы

Журналы находятся в `logs/restarter-YYYY-MM-DD.log` рядом с приложением. Даты и время записываются в UTC. Restarter хранит журналы за 30 календарных дней и проверяет срок хранения при запуске и ежедневно во время работы. Список игроков доступен через `/users`.

## API

### Локально

![Local](media/api_local.png)

### Глобально

![Global](media/api_global.png)

## Быстрый старт

```bash
dotnet build -c Release
```

Запуск:

```bash
Lizerium.Restarter.Server.exe
```

## Конфигурация

Отредактируйте:

```text
appsettings.json
```

Пример:

```json
{
	"StatsFilePath": "stats.json",
	"ServerExecutablePath": "flserver.exe",
	"RestartIfNoPlayersAfterMinutes": 60,
	"CheckIntervalSeconds": 5,
	"ApiPort": 52349,
	"Language": "Ru"
}
```

## Языки интерфейса

Поддерживаются:

- Русский
- English

Смена языка:

```json
"Language": "En"
```

## Документация

- [BUILD.md](docs/BUILD.md)
- [DEPLOY_WINDOWS.md](docs/DEPLOY_WINDOWS.md)
- [API.md](docs/API.md)

## Технологии

- .NET 8
- Kestrel
- JSON API
- Подготовлено для Windows Server

## Лицензия

MIT
