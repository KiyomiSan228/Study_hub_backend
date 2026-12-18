-- Приглашения в комнаты.
create table room_invitations(
    id bigserial primary key,
    room_id bigint not null references rooms,
    sender_id uuid not null references users on delete cascade,
    receiver_id uuid not null references users on delete cascade,
    created_at timestamptz not null default now(),
    expires_at timestamptz not null default now() + interval '10 minutes',
    unique (room_id, receiver_id),
    check (sender_id != receiver_id)
);

-- Поиск входящих приглашений.
create index room_invitations_receiver_idx
    on room_invitations (receiver_id, expires_at);

-- Поиск отправленных приглашений.
create index room_invitations_sender_idx
    on room_invitations (sender_id);

-- Поиск истёкших приглашений.
create index room_invitations_expiry_idx
    on room_invitations (expires_at);