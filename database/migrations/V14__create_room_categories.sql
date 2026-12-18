-- Категории комнат.
create table room_categories(
    id   smallint primary key,
    name text not null unique
);

insert into room_categories (id, name) values
    (1, 'ИТ'),
    (2, 'Химбио'),
    (3, 'Языки'),
    (4, 'Другое');