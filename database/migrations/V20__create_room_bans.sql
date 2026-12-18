-- Пользователи, исключённые из комнат.
create table room_bans(
    id         bigserial primary key,
    room_id    bigint not null references rooms,
    user_id    uuid not null references users on delete cascade,
    created_at timestamptz not null default now(),
    unique (room_id, user_id)
);

-- Поиск комнат, из которых исключён пользователь.
create index room_bans_user_idx
    on room_bans (user_id);