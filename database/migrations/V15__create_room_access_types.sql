-- Типы доступа к комнате.
create table room_access_types(
    id   smallint primary key,
    name text not null unique
);

insert into room_access_types (id, name) values
    (1, 'Открытая'),
    (2, 'Приватная');