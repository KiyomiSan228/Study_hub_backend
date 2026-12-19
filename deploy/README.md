# CI/CD StudyHub

## Как это работает

В обоих репозиториях лежит workflow `.github/workflows/ci-cd.yml`.

| Репозиторий | CI на pull request и push в `main` | CD после успешного CI на `main` |
|---|---|---|
| Study_hub_backend | сборка API; полный запуск Compose: PostgreSQL → Flyway → backend → frontend, затем регистрация, вход, задача и SignalR через фронтенд | `studyhub-deploy backend` |
| studyhub-frontend | lint, тесты, сборка, Docker-образ с nginx | `studyhub-deploy frontend` |

Деплой — скрипт [deploy.sh](deploy.sh). Он работает на сервере в `/opt/studyhub`:

1. для `backend` обновляет клон до `origin/main` и делает `pg_dump` в `/opt/studyhub-backups` (хранятся последние 14 дампов);
2. пересобирает образы: для `backend` — backend и frontend, для `frontend` — только frontend из ветки `main` фронтенд-репозитория;
3. выполняет `docker compose up -d`: Flyway применяет новые миграции, затем перезапускаются сервисы;
4. ждёт статуса `healthy` у backend и frontend и проверяет `/api/health` через фронтенд;
5. удаляет висячие образы только проекта `studyhub`.

Два деплоя одновременно не выполняются: скрипт берёт блокировку.

Пока в репозитории нет секретов `DEPLOY_*`, задача деплоя завершается с предупреждением и ничего не делает.

## Настройка сервера (один раз, администратор)

Ключ из GitHub может только вызвать `studyhub-deploy backend` или `studyhub-deploy frontend`. Shell и проброс портов для него отключены.

```sh
# 1. Скрипт деплоя — копия, а не ссылка в клон: правка в репозитории не получает root без администратора
sudo install -o root -g root -m 755 /opt/studyhub/deploy/deploy.sh /usr/local/bin/studyhub-deploy

# 2. Пользователь для GitHub Actions без пароля
sudo useradd --create-home --shell /bin/sh studyhub-deploy

# 3. Ему разрешены только две команды
echo 'studyhub-deploy ALL=(root) NOPASSWD: /usr/local/bin/studyhub-deploy backend, /usr/local/bin/studyhub-deploy frontend' |
  sudo tee /etc/sudoers.d/studyhub-deploy
sudo chmod 440 /etc/sudoers.d/studyhub-deploy
sudo visudo -cf /etc/sudoers.d/studyhub-deploy

# 4. Ключ для GitHub: приватная часть уходит в секреты, публичная — в authorized_keys с forced command
ssh-keygen -t ed25519 -N '' -C github-actions-studyhub -f studyhub_deploy_key
sudo install -d -o studyhub-deploy -g studyhub-deploy -m 700 /home/studyhub-deploy/.ssh
printf 'restrict,command="sudo -n /usr/local/bin/studyhub-deploy \\"$SSH_ORIGINAL_COMMAND\\"" %s\n' "$(cat studyhub_deploy_key.pub)" |
  sudo tee /home/studyhub-deploy/.ssh/authorized_keys
sudo chown studyhub-deploy: /home/studyhub-deploy/.ssh/authorized_keys
sudo chmod 600 /home/studyhub-deploy/.ssh/authorized_keys
```

После изменения `deploy.sh` в репозитории повторите шаг 1.

## Секреты GitHub (владелец каждого репозитория)

В личном репозитории секреты Actions может добавлять только владелец. Добавьте одинаковые секреты в оба репозитория: **Settings → Secrets and variables → Actions → New repository secret**.

| Секрет | Значение |
|---|---|
| `DEPLOY_HOST` | IP или имя сервера |
| `DEPLOY_USER` | `studyhub-deploy` |
| `DEPLOY_SSH_KEY` | содержимое приватного ключа `studyhub_deploy_key` целиком |
| `DEPLOY_KNOWN_HOSTS` | вывод `ssh-keyscan -t ed25519 <сервер>`, сверенный с отпечатком на сервере |

Workflow использует окружение `production`. В **Settings → Environments → production** можно ограничить деплой веткой `main` или требовать подтверждения.

Передавайте приватный ключ через менеджер паролей, не через чат. После добавления секретов удалите локальные копии ключа.

## Ручной деплой и откат

```sh
sudo studyhub-deploy backend     # или frontend
```

Откат кода — revert коммита в `main`: CI снова задеплоит предыдущее состояние. Если новая миграция уже применилась, сначала восстановите базу из дампа:

```sh
cd /opt/studyhub
docker compose stop backend
docker compose exec -T db pg_restore -U postgres -d studyhub --clean --if-exists < /opt/studyhub-backups/<файл>.dump
docker compose start backend
```

## Безопасность

Кто может слить изменения в `main` бэкенда, тот через `docker-compose.yml` управляет контейнерами на сервере. Включите защиту ветки `main` с обязательным ревью и проверками CI.
