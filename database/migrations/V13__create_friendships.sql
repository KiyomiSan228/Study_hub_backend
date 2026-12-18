-- Запросы в друзья и подтверждённая дружба.
create table friendships(
    id bigserial primary key,
    sender_id uuid not null references users on delete cascade,
    receiver_id uuid not null references users on delete cascade,
    created_at timestamptz not null default now(),
    accepted_at timestamptz,
    check (sender_id != receiver_id)
);

-- Запрет повторных и встречных запросов.
create unique index friendships_pair_idx on friendships
    (least(sender_id, receiver_id), greatest(sender_id, receiver_id));

-- Поиск отправленных и входящих запросов.
create index friendships_sender_idx on friendships (sender_id);
create index friendships_receiver_idx on friendships (receiver_id);