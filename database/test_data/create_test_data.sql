-- Тестовые данные.

begin;

-- пользователи. 
insert into users (id, name, username, email, phone, password_hash, created_at)
values
    ('0195a9c0-0001-7000-8000-000000000001', 'Демо-пользователь', 'demo', 'demo@studyhub.local', '+79990000000',
     'AQAAAAIAAYagAAAAELSUlurLsYMZO1yahwE7HH+Au8VI3hY5NTNae4TC1xJPH8UjFNB2Jz4LpwR5GPPX0w==', '2025-03-18 10:00:00+03'),
    ('0195a9c0-0002-7000-8000-000000000002', 'Анна Иванова', 'anna', 'anna@studyhub.local', '+79991112233',
     'AQAAAAIAAYagAAAAEBpgXRJVWLI1EN+lEAyUq7zoAwHpXU19jloOIPLypmwumUH0fqDXWZ8oHoC6EJO+Nw==', '2025-03-19 11:30:00+03'),
    ('0195a9c0-0003-7000-8000-000000000003', 'Пётр Смирнов', 'petr', 'petr@studyhub.local', '+79994445566',
     'AQAAAAIAAYagAAAAEOkgeD8lPOKW2xxWyUVEffc6ZxAjDMSbJAfipR7i79nAKbE45j3L7jxvayvvqTbXcQ==', '2025-03-20 09:00:00+03');

-- костры. 
insert into fires (user_id, logs, logs_updated_at)
values
    ('0195a9c0-0001-7000-8000-000000000001', 45, current_timestamp),
    ('0195a9c0-0002-7000-8000-000000000002', 0, current_timestamp),
    ('0195a9c0-0003-7000-8000-000000000003', 0, current_timestamp);

-- задачи. 
insert into tasks (user_id, difficulty_id, status_id, title, description, date, created_at, completed_at)
values
    ('0195a9c0-0001-7000-8000-000000000001', 2, 2, 'Прочитать главу по ООП', 'Глава про наследование и полиморфизм',
     current_date - 6, current_date - 7 + time '09:00', current_date - 6 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 3, 2, 'Решить задачи по матанализу', 'Номера 12–20 из задачника',
     current_date - 5, current_date - 7 + time '09:00', current_date - 5 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 1, 3, 'Сходить в библиотеку', null,
     current_date - 5, current_date - 7 + time '09:00', current_date - 5 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 2, 2, 'Подготовить конспект по БД', 'Нормальные формы и индексы',
     current_date - 4, current_date - 7 + time '09:00', current_date - 4 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 3, 2, 'Сделать лабораторную по КГ', 'Освещение в OpenGL',
     current_date - 3, current_date - 7 + time '09:00', current_date - 3 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 1, 2, 'Повторить английские слова', null,
     current_date - 2, current_date - 7 + time '09:00', current_date - 2 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 3, 3, 'Написать эссе по этике ИИ', 'Тема: ответственность за решения ИИ',
     current_date - 2, current_date - 7 + time '09:00', current_date - 2 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 2, 2, 'Разобрать лекцию по электронике', 'Операционные усилители',
     current_date - 1, current_date - 7 + time '09:00', current_date - 1 + time '18:00'),
    ('0195a9c0-0001-7000-8000-000000000001', 3, 2, 'Сделать ERD для проекта', 'Обновить диаграмму после перехода на UUID',
     current_date, current_date - 7 + time '09:00', current_timestamp),
    ('0195a9c0-0001-7000-8000-000000000001', 1, 2, 'Ответить на письмо куратору', null,
     current_date, current_date - 7 + time '09:00', current_timestamp),
    ('0195a9c0-0001-7000-8000-000000000001', 2, 1, 'Подготовиться к защите лабы', 'Повторить',
     current_date, current_date - 7 + time '09:00', null),
    ('0195a9c0-0001-7000-8000-000000000001', 1, 1, 'Повторить SQL-запросы', 'join, group by, having',
     current_date, current_date - 7 + time '09:00', null),
    ('0195a9c0-0001-7000-8000-000000000001', 3, 1, 'Сдать отчёт по ТКА', null,
     current_date + 1, current_date - 7 + time '09:00', null),
    ('0195a9c0-0001-7000-8000-000000000001', 1, 1, 'Купить тетради', null, current_date + 2, current_date - 7 + time '09:00', null),
    ('0195a9c0-0001-7000-8000-000000000001', 3, 1, 'Начать курсовую', 'Выбрать тему и составить план',
     current_date + 5, current_date - 7 + time '09:00', null),
    ('0195a9c0-0002-7000-8000-000000000002', 2, 1, 'Задача Анны на сегодня', null, current_date, current_timestamp, null),
    ('0195a9c0-0003-7000-8000-000000000003', 1, 1, 'Задача Петра на завтра', null, current_date + 1, current_timestamp, null);

