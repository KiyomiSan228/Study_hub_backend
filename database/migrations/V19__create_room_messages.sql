-- Сообщения чата комнаты.
create table room_messages(
    id         bigserial primary key,
    room_id    bigint not null references rooms,
    user_id    uuid not null references users on delete cascade,
    body       varchar(1000) not null,
    created_at timestamptz not null default now()
);

-- Поиск сообщений комнаты в хронологическом порядке.
create index room_messages_chat_idx
    on room_messages (room_id, created_at, id);

-- Поиск последнего сообщения пользователя.
create index room_messages_sender_idx
    on room_messages (user_id, created_at desc);