#!/bin/sh
# Деплой StudyHub на сервере: код → дамп базы → сборка → миграции Flyway → перезапуск → проверка.
#
# Устанавливается копией в /usr/local/bin/studyhub-deploy (root:root, 755), а не запускается из клона:
# изменение скрипта в репозитории не получает root на сервере без участия администратора.
# GitHub Actions вызывает его по SSH через forced command (deploy/README.md).
#
#   studyhub-deploy backend   — обновить клон бэкенда, пересобрать backend и frontend
#   studyhub-deploy frontend  — пересобрать только frontend (Compose берёт его из main фронтенд-репозитория)
set -eu

APP_DIR=${STUDYHUB_DIR:-/opt/studyhub}
BACKUP_DIR=${STUDYHUB_BACKUP_DIR:-/opt/studyhub-backups}
HEALTH_TIMEOUT=${STUDYHUB_HEALTH_TIMEOUT:-180}
KEEP_BACKUPS=${STUDYHUB_KEEP_BACKUPS:-14}

log() { printf '\n==> %s\n' "$*"; }
die() {
  printf 'ОШИБКА: %s\n' "$*" >&2
  exit 1
}

target=${1:-}
case $target in
  backend | frontend) ;;
  *) die "укажите backend или frontend, а не «$target»" ;;
esac

# Деплои из двух репозиториев могут прийти одновременно: выполняем по одному
exec 9>/run/lock/studyhub-deploy.lock
flock -w 900 9 || die "предыдущий деплой не завершился за 15 минут"

cd "$APP_DIR"
owner=$(stat -c %U .)
compose() { docker compose "$@"; }

if [ "$target" = backend ]; then
  log "Код бэкенда"
  # git — от владельца клона, umask 022: контейнер бэкенда работает не от root и должен читать файлы
  runuser -u "$owner" -- sh -c 'umask 022 && git fetch --quiet origin main && git reset --hard --quiet origin/main'
  git -c safe.directory="$APP_DIR" log -1 --format='%h %s'

  if [ -n "$(compose ps -q db)" ]; then
    log "Дамп базы перед миграциями"
    umask 077
    mkdir -p "$BACKUP_DIR"
    dump="$BACKUP_DIR/studyhub-$(date +%Y-%m-%d_%H%M%S).dump"
    compose exec -T db pg_dump -U postgres -d studyhub -Fc >"$dump.part"
    [ -s "$dump.part" ] || die "pg_dump вернул пустой файл"
    mv "$dump.part" "$dump"
    echo "$dump"
    # Храним последние $KEEP_BACKUPS дампов
    ls -1t "$BACKUP_DIR"/studyhub-*.dump | tail -n +"$((KEEP_BACKUPS + 1))" | xargs -r rm -f
    umask 022
  fi
  services="backend frontend"
else
  services="frontend"
fi

log "Сборка: $services"
# Базовые образы не обновляем при каждом деплое: на общем сервере мало места.
# shellcheck disable=SC2086
compose build $services

log "Миграции и перезапуск"
# flyway запускается перед backend (depends_on) и применяет только новые миграции
compose up -d --remove-orphans

log "Проверка (до $HEALTH_TIMEOUT с)"
deadline=$(($(date +%s) + HEALTH_TIMEOUT))
for service in backend frontend; do
  while :; do
    id=$(compose ps -q "$service")
    status=$([ -n "$id" ] && docker inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{else}}{{.State.Status}}{{end}}' "$id" || echo missing)
    [ "$status" = healthy ] && break
    if [ "$(date +%s)" -ge "$deadline" ]; then
      compose logs --tail 50 "$service" >&2
      die "$service не стал healthy (статус: $status)"
    fi
    sleep 3
  done
  echo "$service: healthy"
done
curl -fsS --max-time 5 http://127.0.0.1:3000/api/health >/dev/null || die "/api/health через фронтенд не отвечает"

log "Удаляем старые образы StudyHub"
# Только висячие образы этого проекта: образы других проектов на общем сервере не трогаем
docker image prune -f --filter label=com.docker.compose.project=studyhub >/dev/null || true

log "Готово"