-- блокнот.
insert into notes (user_id, title, body, created_at, updated_at)
values
    ('0195a9c0-0001-7000-8000-000000000001', 'Идеи для курсовой', 'Трекер привычек.',
     current_timestamp - interval '5 days', current_timestamp - interval '5 days'),
    ('0195a9c0-0001-7000-8000-000000000001', 'Вопросы к защите', '??????',
     current_timestamp - interval '1 day', current_timestamp - interval '1 day'),
    ('0195a9c0-0001-7000-8000-000000000001', 'Список покупок', 'Тетради, ручки, маркеры.',
     current_timestamp - interval '2 hours', current_timestamp - interval '2 hours');

-- попытки входа по почте и телефону. после ошибки анна вошла успешно.
insert into login_attempts (user_id, login, success, attempted_at)
values
    ('0195a9c0-0001-7000-8000-000000000001', 'demo@studyhub.local', true, '2025-04-01 09:00:00+03'),
    ('0195a9c0-0002-7000-8000-000000000002', 'anna@studyhub.local', true, '2025-04-02 12:00:00+03'),
    ('0195a9c0-0003-7000-8000-000000000003', '+79994445566', true, current_timestamp - interval '2 hours'),
    ('0195a9c0-0002-7000-8000-000000000002', 'anna@studyhub.local', false, current_timestamp - interval '95 minutes'),
    ('0195a9c0-0002-7000-8000-000000000002', 'anna@studyhub.local', true, current_timestamp - interval '90 minutes'),
    ('0195a9c0-0001-7000-8000-000000000001', 'demo@studyhub.local', true, current_timestamp - interval '1 hour');

-- сеансы входа. первые два истекли или отозваны, остальные действуют 30 дней.
insert into auth_sessions (user_id, token_hash, created_at, expires_at, revoked_at)
values
    ('0195a9c0-0001-7000-8000-000000000001', '28CD64AE269C1D9ADA3084828E610C6336A785512A12B2484CA141BC066DBD29',
     '2025-04-01 09:00:00+03', '2025-05-01 09:00:00+03', null),
    ('0195a9c0-0002-7000-8000-000000000002', '0525F7976A93C85A6BC3C9C3BF1E7915E1C2339FC7301913F1672E856624924D',
     '2025-04-02 12:00:00+03', '2025-05-02 12:00:00+03', '2025-04-02 14:15:00+03'),
    ('0195a9c0-0003-7000-8000-000000000003', '3AB82EECDDCC8A8433909E129B83CC27107009072DA54014A468D1E3B0FB9F0F',
     current_timestamp - interval '2 hours', current_timestamp - interval '2 hours' + interval '30 days', null),
    ('0195a9c0-0002-7000-8000-000000000002', '960F2347131728AA2E72C58A93C140531505F64B6E43C69D8983F4C4BB1B3374',
     current_timestamp - interval '90 minutes', current_timestamp - interval '90 minutes' + interval '30 days', null),
    ('0195a9c0-0001-7000-8000-000000000001', '1CCD8B7734CEEE563BD83383045F39F51496EC7BCD6FA035CD9A5003BBBEA060',
     current_timestamp - interval '1 hour', current_timestamp - interval '1 hour' + interval '30 days', null);

-- анна дружит с обоими пользователями. запрос петра к демо-пользователю ожидает ответа.
insert into friendships (sender_id, receiver_id, created_at, accepted_at)
values
    ('0195a9c0-0001-7000-8000-000000000001', '0195a9c0-0002-7000-8000-000000000002',
     '2025-03-21 12:00:00+03', '2025-03-21 12:05:00+03'),
    ('0195a9c0-0002-7000-8000-000000000002', '0195a9c0-0003-7000-8000-000000000003',
     '2025-03-22 13:15:00+03', '2025-03-22 13:20:00+03'),
    ('0195a9c0-0003-7000-8000-000000000003', '0195a9c0-0001-7000-8000-000000000001', current_timestamp - interval '12 minutes', null);

-- открытая комната анны, приватная комната демо-пользователя и архивная комната.
-- состав участников проверяется при commit, поэтому владельцев указываем сразу.
insert into rooms (id, creator_id, owner_id, name, description, category_id, access_type_id, capacity, slug, created_at, empty_since, closed_at)
values
    (1, '0195a9c0-0002-7000-8000-000000000002', '0195a9c0-0002-7000-8000-000000000002',
     'Практика SQL', 'Разбираем JOIN, GROUP BY и HAVING.', 1, 1, 8, 'studyhub-sql', current_timestamp - interval '45 minutes', null, null),
    (2, '0195a9c0-0001-7000-8000-000000000001', '0195a9c0-0001-7000-8000-000000000001',
     'Защита лабораторной', 'Готовим ответы на вопросы к защите.', 1, 2, 4, 'F306564BAB8E2AD646295407FDADC53059BD8CAFDE6B76D3', current_timestamp - interval '35 minutes', null, null),
    (3, '0195a9c0-0002-7000-8000-000000000002', null,
     'Английский язык', 'Повторяем слова перед зачётом.', 3, 1, 6, 'studyhub-english', '2025-04-02 12:10:00+03', '2025-04-02 13:00:00+03', '2025-04-02 13:10:00+03');

