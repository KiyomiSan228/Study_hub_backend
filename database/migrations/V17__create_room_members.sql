-- Текущие участники комнат.
create table room_members(
    id bigserial primary key,
    room_id bigint not null references rooms on delete cascade,
    user_id uuid not null unique references users on delete cascade,
    joined_at timestamptz not null default now(),
    last_activity_at timestamptz not null default now(),
    unique (room_id, user_id)
);

-- Поиск участников комнаты по времени вступления.
create index room_members_joined_idx
    on room_members (room_id, joined_at, id);

-- Поиск неактивных участников.
create index room_members_activity_idx
    on room_members (last_activity_at);

-- Владелец должен быть участником своей комнаты.
alter table rooms
    add constraint rooms_owner_member_fk
    foreign key (id, owner_id)
    references room_members (room_id, user_id)
    deferrable initially deferred;