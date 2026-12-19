# Study_hub_backend
Backend for a productivity app "StudyHub".
Backend: Salbieva Anastasia,
DB engineer: Pavlova Ksenia

CI/CD и деплой на сервер описаны в [deploy/README.md](deploy/README.md).

## Запуск StudyHub через Docker Compose

Установите Docker с Compose v2 и запустите Docker Engine или Docker Desktop в режиме Linux-контейнеров. Понадобятся свободные порты `3000` и `8080`. Для первой сборки нужен доступ к реестрам образов, NuGet, npm и GitHub. Compose получает [фронтенд](https://github.com/milkabu264-png/studyhub-frontend) из ветки `main`.

### 1. Подготовьте окружение

Откройте терминал в корне репозитория рядом с `docker-compose.yml`. Если файла `.env` ещё нет, скопируйте шаблон.

В PowerShell на Windows выполните

```powershell
Copy-Item .env.example .env
```

В Linux или macOS выполните

```sh
cp .env.example .env
```

В `.env` заполните `POSTGRES_PASSWORD` длинным случайным паролем. Например, сгенерируйте его в менеджере паролей. Для существующего тома укажите действующий пароль базы. Смена значения в файле сама по себе пароль в PostgreSQL не меняет.

Оставьте `FRONTEND_URL=http://localhost:3000` для локального запуска. При размещении на другом домене укажите адрес сайта со схемой и без завершающего слеша. Бэкенд использует его для CORS, то есть для разрешения запросов из браузера. Адрес не меняет привязку портов на компьютере.

Храните пароль только локально. Файл `.env` исключён из Git. В `.env.example` оставляйте поле пароля пустым.

### 2. Запустите приложение

```sh
docker compose up --build -d
```

При первом запуске образы собираются автоматически. Для обычного запуска в терминале с выводом журналов достаточно `docker compose up`.

1. PostgreSQL запускается и проверяет готовность принимать подключения. Данные хранятся в томе `db_data`. Порт базы доступен только внутри сети Docker по адресу `db:5432`.
2. Flyway выполняет `migrate` и применяет по порядку новые пронумерованные SQL-скрипты из [database/migrations](database/migrations). История записывается в `flyway_schema_history`. Схему меняйте только через новую миграцию, например `V21__add_index.sql`, не редактируя уже применённые файлы.
3. После успешного завершения Flyway запускается бэкенд. Его проверка `/api/health` выполняет в PostgreSQL запрос `SELECT 1`.
4. Когда бэкенд готов, стартует фронтенд. Откройте [StudyHub](http://localhost:3000).

### 3. Проверьте запуск

```sh
docker compose config --quiet
docker compose ps -a
docker compose logs flyway
```

У `db`, `backend` и `frontend` должен появиться статус `healthy`. Для `flyway` ожидается `Exited (0)` — миграции завершены успешно. При повторном запуске Flyway проверит историю и применит только новые миграции.

- [Проверка сервера](http://localhost:8080/health) возвращает `Healthy`.
- [Проверка соединения с PostgreSQL](http://localhost:8080/api/health) возвращает `ok`. Этот же запрос доступен [через фронтенд](http://localhost:3000/api/health).
- Swagger UI и OpenAPI включены только в окружении `Development`. При локальном запуске API с профилем `http` и отдельно настроенной базой откройте [Swagger UI](http://localhost:5000/swagger). В обычном запуске через Compose Swagger отключён.

Если Flyway сообщил об ошибке, посмотрите журнал и проверьте пароль и историю миграций. Если в базе уже есть таблицы без истории Flyway, перед дальнейшими действиями сделайте резервную копию и согласуйте исходную версию схемы с инженером БД.

### 4. Остановите проект

```sh
docker compose down
```

Данные в томе сохранятся. Параметр `-v` удаляет том вместе с базой.