-- в открытой комнате два участника, в приватной один. закрытая комната пуста.
insert into room_members (room_id, user_id, joined_at, last_activity_at)
values
    (1, '0195a9c0-0002-7000-8000-000000000002', current_timestamp - interval '45 minutes', current_timestamp),
    (1, '0195a9c0-0003-7000-8000-000000000003', current_timestamp - interval '20 minutes', current_timestamp - interval '2 minutes'),
    (2, '0195a9c0-0001-7000-8000-000000000001', current_timestamp - interval '35 minutes', current_timestamp - interval '1 minute');

-- анна приглашает демо-пользователя в открытую комнату.
insert into room_invitations (room_id, sender_id, receiver_id, created_at, expires_at)
values
    (1, '0195a9c0-0002-7000-8000-000000000002', '0195a9c0-0001-7000-8000-000000000001',
     current_timestamp, current_timestamp + interval '10 minutes');

-- переписка в открытой комнате.
insert into room_messages (room_id, user_id, body, created_at)
values
    (1, '0195a9c0-0002-7000-8000-000000000002',
     'Начнём с JOIN. Как вывести всех студентов, даже если у них нет задач?', current_timestamp - interval '19 minutes'),
    (1, '0195a9c0-0003-7000-8000-000000000003',
     'Через LEFT JOIN. А чтобы посчитать задачи, нужно сгруппировать по студенту.', current_timestamp - interval '18 minutes'),
    (1, '0195a9c0-0002-7000-8000-000000000002',
     'Верно! Теперь оставим только тех, у кого больше трёх задач.', current_timestamp - interval '17 minutes'),
    (1, '0195a9c0-0003-7000-8000-000000000003', 'Добавлю HAVING COUNT(tasks.id) > 3.', current_timestamp - interval '16 minutes');

-- пётр исключён из приватной комнаты до вступления в открытую.
insert into room_bans (room_id, user_id, created_at)
values
    (2, '0195a9c0-0003-7000-8000-000000000003', current_timestamp - interval '25 minutes');

-- личный фокус демо-пользователя. статус 2 — завершена, 3 — прервана.
insert into focus_sessions (id, user_id, planned_seconds, started_at, ended_at, status_id, room_id)
values
    (1, '0195a9c0-0001-7000-8000-000000000001', 1500, current_date - 5 + time '10:00', current_date - 5 + time '10:25', 2, null),
    (2, '0195a9c0-0001-7000-8000-000000000001', 3000, current_date - 4 + time '14:00', current_date - 4 + time '14:50', 2, null),
    (3, '0195a9c0-0001-7000-8000-000000000001', 1500, current_date - 3 + time '11:00', current_date - 3 + time '11:20', 3, null),
    (4, '0195a9c0-0001-7000-8000-000000000001', 2700, current_date - 2 + time '16:00', current_date - 2 + time '16:45', 2, null),
    (5, '0195a9c0-0001-7000-8000-000000000001', 1500, current_date - 1 + time '09:30', current_date - 1 + time '09:55', 2, null),
    (6, '0195a9c0-0001-7000-8000-000000000001', 3600,
     current_timestamp - interval '50 minutes', current_timestamp - interval '10 minutes', 3, null);

-- фокус в комнатах. лимит 12 часов. анна завершила сессию, у петра таймер идёт.
insert into focus_sessions (id, user_id, planned_seconds, started_at, ended_at, status_id, room_id)
values
    (7, '0195a9c0-0002-7000-8000-000000000002', 43200, '2025-04-02 12:15:00+03', '2025-04-02 12:55:00+03', 2, 3),
    (8, '0195a9c0-0003-7000-8000-000000000003', 43200, current_timestamp - interval '15 minutes', null, 1, 1);

-- в каждой прерванной сессии пауза с 10-й по 15-ю минуту.
insert into focus_pauses (session_id, started_at, ended_at)
values
    (3, current_date - 3 + time '11:10', current_date - 3 + time '11:15'),
    (6, current_timestamp - interval '40 minutes', current_timestamp - interval '35 minutes');

select setval('rooms_id_seq', (select max(id) from rooms));
select setval('focus_sessions_id_seq', (select max(id) from focus_sessions));

commit;
