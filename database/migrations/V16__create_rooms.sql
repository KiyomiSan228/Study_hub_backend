-- Комнаты коворкинга.
create table rooms(
    id             bigserial primary key,
    creator_id     uuid references users on delete set null,
    owner_id       uuid unique,
    name           varchar(50) not null,
    description    varchar(1000),
    category_id    smallint not null references room_categories,
    access_type_id smallint not null references room_access_types,
    capacity       smallint not null check (capacity between 2 and 50),
    slug           text not null,
    created_at     timestamptz not null default now(),
    empty_since    timestamptz,
    closed_at      timestamptz
);

-- Уникальный адрес среди активных комнат без учёта регистра.
create unique index rooms_active_slug_idx
    on rooms (lower(slug))
    where closed_at is null;

-- Проверка времени последнего создания комнаты.
create index rooms_creator_time_idx
    on rooms (creator_id, created_at desc);

-- Связь сессий фокуса с комнатами.
alter table focus_sessions
    add constraint focus_sessions_room_fk
    foreign key (room_id) references rooms on delete restrict;
